# Development Guidelines

## Rule 1

New features should be additive.

- Prefer extending UI or adding new Core entry points.
- Avoid changing proven storage or generation contracts unless fixing a defect.

## Rule 2

UI changes should not change business logic.

- WPF should present and orchestrate.
- Numbering, validation, finalization, and path safety stay in Core.

## Rule 3

Business logic belongs in Core.

- Project and report lifecycle rules belong in `CEI.ReportGenerator.Core`.
- UI code should call Core services instead of duplicating the rules.

## Rule 4

No UI should directly manipulate JSON.

- All project and report persistence goes through `ProjectStore`, `ReportStore`, and `JsonStore`.

## Rule 5

No UI should directly manipulate DOCX.

- Template processing and generated document handling go through `TemplateValidator`, `TemplateFiller`, and `ReportGenerator`.

## Rule 6

Template placeholders are a public contract.

Changing one requires updating:

- the template
- placeholder mapping code
- regression tests
- documentation

## Rule 7

Documentation is code.

- Documentation updates are part of the definition of done for feature work.
- Any user-visible feature, workflow, contract, or release-process change should update the relevant docs in the same change set.
- At minimum, contributors should review the affected user guide, developer guide, schema/contract docs, README links, and changelog entries before considering work complete.
- If behavior changed but no documentation changed, that should be treated as incomplete work unless the change is strictly internal and non-observable.

## Protected Foundation Areas

Future work should not modify these baseline systems unless fixing bugs or intentionally changing a documented contract:

- `ProjectStore`
- `ReportStore`
- `JsonStore`
- `ProjectLayout`
- `Validation`
- `TemplateValidator`
- `TemplateFiller`
- `ReportGenerator`
- `SignatureStore`
- photo storage
- photo normalization
- report numbering
- preview/final lifecycle
- `ReportDraftFactory` creation semantics
- project/report JSON contracts
- template validation
- OpenXML generation

UI/UX features may still evolve, but they should not modify these areas without a documented reason tied to a real defect or contract change.
# Current build policy

The repository pins SDK 10.0.405 with `latestPatch`, enables nullable reference types and implicit usings in `src/Directory.Build.props`, and uses Central Package Management plus six normal and six `win-x64` lock files. The supported verification sequence is the same as the ordinary Build workflow: dependency audit, locked normal restore, strict Debug build and smoke test, strict Release build and smoke test, then a strict Release build of `tools/UpdateTemplateTags` without executing the utility. Build commands use `-p:TreatWarningsAsErrors=true`; the hosted baseline is 118 sections and 2,756 assertions.

The repository does not establish an explicit LangVersion, PathMap, or permanent reproducibility policy. Local native builds may be blocked by the documented MSB4184 Windows SDK access restriction; use hosted verification evidence rather than changing SDK targeting or permissions.
