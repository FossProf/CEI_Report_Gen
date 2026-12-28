namespace CEI.ReportGenerator.App.Views.Workbench.Models;

public sealed record OverviewReportItem(
    string ProjectName,
    string ProjectFolderPath,
    int ReportNumber,
    DateTime Date,
    string Summary);
