# Czech SLT/Translator round-trip prototype — 0.4.1 ALPHA

Verified **29 November 2026** in `C:\DirSyncSalam`, based on
`1f1ef546a7abb22d9dbba549d165ff747493f5dc`. This report covers optional translation
authoring. It does not change production resource sources, the SDK, file
operations or published 0.4.0 assets. No SMB test or release was performed.

## Result

Export → actual editor changes → export → import into a fresh English target →
standalone x64 SPL/SLG build works. The original Czech text and complete native
UI model survive the baseline round trip exactly. Both deliberate editor edits
survive separately, with no unintended changes to text, IDs, geometry or styles.

The [prototype archive and instructions](../localization/README.md) are retained
in Git. **Production still compiles the existing EN/CS RC files.** This is not
yet a single-English-layout production migration or a new release language.

## Tool and provenance

The workflow was compared with the upstream
[localization documentation](https://github.com/KRtkovo-eu-AI/salamander/blob/0e9401c18bc17b7d24db069e93160b82d1fa36d2/doc/LOCALIZATION.md).
The local historical source was read to understand Translator's anonymous-ID,
CRC, import and export behavior; it is not a build dependency. The maintenance
helpers are new project code, under GPL-2.0-or-later. The archive derives from
the project's existing attributed GPL resource sources. No Translator executable
or upstream source tree is copied into Git or packages.

The pre-existing local Translator was copied from the retained host build
`C:\Samandarin\builds\working-directory-history-867\color-settings-czech\tools\translator.exe`.
It is a local 15 November build, **not claimed to be an official released tool**:

- Size: 570,880 bytes.
- SHA-256: `d371fba41a527212a60d0fdc46e760ea796616c930073e1a63e3ddcb8d18c29b`.
- Quiet success convention: exit **1**. The wrapper bounds each quiet operation
  to 30 seconds and fails on another exit or timeout.

Inputs were the ordinary Release x64 English/Czech SLGs at development version
`0,4,1,197`. SHA-256 of source inputs:

| Input | SHA-256 |
| --- | --- |
| `src/lang/lang.rc` | `9273d84fd35254c560fc0a3f150ea5238d168e1d02c396ddfeccdd3dbc51b70f` |
| `src/lang/czech.rc` | `8664a889884962cf4b2f6625286a40e0d2129f6c771989ce5fb179f46032074d` |
| `src/resource.h` | `c9e265b8c409be3a54fa217eabaa13a4699456edb50cd03069f4bc0a8c7f8f5c` |
| `src/lang/czech-versinfo.rc2` | `285e444b717f5538ee02f43a316b62cfd167582a2ec68d4a72d29202c905655c` |

These are dated evidence hashes, not prerequisites for another clone's build.

## Two compatibility findings

1. **Anonymous static controls:** 45 controls in 12 DIALOGEX templates have
   DWORD ID `0xffffffff`. The initial raw quiet attempt timed out without
   producing an archive; no error-dialog message was observed. Source inspection
   found that Translator rejects IDs with a nonzero high word. Reversible
   16-bit proxy IDs in disposable EN/CS copies make export/import possible.
   Every proxy is restored to its original ID before the build. Production
   resource IDs and SDK interfaces remain unchanged.
2. **A previous archive is required after an edit:** Translator checks its
   remembered SLT CRC before overwriting. Exporting edited resources to a new
   empty directory can ask a question even in quiet mode; the bounded attempt
   timed out. Supplying the unchanged previous archive in the new directory
   completed successfully. The helper now supports `-PreviousArchive` rather
   than bypassing or rewriting CRC metadata.

The original symbol header also gives unknown-identifier warnings for literal
string IDs 440–446. The GUI reported no errors; the strings are present in the
export and semantic comparison. This prototype does not renumber them.

## Actual Translator GUI edit

Computer Use opened the existing local tool. Its owned Open dialog initially
rejected automation input; the user opened only the prepared project
`out\slt-prototype-041-20261129\normalized\dirsync.atp`. After that handoff,
Computer Use could operate the editor and preview normally.

In dialog **595**, the test changed:

| Field | Original | Deliberate edit |
| --- | --- | --- |
| Caption | `Profil:` | `Profil – zkouška žluťoučký:` |
| Anonymous label, proxy 60000 | `&Název:` | `&Jméno:` |

Both edits appeared in the preview, made the project dirty, and were saved with
Ctrl+S. A timed-out accessibility value-setting attempt was not counted as a
successful edit; ordinary keyboard entry followed by preview/dirty/save checks
established the result. Translator was then closed normally. No installed host
or IDE window/configuration was closed or changed.

The test wording exists only in ignored working outputs. The committed archive
contains the original reviewed Czech translation and a portable
`PROJECTNAME,"dirsync.atp"` header.

## Import, identity and build checks

Three separate fresh-English imports were checked: original export, portable
baseline archive and edited export. None imported over an already translated
target. Each imported SLG was exported again; archive content was identical
except for the project-path header. LANGID remained **1029**, version
`0,4,1,197`, with the expected author, web and Czech comment metadata.

Independent resource-only PE inspection compared all 12 dialog templates and
38 string blocks (362 nonempty Czech strings), including control order/IDs,
captions, empty strings, Unicode, mnemonic ampersands, placeholders, line breaks,
fonts, styles, extended styles, help IDs and coordinates. Restored baseline UI
models equal the ordinary Czech module exactly. The edited model differs at
**exactly the two intended text fields**. VERSIONINFO is excluded from UI-model
equality because Translator deliberately updates translation/CRC metadata.
It is retained in the generated build input; version checks still run.

The optional build links the imported resources as a standard Win32 `.res`,
builds a fresh Czech SLG, embeds it in an otherwise unchanged SPL, and builds
the Czech UI test with the same resources. This avoids pretending that reserved
numeric RC types can be used as arbitrary file resources. Generated projects
refer only to this checkout's build support, source and vendored dependencies.

| Check | Result |
| --- | --- |
| Original/portable archive import and re-export | Identical except PROJECTNAME |
| Edited archive import and re-export | Identical except PROJECTNAME |
| Baseline imported/built UI | Exact identity |
| Edited imported/built UI | Exact identity; only two edits relative to baseline |
| Embedded English / Czech payload / legacy SLGs / versions | 69 checks pass in each prototype build |
| Baseline Czech UI/layout | 6,282 checks pass |
| Edited Czech UI/layout | 6,302 checks pass (text-dependent measurement count) |
| Font/geometry metrics | 96, 120, 144, 192 and 240 DPI pass |
| Offline archive validation | All 565 UI rows match compiled resources |
| Corruption rejection | Wrong LANGID, missing anonymous label, changed placeholder and geometry rejected |

The DPI checks use compiled resources and measured font geometry; they are not
a claim of live cross-monitor movement. Runtime loading/F1 on official 0.16
and 0.15.1 remains the separately dated
[embedded acceptance](directory-sync-plugin-embedded-localization-041.md) and
[lifecycle acceptance](directory-sync-plugin-localization-lifecycle-041.md),
not a repeated host GUI campaign for this authoring experiment.

Both trial builds retain 49,152-byte English and 50,176-byte Czech SLGs. The SPL
was 892,416 bytes in the long portable workspace and 891,904 bytes in the edited
workspace, compared with 891,904 bytes for the ordinary build. PE inspection
shows identical `.text` and `.rsrc` sizes; the long workspace increased `.rdata`
virtual size by 64 bytes and crossed one 512-byte alignment boundary. This is
temporary build/debug-path overhead, not additional runtime localization code.
Production binaries and package inputs are unchanged.

All five ordinary x64 suites were rebuilt and run in **Debug and Release**:
engine 2,216; operations 10,612; lifecycle 2,451; English UI 6,180; Czech UI 6,282.
The new archive check also runs in Release x64 CI without Translator. Cloud
build-matrix/CodeQL results belong to the pushed commit; the final task response
reports their actual result separately. No ARM64 runtime claim is made.

## Local evidence and remaining decisions

Machine-local outputs remain under `out\slt-prototype-041-20261129`:
`baseline-export`, `normalized`, `baseline-roundtrip`, `edited-export-r4`,
`edited-roundtrip`, `portable-roundtrip` and `final-baseline`, with resource
models, ATP projects, archives, build logs and `acceptance.json`. They are
ignored evidence, not files supplied to another clone.

Recommended next step: implement a standalone deterministic archive compiler /
rebase path and then migrate production to one English layout plus reviewed
Czech SLT. Keep reversible anonymous IDs or agree stable named IDs before that
migration, with the same semantic/layout acceptance. Do not make normal builds
depend on an installed Translator, host checkout or network translation.
Additional languages and full clean/update-from-0.4.0 distribution acceptance
remain separate release work. No production-source migration is implied by
this successful prototype.
