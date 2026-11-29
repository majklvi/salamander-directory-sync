# Multilingual 0.4.1 ALPHA: installation and update acceptance

Verified **29 November 2026**, source `f28643255c2cc08afd3d759842f599bbfa240706`,
Windows x64, local NTFS. This completes distribution acceptance of the expanded
33-language payload, superseding the smaller package's distribution scope,
not its dated evidence. No release was published.

> [!CAUTION]
> **ALPHA SOFTWARE — RISK OF DATA LOSS. NO WARRANTY.** Use disposable copies
> and an independent, verified backup. Installation checks do not guarantee
> safe synchronization or provide automatic rollback.

## Hosts and isolation

Six new portable installations under
`out/distribution-multilang-041-20261129/{clean,upgrade}-{017,016,0151}`
use separate file-based configurations. Host files were copied without another
project's plugins or configuration. Existing installed/development windows were
left open. All test hosts and test help windows ended normally.

There is **no public 0.17 release** at the verification date: GitHub's latest
published host is 0.16. The 0.17 case uses the already present development x64
executable also used in another project's PR-890 acceptance. Its exact binary
identity below, rather than an inferred source revision, defines this result.
It is not acceptance of a future official 0.17 release. Official 0.16/0.15.1
files come from the previously checksum-verified release archives.

| Host executable | SHA-256 |
| --- | --- |
| 0.17 development | `962e9791e8f75b089f5c65d75feb75428f20e4e54b0ad324bdcdb1e131f94403` |
| Official 0.16 | `edb9ddfc172571536b4da2fe5577f188885f4cb8e5892cb645552669a68ab6c7` |
| Official 0.15.1 | `bf760e7f8f57b002de969b10b1de95dd7e18543431ca4b44b6c1b1fd81f36bc5` |

The first 0.17 clean fixture mistakenly seeded the older configuration-root
name. The host initialized a fresh current root and showed C:\ panels; plugin
defaults and registration were still genuinely clean. The update fixture was
corrected before starting 0.4.0. Subsequent plugin profiles contain the proper
isolated comparison roots. This was fixture preparation, not a plugin bug.

## Tested package

`tools/package.ps1` produced and independently extracted
`out/distribution-multilang-041-20261129/package/dirsync-0.4.1-x64.zip`.
ZIP: **1,380,514 bytes**, SHA-256
`4a0bcd3c9110e45f764882b6a78e538e42399afc3fefb49cbf944b9c7ecf9295`.
It contains 78 hashed payload files plus `files.json`: the SPL, all 33 external
SLGs, both CHM/HTML help trees, four guides, language-quality notice and licenses.
The SPL also embeds all 32 non-English translations. The installed inventories
and every payload hash match in all six cases. No compiler, SDK or development
`docs/` tree is required. Packaging passed 848 help and 1,954 resource checks.

The tested SPL SHA-256 is
`b4b7a60d18a3ceca88fc299a41fcb8df3951323a641f1ed9071dbae604337d87`.
The complete package retains external SLGs throughout this campaign, including
on modern hosts; it does not independently isolate embedded-only selection.
That path has [separate representative live evidence](directory-sync-plugin-languages-gui-041.md).

## Live matrix and F1

All GUI interaction used Computer Use. Nothing was synchronized or deleted.
The actual HTML Help window, installed CHM path and topic were inspected;
opening HTML sources directly was not substituted for F1.

| Host | Installation | English F1 | Czech F1 | Registration / persistence |
| --- | --- | --- | --- | --- |
| 0.17 development | Clean | Settings | Results | Passed |
| 0.17 development | Published 0.4.0 → current | Settings, second restart | Results | Passed |
| Official 0.16 | Clean | Settings | Settings | Passed |
| Official 0.16 | Published 0.4.0 → current | Settings, second restart | Settings | Passed |
| Official 0.15.1 | Clean | Settings | Settings | Passed |
| Official 0.15.1 | Published 0.4.0 → current | Settings, second restart | Results | Passed |

These are **12 distinct case/language F1 observations**, with English
`help/english/dirsync.chm` and Czech `help/czech/dirsync.chm`, topics
`settings.htm` / `results.htm`. EN/CS labels loaded correctly. Manager entries
retain one registration across restart. Cached language/version metadata can
precede loading; loading refreshes it to localized 0.4.1 normally.

### Clean installations

Initial files had neither plugin registration nor plugin settings. Discovery
registered one loaded 0.4.1. Preferences showed recovery OFF and an empty disabled
recovery path; the first saved profile collection was empty. On 0.17, Color row
text was enabled through the GUI and survived restart. Other clean preferences
remained at defaults.

After that first clean/default check and normal exit, **two synthetic profiles
were added to the stopped private configuration** to isolate persistence from
profile-creation UI. They were not preinstalled defaults or claimed as GUI-created.
The Czech restart loaded and re-saved their complete blobs without changes.
Both Unicode names, roots, independent masks/options/filters and selected B
remain exact. The clean 0.17 preview visibly restored B; other clean cases
loaded through Preferences and were independently decoded after saving.

### Updates from the published binary

The actual published 0.4.0 ZIP has SHA-256
`344468a1275bbc5e8ed7317f418921cfc6a97a567cfc0b5edac6dc70172f719d`.
On each host, its real modules loaded the synthetic configuration, displayed
Preferences, saved with OK and exited. Baseline snapshots therefore come from
0.4.0, not 0.4.1 labelled as old. Only then was the stopped plugin directory moved
aside and replaced by the entire current payload. Configuration and recovery
marker were retained, without removing/re-adding registration or importing profiles.

All 17 settings survive: recovery ON/Unicode path, error policy, 64 KiB/s limit
and 128 KiB/s last positive limit, labels/row colors, relative sizes/times,
side headings, columns/sort, both seven-color palettes, history and two profiles.
The entire profile blob, selected B, Unicode names and options remain identical.
Actual 0.17 and 0.15.1 previews restored B and compared three rows, two visible
and one hidden, matching its disabled rightward filter. Clean 0.17 did likewise.
All equal/one-sided data and recovery markers remain unchanged.

Only directory-history recency changes where Compare ran: the complete roots
are remembered in the expected order. All other 16 settings are byte-identical.
Cases without Compare preserve all 17; each update's second English restart
preserves **all 17 values exactly** relative to its preceding Czech exit.

## Verification and limits

The local independent verifier passed **710 checks**: ZIP identity, 79-file
inventories and hashes, 12 actual F1 targets, unseeded initial registration,
default recovery/empty profiles, exact persisted values and independently decoded
profiles, single final registration and unchanged fixture data/timestamps.
Evidence, scripts and baseline/restart files remain under the ignored campaign
directory: `prepare.py`, `verify.py`, `cases.json`, `gui-evidence.json` (105
observations), `verification.json` and per-case `.reg` snapshots.

No plugin fix was needed. The older host's initial blank panels initialized
after a normal restart, also with 0.4.0. The launcher required an explicit
`process:` path; plain-path launch did not produce a test window. Some owned
dialogs lacked automation geometry, so observed screenshots and keyboard input
were used. These are host/tool boundaries, not plugin regressions.

This is EN/CS installation/update acceptance of the full 33-language package,
not live review of every translation, every dialog, registry-backed storage,
another account, DPI/light-mode coverage or file-operation fault testing.
The 31 new translations remain machine drafts awaiting native-speaker review.
No SDK/host API changes, SMB tests or publication occurred. The same code and
resources passed the full matrix, five x64 Debug/Release suites and cloud
CodeQL at `f286432`; this documentation commit's own CI is checked after push.
Publication still requires a separate request and a final source-pinned package.
