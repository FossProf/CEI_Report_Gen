using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using CEI.ReportGenerator.App.Services;
using CEI.ReportGenerator.Core;
using CEI.ReportGenerator.Core.Models;
using CEI.ReportGenerator.Core.Services;
using Microsoft.Win32;

namespace CEI.ReportGenerator.App.Views;

public partial class ProjectSetupWindow : Window
{
    private readonly Project? _existing;
    private ProjectLocationResolutionOutcome? _locationResolution;

    public ProjectSetupWindow(Project? existing = null)
    {
        InitializeComponent();
        _existing = existing;
        NameBox.TextChanged += NameBox_TextChanged;

        if (existing is not null)
        {
            Title = "Edit Project";
            SaveButton.Content = "Save Changes";
            ProjectFolderLabel.Text = "Project folder *";
            ProjectFolderHelpText.Text = "Project files remain in this folder:";
            FolderBox.Text = existing.FolderPath;
            FolderBrowseButton.IsEnabled = false;
            PopulateFrom(existing);
            ProjectFolderPreviewText.Text = existing.FolderPath;
        }
        else
        {
            FolderBox.Text = App.CurrentApp.Settings.DefaultProjectsFolder;
            try
            {
                ApplicationSettingsValidator.ValidateAndEnsureFolder(FolderBox.Text);
            }
            catch
            {
                // Keep the configured path visible even if it cannot be created yet.
            }

            var bundledTemplate = Path.Combine(AppContext.BaseDirectory, "Templates", "CEI_Base_Template_Refined.docx");
            if (File.Exists(bundledTemplate))
            {
                TemplateBox.Text = bundledTemplate;
            }

            RefreshNewProjectFolderPreview();
        }
    }

    public Project? CreatedProject { get; private set; }

    private string ProjectRootPath => FolderBox.Text.Trim();

    private string SuggestedProjectFolderName => ProjectLayout.SanitizeProjectFolderName(NameBox.Text);

    private string ProjectFolderPath
        => _existing?.FolderPath ?? BuildNewProjectFolderPath();

    private void PopulateFrom(Project project)
    {
        NameBox.Text = project.Name;
        NumberBox.Text = project.Number;
        OwnerBox.Text = project.Owner;
        ContractBox.Text = project.ContractManager;
        GeneralBox.Text = project.GeneralContractor;
        ProjectLocationBox.Text = project.LocationText;
        TemplateBox.Text = project.TemplatePath;
        InspectorNameBox.Text = string.IsNullOrWhiteSpace(project.InspectorName)
            ? SignatureStore.DeriveDisplayName(project.InspectorSignaturePath)
            : project.InspectorName;
        ProjectManagerNameBox.Text = string.IsNullOrWhiteSpace(project.ProjectManagerName)
            ? SignatureStore.DeriveDisplayName(project.ProjectManagerSignaturePath)
            : project.ProjectManagerName;
        RefreshSignatureCombo(InspectorSigCombo, project.InspectorSignaturePath);
        RefreshSignatureCombo(PMSigCombo, project.ProjectManagerSignaturePath);
        if (project.Coordinates is not null)
        {
            _locationResolution = ProjectLocationResolutionOutcome.FromCached(project.LocationText, project.Coordinates);
            ProjectLocationStatusText.Text = "Location resolved.";
        }
    }

    private void NameBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (_existing is not null)
        {
            return;
        }

        RefreshNewProjectFolderPreview();
        RefreshSignatureCombo(InspectorSigCombo, string.Empty);
        RefreshSignatureCombo(PMSigCombo, string.Empty);
    }

    private void FolderBrowseButton_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFolderDialog
        {
            Title = "Select the parent folder for the new project",
            InitialDirectory = GetExistingParent(ProjectRootPath)
        };
        if (dialog.ShowDialog(this) == true)
        {
            FolderBox.Text = dialog.FolderName;
            RefreshNewProjectFolderPreview();
            RefreshSignatureCombo(InspectorSigCombo, string.Empty);
            RefreshSignatureCombo(PMSigCombo, string.Empty);
        }
    }

    private void TemplateBrowseButton_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = "Select the approved CEI Word template",
            Filter = "Word documents (*.docx)|*.docx|All files (*.*)|*.*"
        };
        if (dialog.ShowDialog(this) == true)
        {
            TemplateBox.Text = dialog.FileName;
        }
    }

    private void RefreshSignaturesButton_Click(object sender, RoutedEventArgs e)
    {
        RefreshSignatureCombo(InspectorSigCombo, InspectorSigCombo.SelectedItem as string ?? string.Empty);
        RefreshSignatureCombo(PMSigCombo, PMSigCombo.SelectedItem as string ?? string.Empty);
    }

    private void OpenSignatureFolderButton_Click(object sender, RoutedEventArgs e)
    {
        var folder = ProjectFolderPath;
        if (string.IsNullOrWhiteSpace(folder))
        {
            ShowErrors(new[] { "Enter a project name and select the parent project location first." });
            return;
        }

        Directory.CreateDirectory(folder);
        var signaturesFolder = Path.Combine(folder, ProjectLayout.SignaturesFolderName);
        Directory.CreateDirectory(signaturesFolder);
        Process.Start(new ProcessStartInfo
        {
            FileName = signaturesFolder,
            UseShellExecute = true
        });
    }

    private void InspectorSigImportButton_Click(object sender, RoutedEventArgs e)
    {
        ImportSignature(InspectorSigCombo);
    }

    private void PMSigImportButton_Click(object sender, RoutedEventArgs e)
    {
        ImportSignature(PMSigCombo);
    }

    private void InspectorSigCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        FillDerivedNameIfEmpty(InspectorSigCombo, InspectorNameBox);
    }

    private void PMSigCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        FillDerivedNameIfEmpty(PMSigCombo, ProjectManagerNameBox);
    }

    private static void FillDerivedNameIfEmpty(ComboBox combo, TextBox nameBox)
    {
        if (nameBox is null
            || !string.IsNullOrWhiteSpace(nameBox.Text)
            || combo.SelectedItem is not string selected)
        {
            return;
        }

        var derived = SignatureStore.DeriveDisplayName(selected);
        if (!string.IsNullOrWhiteSpace(derived))
        {
            nameBox.Text = derived;
        }
    }

    private void ImportSignature(ComboBox combo)
    {
        var folder = ProjectFolderPath;
        if (string.IsNullOrWhiteSpace(folder))
        {
            ShowErrors(new[] { "Enter a project name and select the parent project location first." });
            return;
        }

        var dialog = new OpenFileDialog
        {
            Title = "Import a signature image into the project",
            Filter = "Signature images (*.png;*.jpg;*.jpeg)|*.png;*.jpg;*.jpeg"
        };
        if (dialog.ShowDialog(this) != true)
        {
            return;
        }

        try
        {
            Directory.CreateDirectory(folder);
            var relative = SignatureStore.Import(folder, dialog.FileName, replaceIfExists: false);
            if (relative is null)
            {
                ShowErrors(new[] { "The selected signature image could not be imported." });
                return;
            }

            RefreshSignatureCombo(combo, relative);
            ClearErrors();
        }
        catch (Exception ex)
        {
            ShowErrors(new[] { ex.Message });
        }
    }

    private void RefreshSignatureCombo(ComboBox combo, string storedPath)
    {
        var folder = ProjectFolderPath;
        if (string.IsNullOrWhiteSpace(folder))
        {
            combo.ItemsSource = null;
            combo.SelectedItem = null;
            return;
        }

        var names = SignatureStore.ListSignatureFiles(folder)
            .Select(Path.GetFileName)
            .Where(n => n is not null)
            .Select(n => n!)
            .ToList();
        combo.ItemsSource = names;

        var current = string.IsNullOrWhiteSpace(storedPath) ? null : Path.GetFileName(storedPath);
        if (current is not null)
        {
            var match = names.FirstOrDefault(n => string.Equals(n, current, StringComparison.OrdinalIgnoreCase));
            if (match is not null)
            {
                combo.SelectedItem = match;
            }
        }
    }

    private async void TestLocationButton_Click(object sender, RoutedEventArgs e)
    {
        await ResolveProjectLocationAsync(showSuccessMessage: true);
    }

    private async void SaveButton_Click(object sender, RoutedEventArgs e)
    {
        var errors = new List<string>();

        if (string.IsNullOrWhiteSpace(NameBox.Text)) errors.Add("Project name is required.");
        if (string.IsNullOrWhiteSpace(NumberBox.Text)) errors.Add("Cornerstone project number is required.");
        if (string.IsNullOrWhiteSpace(OwnerBox.Text)) errors.Add("Owner is required.");
        if (string.IsNullOrWhiteSpace(ContractBox.Text)) errors.Add("Contract manager is required.");
        if (string.IsNullOrWhiteSpace(GeneralBox.Text)) errors.Add("General contractor is required.");

        if (_existing is null)
        {
            if (string.IsNullOrWhiteSpace(ProjectRootPath))
            {
                errors.Add("Select the parent project location.");
            }

            if (string.IsNullOrWhiteSpace(ProjectFolderPath))
            {
                errors.Add("Enter a project name to create a dedicated project folder.");
            }
        }

        if (!File.Exists(TemplateBox.Text)) errors.Add("Select a valid Word template file.");
        var inspectorSig = InspectorSigCombo.SelectedItem as string;
        var pmSig = PMSigCombo.SelectedItem as string;
        if (string.IsNullOrWhiteSpace(inspectorSig)) errors.Add("Select the Special Inspector signature image.");
        if (string.IsNullOrWhiteSpace(pmSig)) errors.Add("Select the Project Manager signature image.");
        if (string.IsNullOrWhiteSpace(InspectorNameBox.Text)) errors.Add("Enter the Special Inspector name that prints under the signature.");
        if (string.IsNullOrWhiteSpace(ProjectManagerNameBox.Text)) errors.Add("Enter the Project Manager name that prints under the signature.");

        if (errors.Count > 0)
        {
            ShowErrors(errors);
            return;
        }

        try
        {
            var resolvedLocation = await ResolveProjectLocationAsync(showSuccessMessage: false);
            if (_existing is null)
            {
                ApplicationSettingsValidator.ValidateAndEnsureFolder(ProjectRootPath);

                var folder = ProjectFolderPath;
                if (ProjectStore.ResolveProjectJson(folder) is not null)
                {
                    ShowErrors(new[]
                    {
                        $"A project folder named '{Path.GetFileName(folder)}' already contains a project.",
                        "Select the existing project instead, choose another project name, or browse to another parent location."
                    });
                    return;
                }

                if (!ProjectLayout.CanInitializeNewProjectFolder(folder))
                {
                    ShowErrors(new[]
                    {
                        $"A project folder named '{Path.GetFileName(folder)}' already contains other files or folders.",
                        "Select the existing project instead, choose another project name, or browse to another parent location."
                    });
                    return;
                }

                CreatedProject = ProjectStore.Create(
                    folder,
                    NameBox.Text,
                    NumberBox.Text,
                    OwnerBox.Text,
                    ContractBox.Text,
                    GeneralBox.Text,
                    TemplateBox.Text,
                    SignatureStore.SignatureRelativePath(inspectorSig!),
                    SignatureStore.SignatureRelativePath(pmSig!),
                    resolvedLocation.LocationText,
                    resolvedLocation.Coordinates?.Latitude,
                    resolvedLocation.Coordinates?.Longitude,
                    resolvedLocation.Coordinates?.TimeZoneId,
                    inspectorName: InspectorNameBox.Text,
                    projectManagerName: ProjectManagerNameBox.Text);
            }
            else
            {
                ProjectStore.Update(
                    _existing,
                    NameBox.Text,
                    NumberBox.Text,
                    OwnerBox.Text,
                    ContractBox.Text,
                    GeneralBox.Text,
                    TemplateBox.Text,
                    SignatureStore.SignatureRelativePath(inspectorSig!),
                    SignatureStore.SignatureRelativePath(pmSig!),
                    resolvedLocation.LocationText,
                    resolvedLocation.Coordinates?.Latitude,
                    resolvedLocation.Coordinates?.Longitude,
                    resolvedLocation.Coordinates?.TimeZoneId,
                    inspectorName: InspectorNameBox.Text,
                    projectManagerName: ProjectManagerNameBox.Text);
                CreatedProject = _existing;
            }

            if (!string.IsNullOrWhiteSpace(resolvedLocation.LocationText) && !resolvedLocation.IsResolved)
            {
                MessageBox.Show(
                    this,
                    "Project settings were saved, but automatic temperature lookup will be unavailable until this project location can be resolved.",
                    "Location Unresolved",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            }

            DialogResult = true;
        }
        catch (Exception ex)
        {
            ShowErrors(new[] { ex.Message });
        }
    }

    private string BuildNewProjectFolderPath()
    {
        var root = ProjectRootPath;
        if (string.IsNullOrWhiteSpace(root))
        {
            return string.Empty;
        }

        return ProjectLayout.DefaultNewProjectFolderPath(root, NameBox.Text);
    }

    private void RefreshNewProjectFolderPreview()
    {
        if (_existing is not null)
        {
            return;
        }

        ProjectFolderPreviewText.Text = BuildNewProjectFolderPath();
    }

    private void ShowErrors(IEnumerable<string> errors)
    {
        ErrorText.Text = string.Join(Environment.NewLine, errors.Select(e => "* " + e));
        ErrorText.Visibility = Visibility.Visible;
    }

    private void ClearErrors()
    {
        ErrorText.Text = string.Empty;
        ErrorText.Visibility = Visibility.Collapsed;
    }

    private async Task<ProjectLocationResolutionOutcome> ResolveProjectLocationAsync(bool showSuccessMessage)
    {
        var locationText = ProjectLocationBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(locationText))
        {
            _locationResolution = ProjectLocationResolutionOutcome.Cleared();
            ProjectLocationStatusText.Text = "Automatic temperature lookup requires a project location.";
            return _locationResolution;
        }

        var workflow = App.CurrentApp.LocationResolutionWorkflow;
        ProjectLocationStatusText.Text = "Resolving project location...";
        var outcome = await workflow.ResolveAsync(_existing, locationText, CancellationToken.None);
        _locationResolution = outcome;
        if (outcome.IsResolved)
        {
            ProjectLocationStatusText.Text = outcome.UsedCachedCoordinates
                ? "Location resolved from saved project coordinates."
                : "Location resolved.";
            if (showSuccessMessage)
            {
                ClearErrors();
            }
        }
        else
        {
            ProjectLocationStatusText.Text = "Automatic temperature lookup will be unavailable until this location can be resolved.";
        }

        return outcome;
    }

    private static string GetExistingParent(string path)
    {
        var current = path;
        while (!string.IsNullOrWhiteSpace(current))
        {
            if (Directory.Exists(current))
            {
                return current;
            }

            current = Path.GetDirectoryName(current) ?? string.Empty;
        }

        return Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
    }
}
