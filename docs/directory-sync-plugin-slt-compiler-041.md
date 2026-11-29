# Standalone SLT compilation — 0.4.1 ALPHA

Implemented and verified **29 November 2026**, following the
[Translator prototype](directory-sync-plugin-slt-prototype-041.md) at
`fbade812342564039c8c9f0de87ea696d66eb712`.
This report covers the production authoring/build migration, not publication.
No SMB test, SDK change or file-operation behavior change was made.

## Production inputs and build path

The authoritative Czech UI is now
[`localization/czech/dirsync.slt`](../localization/czech/dirsync.slt), initially
copied byte-for-byte from the reviewed prototype. Its SHA-256 is
`e7b03a30cf3a656e43d095087fcda208e2a726ef6000a6a09af1cfe2adc27177`.
The former duplicate Czech dialogs/string tables are removed from
`src/lang/czech.rc`; that file retains only existing Czech VERSIONINFO.
`src/lang/lang.rc` remains the single English UI template/style source.

The [maintenance guide](../localization/README.md) describes normal builds,
editing, explicit rebase and the optional Translator bridge. The converter is
new attributed GPL-2.0-or-later project code, not copied host tooling. Resource
translations retain the original Open Salamander Authors attribution.

`tools/localization/compile.ps1` loads `SltCompiler.cs` through the existing
PowerShell 7.3+/.NET runtime. It reads the English project's compiled Win32
`.res` as data, validates Czech SLT and emits native resources. It does not map
or execute a module. It preserves template styles, fonts, classes, help IDs,
control order and original IDs, applying Czech text and geometry. Archive
proxy IDs never enter the resulting dialogs; anonymous runtime IDs remain
`0xffffffff`. The C# tool is not linked into the plugin.

`build-support/czech-slt.targets` is shared by the Czech language project and
Czech UI tests. It explicitly depends on the standalone English project. After
the native resource compiler creates Czech VERSIONINFO, it merges translated UI
into that intermediate and passes one resource file to LINK. A completion stamp
tracks source/compiler/archive/context inputs and the RC intermediate itself.
A repeated unchanged build skips conversion; rebuilding the RC output causes
conversion again. In-place metadata merging also handles an already combined
intermediate without duplicating UI or VERSIONINFO.

Normal build/test/package prerequisites are unchanged: no installed Translator,
Python, host checkout, certificate or network translation is needed. Python is
used only by the separate independent CI resource check. There is no new SDK
interface or runtime translation format.

## Stale inputs and explicit rebase

`english-ui.sha256` fingerprints the reviewed English UI resource bytes and
identities, excluding VERSIONINFO. The digest was verified identical for Debug
Win32/x64/ARM64 and Release x64:
`a4057a0206674129e46ab116590496e45fdf4fb2b8d95fdb2b411cfe006653ad`.
The archive's numeric module version is checked separately against English
fixed version information. This permits Debug/architecture metadata differences
without accepting an outdated UI or version.

Compilation rejects stale context, missing/duplicate/reordered identities,
unsupported resource/template types, bad Czech metadata, version mismatch,
invalid UTF-8/UTF-16/escapes, embedded NULs and changed placeholders. Named
placeholders may move in translated text; printf conversion order must remain
unchanged. It preserves intentional empty translations. Invalid inputs do not
replace the last good generated resource, and MSBuild fails instead of linking
that cached result as a successful build.

Explicit Rebase requires both the previous and current English resources. The
previous resource must match the old context/archive. It produces three **new**
files: archive, context and a review report. It does not overwrite source inputs.
Unchanged named identities retain their translation/state. Added/changed text
is reset to English with state 0, removed entries disappear, and changed source
geometry is used with a review notice. Anonymous labels are conservatively reset
when a changed control sequence makes their ordinal identity ambiguous. Native
template changes are identified for font/style/layout review. A version-only
rebase preserves UI translations. These outputs still need human translation
and layout review; rebase is not an automatic translation approval.

## Verification

| Check | Result |
| --- | --- |
| All original Czech PE resource payloads versus new SLT-built module | **51/51 byte-identical**, including VERSIONINFO |
| UI inventory | 12 dialogs, 38 string blocks; full text, geometry, styles, fonts, help IDs and IDs retained |
| Independent archive-to-built-resource check | All 565 UI rows match; four corruptions rejected |
| Compiler/rebase suite | **64 checks pass**, including stale/malformed input rejection and last-good-output preservation |
| Unicode, escapes and paths | Supplementary characters, Czech/CJK, quotes, tabs/newlines, backslashes, empty text and a path over 260 characters pass |
| Rebase | No-change archive is byte-identical; changed/added/removed strings, anonymous insertion, named-control layout/style change, old-context mismatch and version-only update pass |
| Ordinary build matrix | Debug Win32/x64/ARM64 and Release x64 build; 69 embedded/legacy resource checks per configuration pass |
| Five x64 suites, Debug and Release | Engine 2,216; operations 10,612; lifecycle 2,451; English UI 6,180; Czech UI 6,282 pass |
| Layout metrics | 96/120/144/192/240 DPI pass in compiled-resource suites |
| Fresh isolated source copy | Release x64 builds from empty outputs without Translator or old Czech UI sources; 69 resource checks pass |
| Package | 848 help checks and 46 packaged-file checks pass; EN/CS CHM/HTML and external SLGs retained |

The independent migration comparison reads both old and new PE resources as
data using the previously verified helper, rather than trusting the new
compiler's own decoder. The pre-migration Czech module was saved before source
replacement. No UI payload or version metadata changed in the final module.

Release x64 sizes remain **891,904 bytes SPL**, **49,152 English SLG** and
**50,176 Czech SLG**. An intermediate implementation used two linker resource
inputs, growing the Czech PE header by one 512-byte block. Merging into the RC
intermediate removes that overhead; the final production sizes are unchanged.
PE files/packages need not be byte-identical across builds because of ordinary
linker metadata. The generated resource file itself is deterministic, and an
unchanged standalone compile does not rewrite it.

The optional trusted local Translator bridge was retained and adjusted to avoid
injecting the production target into its disposable imported-resource projects.
Fresh-English import, re-export and the imported-module SPL/UI build were
checked again. This follow-up used quiet commands, not another live editor
session; the actual GUI edit remains the preceding dated report's evidence.

This task does not claim another live host/F1 or cross-monitor DPI campaign.
The byte-identical resource result complements the separately dated official
0.16/0.15.1 [loader acceptance](directory-sync-plugin-embedded-localization-041.md)
and [restart/fallback acceptance](directory-sync-plugin-localization-lifecycle-041.md).
An ARM64 build remains a compilation/resource check, not ARM64 execution.
Cloud CI/CodeQL conclusions belong to the pushed commit and are reported in the
task result; CodeQL remains configured for C/C++, not the build-time C# helper.

## Evidence and next step

Local ignored evidence is under `out\slt-compiler-041-20261129`: saved old module
and English resource, `acceptance.json`, Debug/Release test logs, final matrix
logs, `clean-checkout`, the development ZIP, and `translator-followup`. These
are machine-local evidence, not prerequisites for another clone.

The next release task is complete **0.4.1 clean installation and update from
0.4.0**, including EN/CS help, settings/profiles and the unchanged older-host
distribution path. Additional languages need separate approval and review.
The published 0.4.0 release remains unchanged; keep its ALPHA/data-loss/no-warranty
warnings and download links until a new publication is explicitly requested.
