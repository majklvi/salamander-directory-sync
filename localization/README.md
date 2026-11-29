# Translation archive prototype (0.4.1 ALPHA)

This is an **optional authoring experiment**, not the production localization
source. Normal builds still compile `src/lang/lang.rc` and `src/lang/czech.rc`.
Do not change this archive instead of those files and expect a normal package
to change. No additional release language is approved by this prototype.

The [acceptance report](../docs/directory-sync-plugin-slt-prototype-041.md)
records a real Translator edit, fresh-English imports and standalone builds.
The checked-in Czech archive contains the original reviewed text, **not** the
two experimental editor changes. Its `PROJECTNAME` is portable; its UTF-8 BOM
and CRLF bytes are preserved by `.gitattributes` because Translator tracks CRCs.
It derives from this project's GPL-2.0-or-later resource sources; their existing
Open Salamander Authors attribution applies to the exported translations.

## Requirements and isolation

- Windows, Python 3.10+, PowerShell 7.3+ and the repository's normal C++ build
  prerequisites. Build Release x64 first through `tools/build.ps1`.
- An explicitly supplied, trusted local `translator.exe`. The tested executable
  and upstream workflow are identified in the report. The executable is neither
  downloaded nor bundled by these scripts. It is not a normal build/CI dependency.
- Use a new, short ASCII path below this checkout's ignored `out/`. This is a
  limitation of the old Translator, not of the plugin's Unicode/long-path support.
- Scripts operate on copies, never on production SLGs or host configuration.
  `Prepare`, `Import` and `Build` refuse existing output directories. For a new
  build attempt supply a new `-BuildDirectoryName build-r2` or a new workspace.
  A quiet Translator operation has a 30-second timeout and requires its
  historical success exit code **1**, not zero.

## Import the prototype and build it

Run from the checkout root, replacing the explicit Translator path:

```powershell
./tools/build.ps1 -Configuration Release -Platform x64
./tools/localization/prototype.ps1 -Action Prepare -Workspace out/slt-import -TranslatorExe C:/Tools/Translator/translator.exe
./tools/localization/prototype.ps1 -Action Import -Workspace out/slt-import -Archive localization/prototype/czech/dirsync.slt
./tools/localization/prototype.ps1 -Action Build -Workspace out/slt-import -ImportedModule out/slt-import/import/restored-czech.slg
```

Import starts from a **fresh English target**, imports Czech, exports it again,
then restores anonymous control IDs. Build links the imported UI and VERSIONINFO
as a generated Win32 `.res` into a new Czech SLG and compiles the unchanged SPL
with that payload. It also builds the Czech UI test executable from those same
imported resources. The generated projects and all outputs stay in the workspace.
The wrapper checks embedded/legacy identity, imported-versus-built UI identity
and the Czech resource/layout suite. It does not install anything or start
synchronization. Translation CRC/version metadata may differ from the original
SLG; UI-model equality deliberately excludes VERSIONINFO.

## Export, edit in Translator, export again

```powershell
./tools/localization/prototype.ps1 -Action Prepare -Workspace out/slt-edit -TranslatorExe C:/Tools/Translator/translator.exe
./tools/localization/prototype.ps1 -Action Export -Workspace out/slt-edit -Archive out/slt-before-edit
```

Open `out/slt-edit/normalized/dirsync.atp` in Translator, edit translated text
and save with Ctrl+S. Retain the previous archive. Then:

```powershell
./tools/localization/prototype.ps1 -Action Export -Workspace out/slt-edit -Archive out/slt-after-edit -PreviousArchive out/slt-before-edit/dirsync.slt
```

The previous archive is copied to the new output directory so Translator can
verify its remembered CRC before replacing the disposable copy. Without it,
even quiet mode can wait for an interactive safety question. A mismatched
archive is also a reason to stop and inspect, not to bypass the CRC check.
Import the edited archive into **another prepared workspace** and use the
Import/Build commands above. Do not replace the checked-in baseline with test
wording. Before adopting a real translation, compare every resource, review
terminology, placeholders/accelerators and layout, and test it in the host.

## Anonymous labels and validation

Twelve DIALOGEX templates include 45 anonymous controls with ID `0xffffffff`.
The tested Translator rejects their 32-bit IDs. Prepare substitutes unique
16-bit proxies `60000 + control ordinal` in both copied SLGs. The generated map
must match English and Czech. Import restores `0xffffffff` at the checked
positions before linking. The checked-in map records this prototype's inventory;
it is not an SDK/resource-ID change. Template/order changes require fresh
preparation and review. The old symbol header also produces harmless unknown-ID
warnings for literal string IDs 440–446; these are not missing translations.

```powershell
python tools/localization/test_archive.py
```

This offline check compares all 565 archived UI rows against current compiled
EN/CS resources and rejects wrong LANGID, a missing anonymous label, a changed
placeholder and changed geometry. CI runs it after Release x64 compilation.
It is **not** a claim that CI runs the GUI Translator round trip. A stale
prototype archive must be regenerated/reviewed when production resources change.

Before production migration, provide a standalone reproducible compiler/rebase
path from one English layout plus SLT translations, retaining native styles,
all control identities and legacy SLGs. Normal builds must remain independent
of Translator and the surrounding host source tree. Full migration and extra
languages remain separate work.
