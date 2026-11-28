# English HTML Help and dialog context verification

Started on **28 November 2026**, at `d43d276` (0.4.0 ALPHA plus unreleased HTML
Help). This follow-up is local NTFS x64 only, with the pinned SDK unchanged.

## Environment

Computer Use operated the private custom Samandarin 0.16 developer host at
`out/help-context-en-20261128/host`. Its file-backed configuration explicitly
selects English, starts without profiles, keeps originals OFF and uses a 4 KiB/s
test copy limit. A draft Preferences recovery path was inspected without
accepting it initially. After desktop access was restored, recovery was enabled
only in this private configuration for the small saved-original test below.
The installed user host and configuration were not changed.

Both fixture roots and the empty recovery directory are under that campaign's
directory. The left root contains only a synthetic 16 MiB `0-progress.bin` and
`1-locked.txt`; the right root started empty. No copy, overwrite or deletion was
started before the desktop access interruption below.

Machine-local accessibility evidence is saved in
`out/help-context-en-20261128/gui-evidence.json`. Acceptance uses the **current
document URI** in the help viewer, not a matching link elsewhere in the page.
An early test-helper match against any page link was too broad; the helper was
corrected to inspect the first `pane mk:@MSITStore:...` document URI. The raw
evidence retains the actual addresses for independent inspection.

## Accepted live checks before the interruption

| Case | Observed result |
| --- | --- |
| English preview, F1 | Plugin-local `help/english/dirsync.chm::/hh/dirsync/comparison.htm`; English title, breadcrumbs and topic text |
| Contents → Introduction | `index.htm`, English introductory text and full ALPHA/data-loss/no-warranty warning |
| Native keyword Index | English keyword list displayed, including recovery, profiles and relative metadata |
| Full-text Search, `profiles` | Six readable English result titles, including Synchronization profiles; no garbled punctuation |
| Preferences, F1 | `hh/dirsync/settings.htm` |
| Focused Recovery folder field, F1 | `hh/dirsync/recovery.htm` |

## Automation interruption (historical)

Stored originals opens as an owned modal child of Preferences. Computer Use's
window inventory exposes the disabled owner rather than a separate target for
this child. Its accessibility tree and screenshot show the child correctly, but
F1 sent to that owner opens `settings.htm`. Clicking the child's sessions list
before sending F1 through the same owner did not resolve this targeting issue.
These two attempts are **not accepted** as verification of Stored originals F1,
and do not establish that a user's physical F1 behaves incorrectly.

A subsequent input attempt reported `GetCursorPos failed: Access is denied
(0x80070005)`. A read-only recheck returned black screenshots although the cached
accessibility tree remained readable. Further app input was stopped and the
operator was asked to prepare/unlock the desktop. The on-screen keyboard was
also inspected as an input fallback, but its elevated/UIAccess process did not
expose usable keys. It was not used to send commands to the plugin.

Pending at that interruption (completed below): Stored originals and its session/item details,
profile management/name/unsaved dialogs, compact synchronization confirmation
and Details, result summaries, active transfer progress, speed-limit Help/F1,
and an operation-error question. For operation dialogs use only this isolated
fixture, new targets and cancellation; destructive scenarios are unnecessary.

## Source finding and correction

Review of `InformationDialog` found a separate product issue: all instances of
the shared table dialog opened Results help, including Synchronization details
and stored-original session/item details. This is a source finding; those
specific live dialogs had not yet been reached when desktop access failed.

The shared dialog now chooses its topic from its existing semantic title ID:

- Synchronization details/results and copy/overwrite/delete confirmations and
  results → Synchronization.
- Save-original confirmations/results and stored session/item details → Recovery.
- Proposal summaries and immediate selected-item removal → Results, which
  documents that separate Recycle Bin/Shift command.

Five additional assertions in each EN/CS UI/resource suite check these distinct
routes, including both recovery detail kinds. No captions, operations, SDK or
compiled help content are changed by the correction.

This report deliberately distinguishes live acceptance, source review and
automated checks. The remaining GUI cases were pending at the interruption;
their later acceptance is recorded separately below, not inferred from the
original help report or CI.

## Automated verification of the correction

All five x64 suites pass in both Debug and Release after the correction:
2,216 engine assertions, 10,612 operation assertions, 2,451 lifecycle checks,
6,180 English and 6,282 Czech resource/layout checks per configuration.
The plugin and both language modules also compile in Debug Win32/x64/ARM64 and
Release x64. ARM64/Win32 compilation is not a runtime test.

`tools/test-help.ps1` still passes all 848 checks; topic sources/CHM snapshots
are unchanged. Packaging/extraction checks pass for all 46 manifest entries
plus `files.json`. The corrected development package is at
`out/package-help-context-en-20261128/dirsync-0.4.0-x64.zip`, SHA-256
`d617a49678dccd22c061932b8d9c134e8e749a28c63877a74376a8fc8d7bc442`.
Documentation checks pass for 77 local targets; the tracked diff has no
whitespace errors or SDK changes.

At the initial interruption, the private GUI host was loaded from the original
`d43d276` build; it had not
been replaced with the corrected binary while desktop interaction is blocked.
No synchronization was started, and both fixture targets remain untouched.
The private host/owned dialogs were left in place rather than terminated outside
Computer Use. These follow-up changes are local and uncommitted; no new cloud CI
or release is claimed.

## Resumed GUI acceptance on the corrected build

Completed on **28 November 2026** after the user restored desktop access.
Computer Use closed only the private browser/Preferences/preview and host through
their normal UI, then the SPL was replaced while that host was stopped. The
private executable was launched from its explicit path through Explorer and its
own registered plugin was opened. The installed user's host remained open.

The private SPL and `out/bin/Release_x64/dirsync/dirsync.spl` have identical
SHA-256 `cd28f17d9ff723ab67cc656229760dd572296d57ef57197ed510f886e16f1ab0`
(794,624 bytes). This is the corrected build, distinct from the initial module
`14ad6c4f6753cfd9187f326bffb1e0adb5d3421b8e5d6fc8a5bd707ea8a01cf8`.
Authored HTML and compiled help content were unchanged. These resumed live
dialog checks used the host's dark appearance; they are not a light/DPI campaign.

All **18** additional F1 cases opened the expected **current document URI** in
the plugin-local English CHM:

| Active UI / focus | Topic opened |
| --- | --- |
| Compared-file list | Results |
| Compact Synchronize confirmation | Synchronization |
| Synchronization details | Synchronization |
| Manage profiles | Profiles |
| Save profile as | Profiles |
| Unsaved profile changes | Profiles |
| Confirm saving originals | Recovery |
| Completed saving-originals result | Recovery |
| Stored originals browser | Recovery |
| Stored session details | Recovery |
| Stored item details | Recovery |
| Confirm copies to new targets | Synchronization |
| Progress during an active limited-speed copy | Progress |
| Set Speed Limit | Progress |
| New-item copy result after Stop | Synchronization |
| File operation error, sharing violation 32 | Operation errors |
| Discard manual changes | Results |
| Plan summary | Results |

The synchronization and recovery table cases directly verify the corrected
routing on the rebuilt SPL. The Plan summary case also confirms that the default
Results route is retained. Copy/overwrite/delete result variants share the same
table implementation; this help campaign did not execute overwrites or deletions
merely to open every variant. Standard Windows file pickers are not plugin-owned
help dialogs; their F1 behavior is not covered by this matrix.

### Owned-dialog targeting and test boundaries

The earlier disabled-Preferences-owner attempts remain rejected evidence.
After resuming, observations and F1 for nested dialogs used the returned main
preview window as their root; the active dialog in its owned-window tree received
F1 correctly. The modeless Progress window was selected separately from the
returned inventory. No fake window identifiers, raw UI Automation helpers,
security changes or plugin window-style changes were needed.

The synthetic right `1-locked.txt` was prepared as a 29-byte older counterpart.
With recovery enabled **only in the private configuration**, Save visible
originals made one independent verified copy and complete manifest outside both
trees. Session and item detail checks used this actual record. Its saved copy and
unchanged right original both hash to
`1702245ac78581c3218750b9aa8c45403e5ac485bd41b428f79a60f7b11c379b`.
No overwrite or deletion was performed.

Only the 16 MiB synthetic `0-progress.bin` was eligible for the separate new-item
copy. At 4 KiB/s, F1 opened help without stopping the active transfer. Opening the
speed dialog paused the transfer; cancelling that dialog resumed it without
changing the limit. Direct Stop ended the copy and produced its normal result.
The second attempt used an exclusive read handle on that same source to produce
the ordinary sharing-violation question. F1 opened Operation errors; Cancel ended
the command, and the test handle was released. This was a help check, not another
Retry/Skip/Skip all campaign. Disk inspection found no published `0-progress.bin`
and no staging residue; the 29-byte counterpart and recovery copy remained.

A temporary Unicode profile was created in the private configuration to reach
the unsaved-changes question. Its Cancel preserved the preview. A temporary
manual Skip was restored to its default after the discard-question check. No
user profiles or host settings were modified. Finally, all campaign help and
plugin windows and the private host were closed through their normal UI. The
installed `Pictures` host (window ID 922306) remained open.

Machine-local evidence is in `out/help-context-en-20261128/`:
`gui-resumed-evidence.json` stores all 18 exact topics and accessibility trees;
`verification-resumed.json` records module/copy hashes and final target state.
The earlier `gui-evidence.json` is retained. No further product defect was found
in this resumed campaign; the already-tested source correction was unchanged.

The English viewing/Contents/Index/search checks above, earlier Czech acceptance
and this dialog matrix complete the requested help GUI follow-up. The documented
Czech full-text indexing limitation remains; this is not a claim that every
context has been exercised in both languages or at every DPI. The correction and
follow-up documentation are included in this change. Published 0.4.0 assets and
their CI evidence are unchanged; SMB and SDK changes remain excluded.

Final documentation validation checked 79 existing local link targets and
`git diff --check` passed. Help validation again passed all 848 checks. The five
x64 suites in both Debug and Release retain their successful results listed
above; only documentation changed during this resumed step. The three unrelated
pre-existing untracked reports retain their original hashes.
