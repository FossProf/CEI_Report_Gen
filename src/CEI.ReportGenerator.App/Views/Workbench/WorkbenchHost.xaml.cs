using System.Windows;
using System.Windows.Controls;
using System.Runtime.CompilerServices;
using CEI.ReportGenerator.App.Views.Workbench.Models;

namespace CEI.ReportGenerator.App.Views.Workbench;

public partial class WorkbenchHost : UserControl
{
    private readonly Dictionary<string, WorkbenchFrame> _frames = new(StringComparer.Ordinal);

    public WorkbenchHost()
    {
        InitializeComponent();
    }

    public string LastDiagnostic { get; private set; } = string.Empty;

    public IReadOnlyDictionary<string, WorkbenchFrame> FrameInstances => _frames;

    public bool ApplyLayout(WorkspaceDefinition workspace, IReadOnlyDictionary<string, UIElement> contentByFrameId)
    {
        var resolution = WorkbenchLayoutValidator.Resolve(workspace);
        if (!resolution.IsSuccess)
        {
            LastDiagnostic = resolution.Diagnostic;
            return false;
        }

        var definitions = workspace.Frames.ToDictionary(frame => frame.FrameId, StringComparer.Ordinal);
        if (resolution.Placements.Any(placement => !contentByFrameId.ContainsKey(placement.FrameId)))
        {
            LastDiagnostic = "A required frame content instance was not supplied.";
            return false;
        }

        if (resolution.Placements.Select(placement => contentByFrameId[placement.FrameId]).Distinct(ReferenceEqualityComparer.Instance).Count() != resolution.Placements.Count)
        {
            LastDiagnostic = "A content instance cannot be owned by multiple frame identities.";
            return false;
        }

        foreach (var pair in contentByFrameId)
        {
            if (_frames.Any(existing => !string.Equals(existing.Key, pair.Key, StringComparison.Ordinal) && ReferenceEquals(existing.Value.ContentInstance, pair.Value)))
            {
                LastDiagnostic = "A content instance is already owned by another frame identity.";
                return false;
            }
        }

        var candidateFrames = new Dictionary<string, WorkbenchFrame>(StringComparer.Ordinal);
        try
        {
            foreach (var placement in resolution.Placements)
            {
                var definition = definitions[placement.FrameId];
                var content = contentByFrameId[placement.FrameId];
                if (!_frames.TryGetValue(placement.FrameId, out var frame))
                {
                    frame = new WorkbenchFrame(definition.FrameId, definition.DisplayTitle, content);
                }
                else if (!ReferenceEquals(frame.ContentInstance, content))
                {
                    frame.UpdateContent(content);
                }

                candidateFrames.Add(placement.FrameId, frame);
                Grid.SetColumn(frame, placement.Column);
                Grid.SetRow(frame, placement.Row);
                Grid.SetColumnSpan(frame, placement.ColumnSpan);
                Grid.SetRowSpan(frame, placement.RowSpan);
                frame.Margin = new Thickness(placement.Column == 0 ? 0 : 6, 0, 6, 12);
            }

            var rowCount = resolution.Placements.Count == 0 ? 1 : resolution.Placements.Max(placement => placement.Row + placement.RowSpan);
            if (rowCount > WorkbenchLayoutValidator.MaximumRowCount)
            {
                LastDiagnostic = "Resolved layout exceeds the maximum row extent.";
                return false;
            }

            var columns = Enumerable.Range(0, workspace.ColumnCount)
                .Select(_ => new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) })
                .ToArray();
            var rows = Enumerable.Range(0, rowCount)
                .Select(_ => new RowDefinition { Height = GridLength.Auto })
                .ToArray();

            LayoutGrid.Children.Clear();
            LayoutGrid.ColumnDefinitions.Clear();
            LayoutGrid.RowDefinitions.Clear();
            foreach (var column in columns) LayoutGrid.ColumnDefinitions.Add(column);
            foreach (var row in rows) LayoutGrid.RowDefinitions.Add(row);
            foreach (var placement in resolution.Placements) LayoutGrid.Children.Add(candidateFrames[placement.FrameId]);
            _frames.Clear();
            foreach (var pair in candidateFrames) _frames.Add(pair.Key, pair.Value);
            LastDiagnostic = resolution.Diagnostic;
            return true;
        }
        catch (Exception exception) when (exception is InvalidOperationException or ArgumentException)
        {
            LastDiagnostic = $"Layout application failed without changing the existing layout: {exception.Message}";
            return false;
        }
    }

    private sealed class ReferenceEqualityComparer : IEqualityComparer<UIElement>
    {
        public static ReferenceEqualityComparer Instance { get; } = new();
        public bool Equals(UIElement? x, UIElement? y) => ReferenceEquals(x, y);
        public int GetHashCode(UIElement obj) => RuntimeHelpers.GetHashCode(obj);
    }
}
