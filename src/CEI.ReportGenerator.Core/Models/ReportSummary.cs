namespace CEI.ReportGenerator.Core.Models;

public enum ReportSummaryLoadStatus
{
    Success,
    Empty,
    Partial,
    Unavailable,
    InvalidMetadata,
    Cancelled
}

public sealed record ReportSummary(int Number, DateTime Date, ReportStatus Status);

public sealed record ReportSummaryIssue(string Message);

public sealed record ReportSummaryLoadResult(
    IReadOnlyList<ReportSummary> Reports,
    IReadOnlyList<ReportSummaryIssue> Issues,
    ReportSummaryLoadStatus Status);
