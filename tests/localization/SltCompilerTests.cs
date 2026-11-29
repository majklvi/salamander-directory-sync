// SPDX-FileCopyrightText: 2026 Michal Várady
// SPDX-License-Identifier: GPL-2.0-or-later
using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;

namespace DirectorySync.Localization
{
    public static class SltCompilerTests
    {
        static int checks;
        static void Check(bool value, string message)
        {
            if (!value) throw new Exception(message);
            checks++;
        }
        static void Reject(Action action, string message)
        {
            bool rejected = false;
            try { action(); }
            catch (InvalidDataException) { rejected = true; }
            catch (EndOfStreamException) { rejected = true; }
            catch (FormatException) { rejected = true; }
            catch (OverflowException) { rejected = true; }
            catch (DecoderFallbackException) { rejected = true; }
            catch (EncoderFallbackException) { rejected = true; }
            Check(rejected, message);
        }
        static void Text(string path, string value) { File.WriteAllText(path, value, new UTF8Encoding(false, true)); }
        static void SetString(SltCompiler.Resource resource, int id, string value)
        {
            using (var input = new BinaryReader(new MemoryStream(resource.Data), SltCompiler.Utf16))
            using (var output = new MemoryStream())
            using (var writer = new BinaryWriter(output, SltCompiler.Utf16, true))
            {
                for (int index = 0; index < 16; index++)
                {
                    int count = input.ReadUInt16(); byte[] bytes = input.ReadBytes(count * 2);
                    if ((resource.Id - 1) * 16 + index == id) bytes = SltCompiler.Utf16.GetBytes(value);
                    writer.Write((ushort)(bytes.Length / 2)); writer.Write(bytes);
                }
                resource.Data = output.ToArray();
            }
        }
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        static extern IntPtr LoadLibraryExW(string path, IntPtr file, uint flags);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        static extern IntPtr FindResourceExW(IntPtr module, IntPtr type, IntPtr name, ushort language);
        [DllImport("kernel32.dll")] static extern IntPtr LoadResource(IntPtr module, IntPtr resource);
        [DllImport("kernel32.dll")] static extern IntPtr LockResource(IntPtr resource);
        [DllImport("kernel32.dll")] static extern uint SizeofResource(IntPtr module, IntPtr resource);
        [DllImport("kernel32.dll")] static extern bool FreeLibrary(IntPtr module);
        static byte[] ModuleResource(string path, int type, int id, ushort language)
        {
            IntPtr module = LoadLibraryExW(path, IntPtr.Zero, 0x22);
            Check(module != IntPtr.Zero, "Cannot map generated module as data");
            try
            {
                IntPtr resource = FindResourceExW(module, (IntPtr)type, (IntPtr)id, language);
                Check(resource != IntPtr.Zero, "Wrong generated resource LANGID");
                var result = new byte[checked((int)SizeofResource(module, resource))];
                Marshal.Copy(LockResource(LoadResource(module, resource)), result, 0, result.Length);
                return result;
            }
            finally { FreeLibrary(module); }
        }
        public static string RunModules(string englishPath, string englishModule, string archivePath, string contextPath, string folder)
        {
            checks = 0; Directory.CreateDirectory(folder);
            string source = SltCompiler.Utf8.GetString(File.ReadAllBytes(archivePath)).TrimStart('\ufeff');
            string archive = Path.Combine(folder, "language.slt"), output = Path.Combine(folder, "german.slg");
            string comment = "Deutsch — machine translation; not native-reviewed";
            Text(archive, source.Replace("LANGID,1029", "LANGID,1031").Replace("Česká verze", comment));
            SltCompiler.BuildLanguageModule(englishPath, englishModule, archive, contextPath, output, "german", 1031, comment);
            var info = FileVersionInfo.GetVersionInfo(output);
            Check(info.InternalName == "GERMAN" && info.OriginalFilename == "GERMAN.SLG" && info.FileBuildPart == 1, "Generated version metadata/identity wrong");
            var ui = SltCompiler.ReadDialog(ModuleResource(output, 5, 100, 1031));
            Check(ui.Title.Text == "Synchronizace adresářů", "Synthetic module text lost");
            Check(ui.Charset == 1 && (ui.ExStyle & 0x402000) == 0, "Latin module has unexpected RTL/font settings");
            byte[] before = File.ReadAllBytes(output); DateTime modified = File.GetLastWriteTimeUtc(output);
            SltCompiler.BuildLanguageModule(englishPath, englishModule, archive, contextPath, output, "german", 1031, comment);
            Check(before.SequenceEqual(File.ReadAllBytes(output)) && modified == File.GetLastWriteTimeUtc(output), "Unchanged language module rebuilt/nondeterministic");
            Reject(() => SltCompiler.BuildLanguageModule(englishPath, englishModule, archive, contextPath, output, "german", 1032, comment), "Catalog/SLT LANGID mismatch accepted");
            Reject(() => SltCompiler.BuildLanguageModule(englishPath, englishModule, archive, contextPath, output, "german", 1031, "Different"), "Catalog/SLT comment mismatch accepted");
            Reject(() => SltCompiler.BuildLanguageModule(englishPath, englishModule, archive, contextPath, output, "../outside", 1031, comment), "Invalid module name accepted");
            Reject(() => SltCompiler.BuildLanguageModule(englishPath, englishModule, archive, contextPath, archive, "german", 1031, comment), "Input overwritten by module generation");
            Check(before.SequenceEqual(File.ReadAllBytes(output)), "Rejected module build changed last good output");
            string rtl = Path.Combine(folder, "arabic.slg");
            Text(archive, source.Replace("LANGID,1029", "LANGID,1025").Replace("Česká verze", comment));
            SltCompiler.BuildLanguageModule(englishPath, englishModule, archive, contextPath, rtl, "arabic", 1025, comment);
            var arabic = SltCompiler.ReadDialog(ModuleResource(rtl, 5, 100, 1025));
            Check((arabic.ExStyle & 0x2000) != 0 && (arabic.ExStyle & 0x400000) == 0, "RTL reading mirrored physical panes");
            Check(arabic.Rect.SequenceEqual(ui.Rect) && arabic.Controls.Select(c => c.Id).SequenceEqual(ui.Controls.Select(c => c.Id)), "RTL generation changed layout/control identity");
            Check(arabic.Controls.Where(c => c.Class.Ordinal == 0x80 || c.Class.Ordinal == 0x82).All(c => (c.ExStyle & 0x2000) != 0), "RTL captions lack reading direction");
            Check(arabic.Controls.Where(c => c.Class.Ordinal == 0x81 || c.Class.Text == "ComboBox").All(c => (c.ExStyle & 0x402000) == 0), "RTL reordered path editors");
            return checks + " multilingual module checks passed";
        }
        public static string Run(string englishPath, string archivePath, string contextPath, string folder)
        {
            checks = 0; Directory.CreateDirectory(folder);
            var original = SltCompiler.English(File.ReadAllBytes(englishPath));
            byte[] archiveBytes = File.ReadAllBytes(archivePath);
            string originalText = SltCompiler.Utf8.GetString(archiveBytes).TrimStart('\ufeff');
            string output = Path.Combine(folder, "compiled.res");
            SltCompiler.Compile(englishPath, archivePath, contextPath, output);
            byte[] first = File.ReadAllBytes(output); DateTime modified = File.GetLastWriteTimeUtc(output);
            SltCompiler.Compile(englishPath, archivePath, contextPath, output);
            Check(first.SequenceEqual(File.ReadAllBytes(output)), "Nondeterministic compile");
            Check(modified == File.GetLastWriteTimeUtc(output), "Unchanged compile rewrote output");
            string metadataPath = Path.Combine(folder, "metadata.res");
            File.WriteAllBytes(metadataPath, SltCompiler.WriteResources(original.Where(r => r.Type == 16)));
            SltCompiler.CompileWithMetadata(englishPath, archivePath, contextPath, metadataPath, metadataPath);
            byte[] combined = File.ReadAllBytes(metadataPath);
            var combinedResources = SltCompiler.ReadResources(combined);
            Check(combinedResources.Count == original.Count && combinedResources.Single(r => r.Type == 16).Data.SequenceEqual(original.Single(r => r.Type == 16).Data), "Metadata merge dropped/changed a resource");
            SltCompiler.CompileWithMetadata(englishPath, archivePath, contextPath, metadataPath, metadataPath);
            Check(combined.SequenceEqual(File.ReadAllBytes(metadataPath)), "Incremental metadata merge duplicated UI");
            string unicodePath = Path.Combine(folder, "žluťoučký 漢字", new String('x', 80), new String('y', 80), new String('z', 80), "česká data.res");
            SltCompiler.Compile(englishPath, archivePath, contextPath, unicodePath);
            Check(first.SequenceEqual(File.ReadAllBytes(unicodePath)) && Path.GetFullPath(unicodePath).Length > 260, "Long/Unicode build path failed");
            var compiled = SltCompiler.ReadResources(first);
            Check(compiled.All(r => r.Language == 1029 && (r.Type == 5 || r.Type == 6)), "Wrong generated resource inventory/language");
            Check(compiled.Where(r => r.Type == 5).SelectMany(r => SltCompiler.ReadDialog(r.Data).Controls).All(c => c.Id < 60000 || c.Id == UInt32.MaxValue), "Proxy ID escaped into production");
            Reject(() => SltCompiler.CheckTokens("%s %d", "%d %s"), "Reordered printf arguments accepted");
            SltCompiler.CheckTokens("{files} {dirs}", "{dirs} {files}"); checks++;
            string bad = Path.Combine(folder, "bad.slt");
            string[] corrupted = {
                originalText.Replace("LANGID,1029", "LANGID,1033"),
                originalText.Replace("VERSION,\"0,4,1,197\"", "VERSION,\"0,4,9,197\""),
                originalText.Replace("{overwrites}", "{overwrite}"),
                originalText.Replace("AUTHOR,\"Michal Várady\"", "AUTHOR,\"Different\""),
                originalText.Replace("60000,8,9,52,10,1,\"&Levý adresář:\"\r\n", ""),
                originalText.Replace("[DIALOG 100]", "[DIALOG 101]"),
                originalText.Replace("LANGID,1029", "LANGID,1029\r\nLANGID,1029"),
                originalText.Replace("&Levý adresář:", "bad\\q"),
                originalText.Replace("&Levý adresář:", "bad\\x0000"),
                originalText.Replace("&Levý adresář:", "bad\\xD800"),
                originalText.Replace("60000,8,9,52,10,1,", "60001,8,9,52,10,1,"),
                originalText.Replace("610,490,1,", "610,99999,1,")
            };
            foreach (string content in corrupted)
            {
                Check(content != originalText, "Stale negative test fixture"); Text(bad, content);
                Reject(() => SltCompiler.Compile(englishPath, bad, contextPath, output), "Corrupt archive accepted");
                Check(first.SequenceEqual(File.ReadAllBytes(output)), "Failure changed the last good output");
            }
            File.WriteAllBytes(bad, new byte[] { 255, 255 });
            Reject(() => SltCompiler.Compile(englishPath, bad, contextPath, output), "Invalid UTF-8 accepted");
            string wrongContext = Path.Combine(folder, "wrong.sha256"); Text(wrongContext, new String('0', 64));
            Reject(() => SltCompiler.Compile(englishPath, archivePath, wrongContext, output), "Stale English context accepted");
            Reject(() => SltCompiler.Compile(englishPath, archivePath, contextPath, archivePath), "Input overwrite accepted");
            string truncated = Path.Combine(folder, "truncated.res"); File.WriteAllBytes(truncated, File.ReadAllBytes(englishPath).Take(100).ToArray());
            Reject(() => SltCompiler.Compile(truncated, archivePath, contextPath, output), "Truncated resource accepted");

            var edited = SltCompiler.ReadArchive(archiveBytes);
            string unicode = "Profil 🌟 漢字 – žluťoučký \"text\" C:\\data\nřádek\t2";
            edited.Dialogs[595][0].Text = unicode;
            edited.Dialogs[595][1].Text = ""; // intentional empty translation, never an English fallback
            string editPath = Path.Combine(folder, "edited.slt");
            File.WriteAllBytes(editPath, SltCompiler.WriteArchive(edited, original));
            SltCompiler.Compile(englishPath, editPath, contextPath, output);
            var unicodeDialog = SltCompiler.ReadDialog(SltCompiler.ReadResources(File.ReadAllBytes(output)).Single(r => r.Type == 5 && r.Id == 595).Data);
            Check(unicodeDialog.Title.Text == unicode && unicodeDialog.Controls[0].Text.Text == "", "Unicode/quotes/escapes/empty translation lost");

            string sameArchive = Path.Combine(folder, "same.slt"), sameContext = Path.Combine(folder, "same.sha256"), sameReport = Path.Combine(folder, "same.txt");
            SltCompiler.Rebase(englishPath, englishPath, archivePath, contextPath, sameArchive, sameContext, sameReport);
            Check(archiveBytes.SequenceEqual(File.ReadAllBytes(sameArchive)), "No-change rebase altered archive bytes/states");
            Reject(() => SltCompiler.Rebase(englishPath, englishPath, archivePath, contextPath, sameArchive, sameContext, sameReport), "Rebase overwrote an existing archive");

            var changed = SltCompiler.English(File.ReadAllBytes(englishPath));
            SetString(changed.Single(r => r.Type == 6 && r.Id == 51), 803, "Changed {files}");
            SetString(changed.Single(r => r.Type == 6 && r.Id == 52), 823, "Added {files}");
            SetString(changed.Single(r => r.Type == 6 && r.Id == 25), 394, "");
            var profile = changed.Single(r => r.Type == 5 && r.Id == 595);
            var dialog = SltCompiler.ReadDialog(profile.Data);
            var cancel = dialog.Controls.Single(c => c.Id == 2);
            cancel.Rect[2]++; cancel.Style ^= 0x100; // changed layout/style uses new English geometry, retains translated text
            dialog.Controls.Insert(0, new SltCompiler.Control { Id = 59000, Class = new SltCompiler.Field { Ordinal = 130 }, Text = new SltCompiler.Field { Text = "Added label" }, Rect = new short[] { 7, 7, 30, 8 } });
            profile.Data = SltCompiler.WriteDialog(dialog);
            string changedPath = Path.Combine(folder, "changed.res"); File.WriteAllBytes(changedPath, SltCompiler.WriteResources(changed));
            Reject(() => SltCompiler.Compile(changedPath, archivePath, contextPath, output), "English change built with stale archive/context");
            string newArchive = Path.Combine(folder, "rebased.slt"), newContext = Path.Combine(folder, "rebased.sha256"), newReport = Path.Combine(folder, "rebased.txt");
            SltCompiler.Rebase(englishPath, changedPath, archivePath, contextPath, newArchive, newContext, newReport);
            var rebased = SltCompiler.ReadArchive(File.ReadAllBytes(newArchive));
            Check(rebased.Strings[803].Text == "Changed {files}" && rebased.Strings[803].State == 0, "Changed English text kept stale translation");
            Check(rebased.Strings[823].Text == "Added {files}" && rebased.Strings[823].State == 0 && !rebased.Strings.ContainsKey(394), "Added/removed strings rebased incorrectly");
            Check(rebased.Strings[821].Text == "czech", "Unchanged special help-language translation was lost");
            Check(rebased.Dialogs[595][2].Text == dialog.Controls[1].Text.Text && rebased.Dialogs[595][2].State == 0, "Anonymous controls were guessed across insertion");
            var cancelRow = rebased.Dialogs[595].Skip(1).Single(r => r.Numbers[0] == 2);
            Check(cancelRow.Text == "Zrušit" && cancelRow.Numbers[3] == cancel.Rect[2], "Stable named control translation/changed geometry lost");
            string report = File.ReadAllText(newReport);
            Check(report.Contains("RESET string 803") && report.Contains("REMOVED string 394") && report.Contains("STYLE control 595/2"), "Rebase review report incomplete");
            SltCompiler.Compile(changedPath, newArchive, newContext, output);
            var result = SltCompiler.ReadDialog(SltCompiler.ReadResources(File.ReadAllBytes(output)).Single(r => r.Type == 5 && r.Id == 595).Data);
            Check(result.Controls.Single(c => c.Id == 2).Style == cancel.Style, "New English style not inherited");
            Reject(() => SltCompiler.Rebase(englishPath, changedPath, archivePath, wrongContext, Path.Combine(folder,"invalid.slt"), Path.Combine(folder,"invalid.sha256"), Path.Combine(folder,"invalid.txt")), "Rebase accepted mismatched previous English context");
            Check(!File.Exists(Path.Combine(folder,"invalid.slt")), "Failed rebase wrote partial archive");
            var versionOnly = SltCompiler.English(File.ReadAllBytes(englishPath));
            byte[] versionData = versionOnly.Single(r => r.Type == 16).Data;
            // Standard fixed-info offset follows the root UTF-16 key, aligned to DWORD.
            int fixedInfo = (6 + SltCompiler.Utf16.GetByteCount("VS_VERSION_INFO\0") + 3) & ~3;
            Buffer.BlockCopy(BitConverter.GetBytes((uint)(2 * 65536 + 197)), 0, versionData, fixedInfo + 12, 4);
            string versionPath = Path.Combine(folder,"version.res"); File.WriteAllBytes(versionPath,SltCompiler.WriteResources(versionOnly));
            string versionArchive = Path.Combine(folder,"version.slt"), versionContext = Path.Combine(folder,"version.sha256");
            SltCompiler.Rebase(englishPath,versionPath,archivePath,contextPath,versionArchive,versionContext,Path.Combine(folder,"version.txt"));
            var updatedVersion = SltCompiler.ReadArchive(File.ReadAllBytes(versionArchive));
            Check(updatedVersion.Export["VERSION"] == "0,4,2,197" && updatedVersion.Strings[821].Text == "czech", "Version-only rebase lost translation");
            Check(SltCompiler.Translate(original,SltCompiler.ReadArchive(archiveBytes)).SelectMany(r => r.Data).SequenceEqual(SltCompiler.Translate(versionOnly,updatedVersion).SelectMany(r => r.Data)), "Version-only rebase changed UI bytes");
            return checks + " SLT compiler/rebase checks passed";
        }
    }
}
