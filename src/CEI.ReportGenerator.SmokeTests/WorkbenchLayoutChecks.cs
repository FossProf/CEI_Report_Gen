using System.Windows;
using System.Windows.Controls;
using System.Threading;
using CEI.ReportGenerator.App.Views.Workbench;
using CEI.ReportGenerator.App.Views.Workbench.Models;
using static CompatibilityChecks;

internal static class WorkbenchLayoutChecks
{
    public static void Run()
    {
        Console.WriteLine("\n== Workbench layout validation and WPF lifecycle ==");
        var production = OverviewWorkspaceDefinition.Create();
        var frameIds = production.Frames.Select(frame => frame.FrameId).ToArray();
        Assert(WorkbenchLayoutValidator.Validate(production).IsValid, "actual production Overview layout is valid");
        Assert(frameIds.SequenceEqual(new[] { OverviewWorkspaceDefinition.RecentProjectsFrameId, OverviewWorkspaceDefinition.RecentReportsFrameId, OverviewWorkspaceDefinition.QuickActionsFrameId }), "actual production frame identifiers are stable");
        Assert(!WorkbenchLayoutValidator.Validate(new WorkspaceDefinition(production.WorkspaceId, production.Frames.Concat(new[] { production.Frames[0] }).ToArray(), production.Placements)).IsValid, "duplicate frame definitions are rejected");
        Assert(!WorkbenchLayoutValidator.Validate(new WorkspaceDefinition(production.WorkspaceId, production.Frames, new[] { production.Placements[0], production.Placements[0], production.Placements[2] })).IsValid, "duplicate placements are rejected");
        Assert(!WorkbenchLayoutValidator.Validate(new WorkspaceDefinition(production.WorkspaceId, production.Frames, new[] { new FramePlacement("overview.unknown", 0, 0, 1, 1) })).IsValid, "unknown frame identifiers are rejected");
        Assert(WorkbenchLayoutValidator.Validate(new WorkspaceDefinition(production.WorkspaceId, production.Frames, production.Placements.Take(2).ToArray())).IsValid, "optional frame omission is accepted");
        var requiredDefinitions = production.Frames.Select((frame, index) => index == 0 ? frame with { IsRequired = true } : frame).ToArray();
        Assert(!WorkbenchLayoutValidator.Validate(new WorkspaceDefinition(production.WorkspaceId, requiredDefinitions, production.Placements.Skip(1).ToArray())).IsValid, "missing required frame placements are rejected");
        Assert(!WorkbenchLayoutValidator.Validate(new WorkspaceDefinition(production.WorkspaceId, production.Frames, new[] { new FramePlacement(frameIds[0], -1, 0, 6, 1), production.Placements[1], production.Placements[2] })).IsValid, "negative columns are rejected");
        Assert(!WorkbenchLayoutValidator.Validate(new WorkspaceDefinition(production.WorkspaceId, production.Frames, new[] { new FramePlacement(frameIds[0], 0, -1, 6, 1), production.Placements[1], production.Placements[2] })).IsValid, "negative rows are rejected");
        Assert(!WorkbenchLayoutValidator.Validate(new WorkspaceDefinition(production.WorkspaceId, production.Frames, new[] { new FramePlacement(frameIds[0], 0, 0, 0, 1), production.Placements[1], production.Placements[2] })).IsValid, "zero spans are rejected");
        Assert(!WorkbenchLayoutValidator.Validate(new WorkspaceDefinition(production.WorkspaceId, production.Frames, new[] { new FramePlacement(frameIds[0], 8, 0, 6, 1), production.Placements[1], production.Placements[2] })).IsValid, "column boundaries are rejected");
        Assert(!WorkbenchLayoutValidator.Validate(new WorkspaceDefinition(production.WorkspaceId, production.Frames, new[] { new FramePlacement(frameIds[0], 0, 0, 6, 1), new FramePlacement(frameIds[1], 5, 0, 6, 1), production.Placements[2] })).IsValid, "overlapping placements are rejected");
        Assert(WorkbenchLayoutValidator.Validate(new WorkspaceDefinition(production.WorkspaceId, production.Frames, production.Placements)).IsValid, "valid adjacent and full-width placements are accepted");
        Assert(!WorkbenchLayoutValidator.Validate(new WorkspaceDefinition(production.WorkspaceId, production.Frames, production.Placements, WorkbenchLayoutValidator.MaximumColumnCount + 1)).IsValid, "invalid workspace dimensions are rejected");
        Assert(!WorkbenchLayoutValidator.Validate(new WorkspaceDefinition(production.WorkspaceId, production.Frames, new[] { new FramePlacement(frameIds[0], 0, WorkbenchLayoutValidator.MaximumRowCount, 6, 1), production.Placements[1], production.Placements[2] })).IsValid, "excessive row coordinates are rejected");
        Assert(!WorkbenchLayoutValidator.Validate(new WorkspaceDefinition(production.WorkspaceId, production.Frames, new[] { new FramePlacement(frameIds[0], WorkbenchLayoutValidator.MaximumColumnCount, 0, 6, 1), production.Placements[1], production.Placements[2] })).IsValid, "excessive column coordinates are rejected");
        Assert(!WorkbenchLayoutValidator.Validate(new WorkspaceDefinition(production.WorkspaceId, production.Frames, new[] { new FramePlacement(frameIds[0], int.MaxValue, int.MaxValue, int.MaxValue, int.MaxValue), production.Placements[1], production.Placements[2] })).IsValid, "integer-overflow boundary cases are rejected safely");
        var invalidRequested = new WorkspaceDefinition(production.WorkspaceId, production.Frames, new[] { new FramePlacement(frameIds[0], 5, 0, 6, 1), production.Placements[1], production.Placements[2] });
        var recovered = WorkbenchLayoutValidator.Resolve(invalidRequested);
        Assert(recovered.IsSuccess && recovered.RecoveredToDefault, "invalid requested layout recovers to a verified default");
        Assert(recovered.Placements.SequenceEqual(production.Placements), "recovered layout is deterministic and valid");
        var invalidDefaultFrames = production.Frames.Select((frame, index) => index == 0 ? frame with { DefaultPlacement = new FramePlacement(frame.FrameId, 20, 0, 6, 1) } : frame).ToArray();
        var invalidDefault = WorkbenchLayoutValidator.Resolve(new WorkspaceDefinition(production.WorkspaceId, invalidDefaultFrames, production.Placements));
        Assert(!invalidDefault.IsSuccess && invalidDefault.Diagnostic.Contains("Invalid default layout", StringComparison.Ordinal), "invalid defaults produce a controlled diagnostic");
        RunWpfLifecycleChecks(production);
    }

    private static void RunWpfLifecycleChecks(WorkspaceDefinition production)
    {
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                var application = new Application();
                application.Resources["PanelCardStyle"] = new Style(typeof(Border));
                application.Resources["SectionTitleText"] = new Style(typeof(TextBlock));
                var host = new WorkbenchHost();
                var projectContent = new TextBox { Text = "project-state", SelectionStart = 4, SelectionLength = 3 };
                var reportContent = new Border { Tag = "report-state" };
                var actionsContent = new Border { Tag = "actions-state" };
                var contents = new Dictionary<string, UIElement>
                {
                    [OverviewWorkspaceDefinition.RecentProjectsFrameId] = projectContent,
                    [OverviewWorkspaceDefinition.RecentReportsFrameId] = reportContent,
                    [OverviewWorkspaceDefinition.QuickActionsFrameId] = actionsContent
                };
                Assert(host.ApplyLayout(production, contents), "initial WPF layout application succeeds");
                var firstFrames = host.FrameInstances.ToDictionary(pair => pair.Key, pair => pair.Value);
                Assert(host.ApplyLayout(production, contents), "repeated WPF layout application succeeds");
                Assert(firstFrames.All(pair => ReferenceEquals(pair.Value, host.FrameInstances[pair.Key])), "repeated layout preserves WorkbenchFrame instances");
                Assert(ReferenceEquals(projectContent, host.FrameInstances[OverviewWorkspaceDefinition.RecentProjectsFrameId].ContentInstance), "repeated layout preserves content instances");
                var moved = new WorkspaceDefinition(production.WorkspaceId, production.Frames, new[]
                {
                    new FramePlacement(OverviewWorkspaceDefinition.RecentProjectsFrameId, 6, 0, 6, 1),
                    new FramePlacement(OverviewWorkspaceDefinition.RecentReportsFrameId, 0, 0, 6, 1),
                    production.Placements[2]
                });
                Assert(host.ApplyLayout(moved, contents), "placement change succeeds");
                Assert(firstFrames.All(pair => ReferenceEquals(pair.Value, host.FrameInstances[pair.Key])), "placement change preserves frame identity");
                Assert(projectContent.Text == "project-state" && projectContent.SelectionStart == 4 && projectContent.SelectionLength == 3, "placement change preserves meaningful content state");
                var movedProjectFrame = host.FrameInstances[OverviewWorkspaceDefinition.RecentProjectsFrameId];
                Assert(Grid.GetColumn(movedProjectFrame) == 6 && Grid.GetRow(movedProjectFrame) == 0 && Grid.GetColumnSpan(movedProjectFrame) == 6 && Grid.GetRowSpan(movedProjectFrame) == 1, "repositioning applies actual grid coordinates and spans");

                var replacement = new TextBox { Text = "replacement" };
                var replacedContents = new Dictionary<string, UIElement>(contents)
                {
                    [OverviewWorkspaceDefinition.RecentProjectsFrameId] = replacement
                };
                Assert(host.ApplyLayout(moved, replacedContents), "content replacement succeeds");
                Assert(ReferenceEquals(movedProjectFrame, host.FrameInstances[OverviewWorkspaceDefinition.RecentProjectsFrameId]) && ReferenceEquals(replacement, movedProjectFrame.ContentInstance), "content replacement preserves frame identity and adopts only the new content");

                var reduced = new WorkspaceDefinition(production.WorkspaceId, production.Frames.Take(2).ToArray(), production.Placements.Take(2).ToArray());
                var reducedContents = replacedContents.Where(pair => pair.Key != OverviewWorkspaceDefinition.QuickActionsFrameId).ToDictionary(pair => pair.Key, pair => pair.Value);
                Assert(host.ApplyLayout(reduced, reducedContents), "frame removal succeeds");
                Assert(!host.FrameInstances.ContainsKey(OverviewWorkspaceDefinition.QuickActionsFrameId), "removed frame leaves the active host membership");
                Assert(host.ApplyLayout(production, contents), "removed content can be re-registered");
                Assert(ReferenceEquals(firstFrames[OverviewWorkspaceDefinition.QuickActionsFrameId], host.FrameInstances[OverviewWorkspaceDefinition.QuickActionsFrameId]), "recalled frame preserves its visual identity");
                Assert(firstFrames[OverviewWorkspaceDefinition.QuickActionsFrameId].IsStoreControlVisible == false, "locked frame does not expose an actionable Store control");
                var requiredWorkspace = new WorkspaceDefinition(production.WorkspaceId, production.Frames.Select(frame => frame.FrameId == OverviewWorkspaceDefinition.QuickActionsFrameId ? frame with { IsRequired = true } : frame).ToArray(), production.Placements);
                Assert(host.ApplyLayout(requiredWorkspace, contents), "required-frame host fixture applies");
                host.SetLayoutEditSurface(true);
                Assert(!host.FrameInstances[OverviewWorkspaceDefinition.QuickActionsFrameId].IsStoreControlVisible, "required frame policy does not expose an actionable Store control");
                host.SetLayoutEditSurface(false);
                Assert(host.ApplyLayout(production, contents), "optional-frame host fixture is restored");
                var empty = new WorkspaceDefinition(production.WorkspaceId, production.Frames, Array.Empty<FramePlacement>());
                Assert(host.ApplyLayout(empty, contents) && host.FrameInstances.Count == 0, "empty optional workspace removes all visual frames");
                Assert(host.ApplyLayout(production, contents) && host.FrameInstances.Count == 3, "empty workspace can recover all registered frames");

                var externalParent = new StackPanel();
                var externallyParented = new Border();
                externalParent.Children.Add(externallyParented);
                var externalContents = new Dictionary<string, UIElement>(contents)
                {
                    [OverviewWorkspaceDefinition.RecentProjectsFrameId] = externallyParented
                };
                Assert(!host.ApplyLayout(production, externalContents), "externally parented content is rejected");
                Assert(ReferenceEquals(projectContent, host.FrameInstances[OverviewWorkspaceDefinition.RecentProjectsFrameId].ContentInstance), "external-parent rejection preserves the prior content");

                var loadedCount = 0;
                var unloadedCount = 0;
                foreach (var frame in host.FrameInstances.Values)
                {
                    frame.Loaded += (_, _) => loadedCount++;
                    frame.Unloaded += (_, _) => unloadedCount++;
                }
                var window = new Window { Content = host, Width = 980, Height = 720, ShowInTaskbar = false };
                window.Show();
                window.Dispatcher.Invoke(() => { }, System.Windows.Threading.DispatcherPriority.Loaded);
                Rect FrameBounds(WorkbenchFrame frame)
                    => frame.TransformToAncestor(window).TransformBounds(new Rect(0, 0, frame.ActualWidth, frame.ActualHeight));
                Assert(host.FrameInstances[OverviewWorkspaceDefinition.RecentProjectsFrameId].VisibleTitle == "Recent Projects" && host.FrameInstances[OverviewWorkspaceDefinition.QuickActionsFrameId].VisibleTitle == "Quick Actions", "registered titles remain in actual WPF frames");
                host.SetLayoutEditSurface(true);
                window.Dispatcher.Invoke(() => { }, System.Windows.Threading.DispatcherPriority.Background);
                Assert(host.IsLayoutEditMode && host.VisibleRowCount >= 3, "edit mode exposes a vacant destination row");
                var measuredFrame = host.FrameInstances[OverviewWorkspaceDefinition.RecentProjectsFrameId];
                var initialWidth = measuredFrame.ActualWidth;
                var initialHeight = measuredFrame.ActualHeight;
                var resizedWorkspace = new WorkspaceDefinition(production.WorkspaceId, production.Frames, new[]
                {
                    new FramePlacement(OverviewWorkspaceDefinition.RecentProjectsFrameId, 0, 0, 9, 2),
                    new FramePlacement(OverviewWorkspaceDefinition.RecentReportsFrameId, 9, 0, 3, 1),
                    new FramePlacement(OverviewWorkspaceDefinition.QuickActionsFrameId, 0, 2, 12, 1)
                });
                Assert(host.ApplyLayout(resizedWorkspace, contents), "accepted resize layout applies to the live host");
                window.Dispatcher.Invoke(() => { }, System.Windows.Threading.DispatcherPriority.Render);
                Assert(measuredFrame.ActualWidth > initialWidth && measuredFrame.ActualHeight > initialHeight, "accepted horizontal and vertical spans change rendered frame dimensions");
                Assert(Grid.GetColumnSpan(measuredFrame) == 9 && Grid.GetRowSpan(measuredFrame) == 2, "live frame receives the accepted resize spans");
                Assert(host.ApplyPlacements(production.Placements), "resized host can be returned to the default layout");
                window.Dispatcher.Invoke(() => { }, System.Windows.Threading.DispatcherPriority.Render);
                host.ShowPlacementPreview(new FramePlacement(OverviewWorkspaceDefinition.RecentProjectsFrameId, 0, 2, 6, 1), true);
                Assert(host.HasPlacementPreview, "actual host displays a noninteractive placement preview");
                host.ClearPlacementPreview();
                Assert(!host.HasPlacementPreview, "preview cleanup removes the actual host outline");
                var validResizeStart = production.Placements[0];
                Assert(!host.TryMapResize(validResizeStart with { ColumnSpan = 0 }, 0, 0, out _), "zero-span resize proposals are rejected before geometry mapping");
                Assert(!host.TryMapResize(validResizeStart with { RowSpan = -1 }, 0, 0, out _), "negative-span resize proposals are rejected before geometry mapping");
                host.ShowPlacementPreview(validResizeStart with { ColumnSpan = -1 }, false, "invalid span");
                Assert(!host.HasPlacementPreview, "invalid preview geometry is cleared without constructing a negative Rect");
                host.ShowPlacementPreview(validResizeStart with { RowSpan = 0 }, false, "invalid span");
                Assert(!host.HasPlacementPreview, "zero-height preview geometry is rejected without an exception");
                host.BeginPointerResize(validResizeStart.FrameId);
                Assert(!host.TryMapResizePointer(validResizeStart, new Point(-10, -10), out _), "release outside the grid is rejected using the actual pointer");
                host.EndPointerResize();
                host.SetLayoutEditSurface(false);
                Assert(host.VisibleRowCount == 2, "locked mode removes temporary edit geometry");

                var spacedRows = new WorkspaceDefinition(production.WorkspaceId, production.Frames, new[]
                {
                    new FramePlacement(OverviewWorkspaceDefinition.RecentProjectsFrameId, 0, 0, 6, 1),
                    new FramePlacement(OverviewWorkspaceDefinition.RecentReportsFrameId, 6, 2, 6, 1),
                    new FramePlacement(OverviewWorkspaceDefinition.QuickActionsFrameId, 0, 4, 12, 1)
                });
                host.SetLayoutEditSurface(true);
                Assert(host.ApplyLayout(spacedRows, contents), "multi-row layout with intentional empty rows applies");
                window.Dispatcher.Invoke(() => { }, System.Windows.Threading.DispatcherPriority.Render);
                var editBounds = host.FrameInstances.ToDictionary(pair => pair.Key, pair => FrameBounds(pair.Value));
                Assert(host.VisibleRowCount >= 5 && host.GetRowHeight(1) >= 140 && host.GetRowHeight(3) >= 140,
                    $"empty destination rows retain the shared minimum geometry (rows={host.VisibleRowCount}, row1={host.GetRowHeight(1):R}, row3={host.GetRowHeight(3):R})");
                host.SetLayoutEditSurface(false);
                window.Dispatcher.Invoke(() => { }, System.Windows.Threading.DispatcherPriority.Render);
                var lockedBounds = host.FrameInstances.ToDictionary(pair => pair.Key, pair => FrameBounds(pair.Value));
                foreach (var frameId in editBounds.Keys)
                {
                    var before = editBounds[frameId];
                    var after = lockedBounds[frameId];
                    Assert(Math.Abs(before.Left - after.Left) < 0.5 && Math.Abs(before.Top - after.Top) < 0.5 &&
                        Math.Abs(before.Width - after.Width) < 0.5 && Math.Abs(before.Height - after.Height) < 0.5,
                        $"locked mode preserves rendered bounds for {frameId}");
                }
                for (var cycle = 1; cycle <= 2; cycle++)
                {
                    host.SetLayoutEditSurface(true);
                    window.Dispatcher.Invoke(() => { }, System.Windows.Threading.DispatcherPriority.Render);
                    host.SetLayoutEditSurface(false);
                    window.Dispatcher.Invoke(() => { }, System.Windows.Threading.DispatcherPriority.Render);
                    foreach (var frameId in lockedBounds.Keys)
                    {
                        var before = lockedBounds[frameId];
                        var after = FrameBounds(host.FrameInstances[frameId]);
                        Assert(Math.Abs(before.Left - after.Left) < 0.5 && Math.Abs(before.Top - after.Top) < 0.5 &&
                            Math.Abs(before.Width - after.Width) < 0.5 && Math.Abs(before.Height - after.Height) < 0.5,
                            $"edit/lock cycle {cycle} does not drift {frameId}");
                    }
                }
                Assert(host.ApplyPlacements(production.Placements), "geometry regression fixture restores the default layout");
                window.Dispatcher.Invoke(() => { }, System.Windows.Threading.DispatcherPriority.Render);
                var loadedBeforeMove = loadedCount;
                var unloadedBeforeMove = unloadedCount;
                Assert(host.ApplyLayout(moved, replacedContents), "loaded host repositioning succeeds");
                window.Dispatcher.Invoke(() => { }, System.Windows.Threading.DispatcherPriority.Background);
                Assert(loadedCount == loadedBeforeMove && unloadedCount == unloadedBeforeMove, "ordinary repositioning avoids Loaded/Unloaded cycles");
                window.Close();
                var framesBeforeInvalid = host.FrameInstances.ToDictionary(pair => pair.Key, pair => pair.Value);
                var invalid = new WorkspaceDefinition(production.WorkspaceId, production.Frames.Select((frame, index) => index == 0 ? frame with { MinimumColumnSpan = 13 } : frame).ToArray(), production.Placements);
                Assert(!host.ApplyLayout(invalid, contents), "invalid application fails in a controlled way");
                Assert(framesBeforeInvalid.All(pair => ReferenceEquals(pair.Value, host.FrameInstances[pair.Key])), "failed application preserves the previous valid layout");
                application.Shutdown();
            }
            catch (Exception exception)
            {
                failure = exception;
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        if (failure is not null) throw failure;
    }
}
