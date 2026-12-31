# SPINgen Workbench Architecture

## Approved vision

SPINgen uses one application shell containing multiple workspaces and reusable, independently identified frames. F1.7 adds native TabControl navigation and reserves four future workspaces; layout editing, persistence, profiles, themes and additional workspace functionality remain separately authorized work.

## Boundaries

- **Application shell:** `MainWindow` owns menus, startup, navigation and service calls.
- **Workspace:** `WorkspaceDefinition` names a workspace and its frame membership.
- **Frame host:** `WorkbenchHost` validates and arranges frames; it does not load domain data.
- **Frame container:** `WorkbenchFrame` supplies the shared border, header and content region.
- **Frame definition:** `FrameDefinition` contains stable identity and presentation metadata.
- **Placement:** `FramePlacement` uses zero-based integer grid coordinates and spans.
- **Content:** the three Overview controls render data and raise typed presentation events.
- **Services/domain:** existing stores remain owned and called by `MainWindow`. Overview recent-report cards use the read-only `ReportStore.LoadReportSummaries` path; operational report loading remains separate.
- **Workspace navigation:** `WorkspaceRegistry` owns stable identity/display-name definitions and `WorkspaceNavigator` validates active workspace selection. Reserved workspace views are presentation-only placeholders.

## Identity and layout contracts

Built-in identifiers are stable, nonlocalized and not index-based: `overview.recentProjects`, `overview.recentReports`, and `overview.quickActions`. The workspace identifier is `overview`. The logical grid has twelve equal columns, content-driven rows, device-independent WPF units and consistent frame spacing. Placements require known unique frame IDs, nonnegative coordinates, positive spans, minimum spans, in-bounds columns and non-overlapping occupied cells. The validator bounds workspaces to 64 columns, 256 rows and 4,096 occupied cells, using 64-bit extent arithmetic. Invalid requested layouts recover only to a separately validated default; invalid definitions/defaults return a diagnostic and do not alter the existing host layout.

## Content lifetime and communication

`MainWindow` constructs the three content controls once, subscribes to typed events, and supplies fresh item collections during its existing refresh path. `WorkbenchHost` stages candidate frames and validates ownership before committing. It keeps a stable frame-instance map, reuses unchanged `WorkbenchFrame` and content instances during repeated application, updates only grid properties for moves, accepts explicit content replacement, and drops removed identities from its active map. It rejects duplicate/external ownership and rolls back the prior frame/content/grid snapshot when a commit exception occurs. The host never calls a store or generation service. Project and report opening/removal remain existing application command pathways.

Overview report summaries are loaded asynchronously after the recent-project snapshot is rendered. A bounded coordinator permits one active enumeration and one latest pending request; superseded work is cancelled cooperatively and obsolete results cannot publish. Workspace switching does not create duplicate frames or trigger a refresh; an in-flight refresh may complete while Overview is inactive and is still generation-checked before publication. Storage failures are isolated per project and represented as partial/unavailable presentation state. Cancellation cannot interrupt a filesystem call already in progress, so the result is discarded at the next cancellation boundary. Recent-project preference loading remains synchronous and may prune invalid entries.

F1.8 adds an explicit, non-persistent Overview Layout Edit mode. `LayoutEditSession` separates applied, pre-edit and candidate placements and reuses `WorkbenchLayoutValidator`; `WorkbenchHost.ApplyPlacements` changes attached Grid coordinates without recreating frame or content instances. Header `Thumb` overlays provide native mouse drag deltas; row targeting uses current `RowDefinition.ActualHeight`, not equal-height assumptions. `Ctrl+Arrow` is the keyboard path for the selected Recent Projects frame. Apply is session-only, Cancel restores the pre-edit snapshot, Reset restores the verified default, and workspace switching is blocked until edits are resolved.

F1.8a makes the header interaction transactional: start/delta/completion/cancel are distinct, candidate placement is previewed without repeated host reapplication, and a bounded edit row is available while editing. Host-relative pointer mapping rejects out-of-bounds destinations explicitly. The edit selector enables keyboard movement of all three Overview frames.

F1.8b applies a valid completed drag through the same checked host pathway used by keyboard movement and Reset. The final pointer destination is revalidated with the captured pointer-to-frame anchor; failed or cancelled completion preserves the previous candidate without leaving edit mode.

F1.9 adds visible registered frame titles, edit-only drag grips and resize handles. Resize candidates use actual host geometry and the same validator/session pathway as movement; Ctrl+Shift+Arrow is the keyboard resize equivalent. F1.9a adds `WorkbenchWidgetRegistry`, optional/required membership validation, an edit-only right-side toolbox, transactional store/recall and retired-frame reuse. Preview remains non-persistent and does not reparent content; all three current Overview widgets remain optional and their application commands remain available outside the workbench.

F1.9a.1 establishes one shared row policy across edit and locked modes: `Height=Auto` with a 140-device-independent-unit minimum on every row. Content may grow and the Overview `ScrollViewer` handles overflow; vacant rows do not collapse. F1.10 adds `WorkbenchLayoutStore` as the persistence boundary. It stores only a versioned logical Overview snapshot in `%LOCALAPPDATA%\SPINgen\workbench-layout.json`: workspace identity, active placements, and retained stored-widget placements. WPF controls, visual state, pointer coordinates, previews, window geometry and scroll position are never serialized. `LayoutEditSession` exports candidate/applied snapshots and remains the transaction authority; `MainWindow` saves only after the host accepts a candidate and before committing the session. Cancel and shutdown do not write storage. Startup validates the complete snapshot before the first host application, restores valid active/stored membership in locked mode, and falls back to the verified default while preserving malformed or unsupported files for diagnosis. Writes use a temporary file followed by replacement so a failed publication leaves the previous layout intact.

## Future contracts

Normal mode keeps frames locked and interactive. Future named profiles, export/import and additional workspace layouts remain outside F1.10. Unknown frames, invalid placements and unsupported storage versions recover to the verified default without guessing or partial application.

## Migration strategy and deferrals

F1.6 migrates only Recent Projects, Recent Reports and Quick Actions. ProjectWindow, ReportEditorWindow, Historical Importer and all other standalone windows remain unchanged. F1.7 is reserved for shell and workspace navigation; F1.8/F1.9 for layout editing, resizing and collision management; F1.9a for bounded dynamic membership and toolbox recall; F1.10/F1.11 for layout persistence and named profiles. No dependency, plugin, MVVM, service locator or docking framework was introduced.
