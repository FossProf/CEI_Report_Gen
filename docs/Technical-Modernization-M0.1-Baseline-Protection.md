# SPINgen M0.1 — Production baseline protection

12 December 2026 · Local source baseline established · Remote publication pending approval

## Recovery points

Use **040fc14** to recover the audited source tree. Use **c1b9182** to identify the existing release packages. Both report version 0.4.0-alpha. The installed build was not inspected, so confirm its identity before selecting a binary rollback.

| Reference | Verified value |
| --- | --- |
| Origin | https://github.com/FossProf/CEI_Report_Gen.git |
| Source baseline | `040fc14a55dbd32dd7c3168ae2c4da5ed85c0801` |
| Unchanged branch | `main`, matching cached `origin/main` and live `refs/heads/main` |
| Annotated local tag | `baseline/pre-modernization`, tag object `decb12ce8220346a7c11b5c19c923bb31b225220` |
| Active local branch | `modernization/net10`, created from the peeled tag, no upstream |
| Existing release tag | `v0.4.0-alpha` at `c1b918267673658c92b4f71ebe41d4130a65b7ad` |

The initial working tree was clean. `git ls-remote origin` confirmed the live main SHA and returned no existing remote refs for the proposed names. [A0](UI-Modernization-A0-Audit.md) and [M0](Technical-Modernization-M0-Audit.md) are tracked at the baseline. They are the only changes since the A0-tested source commit `e2e922fd71a9961f16467ed09ae2adaea4fb5f9b`. That source includes typed signature names and borderless photo changes made after the packaged release.

After switching, the tree was clean. The following checks returned `tag` and five identical baseline commit IDs. The annotated tag object has its own ID.

```powershell
git cat-file -t refs/tags/baseline/pre-modernization
git rev-parse HEAD main origin/main 'refs/tags/baseline/pre-modernization^{commit}' refs/heads/modernization/net10
```

This document is the sole new untracked file after verification. It is outside the tagged snapshot. No commit, push, rebuild, installation or M1 work occurred.

## Existing release inventory

Both local manifests identify the same Release win-x64 build at `c1b9182` with file version 0.4.0.0. The release manifest records 2026-12-07 17:14:11 UTC and reports tests, publish and installer verification passed. These are historical results. M0.1 independently recalculated the two package hashes and checked them against the manifest and sidecars.

| Repository-relative artifact | Bytes | Verification |
| --- | ---: | --- |
| `artifacts/installer/SPINgen_0.4.0-alpha_x64.msi` | 60,875,308 | SHA-256 matched |
| `artifacts/release/SPINgen_0.4.0-alpha_win-x64.zip` | 71,986,963 | SHA-256 matched |
| `artifacts/release/release-manifest.json` | 804 | Commit, filenames and hashes agree |
| `artifacts/publish/win-x64/release-manifest.json` | 301 | Commit matches published CEI.ReportGenerator.App.exe product version |
| `artifacts/release/SPINgen_0.4.0-alpha_x64.msi.sha256` | 95 | Matches MSI |
| `artifacts/release/SPINgen_0.4.0-alpha_win-x64.zip.sha256` | 99 | Matches ZIP |
| `artifacts/installer/SPINgen_0.4.0-alpha_x64.wixpdb` | 544,752 | Installer symbols present |

- MSI SHA-256 `88b75ae6e071dbc4f494996b52b6b8908df1c5ac6560304e3ba90efa83800e83`
- ZIP SHA-256 `cd10edc122ba3b727ce78bae3d94be483fa34485c3d5b1b2aaa28e8ae1b01146`

The intermediate MSI under `installer/CEI.ReportGenerator.Installer/obj/x64/Release/` matches the release MSI hash. It shares the same machine and is unsuitable as an independent backup. No package matching the newer source baseline was identified in these output locations. No separate Importer release was identified there.

**Protect these files before any release build.** Git excludes the artifacts directory. `scripts/build-release.ps1:56–61` cleans prior outputs even with KeepArtifacts. With approval, copy both packages, hashes, manifests, symbols and the complete publish folder to versioned storage outside the repository and build machine. Preserve directory structure so the two manifests remain distinct. Verify hashes on the destination, record the commit and restrict write access. Keep a separate offline or immutable copy. No artifact was copied, deleted or replaced during this audit.

## Recommended independent data backup

**Procedure only.** No production directories or settings were accessed. Obtain authorization for the specific users, data locations and backup destination before inventorying or copying data.

1. Arrange a quiet window. Close Generator and Importer on all machines sharing the projects and pause other writers. Record the installed product version and build identifier, user accounts, custom roots and original paths.
2. Back up each complete project directory, including the default Documents/SPINgen/Projects location if used, redirected Documents, network shares and custom folders. Preserve relative paths, hidden files, metadata, signatures, templates, drafts, working files, photos, final reports and logs. Include any externally referenced media, custom templates, signature libraries and historical archives separately. Confirm synchronized files are available locally or captured at their authoritative source.
3. For each user, preserve `%LOCALAPPDATA%\SPINgen\settings.json` and any legacy `%LOCALAPPDATA%\CEI Report Generator\settings.json` separately. See `src/CEI.ReportGenerator.App/AppIdentity.cs` and `ApplicationSettingsStore.cs`. Keep account-to-path mappings so restored preferences resolve to the correct projects.
4. Use an approved encrypted, access-controlled backup repository independent of Git, the working machine and live sync. Keep dated generations plus an offline or immutable copy. Preserve ACLs and timestamps where supported. Record file counts, sizes, SHA-256 inventories and any skipped or locked files. Retry failures before declaring the backup complete.
5. Restore to an isolated location under a test profile without production share access. Compare inventories and hashes. Redirect absolute references in disposable copies only. Verify settings, project opening, search, draft editing, photos, signatures, DOCX generation, archived report lookup and an import into a disposable destination. Record the tested version, date and recovery owner.

## Rollback runbook

**Source.** Record `git status --short --branch` and preserve ongoing work. Verify the peeled tag against the full SHA above. For an isolated recovery checkout, choose an unused sibling path and run the following from the repository root. This leaves the modernization checkout and its uncommitted work intact.

```powershell
git worktree add --detach ../SPINgen-baseline-recovery 'refs/tags/baseline/pre-modernization^{commit}'
git -C ../SPINgen-baseline-recovery rev-parse HEAD
git -C ../SPINgen-baseline-recovery status --short
```

Expect the audited SHA and clean status. If the local tag is lost, use the verified full commit ID in its place. To return the original checkout to main, first preserve and review outstanding work, confirm main still points to the intended commit, then use `git switch main` from a clean tree. Never reset shared history or move the baseline tag. Git recovery does not restore binaries, settings or projects.

**Application.** With separate deployment authorization, stop writers and capture a fresh pre-rollback snapshot. Match the previously installed commit to a trusted archived package and verify its SHA-256. If the match is unknown, stop before replacement. Test the matching portable package in a separate folder or the MSI in a disposable VM. The available alpha packages predate source changes and may lack required functionality. Do not assume same-version MSI ordering. Validate the approved repair or reinstall path, including account permissions, before touching a live machine.

**Data.** Test backward compatibility on copies first. If a restore is necessary, retain the newest state separately, reconcile post-backup work with the owner and restore approved project and settings snapshots together. Check permissions, paths, report numbering, signed documents and archive hashes. Reopen for normal use only after the owner verifies representative projects and reports.

## Remaining protection gaps

The branch and annotated tag exist locally only. Live origin main contained the source commit at verification. Remote publication requires approval. Independent artifact and data backups, installed-build identification and restore rehearsal remain outstanding. The older binaries also retain the runtime lifecycle risks described in M0.
