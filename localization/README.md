# Localization maintenance (0.4.1 ALPHA)

The production Czech translation is **`localization/czech/dirsync.slt`**.
`src/lang/lang.rc` is the single source of English UI templates and native
styles. `src/lang/czech.rc` now contains only Czech VERSIONINFO; it no longer
duplicates dialogs or string tables. The user approved matching **all 33
languages in Samandarin 0.17** on 29 November 2026, with the additional 31
explicitly accepted as working machine translations awaiting native review.

Normal builds use the existing PowerShell 7.3+/.NET runtime. **Translator,
Python, the host source tree and network translation are not build dependencies.**
The C# converter is a build-time tool; none of it is linked into the SPL.
The existing SDK and host language loader are unchanged. All 32 non-English
payloads are embedded; all 33 external SLGs remain for older hosts. Czech help
stays Czech; the other languages deliberately use the existing English help.

## Language catalog and draft quality

`languages.json` pins names and Windows LANGIDs to the upstream 0.17 snapshot
[`0e9401c`](https://github.com/KRtkovo-eu-AI/salamander/tree/0e9401c18bc17b7d24db069e93160b82d1fa36d2/translations).
It includes English, Arabic, Bulgarian, Catalan, simplified/traditional Chinese,
Croatian, Czech, Danish, Dutch, Finnish, French, German, Greek, Hebrew,
Hungarian, Indonesian, Italian, Japanese, Korean, Lithuanian, Norwegian Bokmål,
Polish, Brazilian Portuguese, Romanian, Russian, Slovak, Slovenian, Spanish,
Swedish, Turkish, Ukrainian and Vietnamese. This is the upstream language set,
not a claim that the upstream or plugin translations were all native-reviewed.

The 31 new `localization/<name>/dirsync.slt` files are complete **machine
drafts**. Initial public-text drafts were prepared with Google Translate,
then checked/corrected by AI for context-sensitive UI terms (for example
Resume is a transfer action, State is an item status, and Save current refers
to a profile). `draft-overrides.json` retains those terminology corrections.
No paid API key, private text or existing Czech translation was sent.
Formatting placeholders, printf order and mnemonic counts are checked against
English. Technical identifiers/units can intentionally retain their spelling.
Machine translation and metric checks do not replace native-speaker review.
Report terminology, accelerator collisions, clipping and bidi problems with
the language, dialog and exact text. Runtime metadata and package
`LANGUAGES.md` identify the draft status.

Arabic/Hebrew use RTL **reading**, without mirroring physical left/right
panes, arrows or paths. New modules retain `MS Shell Dlg` 8 with default font
linking. Draft layouts expand only required horizontal grid intervals; vertical
spacing and square icon buttons remain compact. Captions and selected dynamic
states are measured at 96/144/192 DPI. This is resource/font-metric verification,
not live visual acceptance of every dialog in every language.

`build-support/translations.targets` runs the standalone converter after the
reviewed English/Czech projects. It creates other resource-only SLGs from the
architecture-matched English PE seed and translated resources, rebuilding native
VERSIONINFO identity and preserving the host's fixed `040904b0` lookup block.
The manifest/SLT LANGID and draft comment must match. Outputs are replaced only
when bytes change. The new code is build-time only, never linked into the SPL.
All payloads use the existing `LP_<LANGUAGE>_DIRSYNC` convention. Do not modify
the host langpack or SDK. Embedding all languages necessarily increases SPL
size; keep the measured cost separate from executable-code growth.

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
python tools/localization/test_languages.py
python tools/localization/audit_layout.py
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

This optional bridge remains Czech-specific; its earlier round-trip evidence
does not cover all 31 new languages. Other archives can be edited as SLT and
rebased with explicit `-Archive` and `-Context` parameters. When English changes,
rebase every language against the same retained previous English resource;
never update one shared checksum and silently accept stale translated text.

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

The earlier EN/CS clean/update acceptance predates the full-language payload;
retain its dated scope. See the current handoff for multilingual acceptance.
No release is published merely by changing translation sources.
