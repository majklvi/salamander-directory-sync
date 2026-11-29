# 0.4.1 ALPHA: clean installation and update acceptance

Verified **29 November 2026**, on Windows x64 and local NTFS. The candidate uses
source base `942c1c5cdb136b2a554c98ab5edcdccda50fdb48` (the production SLT
compiler checkpoint), with the updated user guides. This is development
acceptance, **not publication**: public 0.4.0 assets remain unchanged.

> [!CAUTION]
> **ALPHA SOFTWARE — RISK OF DATA LOSS. NO WARRANTY.** Test disposable copies
> with an independent, verified backup. Passing installation/localization checks
> does not guarantee safe synchronization or provide automatic rollback.

## Distribution and isolation

Four private portable installations use the official x64 Samandarin **0.16**
and **0.15.1** distributions, with separate `configstorage.ini` / UTF-8
`config.reg` files. Neither plugin registration nor plugin preferences were
preseeded for clean installation. The complete plugin payload was copied to
`host/plugins/dirsync`; the hosts discovered its installation metadata without
compilation or a second registration. No installed user host/configuration was
changed. All six pre-existing user/development host windows remained open;
the four test hosts and their help windows ended normally.

The older package is the published
[0.4.0 x64 ZIP](https://github.com/majklvi/salamander-directory-sync/releases/download/v0.4.0/dirsync-0.4.0-x64.zip),
SHA-256 `344468a1275bbc5e8ed7317f418921cfc6a97a567cfc0b5edac6dc70172f719d`,
matching the [published release evidence](../HANDOFF.md#release-and-acceptance-evidence).
Actual 0.4.0 modules loaded the synthetic upgrade configuration in Preferences,
saved it with OK and exited before baseline snapshots and replacement. This is
an update from the published binary, not a configuration saved by 0.4.1 and
labelled as old.

`tools/build.ps1` built Release x64; `tools/package.ps1` verified x64/version
metadata, 848 help checks, 69 localization checks and the extracted inventory.
The package contains **47 files**: 46 hashed payload entries plus `files.json`.
Both CHM/HTML languages, both legacy SLGs, four EN/CS guides, licenses and NOTICE
are included. No SDK, compiler, PDB or development `docs/` tree is required.

| GUI-tested module | Bytes | SHA-256 |
| --- | ---: | --- |
| `dirsync.spl` | 891904 | `0a7a6d0a63d325d0064faae7ebe8dde02a61579eae14c4ba3071992efd8ca0be` |
| `lang/english.slg` | 49152 | `3d5252403aa4db9545dc4460b9453349f61184fd0fff60e42b601a4c86bd84c3` |
| `lang/czech.slg` | 50176 | `df3db493189b164ae297e5517b3a43321af3521e09a74ffe49407a0c09746e9d` |

The GUI-test ZIP at
`out/distribution-041-20261129/package/dirsync-0.4.1-x64.zip` has SHA-256
`3e50cc6fcf225b40cc1e5caa25add99cac62a8bc34473be7f5ca95b0452c0ade`.
It predates the final report/guide revisions and is retained as evidence.
After committing documentation, a refreshed candidate is generated in
`out/releases/0.4.1-20261129-acceptance/`; its adjacent `package-sha256.txt`
identifies that ZIP. The three modules must retain the hashes above. Its
documentation links are pinned to the recorded source commit. Unrelated
pre-existing untracked analysis reports cause conservative modified-tree
provenance; they are not package inputs and are not included in this change.

## Live GUI matrix

All application interaction used Computer Use. No synchronization or deletion
was started. Each fixture has an equal pair, a left-only file, a right-only
file and a pre-existing recovery marker outside the compared roots.

| Host | Installation | English | Czech | Restart/settings/profiles |
| --- | --- | --- | --- | --- |
| Official 0.16 x64 | Clean 0.4.1 | Loaded; Settings + Results F1 | Loaded; Settings + Comparison F1 | Passed |
| Official 0.16 x64 | Published 0.4.0 → 0.4.1 | Second restart; Settings + Comparison F1 | First update; Settings + Results F1 | Passed |
| Official 0.15.1 x64 | Clean 0.4.1 | Loaded; Settings + Results F1 | Loaded; Settings + Comparison F1 | Passed |
| Official 0.15.1 x64 | Published 0.4.0 → 0.4.1 | Second restart; Settings + Comparison F1 | First update; Settings + Results F1 | Passed |

These are **16 distinct contextual F1 cases**. The actual HTML Help windows
exposed the installed `help/english` or `help/czech` CHM and exact
`settings.htm`, `comparison.htm` or `results.htm` topic. This validates the
packaged help, not a browser opened directly to source HTML. Both HTML fallback
trees additionally passed package checks; fallback launching and every other
dialog's F1 mapping retain their [separate earlier evidence](directory-sync-plugin-html-help-gui.md).

The universal package retains external SLGs in this campaign. Embedded-only
0.16 loading and fallback/unload cases are covered by the earlier
[runtime prototype](directory-sync-plugin-embedded-localization-041.md) and
[lifecycle follow-up](directory-sync-plugin-localization-lifecycle-041.md),
not inferred from this full-package test.

### Clean configurations

- Plugins Manager showed one registered **0.4.1** plugin, its short localized
  description, Michal Várady attribution and repository URL.
- Default Preferences had recovery OFF, an empty disabled recovery path,
  interactive errors, row coloring/relative display OFF and optional columns ON.
- Enabled Color row text and Stop at first error through the GUI. Compare
  returned three visible rows with zero hidden/blocked rows.
- Created and selected **Čistá 0.4.1 – 漢字** through Manage profiles → Save as.
  Closed normally, changed only the stopped private host's language, restarted.
- Czech UI retained the selected profile, complete roots, mask `*.*`, Subfolders
  and all five filters. No comparison or operation started automatically.
  Compare again returned the same three rows; the two changed preferences
  remained ON and recovery remained OFF/empty.

Independent parsing found all **17 plugin name/value pairs identical** across
the English/Czech restart, including the complete profile blob and shared
directory history, on each host.

### Existing configurations

The actual published 0.4.0 saved 17 non-default values: recovery ON and Unicode
path, Stop at first error ON, 64 KiB/s current and 128 KiB/s last positive limit,
action labels, row coloring, relative sizes/times, side names, column visibility,
sorting, both complete seven-entry color palettes, two profiles and history.

| Profile | Mask | Comparison | Filters |
| --- | --- | --- | --- |
| `Pilot A – žluťoučký 漢字 😀` | `*.*` | Subfolders | All five ON |
| `Pilot B – přejmenováno & 漢字` | `*.txt;*.md` | Subfolders + By content | Rightward OFF; other four ON |

B (ID 2) remained selected after replacement and both language starts. The
profile menu and management details showed both profiles, their independent
options and complete Unicode values. Inspecting A and cancelling retained B.
The first Czech Compare returned three rows, **two visible and one hidden**,
consistent with B's disabled rightward filter. Opening the preview on the next
English restart restored B without starting another scan.

All **16 settings other than history remain byte-for-byte identical** to the
0.4.0 baseline after both starts, including the entire ProfilesV1 blob. The
history retains both complete paths and updates only their expected recency:
the synthetic baseline was `[right, left]`, and a new completed Compare
remembers right then left at the front, producing `[left, right]`. This is
existing `RememberComparedDirectories` behavior, not migration loss. Across the
next restart without another Compare, **all 17 values are exactly identical**.
The initial overstrict local assertion expecting unchanged MRU ordering was
corrected to check this documented behavior; no production fix was warranted.

| Host | Two-profile blob SHA-256 (unchanged from 0.4.0) |
| --- | --- |
| 0.16 | `dedb14669bf852525b4ff2737fb03d72a4cca03858fb40e7ead0002311da6979` |
| 0.15.1 | `a4f59ea63884f58425bbab6701e752fea9151559f7667c2eacc35056fe62e29c` |

Different hashes reflect different fixture root paths. Neither recovery data
nor host configuration was removed/re-added. Registration remained a single
entry, with version 0.4.1 after loading and subsequent restart. Before the first
load, the host may show cached 0.4.0 metadata or the preceding language's name;
loading updates it normally.

## Findings, independent verification and limits

No plugin code fix was needed. On the first start of both minimal 0.15.1 host
configurations, panels were blank before plugin work; normal exit/restart
initialized them, as in earlier host evidence. This also occurred with the
published 0.4.0 plugin. The private 0.16 configurations did not need this step.
Computer Use occasionally lacked owned-dialog element/geometry metadata;
fresh screenshot coordinates relative to the observed owner worked. Neither
tool limitation is reported as a plugin regression.

The outside-Git `verify.py` passed **382 checks** covering package identity,
exact installed inventories/hashes in all four cases, live F1 evidence,
registration, all stored settings, independent profile decoding/selection,
history semantics and unchanged fixture/recovery contents. Equal-pair timestamps
also remain identical. Evidence lives under
`C:\DirSyncSalam\out\distribution-041-20261129`: `cases.json`, `gui-evidence.json`,
`verification.json`, baseline/restart `.reg` and decoded `.json` snapshots,
build/package logs and retained archives. These local outputs are not supplied
by a fresh Git clone.

The same executable sources passed all five x64 suites in Debug and Release,
compiler/rebase tests, the Debug Win32/x64/ARM64 + Release x64 build matrix and
cloud C++ CodeQL at the preceding production compiler checkpoint. This task
only changes documentation; current-commit CI is inspected after push. ARM64
remains compile-only. Do not infer SMB, another account, registry-backed host
storage, light-mode/DPI coverage, operation faults or active-transfer shutdown
from this focused acceptance campaign.

The four current guides now explain complete-package updates from 0.4.0 and
retained settings without a migration/import step. The next release step is a
separate publication decision and final source-pinned package/checksum. Extra
languages remain separately scoped. No SDK/host API changes, SMB tests or
release publication occurred.
