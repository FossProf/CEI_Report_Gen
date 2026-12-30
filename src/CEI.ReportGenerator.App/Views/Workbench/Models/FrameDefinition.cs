namespace CEI.ReportGenerator.App.Views.Workbench.Models;

public sealed record FrameDefinition(
    string FrameId,
    string DisplayTitle,
    int MinimumColumnSpan,
    int MinimumRowSpan,
    FramePlacement DefaultPlacement,
    bool IsRequired = true);
