# Development roadmap

Updated 2026-11-29 for **0.4.1 ALPHA** publication. This separates shipped work from proposed directions; it is not a release commitment or authorization to start implementation. See [HANDOFF.md](HANDOFF.md) for project continuity, approved decisions and release evidence.

The current scope remains local NTFS with the existing SDK. SMB testing and SDK changes are excluded. Keep the reliability and compact native UI at the level of the host's ordinary file operations.

<a id="planned-next-release-041-alpha--localization-and-offline-help"></a>

## Released: 0.4.1 ALPHA — localization and offline help

Selected by the user on **28 November 2026**. Ship the existing EN/CS offline
help and contextual F1 corrections, and adapt the host localization approach
where suitable. The embedded EN/CS runtime prototype is implemented as 0.4.1;
the SLT/Translator prototype and standalone production compiler are verified.
English templates plus translation SLTs drive normal builds. The 33-language
package and EN/CS offline help ship in [0.4.1 ALPHA](docs/releases/0.4.1.md). See the [prototype acceptance report](docs/directory-sync-plugin-embedded-localization-041.md).

### Upstream findings

Research examined upstream commit
[`0e9401c`](https://github.com/KRtkovo-eu-AI/salamander/tree/0e9401c18bc17b7d24db069e93160b82d1fa36d2)
on `release/5.0-samandarin-0.17`, and independently checked loaders in the
published 0.16 and 0.15.1 tags. [Samandarin 0.16](https://github.com/KRtkovo-eu-AI/salamander/releases/tag/5.0-samandarin-0.16)
was released on **16 November 2026**. Earlier evidence using a then-unreleased
custom 0.16 build is historical, not acceptance of that published host.

- **Translation maintenance:** UTF-8 `.slt` archives, current English resource
  skeleton, resource-ID-based rebase, Translator editing, layout validation and
  import/export round trips. Native dialogs remain Windows resources, not a
  runtime JSON replacement. See the [upstream workflow](https://github.com/KRtkovo-eu-AI/salamander/blob/0e9401c18bc17b7d24db069e93160b82d1fa36d2/doc/LOCALIZATION.md).
- **Distribution:** English UI is compiled into each SPL, identified by
  `OPEN_SAMANDARIN_EMBEDDED_ENGLISH`. Translated SLG PE payloads are embedded as
  `RT_RCDATA` named `LP_<LANGUAGE>_<MODULE>`, for example `LP_CZECH_DIRSYNC`.
  Each plugin carries its translations; the host's `langpack.dll` serves the
  main application and must not be modified by this independent plugin. See the
  [resource format](https://github.com/KRtkovo-eu-AI/salamander/blob/0e9401c18bc17b7d24db069e93160b82d1fa36d2/tools/localization/langpack_format.py)
  and [packer](https://github.com/KRtkovo-eu-AI/salamander/blob/0e9401c18bc17b7d24db069e93160b82d1fa36d2/tools/localization/build_official_langpack.ps1).
- **Compatibility:** [0.16's loader](https://github.com/KRtkovo-eu-AI/salamander/blob/5.0-samandarin-0.16/src/langpack.cpp)
  uses embedded English, plugin-local translated payloads, then legacy SLGs as
  appropriate. The public `LoadLanguageModule` call is unchanged; no new SDK or
  private host-loader implementation is needed. The [0.15.1 loader](https://github.com/KRtkovo-eu-AI/salamander/blob/5.0-samandarin-0.15.1/src/plugins1.cpp)
  needs external `lang/*.slg`, so embedded-only packaging loses that existing path.
- **Languages:** the inspected tree has 32 non-English translation directories.
  Their presence is not proof of complete/reviewed translations, and host
  translations do not translate this plugin's distinct messages automatically.

### Recommended scope and sequence

| Distribution option | Consequence | Assessment |
| --- | --- | --- |
| Embedded EN/CS plus external SLGs in one ZIP | Modern host uses embedded resources; older host retains its working installation path. Some duplication. | Recommended transition for 0.4.1, subject to measured acceptance. |
| Embedded resources only | Fewer runtime files, but requires the new loader. | Do not silently drop 0.15.1 compatibility. |
| External SLGs with improved translation tooling | Smallest SPL; explicitly supported for third-party plugins by the new host. | Valid fallback if embedding cost/testing outweighs its benefit. |

Before the prototype, Release x64 sizes were 794,624 bytes for the SPL, 49,152
for English SLG and 50,176 for Czech SLG. The measured 0.4.1 SPL is 891,904 bytes:
**+97,280 bytes (95 KiB, 12.24%)**, still below 1 MiB. External SLG sizes are
unchanged. The report records package sizes separately; do not attribute help
and documentation changes to embedding overhead. Do not embed dozens of
unreviewed translations merely to match the host's language count.

1. Prototype embedded EN/CS through the standalone build and pinned SDK, retaining
   the existing `LoadLanguageModule` call and IDs. Avoid duplicate VERSIONINFO
   when English UI is compiled into the SPL; let the host own returned handles.
   Keep language choice under host control, without a separate plugin switch.
2. Verify both paths: published 0.16 with external SLGs absent in an isolated
   installation, and the older host with external SLGs present. Cover restart,
   unload/reload, missing/invalid translation fallback and EN/CS F1. Do not infer
   published-0.16 acceptance from older custom-build tests.
3. Establish one English layout source and editable translation archives instead
   of manually duplicated dialog geometry. First prove a Translator round trip
   for this plugin, including repeated static-control IDs. Check LANGID, resource
   identities, empty strings, placeholders, accelerators, Unicode and compact DPI
   layouts. Preserve reviewed Czech terminology: **adresář**, **Zrušit**, **relace**.
4. Keep normal builds/CI independent of the host checkout. Upstream tools assume
   a populated host tree and `translator.exe`; do not copy that dependency
   wholesale. Resolve a standalone maintenance-tool/reproducible-build approach
   after the round-trip prototype. Optional AI translation is not a build/network
   dependency. Preserve licenses and attribution for adapted tooling.
5. Start with verified EN/CS; agree additional release languages separately.
   Slovak is a useful first candidate, not yet an implemented/approved translation.
   Missing translated help should use English; Czech keeps Czech help. Do not
   duplicate the English help tree for every new UI language.
6. Set version metadata, plugin-manager version, package checks/names and CI
   artifact naming to **0.4.1 ALPHA** together during implementation. Package the
   already implemented CHM/HTML help, refresh guides/changelog, and verify clean
   installation plus update from 0.4.0 with settings/profiles retained. Keep
   existing public download links until publication is explicitly requested and
   retain the ALPHA/data-loss/no-warranty warnings.

**Prototype status:** steps 1 and the version/package portion of step 6 are
implemented. Step 2 passed four official-host/language cases and eight F1 checks.
The [lifecycle/fallback follow-up](docs/directory-sync-plugin-localization-lifecycle-041.md)
also passed normal restart, actual unloading/reloading, missing/invalid Czech
resources, remembered English fallback, safe legacy load failure and six more
F1 checks on official 0.16/0.15.1. Active-transfer forced unloading was not
repeated in this focused loader campaign. All five x64 suites pass in Debug and Release;
the build matrix also verifies embedded/legacy resource identity.

**Authoring prototype, 29 November:** step 3 now has a verified
[SLT/Translator round trip](docs/directory-sync-plugin-slt-prototype-041.md),
including real editor changes, fresh-English imports and standalone x64 builds.
The [optional tools/archive](localization/README.md) preserve all baseline text,
layout, styles and original IDs; 45 anonymous controls use reversible tool-only
proxies. Edited export retains the previous archive for CRC verification. CI
checks all 565 archived UI rows against compiled EN/CS without Translator.
At that prototype stage production still used two RC sources.

**Production follow-up, 29 November:** the
[standalone compiler/rebase migration](docs/directory-sync-plugin-slt-compiler-041.md)
is implemented. Normal builds use one English template source plus
`localization/czech/dirsync.slt`, without Translator, Python or the host tree.
The Czech RC file retains only VERSIONINFO. Explicit rebase requires matching
previous English context and emits reviewable new files; new/changed text and
ambiguous anonymous identities are never silently treated as reviewed Czech.
All 51 previous Czech resource payloads are byte-identical, with unchanged
module sizes. Compiler/rebase tests, all five x64 suites, the matrix, an isolated
clean build, packaging and the optional Translator bridge pass. Steps 3–4 are
now implemented for EN/CS. The distribution follow-up below completes acceptance.
Possible extra languages in step 5 are not implemented or approved.
No release, SMB tests or SDK changes were made. Large-list
optimization follows this newly requested release scope.

**Distribution acceptance, 29 November:** [clean installation and update from
published 0.4.0](docs/directory-sync-plugin-distribution-041.md) pass on official
0.16 and 0.15.1 x64, including English/Czech UI, 16 contextual F1 cases, single
registration, both existing profiles and all saved preferences. A completed
Compare legitimately changes history recency; no entries are lost. Clean
configurations retain their GUI-created Unicode profile and all 17 values
across restart. All 382 independent checks pass; no production fix was needed.
Step 6's installation/update acceptance is complete. Remaining release work is
a publication decision, source-pinned final package/checksum and public
README/changelog/release notes updates when publication is requested. Keep
public 0.4.0 downloads unchanged until then. The subsequent request below expands
the language scope beyond that accepted EN/CS-only candidate.

### Full 0.17 language set — requested 29 November

The user requested all 33 upstream interface languages and approved working
machine translations for the additional 31, explicitly without native review.
The pinned catalog, complete SLT archives, generic standalone module generation,
all embedded/legacy payloads, metadata/format checks and package integration are
implemented. EN/CS remain reviewed; no new SDK interface is required. New native
dialog grids expand horizontally only where measured captions require it.
Arabic/Hebrew reading direction does not reverse physical sides or paths.
English help is used for every new language. [Maintenance and quality limits](localization/README.md)
· [Implementation/verification report](docs/directory-sync-plugin-languages-041.md).

All-language resource/metadata checks, caption metrics at 100/150/200%, all five
x64 suites in Debug/Release and the build matrix pass. Representative live GUI
acceptance is now complete for German, Japanese and Arabic on official 0.16,
including English Results/Preferences F1 fallback. Contextual left/right wording
was corrected; see the [dated follow-up](docs/directory-sync-plugin-languages-gui-041.md).
Expanded-payload clean/update acceptance is now complete on official 0.16/0.15.1
and an identified 0.17 development binary: 12 EN/CS F1 cases and 710 independent
checks pass, retaining settings and profiles. See the
[distribution follow-up](docs/directory-sync-plugin-distribution-multilingual-041.md).
Official 0.17 release acceptance must wait for an actual release. Do not
reuse the earlier smaller EN/CS package's distribution acceptance as proof of
the expanded payload. Native-speaker review remains open; draft metadata must
not be changed to reviewed merely because automated checks pass. A separate
publication is authorized for 0.4.1 ALPHA and recorded in its release notes.
Future releases require a new request. No SMB tests or SDK changes.

## Implemented after 0.4.0: offline HTML Help

Requested and implemented on 28 November 2026: English/Czech user help in Salamander's original HTML help style, CHM contents/index/search, contextual F1 and offline HTML fallback. Sources, bundled archives and their hash manifest live in `help/`; development packaging and CI validate them. This is not a new release or a replacement of published assets. [Help maintenance](help/README.md) · [Verification](docs/directory-sync-plugin-html-help.md).

English/dialog follow-up completed on 28 November 2026: [live verification](docs/directory-sync-plugin-html-help-gui.md). Shared information tables now route help according to their synchronization/recovery purpose; 18 additional F1 checks on the corrected build include nested recovery details, profiles, active progress, speed limit and a sharing-error question. The source fix and follow-up evidence are included in this change. Published assets remain unchanged; the documented Czech full-text indexing limitation remains.

## Completed: interactive error handling — released in 0.4.0

Released 0.4.0 offers **Retry / Skip / Skip all / Cancel** for supported recoverable errors, such as a locked file or temporarily denied access. Stop at first error remains a remembered alternative policy.

Selected for research and discussion on 2026-10-21. Direct reference-GUI tests, review of the existing executor, approved decisions and the proposed implementation sequence are recorded in [interactive operation errors](docs/directory-sync-plugin-error-handling.md). R1–R5 were approved by the user on 2026-10-21:

- **R1:** interactive questions by default, with a remembered global setting to stop on the first error.
- **R2:** Skip all applies to matching operation/phase/error classes in the current batch only; no persistence or suppression of fatal failures.
- **R3:** continue independent confirmed operations after Skip, including later deletions, preserving phase order, plan validation and protection of retained children and their ancestors.
- **R4:** allow per-item decisions for recoverable saving failures, skipping the dependent overwrite/deletion as well; shared recovery-manifest or operation-journal write failures stop the entire batch.
- **R5:** space shortage before changing the target can offer item decisions; verification mismatch, invalidated plan, post-publication failure, uncertain removal and shared-protocol write failures stop the batch. No automatic rollback or repeating already completed operations.

**Stages 1–2 implemented:** common decisions/outcomes, remembered global policy, and cancellable EN/CS questions for the separate new-item copy command. [Implementation and tests](docs/directory-sync-plugin-errors-040.md). **Recovery/overwrite part of stage 3 is implemented:** row/side mapping, per-item original preservation, dependency-blocked overwrites and fatal shared-protocol handling. [Follow-up and tests](docs/directory-sync-plugin-original-errors-040.md). **Stage 3 is complete:** interactive asymmetric deletion now includes original-save dependencies and protection of all retained-child ancestors. [Deletion verification](docs/directory-sync-plugin-delete-errors-040.md). **Stage 4 is implemented:** combined synchronization continues independent confirmed operations and later phases after Skip, with per-command Skip all and fatal/cancellation boundaries. [Combined verification](docs/directory-sync-plugin-combined-errors-040.md). Native results and exports distinguish execution skips, blocked dependencies and unstarted work.

Preserved implementation requirements:

- Which errors permit Retry or Skip, and which must stop the batch.
- A compact English/Czech error dialog showing the affected operation, paths and system error.
- Revalidation before retrying; a changed source or target must not be silently accepted.
- Dependencies after Skip: skipping a child must protect its parent from deletion, and later phases must not assume an unsuccessful prerequisite completed.
- Truthful summaries and exports distinguishing completed, skipped, failed and unstarted operations. Completed changes remain; there is no automatic rollback.

**Live combined-command verification completed:** six isolated local NTFS GUI cases cover Retry/Skip/Skip all, independent phase continuation and protected parents, plus Stop/Close while awaiting item decisions with recovery ON/OFF. Actual disk state, ADS, timestamps, saved originals and journals agree with the results; no code fix was needed. See the [live GUI report](docs/directory-sync-plugin-combined-errors-gui-040.md) for the precise boundaries. Active-I/O/Verify and further deletion-decision cancellation timings retain automated coverage; they were not additional live cases in this campaign.

The approved policy is shipped. Broader failure scenarios and future releases require separate requests; no additional R1–R5 implementation is pending merely because earlier reports describe development stages.

**Focused native-dialog acceptance completed:** the common error question follows the host's basic file-error layout, retaining complete Unicode paths and the cancellable modeless channel. Four private EN/CS light/dark GUI cases cover plain confirmation/result captions, keyboard use and shutdown/forced unload with an unanswered question. Both Manager cases actually unmap SPL/SLG and reload successfully in the same host PID. See the [source comparison and live report](docs/directory-sync-plugin-native-errors-gui-040.md).

Release acceptance is complete: [mixed GUI outcomes, exports and Stored originals](docs/directory-sync-plugin-outcomes-gui-040.md), [real buffered copying on a full NTFS VHD](docs/directory-sync-plugin-vhd-buffered-040.md), and [clean installation/update from 0.3.0](docs/directory-sync-plugin-distribution-040.md). The [published release](docs/releases/0.4.0.md) contains the tested binary modules; its ZIP and SHA-256 were downloaded and checked after publication. Older readiness reports remain dated evidence, not outstanding release tasks. Restoration and large-list optimization remain separate work below.

## Completed: compact synchronization confirmation — released in 0.4.0

Reference GUI research on 2026-10-21 found independent direction choices based on eligible visible proposals, including zero-count disabling and separate asymmetric deletion. Unequal file counts/bytes did not select a dominant direction. See the [observations and proposed compact confirmation](docs/directory-sync-plugin-sync-confirmation-design.md).

Released 0.4.0 has a compact native confirmation with left-to-right/right-to-left choices, explicit deletion and recovery status, and **Details…** opening the existing tabular summary read-only. Direction choices restrict existing proposals; they do not reverse them. Confirmation, execution, progress and exports must use the same selected plan. Approved by the user and implemented on 2026-10-21. See the [implementation and verification](docs/directory-sync-plugin-sync-confirmation-040.md). No SMB tests or SDK changes are included.

## Planned after localization: improve large-list responsiveness

Recommended after 0.4.0: first refresh the baseline on the released revision, then optimize report-result indexing before wider list/UI changes. The existing local analysis was measured on **0.3.0**, not 0.4.0; it identified native-list rebuilding and report-finalization matching as bottlenecks. No optimization is implemented yet and no current speedup is claimed. The portable [handoff](HANDOFF.md) records baseline limits and locations of machine-local evidence.

Measure filtering, sorting, repainting, memory use and CSV/text export on large isolated local sets. Separate normal interactive behavior from UI Automation overhead; automation delays alone do not establish a product performance defect.

Optimize demonstrated bottlenecks, preserving grouping, selection, filters, Skip and export semantics. Avoid broad refactoring or repeating the full historical verification campaign without a concrete reason.

Start with a contained change in `src/report.cpp`, comparing repeated before/after timings at 1k/10k/50k/100k rows and exact report outcomes for partial, skipped, failed and cancelled batches. Then consider reusing sorted model order and avoiding full native item/group reconstruction for pure reordering. Do not remove path checks, staging or verification for speed. Choose the version and authorize implementation in a subsequent task.

## Proposed next feature: restore an individual stored original

Extend the existing read-only Stored originals browser with explicit restoration of one selected item. Start with a target preview, validation of the stored copy and an explicit collision decision. Preserve the recovery source and report the actual result.

Agree on destination and collision rules before implementation. Batch restoration, automatic restoration and backup cleanup remain outside this first stage.

## Deferred host integration

Shared host transfer windows/queues and additional host configuration APIs remain conditional on an appropriate released SDK. See the [design record](docs/directory-sync-plugin-design.md) for the existing long-term integration plans; this roadmap does not authorize SDK changes.
