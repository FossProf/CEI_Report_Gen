# M10.1.1 Licensing eligibility and installer alternatives

## Decision for the current use

**PARTIAL — supported official WiX without a recurring fee is possible but unconfirmed. Hold M10.2.** Keep the native MSI path and prefer matching WiX SDK and UI extension 7.0.1 if cleared. Seek written guidance on the mixed personal and professional use described below before authorizing acquisition or acceptance. No evidence establishes that a payment is due today for the existing 5.0.2 toolchain.

SPINgen is independently developed and maintained by one individual for personal productivity in professional inspection and reporting. **SPINgen generates no revenue for the developer.** There are no receipts from sale, licensing or distribution. The owner prefers WiX and wants to avoid recurring expenses. GitHub Actions runs application builds. The separate manual release workflow can build an MSI. Nothing here assumes employment arrangements, ownership of equipment or IP, who controls a build account, existing coverage, future sales, headcount or anyone’s income.

### What the terms establish

**Controlling texts.** Consult the terms for the precise release and any applicable contract. This assessment interprets public material for an owner decision and is not a legal determination.

| Version | Source and official binary terms | Servicing and consequence |
| --- | --- | --- |
| 5.0.2 | [MS-RL §§2–3](https://github.com/wixtoolset/wix/blob/v5.0.2/LICENSE.TXT). Both [SDK](https://api.nuget.org/v3-flatcontainer/wixtoolset.sdk/5.0.2/wixtoolset.sdk.nuspec) and [UI](https://api.nuget.org/v3-flatcontainer/wixtoolset.ui.wixext/5.0.2/wixtoolset.ui.wixext.nuspec) declare MS-RL. No WiX maintenance fee for v5. | Consumer security fixes ended 5 February 2026. Historical baseline only. |
| 6.0.2 | [MS-RL](https://github.com/wixtoolset/wix/blob/v6.0.2/LICENSE.TXT) plus [binary agreement v1.0, opening and §§1–4](https://github.com/wixtoolset/wix/blob/v6.0.2/OSMFEULA.txt). Revenue generation using the software is the test. No v7 dollar threshold. Non-revenue use and qualifying separate support or maintenance payments are exempt. [SDK](https://api.nuget.org/v3-flatcontainer/wixtoolset.sdk/6.0.2/wixtoolset.sdk.nuspec) and [UI](https://api.nuget.org/v3-flatcontainer/wixtoolset.ui.wixext/6.0.2/wixtoolset.ui.wixext.nuspec) both name OSMFEULA.txt and require acceptance. | Consumer fixes through 5 February 2027. Too little runway and no clearer exemption. |
| 7.0.1 | [MS-RL](https://github.com/wixtoolset/wix/blob/v7.0.1/LICENSE.TXT) plus [binary agreement v1.1, opening and §§1–4](https://github.com/wixtoolset/wix/blob/v7.0.1/OSMFEULA.txt). [SDK](https://api.nuget.org/v3-flatcontainer/wixtoolset.sdk/7.0.1/wixtoolset.sdk.nuspec) and [UI](https://api.nuget.org/v3-flatcontainer/wixtoolset.ui.wixext/7.0.1/wixtoolset.ui.wixext.nuspec) both name OSMFEULA.txt and require acceptance. | Consumer fixes through 5 February 2028. Latest stable matching pair in both version indexes at review. Explicit acceptance is mandatory even if no fee is due. |

Checked the [SDK index](https://api.nuget.org/v3-flatcontainer/wixtoolset.sdk/index.json), [UI index](https://api.nuget.org/v3-flatcontainer/wixtoolset.ui.wixext/index.json), [WiX lifecycle](https://docs.firegiant.com/wix/) and [release notes, WiX v7.0.1](https://docs.firegiant.com/wix/whatsnew/releasenotes/). The October 2026 patch avoids a vulnerable dependency. Recheck servicing before selection. Contractual support may differ.

For v7, §1 requires **both** use of official binaries in revenue-generating activity **and** annual gross revenue of the applicable user of at least US$10,000. Below that threshold the fee exemption applies. Separate qualifying payments for support or maintenance to the maintainers also exempt the user from duplicate fees. §§2–4 distinguish payment for maintained binaries from source rights. The opening terms attach significance to accessing or using official binaries. Defer even evaluation downloads until authorized. The absence of a build error is not evidence of compliance.

### Applying the guidance

**Official explanation.** The [FireGiant WiX fee FAQ](https://docs.firegiant.com/wix/osmf/faq/) covers [internal tools](https://docs.firegiant.com/wix/osmf/faq/#we-use-wix-only-for-internal-tools-do-we-pay), [free products](https://docs.firegiant.com/wix/osmf/faq/#our-product-is-free-but-our-organization-makes-money-do-we-pay), [individual developers and employee work](https://docs.firegiant.com/wix/osmf/faq/#im-an-individual-developer-what-counts-toward-the-us10000), [client builds](https://docs.firegiant.com/wix/osmf/faq/#we-build-installers-for-a-client-who-pays), [installer recipients](https://docs.firegiant.com/wix/osmf/faq/#do-our-customers-pay-when-they-install-software-we-built-with-wix) and [build machines](https://docs.firegiant.com/wix/osmf/faq/#do-we-pay-for-each-developer-build-machine-or-product). The [OSMF consumer FAQ](https://opensourcemaintenancefee.org/consumers/faq/) also explains free products supporting commercial activities. These explanations inform the application of §1. They do not replace the agreement.

| Question | Application to SPINgen |
| --- | --- |
| Direct versus indirect revenue | Zero SPINgen revenue rules out direct sales today. A tool used to deliver paid inspections could still support revenue. Saving time alone has no stated dollar conversion or standalone fee test. Professional use alone does not establish either condition. |
| Who is the user? | The individual is the leading candidate if building independently on their own behalf. The agreement addresses the user accessing or using project binaries. The FAQ assigns employee work to employer coverage and client projects to client coverage. Personal development followed by professional use does not conclusively establish on whose behalf packaging occurs. Hardware, repository account and installer branding alone cannot decide this. |
| Salary and unrelated income | The individual-developer FAQ ties the threshold to gross receipts from work using WiX, including client work. That points away from counting wholly unrelated income. §1 uses broader user-level language. The guidance does not say how to classify wages when someone independently builds a personal tool and later uses it at a salaried job, or how to apportion any such wages. Do not count all income or assume zero relevant revenue. |
| Employer revenue | Even if the employer neither owns nor maintains the toolchain, an employee assignment could matter. Merely benefiting from reports or installing an MSI does not demonstrate that the employer is the WiX user. Do not apply employer turnover or staffing to a personal build by default. If packaging is employer work, evaluate employer coverage and the relevant entity’s revenue and headcount. |
| GitHub Actions | Ordinary Build compiles the applications and utility without invoking WiX. Manual MSI packaging would use WiX. The FAQ covers build machines under the responsible party’s coverage. No per-runner payment is indicated. Using hosted automation does not resolve whose project it is or grant authority to accept terms. |
| Redistribution | Installing the finished application alone does not make a customer a WiX builder. Free sharing does not resolve the builder’s fee status. Check actual embedded code and distribution rights independently. |

**Unresolved point.** The published materials do not expressly allocate this independent builder’s professional use between personal activity and employee or client work, or define the relevant receipts in that mixed case. The fee is plausible if builds support paid work meeting the applicable threshold. Neither a fee nor a fee-free v7 migration is established. No private financial records are needed for this assessment.

## Private owner decision process

1. Identify the principal for each packaging operation, including who directs it, whose project it serves and who may bind that party. Distinguish personal builds, assigned employee work and client work. Ask for written clarification where mixed.
2. Determine whether the build supports paid activity. If clearly unrelated to revenue generation, document that basis privately. Otherwise determine whose gross revenue applies before comparing the relevant annual amount privately with US$10,000. Exactly US$10,000 meets the threshold. Do not put income figures in Git.
3. Check existing active sponsorship or qualifying support and maintenance for that principal, version, period and scope. The FAQ covers divisions, subsidiaries and contractors on covered projects. Do not infer coverage from affiliation. Verify with the authorized account holder. A separate developer support subscription is not a universal prerequisite.
4. Only if payable, use total organizational employees, including staff who never build installers. Confirm the independent individual’s tier and any group aggregation with the maintainer if uncertain. No separate CI seat is indicated for the same principal. Confirm distinct principals separately.
5. Record only the approved conclusion, acceptance authority, coverage scope and renewal review date in an appropriate private record. Reassess changes in use, control, distribution, receipts, staffing or coverage. Obtain explicit owner authorization for a later implementation slice.

[FireGiant fee FAQ](https://docs.firegiant.com/wix/osmf/faq/) sections on amount, employee count, payment channels and duration give these current prices. Fees continue while the maintained binaries are used and the conditions apply.

| Total employees | FireGiant annual USD | GitHub Sponsors monthly USD |
| --- | ---: | ---: |
| Under 20 | 120 | 10 |
| 20–100 inclusive | 480 | 40 |
| Over 100 | 720 | 60 |

## Other scenarios

These are conditional and do not change the current facts. For each row, apply the principal’s coverage to its authorized CI, check that party’s relevant receipts and total employee tier only if needed, and review distributed files under the rules below.

| Scenario | Likely user, revenue and tier | CI, recipients and remaining clarification |
| --- | --- | --- |
| A. Free installers for coworkers | Individual if independent. Employer if an assigned internal project. Paid-service link could matter despite no charge. | CI follows the builder’s principal. Coworkers installing only have no build fee. Clarify whether internal sharing changes attribution. |
| B. Employer adopts without building or maintaining | Existing builder remains the starting point. Adoption by itself does not assign employer revenue or staff to the builder. | Installation alone is addressed by the FAQ. No new employer CI assumed. Clarify if the developer is now building for the employer. |
| C. Employer assumes responsibility | Employer-directed builds generally use employer coverage, revenue and headcount. Maintenance or forwarding an unchanged MSI alone needs a separate factual check. | Employer-authorized CI and acceptance for its builds. Check redistribution and clarify distribution-only or mixed contractor roles. |
| D. Free installers for other inspectors | Individual if still independent. Examine paid services, leads or client obligations. Recipient businesses’ headcounts do not automatically aggregate. | Same personal CI. Installer-only recipients are covered by the FAQ distinction. Clarify any commissions or mixed-use attribution. |
| E. Individual sells or licenses SPINgen | Paid sales or licenses directly support the revenue test. Apply the individual’s relevant gross receipts, threshold, coverage and applicable tier. | Same-principal CI and customer installation rules. Recheck customer terms and embedded notices. Clarify any disputed business boundary. |
| F. Actions packages for the individual | Individual remains presumptive principal. No separate GitHub revenue or staff test. | Machine coverage is addressed by the FAQ. Obtain explicit authority for ephemeral builds. Clarify the original professional-use ambiguity, not a new runner fee. |

## Acceptance and redistribution

[FireGiant OSMF documentation](https://docs.firegiant.com/wix/osmf/), sections on direct acceptance, indirect acceptance and available EULA IDs, identifies the v7 ID as `wix7`. Missing acceptance can trigger WIX7015.

- Local CLI supports a direct build option or a one-time acceptance for each user on each computer. MSBuild also offers the AcceptEula target with an EulaId parameter for local state.
- For SDK-style builds after authorization, the minimal durable change would be matching SDK/UI version updates and the approved `AcceptEula` property on the installer project. The existing release script builds that project. No billing token, private identity, persistent runner profile or extra GitHub permission is required by this mechanism. A scoped build property is another option if acceptance must be limited to authorized packaging. A committed project property would affect other builders too. Review that scope before choosing it.
- An ephemeral Windows runner cannot rely on a local developer’s saved acceptance. Confirm the principal authorizes automated builds and that all users of a shared configuration have appropriate authority. No acceptance option has been set.

[MS-RL §§2–3](https://licenses.nuget.org/MS-RL) allows commercial use subject to its terms. File-level reciprocal duties include providing corresponding source and the license for distributed files containing covered code, retaining notices and using compatible distribution terms. Independent application code can retain separate terms. Binary agreement §4 preserves source rights and conditions redistribution of WiX binaries on license compliance. Distinguish the generated MSI database from shipping the compiler or embedding WiX code. Review cabinet files, Binary streams, UI resources, dialog text, custom actions and third-party notices, especially after restoring the directory picker. Verify .NET/runtime, template, branding and library rights separately for MSI and ZIP. Resolve uncertain embedded-resource obligations before sharing. No blanket exemption or automatic relicensing of SPINgen is inferred.

## Conditional alternatives

The unresolved fee question warrants this comparison. These are engineering estimates based on documentation. No candidate was acquired, installed, built or prototyped. Each can deliver the existing self-contained win-x64 .NET 10 WPF tree. The developer must service that runtime and sign owned executables independently of installer choice.

### Can self-built WiX legitimately work?

**Permitted in principle, operationally expensive.** Binary agreement §§2–4 expressly allow independent compilation under the open-source license. The FireGiant FAQ also identifies source builds as an alternative. A self-built CLI combined with official SDK or UI binaries would still use official releases. Review every bootstrap dependency, extension, prebuilt helper and direct upstream agreement before concluding the entire path qualifies. Check technical acceptance behavior in the self-built SDK with the maintainer. Do not disable acceptance checks or claim that a source build removes all licensing obligations.

The [7.0.1 README, Prerequisites and build instructions](https://github.com/wixtoolset/wix/blob/v7.0.1/README.md) and [build orchestration](https://github.com/wixtoolset/wix/blob/v7.0.1/src/build_all.cmd) describe Windows, Visual Studio, managed desktop, web and C++ workloads, v143 native tools and ATL, .NET 10 runtime, .NET Framework targeting packs and SDK, Git and NuGet CLI. Verify exact workload availability and Visual Studio licensing. The SPINgen SDK pin alone does not supply these.

A sustainable process would pin and authenticate the upstream tag and commit, review dependencies and license provenance, isolate clean Windows builders, produce both SDK and extension and native helpers, test against upstream behavior, compare independent rebuilds and explain nondeterminism. Maintain signed internal packages, hashes, provenance and restricted feeds. Ensure CI resolves only reviewed artifacts without fallback to official binaries. Budget for upstream advisory monitoring, rapid rebuilds, rollback archives and repeated MSI validation. No reproducibility equivalence is established. MS-RL and redistributed component duties remain. This exceeds the likely maintenance benefit for a personal tool.

### Deployment and lifecycle comparison

| Route | Support, licensing and servicing | Windows automation, signing and user experience |
| --- | --- | --- |
| Official WiX 7.0.1 | Supported pair above. Conditional ongoing fee. Monitor vendor patches and bundled tools. | Current dotnet/MSBuild Windows Actions path. Sign MSI after linking. Native x64 machine installation, planned directory picker, MSI upgrade policy, repair and uninstall. |
| Independently built WiX | Same upstream source window. Developer owns build security, verification and redistribution. No project binary fee expected for a wholly qualifying source build. Other costs uncertain. | Private SDK/UI supply in Windows CI. Same MSI capabilities and signing flow if equivalent. Verify identities, resources, UI and servicing before relying on parity. |
| Inno Setup 7.1.1 | [Recommended version](https://jrsoftware.org/inno-setup/downloads), [revision history](https://jrsoftware.org/files/is7-whatsnew.htm). [License](https://github.com/jrsoftware/issrc/blob/is-7_1_1/license.txt) permits commercial use subject to conditions. Vendor [commercial FAQ](https://jrsoftware.org/inno-setup/purchase) requests purchase for qualifying commercial users, including in-house builds, but says purchase is optional. Its own for-profit criteria reference revenue over US$5,000. No mandatory recurring license identified. Paid licenses are perpetual with an update window generally starting at two years. | [ISCC](https://jrsoftware.org/inno-setup/documentation/topic_compilercmdline.htm) on Windows Actions, [SignTool integration](https://jrsoftware.org/inno-setup/documentation/topic_setup_signtool.htm), x64 mode, administrator setup, directory wizard and uninstaller. Maintain stable AppId, add downgrade checks and recovery/reinstall logic. No native MSI repair. |
| NSIS 3.13 | [Current release](https://nsis.sourceforge.io/Download), [security history](https://nsis.sourceforge.io/Docs/AppendixF.html). [License](https://nsis.sourceforge.io/License) mainly zlib/libpng with separate compression and plug-in terms. Commercial use permitted under applicable terms. No required recurring fee identified. | [MakeNSIS](https://nsis.sourceforge.io/Docs/Chapter3.html) in Windows Actions. [Script](https://nsis.sourceforge.io/Docs/Chapter4.html) elevation, x64 folders and registry views, picker, version checks, upgrade, uninstall registration and cleanup. Sign installer and [uninstaller](https://nsis.sourceforge.io/Signing_an_Uninstaller) separately. Repair and recovery require custom logic. |
| Existing portable ZIP | No additional installer license. Maintain runtime and package notices, archive integrity and patch delivery. No installer vendor servicing. | Existing PowerShell packaging can skip WiX. Sign binaries and authenticate hashes. Extract into a new versioned folder. Manual selection and launch, no machine registration, automatic upgrade, downgrade guard, repair or managed uninstall. |

Inno and NSIS have published releases and fixes. No equivalent guaranteed support window is assumed. Pin and verify compiler downloads in any future automation and monitor security releases and plug-ins. All three installer technologies would need an approved signing identity and a separate directory-selection test.

| Route | Initial change / verification | Recurring work | Existing MSI transition and rollback |
| --- | --- | --- | --- |
| Official WiX | Low–medium / high | Low–medium | Lowest migration risk. Keep upgrade family. Validate versioning and restore previous media if required. |
| Self-built WiX | Very high / very high | Very high | Native continuity possible. Preserve private compiler builds and known-good MSI media. |
| Inno | Medium–high / high | Medium | High transition risk. Replace packaging and release checks. Recover by removing replacement and reinstalling previous MSI. |
| NSIS | High / very high | High | High transition risk. More scripted state and cleanup to reverse. |
| ZIP | Low / medium for parallel use | Low tooling, higher user effort | Easy folder rollback for separate copies. Existing MSI remains registered until explicitly retired. |

**Migration boundary.** Inno, NSIS and ZIP cannot inherit the existing MSI product registration or implement Windows Installer repair by reusing the UpgradeCode. Before any replacement, back up and rehearse recovery, detect the actual registered product and scope, preserve changed settings and external projects, and use a supported uninstall with cancellation, failure and reboot handling. Verify clean ownership before putting replacement files in place. Never extract over the MSI tree. Compare synthetic project, report, archive, photo, signature, template and settings hashes through upgrade, repair, rollback and uninstall. Reconcile newer data before using an older reader.

**Recommendation.** If exemption or existing coverage is confirmed, migrate directly to supported official WiX after authorization. If fees apply, compare the applicable tier privately with the ongoing support burden. If recurring costs are unacceptable, use the existing ZIP as a separately managed interim option and evaluate Inno first for a replacement wizard. Neither justifies silently abandoning MSI continuity. Do not keep unsupported WiX 5 as the permanent solution.

## Maintainer inquiry for owner review — unsent

> I independently develop and maintain SPINgen, a personal inspection reporting tool. I use it in professional work and receive no revenue from its sale, licensing or distribution. I may eventually share compiled installers with coworkers or other inspectors at no charge. I use GitHub Actions for builds and would like to package the MSI there using the official WiX 7 SDK and UI extension.
>
> Does this qualify for the maintenance-fee exemption? Who is the WiX user when I develop and package the tool independently but use it professionally? How do you distinguish productivity benefits from revenue-generating activity? If the work is salaried, how should I treat wages, unrelated personal income and employer revenue when applying the gross revenue threshold? Whose employee count determines any tier?
>
> Would free installer sharing change the answer? Does an ephemeral GitHub Actions runner need separate coverage or authorization? Which acceptance method and scope do you recommend for my local and automated builds?

The owner can seek this guidance without providing financial records. Review any reply against the agreement, obtain legal advice if needed and authorize the chosen route separately. No one was contacted. No account lookup, acceptance, purchase or eligibility declaration occurred.

## Approved future release, unchanged today

| Generator field | Authorized future value |
| --- | --- |
| Version | `0.5.0` |
| AssemblyVersion | `0.5.0.0` |
| FileVersion | `0.5.0.0` |
| InformationalVersion | `0.5.0-alpha` |
| MSI ProductVersion | `0.5.0` |
| Preserved UpgradeCode | `8B29C486-81BF-49A5-94D0-D58A9D81186C` |

Importer versioning remains independent. Correct the directory picker in a subsequent authorized slice and validate the linked dialogs. The numeric increase separates the future Generator from 0.4.0. Equal-version major upgrade behavior remains a separate implementation and lifecycle decision. Neither change was made here.

## Verification record

Started clean on `modernization/net10` at `fc6be2c89edd001bfefca6b661a3d32324f5ba0e`. Reviewed [M10.1](Technical-Modernization-M10.1-Audit.md), history through M1–M9 and the diff from `0355aa5`. M10.1 added only its audit. Both WiX references remain 5.0.2. The [M10.1 documentation push](https://github.com/FossProf/CEI_Report_Gen/actions/runs/50216795935/job/154874410802) concluded **success**. It verified SDK 10.0.405 and Desktop 10.0.16, normal and win-x64 auditing, strict Debug and Release builds, 53 sections and 868 assertions per configuration and a standalone Release utility build. All three compilations reported zero warnings and errors.

Checked the existing normal dependency graphs against accepted snapshots without restoring. All six projects remain `net10.0-windows`, with SDK 10.0.405 / latestPatch, OpenXML and Framework 3.5.1 and existing Packaging and Drawing.Common 10.0.16 resolutions. No application, test, project, version, SDK, installer, release script, audit or workflow changes. Immutable pins, contents read, checkout persistence disabled, both audit graphs and command-scoped strict compilation remain intact. No repeat local regression run was needed. No MSI, release pipeline or replacement tools were run.

All 476 preserved release files under installer, release and publish/win-x64 in artifacts matched the reference inventory and the post-assessment comparison by case-sensitive relative path, byte length and SHA-256. No production data was accessed. The only tracked change is this assessment.

The [M10.1.1 assessment push](https://github.com/FossProf/CEI_Report_Gen/actions/runs/50220033988/job/154885074547) for `e425826b7f40ce52a0418aee853e4da552cc2000` succeeded. Logs confirmed read-only Contents and Metadata, checkout persistence disabled, SDK 10.0.405, Desktop 10.0.16 and passing six-project audits for win-x64 and normal resolution. Debug and Release each passed 53 sections and 868 assertions. Both solution builds and the standalone Release utility build reported zero warnings and errors. This verifies application continuity only. No installer compilation or license check ran.
