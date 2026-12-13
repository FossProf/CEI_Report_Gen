# SPINgen M0.2 — Recovery checkpoint

12 December 2026 · **PARTIAL** · Source recovery verified. Independent binary backup pending destination approval.

## Source recovery

The initial tree was clean on `modernization/net10`. The accepted [M0.1 protection record](Technical-Modernization-M0.1-Baseline-Protection.md) was already committed and published. It accounts for the entire one-commit difference from main. No additional commit or branch push was necessary.

| Ref | Verified local and origin value |
| --- | --- |
| `main` | `040fc14a55dbd32dd7c3168ae2c4da5ed85c0801` |
| `modernization/net10` | `20ce74d716dd7af3393236869a00eca07ed283d2` |
| `baseline/pre-modernization` annotated tag object | `decb12ce8220346a7c11b5c19c923bb31b225220` |
| `baseline/pre-modernization^{}` peeled commit | `040fc14a55dbd32dd7c3168ae2c4da5ed85c0801` |

The first live query returned both matching branches and no tag. Only the existing annotated tag was published. The second query returned all four values above. Main remained unchanged. The local tag object was neither moved nor replaced.

```powershell
git ls-remote origin refs/heads/main refs/heads/modernization/net10 refs/tags/baseline/pre-modernization 'refs/tags/baseline/pre-modernization^{}'
```

For source recovery, follow the isolated worktree procedure in M0.1. The tag protects the audited source. It does not contain the release binaries or later checkpoint records.

## Installed build

**The installed Generator matches the archived release** at `c1b918267673658c92b4f71ebe41d4130a65b7ad`. The newer source baseline `040fc14` includes subsequent changes. Use the release commit when identifying replacement binaries.

- Read-only executable metadata showed SPINgen, file version `0.4.0.0` and product version `0.4.0-alpha+c1b918267673658c92b4f71ebe41d4130a65b7ad`.
- The installed `release-manifest.json` independently identified the same commit, Release configuration and win-x64 runtime, built 7 December 2026 at 17:11:32 UTC.
- SHA-256 matched the publish directory for the installed executable, Generator App DLL, Generator Core DLL and installed release manifest. No application launch, installation or rebuild occurred.

## Release integrity and backup

| Package | SHA-256 verified against M0.1, release manifest and sidecar |
| --- | --- |
| `SPINgen_0.4.0-alpha_x64.msi` | `88b75ae6e071dbc4f494996b52b6b8908df1c5ac6560304e3ba90efa83800e83` |
| `SPINgen_0.4.0-alpha_win-x64.zip` | `cd10edc122ba3b727ce78bae3d94be483fa34485c3d5b1b2aaa28e8ae1b01146` |

The local portable ZIP matched all 470 files under `artifacts/publish/win-x64` by relative path and SHA-256, including the publish manifest. No extra or missing files were found. The uncompressed payload totals 175,260,071 bytes.

**Backup location pending.** An independent destination was requested from the product owner. No external copy or destination hash verification has occurred. The local files remain vulnerable to build cleanup. Preserve them before running a release build.

The intended backup contains 476 files in the original relative layout. Include the MSI and WiX symbols under `installer`, the ZIP, two checksum sidecars and release manifest under `release`, and the complete `publish/win-x64` directory. Keep the two manifests separate. Compare every copied file to its source and recheck both package digests against the table above.

## Product-owner data backup checklist

- [ ] Close both applications and pause other writers. Identify all users, project roots, custom folders and external references.
- [ ] Back up complete project trees, including drafts, finals, media, signatures, templates and historical archives. Preserve relative paths, timestamps and permissions.
- [ ] For each user, save `%LOCALAPPDATA%\SPINgen\settings.json` and any legacy `%LOCALAPPDATA%\CEI Report Generator\settings.json` separately.
- [ ] Use encrypted, access-controlled storage independent of the build machine and live synchronization. Retain a dated offline or immutable generation.
- [ ] Verify file counts and hashes. Restore into an isolated test profile with no access to live shares. Confirm settings, opening a project, photos, signatures, search and report generation on disposable copies. Record the result.

## Remaining gaps

External artifact protection, owner-managed data backup and an isolated restore rehearsal remain open. No production projects or user settings were read or copied. M1 remains pending technical review.
