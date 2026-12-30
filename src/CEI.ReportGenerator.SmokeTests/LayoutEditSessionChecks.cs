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
        Assert(WorkbenchLayoutValidator.Validate(new WorkspaceDefinition(workspace.WorkspaceId, workspace.Frames,
            new[] { original[0], original[1] })).IsValid, "optional frame omission is accepted by the production validator");
        var requiredWorkspace = new WorkspaceDefinition(workspace.WorkspaceId, workspace.Frames.Select((frame, index) => index == 0 ? frame with { IsRequired = true } : frame).ToArray(),
            new[] { original[1], original[2] });
        Assert(!WorkbenchLayoutValidator.Validate(requiredWorkspace).IsValid, "required frame omission is rejected by the production validator");

        var transaction = new LayoutEditSession(workspace);
        transaction.Begin();
        var before = transaction.CandidatePlacements.ToArray();
        var moved = before[0] with { Row = 2 };
        Assert(transaction.TryPropose(moved, out var proposal) && transaction.CandidatePlacements.SequenceEqual(before), "movement preview leaves the candidate unchanged");
        Assert(!transaction.TryApplyCandidate(proposal, _ => false) && transaction.CandidatePlacements.SequenceEqual(before), "failed host application preserves candidate");
        Assert(transaction.TryApplyCandidate(proposal, _ => true), "completed movement commits after host acceptance");
        var resized = transaction.CandidatePlacements[0] with { RowSpan = 2 };
        Assert(transaction.TryPropose(resized, out var resizeProposal) && transaction.CandidatePlacements[0].RowSpan == 1, "vertical resize preview is non-mutating");
        Assert(transaction.TryApplyCandidate(resizeProposal, _ => true) && transaction.CandidatePlacements[0].RowSpan == 2, "valid vertical resize commits");
        Assert(!transaction.TryPropose(transaction.CandidatePlacements[0] with { ColumnSpan = 0 }, out _) && transaction.CandidatePlacements[0].ColumnSpan == 6, "zero-column preview is rejected without mutating the candidate");
        Assert(!transaction.TryPropose(transaction.CandidatePlacements[0] with { RowSpan = -1 }, out _) && transaction.CandidatePlacements[0].RowSpan == 2, "negative-row preview is rejected without mutating the candidate");
        var changed = transaction.CandidatePlacements.ToArray();
        Assert(!transaction.TryPropose(changed[0] with { Row = 1 }, out _) && transaction.CandidatePlacements.SequenceEqual(changed), "invalid final destination preserves prior candidate");
        Assert(transaction.TryPropose(changed[0] with { Row = 4 }, out _) && transaction.CandidatePlacements.SequenceEqual(changed), "cancel after valid intermediate proposal preserves candidate");
        Assert(transaction.CandidatePlacements is not FramePlacement[] && transaction.AppliedPlacements is not FramePlacement[], "exposed placement collections are not mutable arrays");
        transaction.Cancel();
        Assert(transaction.AppliedPlacements.SequenceEqual(before), "Cancel restores dimensions after nondefault resize");

        var registry = OverviewWorkspaceDefinition.Registry;
        Assert(registry.Definitions.Select(item => item.FrameId).Distinct(StringComparer.Ordinal).Count() == 3, "Overview widget registry identities are unique");
        Assert(registry.CompatibleWith(OverviewWorkspaceDefinition.WorkspaceId).Count == 3, "Overview registry compatibility is explicit");
        var membership = new LayoutEditSession(workspace);
        membership.Begin();
        Assert(membership.TryRemove(OverviewWorkspaceDefinition.RecentReportsFrameId, out var withoutReports), "optional frame removal creates a valid candidate");
        Assert(withoutReports.All(item => item.FrameId != OverviewWorkspaceDefinition.RecentReportsFrameId) && membership.CandidatePlacements.Count == 3, "removed frame leaves the candidate active membership");
        Assert(membership.TryApplyCandidate(withoutReports, _ => true), "frame removal commits only after host acceptance");
        Assert(membership.StoredFrameIds.Contains(OverviewWorkspaceDefinition.RecentReportsFrameId), "removed frame becomes available in the toolbox state");
        Assert(membership.TryRecall(OverviewWorkspaceDefinition.RecentReportsFrameId, out var recalled), "stored frame can be recalled transactionally");
        Assert(membership.TryApplyCandidate(recalled, _ => true) && membership.CandidatePlacements.Count == 3, "recalled frame returns to active membership without duplication");
        membership.Reset();
        Assert(membership.CandidatePlacements.Count == 3 && membership.StoredFrameIds.Count == 0, "Reset restores all default members and clears toolbox state");
        membership.Cancel();
        Assert(membership.AppliedPlacements.Count == 3, "Cancel restores the pre-edit membership snapshot");

        Assert(!registry.TryGet("malformed.widget", out _), "unknown widget identity is rejected without a registry exception");
        var fallback = new LayoutEditSession(workspace);
        fallback.Begin();
        Assert(fallback.TryRemove(OverviewWorkspaceDefinition.RecentReportsFrameId, out var noReports), "fallback fixture stores Recent Reports");
        Assert(fallback.TryApplyCandidate(noReports, _ => true), "fallback fixture applies the stored membership");
        Assert(fallback.TryMove(OverviewWorkspaceDefinition.RecentProjectsFrameId, 6, 0), "fallback fixture occupies the stored report location");
        Assert(fallback.TryRecall(OverviewWorkspaceDefinition.RecentReportsFrameId, out var fallbackLayout), "Add searches for a deterministic vacant placement when the stored location is occupied");
        Assert(fallbackLayout.Single(item => item.FrameId == OverviewWorkspaceDefinition.RecentReportsFrameId).Column != 6, "deterministic Add does not collide with an active frame");
        Assert(!fallback.TryApplyCandidate(fallbackLayout, _ => false) && fallback.CandidatePlacements.Count == 2 && fallback.StoredFrameIds.Contains(OverviewWorkspaceDefinition.RecentReportsFrameId), "failed recall host application preserves membership and toolbox state");
    }
}
