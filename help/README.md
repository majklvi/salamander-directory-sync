# HTML Help

English and Czech offline user help for Directory Synchronization. Start with
[English](english/index.htm) or [Czech](czech/index.htm) in a browser. The Windows
HTML Help editions are [English](compiled/english/dirsync.chm) and
[Czech](compiled/czech/dirsync.chm), with Contents, Index and Search.

The plugin opens the matching topic with **F1**. Keep the installed `help/`
directory beside `dirsync.spl`; the package includes both CHM and HTML. Help
language follows the plugin language. Pages remain readable without CHM support.
The existing SDK searches the host-wide help directory, so the standalone plugin
opens its own local archive using Windows `hh.exe`. No host or SDK change is
required. External bug-report links are optional; reading help works offline.

## Sources and builds

Each language contains 13 authored topics, the stylesheet pair and HHP/HHC/HHK
project, contents and index files. `src/help_context.h` defines stable topic IDs;
the HHP maps repeat those IDs and are checked against the header.

Compiled CHM snapshots and their source/archive SHA-256 manifest are kept in
`compiled/`. Normal builds and CI do not need a help compiler. Packaging checks
that the snapshots match the current authored sources:

Git attributes preserve the exact bytes of help sources and `src/help_context.h`
across checkouts, including mixed UTF-8/Windows-1250 inputs and original CSS line
endings. Automatic line-ending conversion would invalidate the source hashes.

```powershell
pwsh -NoProfile -File tools/test-help.ps1
```

After editing help, regenerate both snapshots with an installed Free Pascal
`chmcmd` compiler (tested with the 3.2.2 tool shipped with Lazarus):

```powershell
pwsh -NoProfile -File tools/build-help.ps1 -CompilerPath 'C:\path\to\chmcmd.exe' -UpdateBundled
```

The script compiles in a new ignored `out/` directory, checks the CHM signature,
updates snapshots/hashes and validates links, topics and context IDs. It never
downloads a compiler. Include source changes, snapshots and manifest together in
the same commit. Without `-UpdateBundled`, compilation only creates local output.

Authored/browser topic HTML is UTF-8. The build script transcodes its temporary
CHM input to Windows-1250 (Czech) or Windows-1252 (English), using numeric entities
for characters outside that code page. This also keeps full-text result titles
readable in Windows HTML Help. **Czech HHP/HHC/HHK files are Windows-1250**: the tested
compiler requires this for correct Czech contents/index labels and window title.
Do not replace their raw accented characters with numeric HTML entities. English
project files are ASCII/UTF-8. Use forward slashes in HHP aliases; listing the
HHC/HHK files again in `[FILES]` creates duplicate entries with this compiler.

Known compiler limit: full-text lookup of some accented Czech words did not find
present text in live testing (`přepisy`). Contents and the accented keyword Index
remain available; this does not affect page rendering. See the
[verification report](../docs/directory-sync-plugin-html-help.md).

## Style and provenance

The two `hh/salamander_help*.css` files in each language are unchanged copies of
the Open Salamander File Comparator help styles, from
`src/plugins/filecomp/help/hh/` in the retained Samandarin source checkout at revision
`e1efc2863e4bbee5ee78f27cacc8d8bcf7ed31d4`.
Their source attribution is **Open Salamander Authors**, GPL-2.0-or-later, covered
by this repository's [LICENSE](../LICENSE). Their layout uses the original blue
breadcrumb header, Verdana text, white pages, compact headings/tables and footer.
All Directory Synchronization topic text is authored for this plugin; no external
file-manager help text or graphics are copied. See [third-party credits](../docs/third_party.md).
