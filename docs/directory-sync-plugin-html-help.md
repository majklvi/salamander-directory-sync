# Offline HTML Help

Implemented on **28 November 2026**, after the published **0.4.0 ALPHA** release,
on base revision `90779c2e45039de3e07c9f554dc53c2f4ee6c3f1`. This does not replace
published release assets or change the version. No SDK or file-operation changes
and no SMB tests are included.

## Content and native style

English and Czech each have an introduction plus twelve topics: installation,
comparison, results/proposals, synchronization, recovery/stored originals,
profiles, settings/appearance, transfer progress/speed, operation errors,
CSV/text export, keyboard use, and limitations/bug reports. The introduction
retains the full ALPHA/data-loss/no-warranty warning. Execution scope, R1–R5,
optional recovery, empty-directory deletion and immediate Recycle Bin removal
are documented separately.

The unchanged stylesheet pair from Open Salamander File Comparator provides the
blue breadcrumb header, Verdana body, white background, headings, tables and
footer. Source provenance and maintenance instructions are in
[help/README.md](../help/README.md). Topic prose is newly authored for this plugin.
There are no scripts, remote styles/fonts or runtime network dependencies.

## Integration and packaging

F1 opens a relevant authored topic from the main preview, Preferences, profile
dialogs, synchronization confirmation, Stored originals, transfer progress,
speed-limit dialog and operation-error question. Plugin-menu help opens the
introduction. The speed-limit Help button opens the progress topic.

The current SDK resolves help archives under the **host's** shared help directory,
which may use another help language. To avoid host installation changes, the
plugin opens its language-specific archive beside the SPL through the Windows
HTML Help viewer (`hh.exe` from the Windows directory). Unknown language/context
values fall back to English/the introduction. Only fixed authored local topics
can be opened. The launcher uses wide paths and growing module-path storage.
Plain local HTML is the fallback if the CHM/viewer is absent; missing help reports
a localized reinstall message.

`tools/build-help.ps1` optionally compiles using the already installed Free Pascal
`chmcmd` 3.2.2, in isolated ignored output. Committed CHM snapshots plus a SHA-256
source/archive manifest avoid an extra compiler/download requirement in normal
builds and CI. Source changes require regeneration; packaging rejects stale
snapshots. Both CHM and browser-readable HTML/CSS are installed under
`dirsync/help/{english,czech}`. Project/build metadata is not installed.

`tools/test-help.ps1` checks both languages, topic/context completeness, local
links/anchors, contents/index targets, original style structure, safety warnings
and snapshot hashes. CI runs it in both x64 test jobs; package creation runs it
again and verifies the extracted inventory, hashes and local guide links.

## Verification

- All five x64 runtime suites pass in **Debug and Release**: engine, operations,
  lifecycle and both language/resource suites. Help-specific assertions cover
  language resources, safe language fallback, unknown contexts and topic paths.
- Plugin/language compilation passes **Debug Win32/x64/ARM64 and Release x64**.
  Win32/ARM64 are compile checks, not runtime acceptance.
- Help validation passes **848 checks**. Independent CHM extraction confirms
  all **30** installed HTML/CSS files match their authored contents after
  accounting for the compilation-stage encoding conversion. All four copied CSS
  files match the original source hashes.
- The local x64 development ZIP contains **46 hashed payload files plus
  files.json**, including both complete language help trees. Extracted hashes
  and guide links pass. Evidence: `out/package-html-help-20261128-ready`.
- Computer Use opened the Czech CHM in the native Windows viewer. Introduction,
  warning, original layout, full Czech window title, contents labels, index
  entries and ASCII full-text query `obnova` display correctly, including the
  accented titles of found topics.
- In the isolated custom 0.16 host under `out/html-help-gui-20261128/host`, F1
  from the Czech preview opens the installed local CHM directly at
  `hh/dirsync/comparison.htm`, with the correct topic selected in Contents.
  F1 in Preferences opens `hh/dirsync/settings.htm`.
  No comparison or synchronization was started. The installed user host and
  its configuration were preserved.

Live checks found and corrected two compiler interoperability issues: Czech
contents/index/title need Windows-1250 project metadata; full-text result titles
need legacy-code-page HTML in the compilation stage. Authored/browser pages
remain UTF-8. Numeric entities preserve characters outside the compilation code
page. Forward-slash aliases and explicit matching map IDs produce the CHM
context table; duplicate HHC/HHK `[FILES]` entries are omitted.

The live F1 check also corrected the viewer executable location: `hh.exe` is in
the Windows directory, not System32. The initial attempt correctly reached the
HTML fallback, but a machine without an `.htm` association showed Windows' app
chooser. The fallback intentionally uses the user's normal association and does
not change system defaults.

**Known help limitation:** the tested compiler's full-text index did not find
the exact Czech query `přepisy`, although that word is present. The native Index
correctly displays accented keywords and provides topic navigation; use Contents
or Index when a full-text query is not found. Do not claim complete Czech
linguistic full-text coverage. This does not affect rendered topic text.

Local build/compiler outputs, private host and extracted checks are under
ignored `out/`; a fresh clone contains authored help, snapshots and validation
scripts. Cloud CI has not been run for these unpushed changes. No sync/deletion
test campaign was repeated for this help-only behavior change.

Pre-commit follow-up on 28 November 2026: Git attributes preserve exact source
bytes for the manifest, including legacy Czech metadata and unchanged upstream
styles. Exporting the staged tree to a new isolated local directory and running
`tools/test-help.ps1` there passes all 848 checks without the original worktree.
The three pre-existing untracked analysis reports remain outside this change.

The [English/dialog-context follow-up](directory-sync-plugin-html-help-gui.md)
records later English acceptance, a shared information-dialog context correction,
the initial desktop-access interruption and 18 additional successful F1 cases
after resuming on the corrected build. See that report for the precise live
matrix and the distinction between rejected owner-targeting attempts and accepted
dialog checks.
