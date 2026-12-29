using CEI.ReportGenerator.App.Views.Workbench.Models;
using static CompatibilityChecks;

internal static class LayoutEditSessionChecks
{
    public static void Run()
    {
        var workspace = OverviewWorkspaceDefinition.Create();
        var session = new LayoutEditSession(workspace);
        Assert(!session.IsEditing, "layout editing starts locked");
        var original = session.AppliedPlacements.ToArray();
        session.Reset();
        Assert(session.LastDiagnostic.Contains("only during", StringComparison.Ordinal), "Reset outside edit mode is rejected with a diagnostic");
        Assert(!session.TryMove(OverviewWorkspaceDefinition.RecentProjectsFrameId, 0, 1), "movement outside edit mode is rejected");
        Assert(!session.TryResize(OverviewWorkspaceDefinition.RecentProjectsFrameId, 7, 1), "resize outside edit mode is rejected");
        session.Begin();
        session.Begin();
        Assert(session.IsEditing, "layout edit mode begins explicitly");
        Assert(!ReferenceEquals(session.AppliedPlacements, session.CandidatePlacements), "candidate layout is independent from applied layout");
        Assert(session.TryMove(OverviewWorkspaceDefinition.RecentProjectsFrameId, 0, 2), "valid vertical movement is accepted");
        Assert(session.CandidatePlacements.Single(item => item.FrameId == OverviewWorkspaceDefinition.RecentProjectsFrameId).Row == 2, "vertical movement updates the candidate coordinate");
        Assert(session.TryMove(OverviewWorkspaceDefinition.RecentProjectsFrameId, 6, 2), "valid horizontal movement is accepted");
        Assert(session.CandidatePlacements.Single(item => item.FrameId == OverviewWorkspaceDefinition.RecentProjectsFrameId).Column == 6, "horizontal movement updates the candidate coordinate");
        var candidateBeforeReject = session.CandidatePlacements.ToArray();
        Assert(!session.TryMove(OverviewWorkspaceDefinition.RecentProjectsFrameId, -1, 2), "negative coordinates are rejected");
        Assert(!session.TryMove(OverviewWorkspaceDefinition.RecentProjectsFrameId, 6, 0), "overlapping destinations are rejected");
        Assert(candidateBeforeReject.SequenceEqual(session.CandidatePlacements), "rejected movement preserves the candidate layout");
        Assert(!session.TryMove("unknown.frame", 0, 0), "unknown frame identities are rejected");
        Assert(session.LastDiagnostic.Contains("Unknown frame", StringComparison.Ordinal), "unknown frame rejection is diagnostic");
        Assert(session.CandidatePlacements.All(item => item.ColumnSpan == original.Single(before => before.FrameId == item.FrameId).ColumnSpan && item.RowSpan == original.Single(before => before.FrameId == item.FrameId).RowSpan), "movement preserves frame spans");
        Assert(session.TryMove(OverviewWorkspaceDefinition.RecentProjectsFrameId, 0, 2), "resize fixture returns to an open column range");
        Assert(session.TryResize(OverviewWorkspaceDefinition.RecentProjectsFrameId, 8, 1), "valid horizontal resize is accepted");
        Assert(!session.TryResize(OverviewWorkspaceDefinition.RecentProjectsFrameId, 0, 1), "below-minimum resize is rejected");
        Assert(!session.TryResize(OverviewWorkspaceDefinition.RecentProjectsFrameId, 13, 1), "out-of-bounds resize is rejected");
        Assert(!session.TryResize(OverviewWorkspaceDefinition.QuickActionsFrameId, 12, 2), "overlapping resize is rejected");
        session.Cancel();
        Assert(!session.IsEditing && session.AppliedPlacements.SequenceEqual(original), "Cancel restores the pre-edit layout");

        session.Begin();
        session.Reset();
        Assert(session.CandidatePlacements.SequenceEqual(original), "Reset restores the authoritative default candidate");
        Assert(session.TryMove(OverviewWorkspaceDefinition.RecentReportsFrameId, 0, 2), "a second candidate movement is accepted");
        session.Reset();
        session.Cancel();
        Assert(session.AppliedPlacements.SequenceEqual(original), "Reset followed by Cancel restores the pre-edit layout");

        session.Begin();
        Assert(session.TryMove(OverviewWorkspaceDefinition.RecentReportsFrameId, 0, 2), "candidate can be changed before Apply");
        session.Apply();
        Assert(!session.IsEditing && session.AppliedPlacements.Single(item => item.FrameId == OverviewWorkspaceDefinition.RecentReportsFrameId).Column == 0, "Apply commits the valid candidate for the session");
        session.Begin();
        session.Cancel();
        Assert(session.AppliedPlacements.Single(item => item.FrameId == OverviewWorkspaceDefinition.RecentReportsFrameId).Column == 0, "repeated edit/cancel cycles are deterministic");
        Assert(!WorkbenchLayoutValidator.Validate(new WorkspaceDefinition(workspace.WorkspaceId, workspace.Frames,
            new[] { new FramePlacement(OverviewWorkspaceDefinition.RecentProjectsFrameId, 0, 0, 0, 1), original[1], original[2] })).IsValid, "zero column span is rejected by the production validator");
        Assert(!WorkbenchLayoutValidator.Validate(new WorkspaceDefinition(workspace.WorkspaceId, workspace.Frames,
            new[] { new FramePlacement(OverviewWorkspaceDefinition.RecentProjectsFrameId, 0, 0, 6, 0), original[1], original[2] })).IsValid, "zero row span is rejected by the production validator");
        Assert(!WorkbenchLayoutValidator.Validate(new WorkspaceDefinition(workspace.WorkspaceId, workspace.Frames,
            new[] { new FramePlacement(OverviewWorkspaceDefinition.RecentProjectsFrameId, 7, 0, 6, 1), original[1], original[2] })).IsValid, "upper column bound is rejected by the production validator");
        Assert(!WorkbenchLayoutValidator.Validate(new WorkspaceDefinition(workspace.WorkspaceId, workspace.Frames,
            new[] { new FramePlacement(OverviewWorkspaceDefinition.RecentProjectsFrameId, 0, -1, 6, 1), original[1], original[2] })).IsValid, "negative coordinates are rejected by the production validator");
        Assert(!WorkbenchLayoutValidator.Validate(new WorkspaceDefinition(workspace.WorkspaceId, workspace.Frames,
            new[] { original[0], original[1], new FramePlacement(OverviewWorkspaceDefinition.QuickActionsFrameId, 0, 0, 12, 1) })).IsValid, "overlap is rejected by the production validator");
        Assert(!WorkbenchLayoutValidator.Validate(new WorkspaceDefinition(workspace.WorkspaceId, workspace.Frames,
            new[] { original[0], original[1] })).IsValid, "required frame membership is rejected by the production validator");
    }
}
