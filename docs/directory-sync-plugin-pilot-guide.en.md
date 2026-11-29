# Directory Synchronization — pilot testing

> [!CAUTION]
> **ALPHA SOFTWARE — RISK OF DATA LOSS. NOT FOR PRODUCTION USE.**
> Use entirely at your own risk. The authors and contributors provide **NO WARRANTY** and accept **NO RESPONSIBILITY OR LIABILITY FOR ANY LOSS OR CORRUPTION OF DATA**. Test only on disposable copies with a separate, verified backup. Keep originals does not provide automatic rollback or eliminate the risk of data loss.

**0.4.1 ALPHA:** all 33 interface languages from the Samandarin 0.17 catalog are available. English/Czech are reviewed; the other 31 are working machine translations awaiting native-speaker review, identified in `LANGUAGES.md` and module metadata. All translations are embedded for modern hosts and retained as external SLGs for older hosts. Czech UI uses Czech help; other languages use English help. Keep the complete plugin directory when updating. [Download the compiled x64 release](https://github.com/majklvi/salamander-directory-sync/releases/download/v0.4.1/dirsync-0.4.1-x64.zip).

**Current package acceptance:** the complete 33-language package passed clean installation and update from published 0.4.0 on official 0.16/0.15.1 and a 0.17 development build, including 12 EN/CS F1 cases and retained settings/profiles. See [coverage and host identities](directory-sync-plugin-distribution-multilingual-041.md). Version 0.17 is not yet a public host release.

**Offline help:** press F1 in the plugin, or open [HTML Help](../help/english/index.htm). Keep the complete `help/` directory when installing or updating. Help is included in release 0.4.1 and later packages.

[Česky](directory-sync-plugin-pilot-guide.md) · [Full user guide](directory-sync-plugin.en.md)

**0.4.1 ALPHA** for Samandarin x64 retains the file-operation behavior released in 0.4.0 on 22 October 2026. The unsigned package contains the compiled plugin; installation requires no compilation. This pilot is for **copies of local NTFS data**; SMB/network-drive tests and SDK changes are outside scope. Clean installation and update from 0.4.0 passed on official 0.15.1/0.16 and an identified 0.17 development build, including EN/CS F1 and retained settings/profiles; see [distribution acceptance](directory-sync-plugin-distribution-multilingual-041.md).

**Updating from 0.4.0:** close hosts using the plugin and replace the complete plugin directory, including `help/` and `lang/`. Keep the host configuration and recovery data. Existing profiles, selected profile, appearance, error policy, speed limit and history remain; no migration or profile import is required. New configurations have Keep originals OFF until recovery is configured; an existing saved ON choice is retained. When updating older releases, 0.4.0 introduced interactive errors by default; **Settings → Stop at first error** selects immediate stopping.

Available since 0.3.0 ALPHA: **Settings → Stored originals…** shows existing recovery sessions without changing them, even with Keep originals off. Select a session, double-click an item for details, copy original/saved paths or open their directories. Ctrl+C / Ctrl+Shift+C copy the original/saved path in the items list; Refresh rereads records. Recorded success is not a new content verification. This browser offers no automatic restore or cleanup. See the [full guide](directory-sync-plugin.en.md#stored-originals-030).

Click a heading to switch ascending/descending sorting within each directory. Right-click a heading or use **Settings → Columns** to hide/show optional columns. Both names, directory paths, and Action remain. Column choices/sorting persist; hiding a column does not exclude files from synchronization.

Results are grouped by relative directory (`\` is the root). Headings are not action rows and do not select descendants. Groups disappear when filtering leaves no visible entries. A directory proposed for deletion has its own row in its parent group.

Since 0.3.0, **Synchronize… → Export comparison and results…** saves CSV/text containing all loaded rows, including hidden/Skip rows, and the last confirmed batch's recorded outcomes. Export before a new comparison or closing. Choose an output outside the compared/recovery trees and review paths before sharing a report. See the [export guide](directory-sync-plugin.en.md#export-comparison-and-operation-results-030).

Confirmed file operations show a separate **Synchronization progress** window. Cancel, Escape or its close button asks before cancelling and waits for the worker; Stop requests cancellation directly. Completed changes remain. Total progress weights estimated data work, including saved originals and verification. See [transfer progress](directory-sync-plugin.en.md#transfer-progress-030).

<a id="interactive-errors-040-development"></a>

## Interactive errors (0.4.0)

In 0.4.0, **Synchronize…** directly opens a compact confirmation with independent copy directions, separate asymmetric deletion, visible recovery status and read-only **Details…**. Deselecting a group excludes its proposals from this batch without reversing arrows or hiding rows. No selection disables OK. Individual commands and export remain under the **Visible plan** context menu. Results/CSV/text distinguish confirmation exclusions from execution skips. See the [implementation and verified scope](directory-sync-plugin-sync-confirmation-040.md).

The same error policy now covers separate operations and **Execute visible plan…**. Review the confirmation, recovery mode and final skipped/blocked counts. Skip all matches operation/phase/site/Windows code for one command; matching saving decisions can carry from overwrites into deletion preservation. Stop/Close prevent later phases, completed changes remain, and another comparison is required before another execution. See the [current guide](directory-sync-plugin.en.md#interactive-operation-errors-040-development) and [verified scenarios](directory-sync-plugin-combined-errors-040.md).

## Profiles (0.2.0)

Since **0.2.1**, closing the main window with a modified saved profile offers three buttons: **Save**, **Don't save** and **Cancel**. Cancel keeps the window and edits open. Save validates directory paths and masks; a failed save keeps the window open. An unchanged profile or an unnamed task closes without this question. If work is running, Close first requests Stop and waits for completion; Cancel at the later profile question cannot resume already stopped work. Forced plugin unload bypasses interactive questions.

Use the **Profiles icon at the far right of the directory inputs**. Its menu lists saved profiles, marks the active one, and offers **Current panel directories** plus **Manage profiles…**. The panel entry restores the directories captured from the host panels when the window opened. Selecting an entry only loads settings; it never starts Compare or synchronization.

The active profile appears in the main window title and the icon's tooltip. An asterisk marks unsaved directory, mask, comparison-option or filter changes. In **Manage profiles…**, select a profile and use **Save current** to replace its settings with the current main-window values, **Save as…** to create a named variant, or Rename/Delete. The complete stored profile appears below the list: both paths, masks, five comparison choices and five result filters, each with an explicit On/Off state. Paths and masks are read-only and can be selected and copied. **OK** applies management changes and loads the selected settings when different; **Cancel** discards all changes made in that management session. Profile deletion never deletes files. Switching away from unsaved settings or existing results requires confirmation; a successful load clears the old comparison. Saving or renaming the current task keeps its comparison results.

The last selected saved profile opens next time. Only explicitly saved values are restored. **Keep originals, recovery directory, appearance, columns, sorting and relative display remain global**; the host's time tolerance is read for each comparison. Panel selection, highlighted rows, results and manual proposals are not saved. Use **Save profile as…** to keep a second variant. Profile management is disabled during an operation. Profiles have no scheduling or automatic execution in this version.

## Installation

1. Close host instances using an older plugin. Extract the ZIP's complete `dirsync` directory into `plugins` beside `salamand.exe`; retain `lang` with both SLGs.
2. In **Plugins → Plugins Manager → Add…**, choose `plugins/dirsync/dirsync.spl` if not registered. Launch **Directory Synchronization → Directory synchronization…** (Czech: Synchronizace adresářů).
3. For recovery testing, enable **Settings… → Keep originals** and select an existing recovery directory outside both trees that is not an ancestor of either. New configurations start with this option off. Allow space for backups and the current transfer. Preferences persist; the host controls language and light/dark mode.

## Short workflow

1. Choose two separate test copies of directories. Set masks/options and click **Compare**. This only reads data.
2. Review proposals and reasons. Combine filters; right-click or Shift+F10 changes highlighted-row proposals. **Skip** omits an item. Action labels can be enabled in Settings.
3. The main **Synchronize…** button opens combined confirmation. Its arrow offers separate new-copy, overwrite and deletion commands. **They execute all visible eligible proposals, not just highlighted rows.** Hidden and Skip rows are excluded; confirmation can further exclude directions, overwrites or deletion. Check counts and recovery mode; **Details…** opens the complete explanation.
4. Deletion requires asymmetry: **left is the source**, and right-only entries are deletion candidates. Directory entries require Empty folders. Children go first, and directories are removed only when actually empty; an omitted child protects its parent. Roots and common empty directories remain.
5. Read each result, then Compare again. New comparisons discard manual proposals, so reapply Skip as needed. The six comparison checkboxes affect the next Compare; path/mask edits invalidate the old plan.
6. The × beside Compare or Synchronize stops that work. Closing waits for the worker. **Completed changes remain; automatic rollback is not provided.**

Try ordinary copying, overwriting, and a small removal of your own test data, then restore manually to a new checking directory. On larger results, watch responsiveness, filters, keyboard control, and resizing. Report experiences with different DPI or multiple monitors too. Repeating laboratory fault-injection tests is unnecessary.

## Direct removal from the context menu

Upper **Mark for copy… / Mark to skip** commands only change proposals. The separate **Remove selected… → Left… / Right… / Both sides…** command removes highlighted entries. It uses the Recycle Bin normally, or permanent deletion with Shift held while activating a side command. Check mode and actual paths in OK/Cancel confirmation. Keep originals does not apply; permanent removal has no plugin backup. Directories must be empty, and selecting a parent does not include children. The first error stops the batch; Compare again afterwards. Restore recycled entries through the Windows Recycle Bin.

## Recovery and main limits

- ON saves and verifies included originals before overwriting/deleting. The summary names `manifest.jsonl` and the execution journal. With OFF, synchronization commands **create no new backup or persistent execution journal and do not use the Recycle Bin**. Older backups are not automatically cleaned and continue to occupy space.
- Manual recovery: use `saved` on a successfully saved manifest item. Recreate directory structure in a new checking directory first, then copy files from their saved paths with ordinary F5. Do not copy the entire auxiliary session tree into the original root. Verified recovery covers structure, file data, ADS, and file times. F7 creates directories with new timestamps; exact directory metadata and original permissions are not automatically restored.
- Hidden/System entries are included by mask/scope even if the main panels hide them. H/S attributes are in row tooltips. By content compares only main data, not ADS; timestamp tolerance follows Configuration → General at each Compare (normally 2 seconds; exact timestamps when disabled). Hourly DST shifts are not inherited.
- Empty directories can be copied in either direction when **Empty folders** is enabled and the visible proposal is eligible; filters and Skip still apply. Reparse/junction/symlink, EFS, and unsupported cloud/offline entries are blocked. Directories with their own ADS are rejected before deletion. Read-only attributes are not bypassed for overwrite/deletion.
- In 0.4.0, recoverable item errors ask unless stop-first is enabled; Skip can continue independent work, while fatal errors or Stop still end the rest. This is not transactional backup or a complete NTFS backup tool. Do not modify either test tree through another program during a run. Created empty parents, incomplete journals, or reported staging residue may remain.
- Transfers use the plugin's own window with Pause/Resume; they do not join the core's shared queue. In 0.4.0, the speed limit is remembered globally across operations and restarts, low limits reduce actual I/O blocks, and progress-window Cancel/Close asks Yes/No. Host panels remain usable in modeless mode. Runtime verification is x64. Live runs at other system DPI and cross-monitor moves remain to be checked; accessibility enumeration of thousands of rows previously caused delays.

See the [full guide](directory-sync-plugin.en.md), included as `README.md` in the ZIP. Detailed development records remain on GitHub and are not bundled.

## Reporting bugs

Report in [Issues](https://github.com/majklvi/salamander-directory-sync/issues). Copy a result summary with **Ctrl+Shift+C**, or selected rows' relative paths with **Ctrl+C**. Ideally include:

- ZIP name and SHA-256 from the release's `package-sha256.txt`; `files.json` also contains the SPL hash.
- Samandarin/Windows versions, language, light/dark scheme, monitor DPI, and confirmation of local NTFS.
- Exact steps, masks, comparison options, filters, manual proposals, operation type, and Keep originals ON/OFF.
- Expected/actual results, counts, and exact errors from the summary, optionally a screenshot. For delays, include row count, waiting time, and whether UI Automation was active.
- With ON, relevant `manifest.jsonl`, `delete.jsonl`, or `overwrite.jsonl` if present. Their absence with OFF is not a bug. Remove sensitive paths/names from copies before sharing; retain original journals for recovery. Do not send private file contents. A small synthetic reproducer is best.

After unexpected data changes, stop further writes, retain the summary and recovery session, and inspect copies in a separate directory first.

Since 0.1.3, **Settings → Columns** offers independent relative-size and relative-time display, both off by default. Differing paired values show differences from the other side; equal values and missing counterparts retain absolute display. Sorting still uses actual sizes/times. See the full guide.

Columns are symmetric: Name | Size | Modified | Action | Modified | Size | Name. The first three belong left, the final three right. **Settings → Columns → Show side names in headers**, off by default and remembered, adds explicit side labels.

## Profile transfer and empty directories (0.2.1)

Manage profiles offers **Export…** for the entire list currently shown and **Import…** for a versioned `.dsprofiles` file. Export is independent of the manager's OK/Cancel: it writes the shown list immediately. Import only adds profiles to the manager draft; **OK** saves them, **Cancel** discards that import. Name collisions receive a numeric suffix; existing profiles and the active selection are preserved. Import alone does not load a profile, clear the current comparison or start any operation. Stored directory paths remain unchanged and may need adjustment on another computer. Recovery, appearance, results, manual proposals and active-selection state are not transferred. The format is a bounded binary collection using the profile storage version, not a text configuration or executable script.

Enable **Empty folders** before Compare to include physically empty directories. **Copy visible new items…** copies eligible visible directory proposals in either direction alongside new files. Skip and result filters apply. Files/directories inherit destination permissions; empty directories preserve modification time and supported attributes. Directory ADS are refused. Contents excluded by a mask do not make a directory physically empty. Existing targets are never replaced by this command. Stop stops remaining items and cleans unpublished owned staging where possible; completed targets and necessary created parents remain. Compare again after execution.

## Combined visible-plan synchronization (0.2.1)

Choose the main **Synchronize…** button, or **Execute visible plan…** from its arrow menu, to confirm the combined visible plan. Highlighting does not limit this command; Skip, hidden, blocked and unresolved rows are omitted. Compact confirmation selects directions, overwrites and asymmetric deletion, with counts and recovery status; **Details…** shows full counts, main/original-data bytes, omitted/hidden rows and the recovery path. With recovery OFF, overwritten/deleted originals have no plugin recovery copy; the Recycle Bin is not used.

Order: new targets first, existing-file overwrites second, right-only asymmetric deletions last (files before empty directories, deepest first). Each existing adapter keeps its verification and recovery rules. Before later phases the pending items must still match the confirmed identities and metadata; completed operations do not authorize changes to other pending items. In 0.4.0, recoverable item errors can ask Retry / Skip / Skip all / Cancel. Skipping permits independent confirmed operations and later phases; an unsaved original blocks its destructive operation and retained children protect their parents. Fatal failures, invalid plans, shared protocol errors and Stop/Close end the remainder. The global stop-at-first-error preference applies to this command too. Completed changes stay, without automatic rollback. The final report lists completed/planned counts, execution-skipped and dependency-blocked items, errors, unstarted items and available recovery manifests/journals. Compare again before any retry. Close requests Stop and waits before the profile-save question. There is no scheduling or automatic start.
