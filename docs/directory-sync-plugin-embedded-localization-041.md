# Embedded EN/CS localization prototype — 0.4.1 ALPHA

Verified on **28 November 2026**, based on `613f5fccaf963c98534883e4f1be5c9994f0f8b5` plus the changes accompanying this report. This is an unreleased development prototype, not publication or replacement of 0.4.0 assets. ALPHA software still carries a risk of data loss and no warranty.

## Implementation and compatibility

The standalone resource build compiles the existing English `src/lang/lang.rc` into both the SPL and the legacy English SLG. The SPL receives the host's `OPEN_SAMANDARIN_EMBEDDED_ENGLISH` RCDATA marker, while the English resource build omits its language-module VERSIONINFO only in this embedded compilation. The plugin retains its own single VERSIONINFO.

`src/embedded_languages.rc` embeds the freshly built Czech SLG as neutral-language `LP_CZECH_DIRSYNC` RCDATA. Project references build the SLG before resource compilation; no post-link patcher, network tooling, private loader or host checkout is required. The existing `LoadLanguageModule` SDK call and host ownership of returned handles remain unchanged. Language choice remains controlled by the host.

This follows the published [0.16 language loader](https://github.com/KRtkovo-eu-AI/salamander/blob/5.0-samandarin-0.16/src/langpack.cpp). The [0.15.1 loader](https://github.com/KRtkovo-eu-AI/salamander/blob/5.0-samandarin-0.15.1/src/plugins1.cpp) still requires external SLGs. Consequently the universal development ZIP retains `lang/english.slg` and `lang/czech.slg`. Do not remove `lang/` from normal installations, replace the host's `langpack.dll`, or free host-managed language handles in the plugin.

All module versions, the Manager version, package validation/names and CI artifact name are now 0.4.1. English/Czech CHM snapshots were rebuilt after updating current installation/version guidance; the existing HTML fallback remains included. Public download links still point to 0.4.0.

The first prototype quoted the English marker identifier in RC source. Microsoft's resource compiler preserved the quotes in its name, which the loader would not recognize. Resource validation detected this before live acceptance; using the unquoted RC identifier fixes it. The automated check now requires the exact marker name and bytes, all English UI resources, the current Czech payload and one VERSIONINFO.

## Live Computer Use acceptance

Four independent portable installations used official upstream x64 ZIPs and private file-backed configurations under local ignored `out/embedded-l10n-041-20261128/`. The user approved running these downloaded hosts. The installed host and its configuration were preserved. No comparison or synchronization was started.

| Host | UI | Plugin external SLGs | Observed language path | Main F1 | Settings F1 |
| --- | --- | --- | --- | --- | --- |
| Official 0.16 | English | Absent | SPL English resources | English comparison | English settings |
| Official 0.16 | Czech | Absent | Host-extracted embedded payload | Czech comparison | Czech settings |
| Official 0.15.1 | English | Present | Plugin `lang/english.slg` loaded | English comparison | English settings |
| Official 0.15.1 | Czech | Present | Plugin `lang/czech.slg` loaded | Czech comparison | Czech settings |

All four preview/Preferences checks and **eight F1 topic checks passed**. HTML Help exposed the correct local `help/{english,czech}/dirsync.chm::/hh/dirsync/{comparison,settings}.htm` URI in each case. Czech captions included “Synchronizace adresářů”, “Nastavení” and “Zrušit”. All test previews and hosts closed normally; the user's installed `Pictures` host remained open. Module snapshots independently confirmed the legacy SLGs in 0.15.1 and the absence of external plugin language files in 0.16.

The 0.16 Czech host extracted temporary SLGs under the user's Temp directory. Two files remained after normal host exit: 301,056 bytes for the host language and 50,176 bytes for the plugin payload. The process had exited. This is observed host-loader cleanup behavior, not a plugin-created recovery copy; the prototype does not delete those files or patch the host. It does not invalidate the successful language/F1 checks, but should be kept distinct from claims of complete temporary-file cleanup.

An initial fixture encoded `REGEDIT4` configuration files as UTF-16; 0.16 rejected that fixture with a configuration-load error. Rewriting the private files as UTF-8 without BOM, matching the existing accepted seed, corrected the test setup. No plugin fix or installed-user configuration change was needed.

Official input ZIPs, checked against the GitHub release asset SHA-256 values:

| Input | SHA-256 |
| --- | --- |
| [0.16 x64](https://github.com/KRtkovo-eu-AI/salamander/releases/download/5.0-samandarin-0.16/5.0-samandarin-0.16_win_x64.zip) | `366a6675f2ee363f774968aa78fa37bea618b356549d8d2b19c7030f5e0dcc52` |
| [0.15.1 x64](https://github.com/KRtkovo-eu-AI/salamander/releases/download/5.0-samandarin-0.15.1/5.0-samandarin-0.15.1_win_x64.zip) | `e9d917f31abc1bae6a86f0e0f61eed973eaf041e57fa3ea5ae12e6cfa8e22627` |

Machine-local evidence includes `gui-evidence.json` with topic URIs/accessibility observations, `modules-*.json`, the four host configurations, original downloads, baseline modules and test/build logs. These ignored artifacts are not portable repository prerequisites.

## Automated checks

| Verification | Result |
| --- | --- |
| Plugin build: Debug Win32, Debug x64, Debug ARM64, Release x64 | PASS |
| `tools/test-localization.ps1` for each matrix build | 69 checks PASS per build |
| Engine suite, Debug and Release x64 | 2,216 assertions each |
| Copy/recovery/overwrite/delete suite, Debug and Release x64 | 10,612 assertions each |
| Lifecycle suite, Debug and Release x64 | 2,451 checks each |
| English UI suite, Debug and Release x64 | 6,180 checks each |
| Czech UI suite, Debug and Release x64 | 6,282 checks each |
| Help links/topics/source hashes/CHM validation | 848 checks PASS |

The new resource-only validator never executes mapped plugin code and also checks ARM64 PE resources. It compares English dialogs, strings, menus and accelerators byte-for-byte with the external English module, and the embedded Czech PE byte-for-byte with the current Czech SLG. It runs in the build matrix and before packaging. ARM64 is build/resource acceptance, not runtime acceptance.

Reproduce from the standalone root:

```powershell
./tools/build.ps1 -Configuration Release -Platform x64
./tools/test-localization.ps1 -Configuration Release -Platform x64
./tools/build.ps1 -Configuration Debug -Mode Tests
./tools/test.ps1 -Configuration Debug
./tools/build.ps1 -Configuration Release -Mode Tests
./tools/test.ps1 -Configuration Release
./tools/test-help.ps1
./tools/package.ps1 -OutputDirectory out/package-localization-new
```

## Measured size

| Release x64 module | Before prototype | 0.4.1 prototype | Difference |
| --- | ---: | ---: | ---: |
| `dirsync.spl` | 794,624 B | 891,904 B | +97,280 B (95 KiB; 12.24%) |
| `english.slg` | 49,152 B | 49,152 B | 0 B |
| `czech.slg` | 50,176 B | 50,176 B | 0 B |

The SPL remains below 1 MiB. Duplicating the legacy SLGs is deliberate compatibility overhead. Both help archives are separate: English 40,769 B and Czech 43,075 B.

The verified development package at `out/package-embedded-l10n-041-20261128-r2/dirsync-0.4.1-x64.zip` is **623,679 bytes**, SHA-256 `3543897ec6d1c8ddef0b8e13d7c0cd805211109b05d8d5aa570c25c1ebf5a15c`. Extraction verified all 46 payload hash entries (47 files including `files.json`), both legacy SLGs and both help languages; development `docs/` is excluded. The preceding local 0.4.0 help package was 599,470 bytes. The +24,209-byte archive difference includes documentation/help changes as well as resources and must not be described as pure embedding overhead. This package records its modified-tree development provenance; it is not a published release candidate.

## Remaining work and boundaries

**Subsequent follow-up:** [normal restart/unload and representative language fallbacks](directory-sync-plugin-localization-lifecycle-041.md) are now verified. The list below retains the scope boundary at the time of this original prototype report.

- No migration to editable `.slt` archives or single-source translated layouts yet. Prove the Translator round trip and a standalone maintenance workflow separately; ordinary builds must remain independent of a host checkout.
- Additional languages remain a decision, not automatically inherited host translations.
- Restart/unload and missing/invalid-translation fallback are focused follow-up checks. This campaign covers normal load, preview/settings F1 and normal close, not those cases.
- Full clean installation and update from 0.4.0 with profiles/settings retained remain acceptance before publishing 0.4.1. The public release is still 0.4.0.
- This change does not modify file operations, the pinned SDK, host APIs or security settings. No SMB tests, full filesystem fault campaign or release publication was performed.
