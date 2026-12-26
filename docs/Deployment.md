# Deployment

## System Requirements

- Windows 10 or Windows 11
- x64 operating system
- No separate .NET runtime installation required for the packaged release

## Installer Procedure

Production release is not authorized on `modernization/net10`. M10 installer modernization is suspended. Existing MSI/ZIP artifacts must remain preserved; independent production backup and restore remain outstanding; installer lifecycle validation remains outstanding. The commands in this document are for future, separately authorized release operations only and must not be executed in this slice.

1. Build a release with `.\scripts\build-release.ps1`.
2. Obtain `artifacts\installer\SPINgen_0.4.0-alpha_x64.msi`.
3. Optionally keep `artifacts\release\SPINgen_0.4.0-alpha_win-x64.zip` for portable diagnostics.
4. Run the MSI.
5. Accept the installation prompts.
6. Launch the application from the Start Menu entry `SPINgen`.

## Building a Release

Preferred local command:

```powershell
.\scripts\build-release.ps1
```

This command:

- cleans old `artifacts/publish`, `artifacts/installer`, and `artifacts/release`
- restores, builds, and tests the solution
- publishes the current win-x64 self-contained app
- verifies the published executable version
- builds the MSI from that verified publish output
- creates a portable ZIP and SHA-256 hashes

Important output directories:

- `artifacts/publish/win-x64/`
- `artifacts/installer/`
- `artifacts/release/`

Future authorized variants (not read-only diagnostics):

- `.\scripts\build-release.ps1 -SkipInstaller`
- `.\scripts\publish-release.ps1`

`build-release.ps1` cleans `artifacts/publish`, `artifacts/installer`, `artifacts/installer-staging`, `artifacts/release`, and generated installer files before restoring, building, testing, publishing, and producing new ZIP/MSI outputs. `-KeepArtifacts` only suppresses cleanup in the failure handler; it does not preserve existing outputs. `-SkipInstaller` still cleans and generates a publish directory, portable ZIP and manifests. `publish-release.ps1` delegates to the same build-release operation and is not inherently safe or read-only. Historical MSI/ZIP artifacts are distinct from newly generated release artifacts.

## Installed Application Location

Default application install location:

`C:\Program Files\SPINgen\`

The deployed bundle includes the packaged template at:

`C:\Program Files\SPINgen\Templates\CEI_Base_Template_Refined.docx`

The packaged release includes the current SPINgen executable, bundled template,
branding assets, icon resources, and self-contained .NET runtime dependencies.

## User and Project Data Location

User project data must remain outside the install directory.

Preferred default user location:

`%USERPROFILE%\Documents\SPINgen\Projects\`

The application may still let the user choose another writable project folder.

## Uninstall Behavior

- Uninstall removes installed application files.
- Uninstall must not remove user project folders.
- Uninstall must not remove user-selected project locations.

## SmartScreen Note

This `0.4.0-alpha` build is unsigned.

Windows SmartScreen may warn on first launch or install. Future release engineering can insert code signing at:

- executable signing after publish
- MSI signing after installer build

## Troubleshooting and Logs

- Generated error logs are written next to the affected report folder as `generation-error.log`.
- Preview files are written under a report `working\` folder.
- If installation fails, re-run the MSI with administrator permissions where required for a per-machine install.
- If `SPINgen is currently running`, close it before invoking `build-release.ps1`.
- If artifact cleanup fails, close Explorer windows or other processes holding files under `artifacts\`.
- If WiX packaging is denied or unavailable during a future authorized release, consult the release gates above; do not invoke `-SkipInstaller` as a diagnostic operation.

## Clean-Machine Acceptance Test

Use a clean Windows 10 or Windows 11 VM with:

- no Visual Studio
- no VS Code
- no .NET SDK
- no repository checkout

Test steps:

1. Install the MSI.
2. Launch from Start Menu.
3. Create a project.
4. Use the bundled template.
5. Import two signature images.
6. Create a zero-photo report.
7. Generate and finalize it.
8. Create a report with portrait and landscape photos.
9. Close and reopen the application.
10. Reopen the project.
11. Uninstall the application.
12. Confirm the user project still exists.
## Release status clarification

The MSI and portable ZIP paths documented in this guide identify historical/recovered `0.4.0-alpha` artifacts and the existing release workflow. They are not evidence of a current production release from `modernization/net10`. Installer modernization, licensing, upgrade/downgrade, repair/uninstall, independent backup/restore and production acceptance remain open release gates.
