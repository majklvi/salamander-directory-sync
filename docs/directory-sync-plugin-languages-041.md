# 0.4.1 ALPHA: complete Samandarin 0.17 language set

Implemented **29 November 2026**, after source base
`3e87c4efdcb204d8e602d4f6ae6fb23ec9cef59d`. The user requested every language in
the current Samandarin 0.17 catalog and explicitly accepted the additional
languages as working AI/machine translations awaiting native-speaker review.
Published 0.4.0 assets and the SDK remain unchanged.

## Scope and provenance

The upstream `release/5.0-samandarin-0.17` branch was checked through GitHub at
[`0e9401c18bc17b7d24db069e93160b82d1fa36d2`](https://github.com/KRtkovo-eu-AI/salamander/tree/0e9401c18bc17b7d24db069e93160b82d1fa36d2/translations).
It contains **32 non-English language directories**, in addition to English.
Each `translations/<language>/salamand.slt` header was read independently for its
Windows LANGID. The plugin pins these identities in
[`localization/languages.json`](../localization/languages.json), including
Norwegian Bokmål (1044), Brazilian Portuguese (1046), Spanish (3082), and distinct
simplified/traditional Chinese (2052/1028). Directory names alone are not proof
of linguistic completeness or quality in either project.

The existing English layout/string source and Czech archive are unchanged.
All 31 new archives contain the complete 565-row UI structure, rather than
English copies renamed as additional languages. The initial drafts were
prepared from public English UI text with Google Translate; no API key, private
configuration, fixture paths or existing Czech text was sent. Request markers,
placeholders, paragraph separators and technical tokens were protected and
validated before import. Four empty draft results were rejected and corrected.
The helper/network caches are ignored local preparation evidence, not a normal
build dependency or a promise of a stable public translation-service API.

AI review corrected ambiguous context-free terms, including Resume translated
as a CV, State translated as a country, Save current translated as electric
current, and Masks translated as face masks. The explicit terminology overrides
remain in `localization/draft-overrides.json`. This is targeted review, **not a
native-speaker review of 31 complete interfaces**. All new modules/catalog
entries and the package `LANGUAGES.md` retain the machine-draft warning.

See the complete language list and maintenance instructions in
[`localization/README.md`](../localization/README.md). Translator state 1 means
translated in the archive workflow; it does not supersede the catalog's draft
status or imply native review. Technical identifiers and units may retain
their original spelling. There is no network translation at runtime/build time.

## Build and runtime integration

- The existing standalone SLT converter now reads the archive LANGID and rebases
  it without resetting it to Czech. Author/web metadata remain guarded; reviewed
  Czech metadata checks and the original 64 compiler/rebase cases still pass.
- `build-support/translations.targets` runs after the reviewed English/Czech
  projects. `tools/localization/build-languages.ps1` builds the other 31
  resource-only SLGs from the architecture-matched English PE seed. The
  converter replaces its resource set, creates proper module identity and
  VarFileInfo language metadata, and preserves the fixed `040904b0` string block
  queried by the unchanged host/SDK. No host-tree/Translator/Python dependency is
  introduced into normal builds. Unchanged outputs are not rewritten.
- All 32 translated SLGs are embedded as `LP_<LANGUAGE>_DIRSYNC`; all 33 external
  modules are retained for legacy hosts. Catalog, declarations, PE architecture,
  versions, identities, complete UI inventories and embedded bytes are checked.
- New native dialog layouts expand only required horizontal grid intervals,
  preserving alignment, small gaps, vertical spacing and square icon buttons.
  Default font linking supports additional scripts with `MS Shell Dlg` 8.
  Existing EN/CS layouts/resources remain byte-identical.
- Arabic/Hebrew use RTL reading for dialog captions and text/button controls;
  physical panes, arrows, column order and path editors are not mirrored. This
  avoids confusing display direction with actual synchronization direction.
- `IDS_HELP_LANGUAGE` remains `czech` for Czech and is `english` for every new
  language. The existing EN/CS CHM/HTML trees are reused; no placeholder copies
  of English help are shipped under 31 new directory names.

No comparison, staging, verification, recovery, synchronization, profile or
error-policy semantics changed. The SDK stays pinned to 0.16. This does not
assert a runtime test on an actual 0.17 host or ARM64 execution.

## Verification

| Check | Result |
| --- | --- |
| All five x64 suites, Debug and Release | Engine 2216; operations 10612; lifecycle 2451; EN UI 6180; CS UI 6282; passed |
| Existing compiler/rebase suite | 64 checks per configuration; passed |
| New module regression cases | 17 checks: identities, LANGIDs, metadata mismatch rejection, last-good preservation, deterministic output, RTL boundaries; passed |
| Debug Win32/x64/ARM64 + Release x64 build matrix | Passed; ARM64 compile/resource-only |
| Embedded/legacy resource checks | 1954 per configuration; all 33 modules/payloads passed |
| Independent compiled-PE/archive comparison | 38016 checks; all 18080 translated UI rows, tokens, mnemonics, help and metadata passed |
| Additional-language caption metrics | 14508 measurements at 96/144/192 DPI; no reported overflow after adjustment |
| Help/package validation | 848 help checks; 78 payload hashes plus `files.json`, 79 files total |
| Reviewed EN/CS module hashes | Byte-identical to the preceding accepted 0.4.1 package |

The independent Python checks are optional maintenance/CI checks, not ordinary
build prerequisites. CI now includes all-language archive verification and the
caption audit. Font measurements cover static captions plus selected dynamic
states; they do not prove every runtime string, accelerator collision, font
installation or live window layout in every language. Native review remains
needed, especially for bidi presentation and specialized recovery/error terms.

### Live GUI boundary

The interrupted campaign below was followed by successful representative
German/Japanese/Arabic acceptance on 29 November 2026. See the separate
[GUI follow-up](directory-sync-plugin-languages-gui-041.md) for corrections,
English contextual F1 and the remaining distribution/native-review limits.
The original observations below remain historical evidence.

Two private official-host configurations were prepared under ignored
`out/multilang-041-20261129/gui-{016,0151}`. The 0.16 test copy has no external
plugin SLGs, to test the embedded path; the 0.15.1 copy retains them. The new
0.16 configuration initially showed English, then its normal initialized
restart selected German. This observes the host language only.

Representative plugin acceptance was **not completed**. Computer Use twice
returned `unknown screenshotId screenshot-0`, then
`Computer Use helper already has an active request`. Later screenshots showed
an unrelated Everything-plugin window although the requested accessibility
window remained the isolated host. This is helper/cache contention evidence,
not a Directory Synchronization rendering failure. No input was sent to the
unrelated window. GUI input was paused and the user was asked whether another
chat was using Computer Use. The initialized German test host may remain open;
preserve the user's installed host and other development windows.

Finish focused German, CJK and RTL loading, comparison and English F1 fallback,
plus a legacy external-SLG case when isolated control is available. Do not claim
live GUI acceptance of all 33 languages or reuse the earlier smaller EN/CS
package's complete distribution campaign for the expanded payload. No GUI
synchronization/deletion was started by this language task.

## Size, package and remaining work

Release x64 SPL is **2,485,760 bytes**, compared with 891,904 before the
additional languages: **+1,593,856 bytes**, approximately 1.52 MiB of translated
resource/PE payloads. The new converter code is build-time only. Reviewed English
and Czech SLGs remain 49,152 and 50,176 bytes. The increase is the explicit cost
of a self-contained 33-language SPL plus legacy-compatible distribution, not
growth of the file-operation backend. The ZIP compresses repeated resource data.

The local `out/multilang-041-20261129/package` archive is an intermediate
candidate. A refreshed candidate with current user documentation is kept under
`out/releases/0.4.1-20261129-multilingual-final`; use its adjacent checksum/provenance.
Nothing is published automatically. User-facing ALPHA/data-loss/no-warranty
warnings remain. This change does not extend SMB testing, modify the SDK or
perform another destructive-filesystem fault campaign.
