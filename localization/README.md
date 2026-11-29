# Localization maintenance (0.4.1 ALPHA)

The production Czech translation is **`localization/czech/dirsync.slt`**.
`src/lang/lang.rc` is the single source of English UI templates and native
styles. `src/lang/czech.rc` now contains only Czech VERSIONINFO; it no longer
duplicates dialogs or string tables. No additional release language is approved.

Normal builds use the existing PowerShell 7.3+/.NET runtime. **Translator,
Python, the host source tree and network translation are not build dependencies.**
The C# converter is a build-time tool; none of it is linked into the SPL.
The existing SDK, host language loader, embedded EN/CS payloads, external SLGs
and help-language selection are unchanged.

See the [compiler acceptance report](../docs/directory-sync-plugin-slt-compiler-041.md)
and the earlier [Translator prototype](../docs/directory-sync-plugin-slt-prototype-041.md).
Resource translations retain their existing Open Salamander Authors attribution
and GPL-2.0-or-later license. The new tools have their own SPDX headers.

## Normal build and checks

```powershell
./tools/build.ps1 -Configuration Release -Platform x64
./tools/test-localization.ps1 -Configuration Release
./tools/build.ps1 -Configuration Release -Mode Tests
./tools/test.ps1 -Configuration Release
./tools/test-slt.ps1 -Configuration Release
```

The English project supplies the architecture-neutral compiled `lang.res`.
`build-support/czech-slt.targets` generates Czech native resources from that
English skeleton plus the SLT. It preserves fonts, classes, styles, help IDs,
control order and original IDs, and applies reviewed Czech text/coordinates.
After the native RC task creates Czech version metadata, conversion merges the
UI into its intermediate before linking. A completion stamp tracks changes to
both the RC output and converter/archive inputs. There is one resource input to
LINK, keeping the previous module sizes and avoiding an extra PE-header block.
The Czech UI test executable uses exactly the same conversion path.

`english-ui.sha256` records the reviewed English UI resources, excluding
VERSIONINFO so Debug/Release and all supported architectures share one context.
The archive's numeric version must separately match the current English module.
A changed English UI or missing/duplicate/stale translation identity fails the
build. No automatic fallback silently hides an outdated archive.

`tools/test-slt.ps1` exercises the converter and explicit rebase without an IDE.
The independent Python check `tools/localization/test_archive.py` compares the
archive with the built SLG in CI; Python is needed for that optional maintenance
check, not normal build/test/package scripts. CI also runs the converter tests
in Debug and Release. Resource/font-metric checks are not live GUI acceptance.

## Editing existing Czech text

Edit the UTF-8 SLT, then rebuild and run the checks above. Keep its BOM/CRLF
bytes for Translator CRC compatibility; `.gitattributes` preserves them.
The format is **not CSV**: quotation marks inside text are literal, and
backslashes use Translator escapes such as `\\`, `\n`, `\t` and `\xNNNN`.
Preserve named placeholders and printf argument order. Empty translated text is
preserved as empty, rather than replaced by English. Keep reviewed terminology:
**adresář**, **Zrušit**, **relace**. Review clipped text/mnemonics in the host.

Czech LANGID is 1029. Archive author/web/comment metadata must match this
project's existing Czech module metadata; language/version mismatch is an error.
The compiler currently supports this project's DIALOGEX/string-table resources.
New resource types require explicit implementation and tests, not silent omission.

## Changing the English source: explicit rebase

Keep the old compiled English resource **before** editing English UI:

```powershell
Copy-Item out/obj/Release_x64/lang_dirsync/lang.res out/english-before.res
# Edit src/lang/lang.rc and, if needed, src/resource.h.
./tools/build.ps1 -Configuration Release -Project lang_dirsync
./tools/localization/compile.ps1 -Action Rebase -PreviousEnglishResource out/english-before.res -EnglishResource out/obj/Release_x64/lang_dirsync/lang.res -Output out/rebased/dirsync.slt -OutputContext out/rebased/english-ui.sha256 -Report out/rebased/review.txt
```

All three rebase outputs must be new files. The previous English resource must
match the old context and archive; otherwise the converter refuses to guess.
The command never modifies input sources, installs a plugin or starts operations.
If the old resource was not retained, rebuild it from the corresponding Git
revision in a separate checkout rather than manually blessing a new checksum.

Rebase retains unchanged translations by resource/control ID, updates changed
English geometry, drops removed items and lists changes in the review report.
New/changed text is reset to English with state 0. Anonymous controls are
conservatively reset when a changed control sequence makes their identity
ambiguous. Stable named IDs are preferable when extending a dialog. A pure
version change preserves translations while updating the archive version.

Review the diff/report, translate reset entries and inspect the resulting layout.
Only then replace the canonical archive and context together with the reviewed
outputs and rebuild all configurations. **Do not update the checksum by hand.**
State 0 is a translation-workflow flag, not proof of incompleteness by itself;
unchanged captions such as OK also have state 0 in the reviewed baseline.

## Optional Translator authoring

`tools/localization/prototype.ps1` remains an optional editor bridge. It needs
an explicitly supplied trusted local `translator.exe`, and a new short ASCII
workspace under ignored `out/` because the tested old tool has path limitations.
The plugin and standalone converter retain long/Unicode path support.

```powershell
./tools/localization/prototype.ps1 -Action Prepare -Workspace out/slt-edit -TranslatorExe C:/Tools/Translator/translator.exe
./tools/localization/prototype.ps1 -Action Export -Workspace out/slt-edit -Archive out/slt-before-edit
```

Open `out/slt-edit/normalized/dirsync.atp`, edit and save with Ctrl+S. Then:

```powershell
./tools/localization/prototype.ps1 -Action Export -Workspace out/slt-edit -Archive out/slt-after-edit -PreviousArchive out/slt-before-edit/dirsync.slt
```

The prior archive lets Translator verify its remembered CRC; without it even
quiet export can wait for an interactive safety question. The wrapper times out
a quiet operation after 30 seconds and requires Translator's success exit **1**.
It never bypasses CRC checks. Review the export, normalize the PROJECTNAME header
to `dirsync.atp` if needed, and keep it paired with the matching English context.

The archive identifies 45 current anonymous labels with tool-only proxies
`60000 + control ordinal`. Neither the production converter nor the bridge's
restored modules retain those proxies: runtime IDs stay `0xffffffff`.
`localization/prototype/` is a frozen historical baseline from the first
experiment; it is no longer the production source or a map to edit by hand.
Optional fresh-English Import/Build actions remain available as described in
the dated report. The old symbol header can warn about literal string IDs
440–446; the archive and resource checks verify those strings independently.

Additional languages and complete 0.4.1 clean/update-from-0.4.0 acceptance remain
separate work. No release is published merely by changing translation sources.
