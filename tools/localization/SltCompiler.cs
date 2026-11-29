// SPDX-FileCopyrightText: 2026 Michal Várady
// SPDX-License-Identifier: GPL-2.0-or-later
// Build-time resource conversion only. This code is not linked into the plugin.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace DirectorySync.Localization
{
    public static class SltCompiler
    {
        internal static readonly Encoding Utf8 = new UTF8Encoding(false, true);
        internal static readonly Encoding Utf16 = new UnicodeEncoding(false, false, true);
        internal sealed class Resource
        {
            internal ushort Type, Id, Language, Flags;
            internal uint DataVersion, Version, Characteristics;
            internal byte[] Data;
        }
        internal sealed class Field
        {
            internal string Text = "";
            internal ushort? Ordinal;
        }
        internal sealed class Control
        {
            internal uint Help, ExStyle, Style, Id;
            internal short[] Rect;
            internal Field Class, Text;
        }
        internal sealed class Dialog
        {
            internal uint Help, ExStyle, Style;
            internal short[] Rect;
            internal Field Menu, Class, Title, Font;
            internal ushort Point, Weight;
            internal byte Italic, Charset;
            internal List<Control> Controls = new List<Control>();
        }
        internal sealed class Row
        {
            internal int[] Numbers;
            internal int State;
            internal string Text;
        }
        internal sealed class Archive
        {
            internal Dictionary<string, string> Export = new Dictionary<string, string>();
            internal Dictionary<string, string> Translation = new Dictionary<string, string>();
            internal Dictionary<int, List<Row>> Dialogs = new Dictionary<int, List<Row>>();
            internal SortedDictionary<int, Row> Strings = new SortedDictionary<int, Row>();
            internal int StringSections;
        }
        static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidDataException(message);
        }
        static int Align(int value) { return checked((value + 3) & ~3); }
        static void Pad(BinaryWriter writer)
        {
            while (writer.BaseStream.Position % 4 != 0) writer.Write((byte)0);
        }
        static BinaryReader Reader(byte[] bytes) { return new BinaryReader(new MemoryStream(bytes), Utf16); }
        static Field ReadField(BinaryReader reader)
        {
            ushort word = reader.ReadUInt16();
            if (word == 65535) return new Field { Ordinal = reader.ReadUInt16() };
            var bytes = new List<byte>();
            while (word != 0)
            {
                bytes.Add((byte)word); bytes.Add((byte)(word >> 8));
                word = reader.ReadUInt16();
            }
            return new Field { Text = Utf16.GetString(bytes.ToArray()) };
        }
        static void WriteField(BinaryWriter writer, Field value)
        {
            if (value.Ordinal.HasValue) { writer.Write((ushort)65535); writer.Write(value.Ordinal.Value); }
            else { Require(!value.Text.Contains('\0'), "NUL in resource text"); writer.Write(Utf16.GetBytes(value.Text)); writer.Write((ushort)0); }
        }
        static short[] ReadRect(BinaryReader reader)
        {
            return new[] { reader.ReadInt16(), reader.ReadInt16(), reader.ReadInt16(), reader.ReadInt16() };
        }
        static void WriteRect(BinaryWriter writer, short[] rect) { foreach (short value in rect) writer.Write(value); }
        internal static Dialog ReadDialog(byte[] bytes)
        {
            using (var reader = Reader(bytes))
            {
                Require(reader.ReadUInt16() == 1 && reader.ReadUInt16() == 65535, "Only DIALOGEX is supported");
                var dialog = new Dialog { Help = reader.ReadUInt32(), ExStyle = reader.ReadUInt32(), Style = reader.ReadUInt32() };
                int count = reader.ReadUInt16();
                dialog.Rect = ReadRect(reader); dialog.Menu = ReadField(reader); dialog.Class = ReadField(reader); dialog.Title = ReadField(reader);
                if ((dialog.Style & 0x40) != 0)
                {
                    dialog.Point = reader.ReadUInt16(); dialog.Weight = reader.ReadUInt16();
                    dialog.Italic = reader.ReadByte(); dialog.Charset = reader.ReadByte(); dialog.Font = ReadField(reader);
                }
                for (int index = 0; index < count; index++)
                {
                    reader.BaseStream.Position = Align((int)reader.BaseStream.Position);
                    var control = new Control { Help = reader.ReadUInt32(), ExStyle = reader.ReadUInt32(), Style = reader.ReadUInt32(), Rect = ReadRect(reader), Id = reader.ReadUInt32() };
                    control.Class = ReadField(reader); control.Text = ReadField(reader);
                    Require(reader.ReadUInt16() == 0, "Control creation data requires explicit compiler support");
                    dialog.Controls.Add(control);
                }
                Require(reader.BaseStream.Length - reader.BaseStream.Position <= 3, "Unexpected dialog trailing data");
                while (reader.BaseStream.Position < reader.BaseStream.Length) Require(reader.ReadByte() == 0, "Nonzero dialog padding");
                return dialog;
            }
        }
        internal static byte[] WriteDialog(Dialog dialog)
        {
            using (var stream = new MemoryStream())
            using (var writer = new BinaryWriter(stream, Utf16, true))
            {
                writer.Write((ushort)1); writer.Write((ushort)65535); writer.Write(dialog.Help); writer.Write(dialog.ExStyle); writer.Write(dialog.Style);
                writer.Write(checked((ushort)dialog.Controls.Count)); WriteRect(writer, dialog.Rect);
                WriteField(writer, dialog.Menu); WriteField(writer, dialog.Class); WriteField(writer, dialog.Title);
                if ((dialog.Style & 0x40) != 0)
                {
                    writer.Write(dialog.Point); writer.Write(dialog.Weight); writer.Write(dialog.Italic); writer.Write(dialog.Charset); WriteField(writer, dialog.Font);
                }
                foreach (Control control in dialog.Controls)
                {
                    Pad(writer); writer.Write(control.Help); writer.Write(control.ExStyle); writer.Write(control.Style);
                    WriteRect(writer, control.Rect); writer.Write(control.Id); WriteField(writer, control.Class); WriteField(writer, control.Text); writer.Write((ushort)0);
                }
                return stream.ToArray();
            }
        }
        internal static List<Resource> ReadResources(byte[] bytes)
        {
            var result = new List<Resource>();
            using (var reader = Reader(bytes))
            {
                while (reader.BaseStream.Position < bytes.Length)
                {
                    int start = (int)reader.BaseStream.Position;
                    int size = checked((int)reader.ReadUInt32()), header = checked((int)reader.ReadUInt32());
                    Require(header >= 32 && header % 4 == 0 && (long)start + header + size <= bytes.Length, "Truncated .res record");
                    Field type = ReadField(reader), id = ReadField(reader);
                    Require(type.Ordinal.HasValue && id.Ordinal.HasValue, "Only numeric resource names/types are supported");
                    Require(reader.BaseStream.Position <= start + header - 16, "Invalid .res header");
                    reader.BaseStream.Position = Align((int)reader.BaseStream.Position);
                    var resource = new Resource { Type = type.Ordinal.Value, Id = id.Ordinal.Value, DataVersion = reader.ReadUInt32(), Flags = reader.ReadUInt16(), Language = reader.ReadUInt16(), Version = reader.ReadUInt32(), Characteristics = reader.ReadUInt32() };
                    reader.BaseStream.Position = start + header;
                    resource.Data = reader.ReadBytes(size);
                    if (resource.Type != 0 || size != 0)
                    {
                        Require(!result.Any(r => r.Type == resource.Type && r.Id == resource.Id && r.Language == resource.Language), "Duplicate resource");
                        result.Add(resource);
                    }
                    reader.BaseStream.Position = Align(checked(start + header + size));
                    Require(reader.BaseStream.Position <= bytes.Length, "Truncated .res alignment");
                }
            }
            return result;
        }
        internal static byte[] WriteResources(IEnumerable<Resource> resources)
        {
            using (var stream = new MemoryStream())
            using (var writer = new BinaryWriter(stream, Utf16, true))
            {
                writer.Write(new byte[] { 0,0,0,0,32,0,0,0,255,255,0,0,255,255,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0 });
                foreach (Resource resource in resources.OrderBy(r => r.Type).ThenBy(r => r.Id).ThenBy(r => r.Language))
                {
                    writer.Write(resource.Data.Length); writer.Write(32); writer.Write((ushort)65535); writer.Write(resource.Type);
                    writer.Write((ushort)65535); writer.Write(resource.Id); writer.Write(resource.DataVersion); writer.Write(resource.Flags);
                    writer.Write(resource.Language); writer.Write(resource.Version); writer.Write(resource.Characteristics);
                    writer.Write(resource.Data); Pad(writer);
                }
                return stream.ToArray();
            }
        }
        internal static List<Resource> English(byte[] bytes)
        {
            var resources = ReadResources(bytes);
            Require(resources.Count(r => r.Type == 16) == 1, "English input must have exactly one VERSIONINFO");
            Require(resources.All(r => r.Type == 5 || r.Type == 6 || r.Type == 16), "New resource type requires explicit compiler support");
            Require(resources.All(r => r.Language == 0x409), "English resource language must be 1033");
            Require(resources.Any(r => r.Type == 5) && resources.Any(r => r.Type == 6), "English UI is missing");
            return resources;
        }
        internal static string Version(List<Resource> resources)
        {
            using (var reader = Reader(resources.Single(r => r.Type == 16).Data))
            {
                reader.ReadUInt16(); Require(reader.ReadUInt16() == 52 && reader.ReadUInt16() == 0, "Invalid fixed version information");
                Require(ReadField(reader).Text == "VS_VERSION_INFO", "Invalid version key");
                reader.BaseStream.Position = Align((int)reader.BaseStream.Position);
                Require(reader.ReadUInt32() == 0xfeef04bd, "Invalid fixed version signature"); reader.ReadUInt32();
                uint high = reader.ReadUInt32(), low = reader.ReadUInt32();
                return String.Join(",", high >> 16, high & 65535, low >> 16, low & 65535);
            }
        }
        internal static string Digest(List<Resource> resources)
        {
            using (var hash = SHA256.Create()) return Convert.ToHexString(hash.ComputeHash(WriteResources(resources.Where(r => r.Type != 16)))).ToLowerInvariant();
        }
        static void CheckContext(List<Resource> resources, string context)
        {
            Require(Regex.IsMatch(context.Trim(), "^[a-f0-9]{64}$") && Digest(resources) == context.Trim(), "English UI changed: explicitly rebase/review the SLT archive and its English context before building");
        }
        internal static string Decode(string text)
        {
            var result = new StringBuilder();
            for (int index = 0; index < text.Length; index++)
            {
                char value = text[index];
                if (value != '\\') { Require(value != '\0', "NUL in SLT text"); result.Append(value); continue; }
                Require(++index < text.Length, "Incomplete SLT escape"); value = text[index];
                switch (value)
                {
                    case '\\': case '"': case '\'': case '?': result.Append(value); break;
                    case 'a': result.Append('\a'); break; case 'b': result.Append('\b'); break;
                    case 'f': result.Append('\f'); break; case 'n': result.Append('\n'); break;
                    case 'r': result.Append('\r'); break; case 't': result.Append('\t'); break; case 'v': result.Append('\v'); break;
                    case 'x': case 'X':
                        int start = index + 1;
                        while (index + 1 < text.Length && index + 1 - start < 4 && Uri.IsHexDigit(text[index + 1])) index++;
                        Require(index >= start, "Empty hexadecimal SLT escape");
                        char decoded = (char)Int32.Parse(text.Substring(start, index - start + 1), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
                        Require(decoded != 0, "NUL in SLT escape"); result.Append(decoded); break;
                    default: throw new InvalidDataException("Unknown SLT escape: \\" + value);
                }
            }
            Utf16.GetBytes(result.ToString()); // reject unpaired surrogates instead of replacement characters
            return result.ToString();
        }
        internal static string Encode(string text)
        {
            var result = new StringBuilder();
            foreach (char value in text)
            {
                switch (value)
                {
                    case '\\': result.Append("\\\\"); break; case '\a': result.Append("\\a"); break;
                    case '\b': result.Append("\\b"); break; case '\f': result.Append("\\f"); break;
                    case '\n': result.Append("\\n"); break; case '\r': result.Append("\\r"); break;
                    case '\t': result.Append("\\t"); break; case '\v': result.Append("\\v"); break;
                    case '\ufffe': case '\ufeff': case '\uffff': result.Append("\\x" + ((int)value).ToString("X4")); break;
                    default: Require(value != 0, "NUL in SLT text"); result.Append(value); break;
                }
            }
            return result.ToString();
        }
        internal static Archive ReadArchive(byte[] bytes)
        {
            string content = Utf8.GetString(bytes).TrimStart('\ufeff');
            var archive = new Archive(); var sections = new HashSet<string>();
            string section = null; List<Row> dialog = null;
            foreach (string line in content.Replace("\r\n", "\n").Split('\n'))
            {
                if (line.Length == 0) continue;
                if (line.StartsWith("[") && line.EndsWith("]"))
                {
                    section = line.Substring(1, line.Length - 2); Require(sections.Add(section), "Duplicate SLT section");
                    dialog = null;
                    if (section.StartsWith("DIALOG "))
                    {
                        int id = Int32.Parse(section.Substring(7), CultureInfo.InvariantCulture);
                        Require(id > 0 && id <= 65535 && !archive.Dialogs.ContainsKey(id), "Invalid/duplicate dialog identity");
                        dialog = new List<Row>(); archive.Dialogs.Add(id, dialog);
                    }
                    else if (Regex.IsMatch(section, "^STRINGTABLE [0-9]+$")) archive.StringSections++;
                    else Require(section == "EXPORTINFO" || section == "TRANSLATION", "Unsupported SLT section: " + section);
                    continue;
                }
                Require(section != null, "SLT data outside a section");
                if (section == "EXPORTINFO" || section == "TRANSLATION")
                {
                    int comma = line.IndexOf(','); Require(comma > 0, "Malformed SLT metadata");
                    string key = line.Substring(0, comma), value = line.Substring(comma + 1);
                    if (value.StartsWith("\"")) { Require(value.Length >= 2 && value.EndsWith("\""), "Malformed quoted metadata"); value = value.Substring(1, value.Length - 2); }
                    var target = section == "EXPORTINFO" ? archive.Export : archive.Translation;
                    Require(!target.ContainsKey(key), "Duplicate metadata key"); target.Add(key, value);
                    continue;
                }
                int quote = line.IndexOf(",\"", StringComparison.Ordinal);
                Require(quote > 0 && line.EndsWith("\""), "Malformed SLT UI row");
                int[] numbers = line.Substring(0, quote).Split(',').Select(s => Int32.Parse(s, CultureInfo.InvariantCulture)).ToArray();
                Require(numbers.Length >= 2 && (numbers.Last() == 0 || numbers.Last() == 1), "Invalid SLT translation state");
                var row = new Row { Numbers = numbers.Take(numbers.Length - 1).ToArray(), State = numbers.Last(), Text = Decode(line.Substring(quote + 2, line.Length - quote - 3)) };
                if (dialog != null)
                {
                    Require(row.Numbers.Length == (dialog.Count == 0 ? 2 : 5), "Malformed dialog row"); dialog.Add(row);
                }
                else
                {
                    Require(row.Numbers.Length == 1 && row.Numbers[0] >= 0 && row.Numbers[0] <= 65535 && !archive.Strings.ContainsKey(row.Numbers[0]), "Invalid/duplicate string identity");
                    archive.Strings.Add(row.Numbers[0], row);
                }
            }
            Require(archive.Export.Keys.OrderBy(s => s).SequenceEqual(new[] { "PROJECTNAME", "TEXTVERSION", "VERSION" }), "Invalid export metadata keys");
            Require(archive.Translation.Count == 4 && archive.Translation.TryGetValue("LANGID", out string language) &&
                UInt16.TryParse(language, NumberStyles.None, CultureInfo.InvariantCulture, out ushort languageId) && languageId != 0 && languageId != 1033 &&
                archive.Translation.TryGetValue("AUTHOR", out string author) && author == "Michal Várady" &&
                archive.Translation.TryGetValue("WEB", out string web) && web == "github.com/majklvi/salamander-directory-sync" &&
                archive.Translation.TryGetValue("COMMENT", out string comment) && !String.IsNullOrWhiteSpace(comment) &&
                (language != "1029" || comment == "Česká verze"), "Invalid translation language/author/web/comment metadata");
            return archive;
        }
        internal static Dictionary<int, string> ReadStrings(List<Resource> resources)
        {
            var result = new Dictionary<int, string>();
            foreach (Resource resource in resources.Where(r => r.Type == 6))
            using (var reader = Reader(resource.Data))
            {
                for (int index = 0; index < 16; index++)
                {
                    int size = reader.ReadUInt16(); byte[] text = reader.ReadBytes(size * 2);
                    Require(text.Length == size * 2, "Truncated string table");
                    if (size != 0) result.Add((resource.Id - 1) * 16 + index, Utf16.GetString(text));
                }
                Require(reader.BaseStream.Position == reader.BaseStream.Length, "Trailing string-table data");
            }
            return result;
        }
        internal static int ControlKey(Dialog dialog, int index)
        {
            uint id = dialog.Controls[index].Id;
            if (id != UInt32.MaxValue) { Require(id < 60000, "Reserved Translator proxy range used by a named control"); return (int)id; }
            Require(index < 5535, "Too many anonymous controls"); return 60000 + index;
        }
        internal static void CheckTokens(string original, string translated)
        {
            const string pattern = @"\{[^{}]+\}|%(?:\d+\$)?[-+#0 ]*(?:\d+|\*)?(?:\.(?:\d+|\*))?(?:hh|ll|I64|[hljztL])?[diouxXfFeEgGaAcspn%]";
            var source = Regex.Matches(original, pattern).Select(m => m.Value).ToArray();
            var target = Regex.Matches(translated, pattern).Select(m => m.Value).ToArray();
            Require(source.Where(s => s.StartsWith("{")).OrderBy(s => s).SequenceEqual(target.Where(s => s.StartsWith("{")).OrderBy(s => s)) &&
                source.Where(s => s.StartsWith("%")).SequenceEqual(target.Where(s => s.StartsWith("%"))), "Translation changes formatting placeholders or printf argument order");
        }
        internal static List<Resource> Translate(List<Resource> english, Archive archive)
        {
            Require(archive.Export["VERSION"] == Version(english), "SLT version differs from the English resource version; rebase explicitly");
            Require(archive.Dialogs.Keys.OrderBy(i => i).SequenceEqual(english.Where(r => r.Type == 5).Select(r => (int)r.Id).OrderBy(i => i)), "Dialog inventory differs from English");
            var strings = ReadStrings(english);
            Require(archive.StringSections == english.Count(r => r.Type == 6) && archive.Strings.Keys.SequenceEqual(strings.Keys.OrderBy(i => i)), "String inventory differs from English");
            foreach (int key in strings.Keys) CheckTokens(strings[key], archive.Strings[key].Text);
            var result = new List<Resource>();
            foreach (Resource source in english.Where(r => r.Type != 16))
            {
                byte[] translated;
                if (source.Type == 5)
                {
                    Dialog dialog = ReadDialog(source.Data); var rows = archive.Dialogs[source.Id];
                    Require(rows.Count == dialog.Controls.Count + 1, "Dialog control inventory differs");
                    CheckTokens(dialog.Title.Text, rows[0].Text); dialog.Title = new Field { Text = rows[0].Text };
                    dialog.Rect[2] = Dimension(rows[0].Numbers[0]); dialog.Rect[3] = Dimension(rows[0].Numbers[1]);
                    var keys = new HashSet<int>();
                    for (int index = 0; index < dialog.Controls.Count; index++)
                    {
                        var control = dialog.Controls[index]; Row row = rows[index + 1]; int key = ControlKey(dialog, index);
                        Require(keys.Add(key) && row.Numbers[0] == key, "Dialog control identity/order differs; rebase explicitly");
                        if (control.Text.Ordinal.HasValue) Require(row.Text.Length == 0, "Ordinal control text cannot become translated text");
                        else { CheckTokens(control.Text.Text, row.Text); control.Text = new Field { Text = row.Text }; }
                        control.Rect = new[] { checked((short)row.Numbers[1]), checked((short)row.Numbers[2]), Dimension(row.Numbers[3]), Dimension(row.Numbers[4]) };
                    }
                    translated = WriteDialog(dialog);
                }
                else
                {
                    using (var stream = new MemoryStream())
                    using (var writer = new BinaryWriter(stream, Utf16, true))
                    {
                        for (int index = 0; index < 16; index++)
                        {
                            int key = (source.Id - 1) * 16 + index;
                            string text = archive.Strings.TryGetValue(key, out Row row) ? row.Text : "";
                            byte[] bytes = Utf16.GetBytes(text); Require(!text.Contains('\0'), "NUL in translated string");
                            writer.Write(checked((ushort)(bytes.Length / 2))); writer.Write(bytes);
                        }
                        translated = stream.ToArray();
                    }
                }
                result.Add(new Resource { Type = source.Type, Id = source.Id, Language = UInt16.Parse(archive.Translation["LANGID"], CultureInfo.InvariantCulture), Flags = source.Flags, DataVersion = source.DataVersion, Version = source.Version, Characteristics = source.Characteristics, Data = translated });
            }
            return result;
        }
        static short Dimension(int value) { Require(value >= 0, "Negative dialog dimension"); return checked((short)value); }
        internal static void WriteIfChanged(string path, byte[] bytes)
        {
            if (File.Exists(path) && File.ReadAllBytes(path).SequenceEqual(bytes)) return;
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path)));
            string temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try { File.WriteAllBytes(temporary, bytes); File.Move(temporary, path, true); }
            finally { if (File.Exists(temporary)) File.Delete(temporary); }
        }
        public static string Context(string englishRes)
        {
            return Digest(English(File.ReadAllBytes(englishRes))) + "\n";
        }
        public static void Compile(string englishRes, string archivePath, string contextPath, string output)
        {
            CompileWithMetadata(englishRes, archivePath, contextPath, output, null);
        }
        public static void CompileWithMetadata(string englishRes, string archivePath, string contextPath, string output, string metadataResource)
        {
            Require(new[] { englishRes, archivePath, contextPath }.All(p => !String.Equals(Path.GetFullPath(p), Path.GetFullPath(output), StringComparison.OrdinalIgnoreCase)), "Output must not replace an input");
            List<Resource> english = English(File.ReadAllBytes(englishRes)); CheckContext(english, File.ReadAllText(contextPath, Utf8));
            Archive archive = ReadArchive(File.ReadAllBytes(archivePath));
            List<Resource> translated = Translate(english, archive);
            if (!String.IsNullOrEmpty(metadataResource))
            {
                // The RC task owns this intermediate. It may contain the last
                // combined UI when RC is up to date; retain only VERSIONINFO.
                var metadata = ReadResources(File.ReadAllBytes(metadataResource));
                Require(metadata.All(r => r.Type == 5 || r.Type == 6 || r.Type == 16) && metadata.Count(r => r.Type == 16) == 1 && Version(metadata) == Version(english), "Translation metadata version differs from English");
                translated.Add(metadata.Single(r => r.Type == 16));
            }
            byte[] result = WriteResources(translated);
            WriteIfChanged(output, result);
        }
        sealed class VersionNode
        {
            internal string Key;
            internal ushort Type;
            internal byte[] Value;
            internal List<VersionNode> Children = new List<VersionNode>();
        }
        static VersionNode ReadVersionNode(BinaryReader reader)
        {
            int start = checked((int)reader.BaseStream.Position);
            int length = reader.ReadUInt16(), valueLength = reader.ReadUInt16();
            ushort type = reader.ReadUInt16();
            Require(length >= 6 && start + length <= reader.BaseStream.Length, "Invalid VERSIONINFO node");
            string key = ReadField(reader).Text;
            reader.BaseStream.Position = Align((int)reader.BaseStream.Position);
            byte[] value = reader.ReadBytes(valueLength * (type == 1 ? 2 : 1));
            Require(value.Length == valueLength * (type == 1 ? 2 : 1), "Truncated VERSIONINFO value");
            var node = new VersionNode { Key = key, Type = type, Value = value };
            while (Align((int)reader.BaseStream.Position) + 6 <= start + length)
            {
                reader.BaseStream.Position = Align((int)reader.BaseStream.Position);
                node.Children.Add(ReadVersionNode(reader));
            }
            reader.BaseStream.Position = start + length;
            return node;
        }
        static byte[] WriteVersionNode(VersionNode node)
        {
            using (var memory = new MemoryStream())
            using (var writer = new BinaryWriter(memory, Utf16, true))
            {
                writer.Write((ushort)0); writer.Write(checked((ushort)(node.Value.Length / (node.Type == 1 ? 2 : 1)))); writer.Write(node.Type);
                WriteField(writer, new Field { Text = node.Key }); Pad(writer); writer.Write(node.Value);
                foreach (VersionNode child in node.Children) { Pad(writer); writer.Write(WriteVersionNode(child)); }
                int length = checked((int)memory.Length); memory.Position = 0; writer.Write(checked((ushort)length));
                return memory.ToArray();
            }
        }
        static Resource TranslatedVersion(Resource english, Archive archive, string name)
        {
            VersionNode root;
            using (var reader = Reader(english.Data)) root = ReadVersionNode(reader);
            // The unchanged SDK/host queries this fixed English block even for
            // translated modules. VarFileInfo carries the actual UI LANGID.
            var strings = root.Children.Single(n => n.Key == "StringFileInfo").Children.Single(n => n.Key == "040904b0");
            var changes = new Dictionary<string, string> {
                { "InternalName", name.ToUpperInvariant() }, { "OriginalFilename", name.ToUpperInvariant() + ".SLG" },
                { "SLGAuthor", archive.Translation["AUTHOR"] }, { "SLGWeb", archive.Translation["WEB"] },
                { "SLGComment", archive.Translation["COMMENT"] }
            };
            foreach (var pair in changes)
            {
                VersionNode node = strings.Children.Single(n => n.Key == pair.Key);
                node.Value = Utf16.GetBytes(pair.Value + "\0");
            }
            var translation = root.Children.Single(n => n.Key == "VarFileInfo").Children.Single(n => n.Key == "Translation");
            ushort language = UInt16.Parse(archive.Translation["LANGID"], CultureInfo.InvariantCulture);
            translation.Value = BitConverter.GetBytes(language).Concat(BitConverter.GetBytes((ushort)1200)).ToArray();
            return new Resource { Type = 16, Id = english.Id, Language = english.Language, Flags = english.Flags,
                DataVersion = english.DataVersion, Version = english.Version, Characteristics = english.Characteristics, Data = WriteVersionNode(root) };
        }
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        static extern IntPtr BeginUpdateResourceW(string path, bool deleteExisting);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        static extern bool UpdateResourceW(IntPtr update, IntPtr type, IntPtr name, ushort language, byte[] data, uint size);
        [DllImport("kernel32.dll", SetLastError = true)]
        static extern bool EndUpdateResourceW(IntPtr update, bool discard);
        public static void BuildLanguageModule(string englishRes, string englishModule, string archivePath, string contextPath,
            string output, string name, ushort languageId, string comment)
        {
            Require(Regex.IsMatch(name, "^[a-z]+$") && name != "english" && name != "czech", "New language module name is invalid");
            Require(new[] { englishRes, englishModule, archivePath, contextPath }.All(p => !String.Equals(Path.GetFullPath(p), Path.GetFullPath(output), StringComparison.OrdinalIgnoreCase)), "Module output must not replace an input");
            var english = English(File.ReadAllBytes(englishRes)); CheckContext(english, File.ReadAllText(contextPath, Utf8));
            Archive archive = ReadArchive(File.ReadAllBytes(archivePath));
            Require(archive.Translation["LANGID"] == languageId.ToString(CultureInfo.InvariantCulture) && archive.Translation["COMMENT"] == comment,
                "Archive metadata differs from language catalog");
            var translated = Translate(english, archive);
            // Preserve physical left/right panes, arrows, paths and column order.
            // RTL affects text reading, never the synchronization coordinate system.
            foreach (Resource resource in translated.Where(r => r.Type == 5))
            {
                Dialog dialog = ReadDialog(resource.Data); dialog.Charset = 1; // DEFAULT_CHARSET/font linking
                if (languageId == 1025 || languageId == 1037)
                {
                    dialog.ExStyle |= 0x2000; // WS_EX_RTLREADING; deliberately no WS_EX_LAYOUTRTL
                    foreach (Control control in dialog.Controls.Where(c => c.Class.Ordinal == 0x80 || c.Class.Ordinal == 0x82))
                        control.ExStyle |= 0x2000;
                }
                resource.Data = WriteDialog(dialog);
            }
            translated.Add(TranslatedVersion(english.Single(r => r.Type == 16), archive, name));
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(output)));
            string temporary = output + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                File.Copy(englishModule, temporary);
                IntPtr update = BeginUpdateResourceW(temporary, true);
                Require(update != IntPtr.Zero, "Cannot prepare resource-only language module: " + Marshal.GetLastWin32Error());
                bool success = false;
                try
                {
                    foreach (Resource resource in translated)
                        Require(UpdateResourceW(update, (IntPtr)resource.Type, (IntPtr)resource.Id, resource.Language, resource.Data, checked((uint)resource.Data.Length)),
                            "Cannot write language resource: " + Marshal.GetLastWin32Error());
                    success = true;
                }
                finally { Require(EndUpdateResourceW(update, !success), "Cannot finish language module: " + Marshal.GetLastWin32Error()); }
                WriteIfChanged(output, File.ReadAllBytes(temporary));
            }
            finally { if (File.Exists(temporary)) File.Delete(temporary); }
        }
        static Row CopyRow(Row row)
        {
            return new Row { Numbers = (int[])row.Numbers.Clone(), State = row.State, Text = row.Text };
        }
        static Row OriginalRow(Control control, int key)
        {
            return new Row { Numbers = new[] { key }.Concat(control.Rect.Select(n => (int)n)).ToArray(), State = 0, Text = control.Text.Text };
        }
        static string ClassKey(Control control)
        {
            return control.Id.ToString(CultureInfo.InvariantCulture) + ":" + (control.Class.Ordinal.HasValue ? "#" + control.Class.Ordinal.Value : control.Class.Text);
        }
        internal static byte[] WriteArchive(Archive archive, List<Resource> english)
        {
            var text = new StringBuilder("[EXPORTINFO]\r\n");
            foreach (string key in new[] { "PROJECTNAME", "TEXTVERSION", "VERSION" }) text.Append(key).Append(",\"").Append(archive.Export[key]).Append("\"\r\n");
            text.Append("\r\n[TRANSLATION]\r\nLANGID,").Append(archive.Translation["LANGID"]).Append("\r\n");
            foreach (string key in new[] { "AUTHOR", "WEB", "COMMENT" }) text.Append(key).Append(",\"").Append(archive.Translation[key]).Append("\"\r\n");
            text.Append("\r\n");
            Action<Row> write = row => text.Append(String.Join(",", row.Numbers.Select(n => n.ToString(CultureInfo.InvariantCulture)))).Append(',').Append(row.State).Append(",\"").Append(Encode(row.Text)).Append("\"\r\n");
            foreach (var entry in archive.Dialogs.OrderBy(p => p.Key))
            {
                text.Append("[DIALOG ").Append(entry.Key).Append("]\r\n");
                foreach (Row row in entry.Value) write(row);
                text.Append("\r\n");
            }
            int index = 0;
            foreach (Resource resource in english.Where(r => r.Type == 6).OrderBy(r => r.Id))
            {
                text.Append("[STRINGTABLE ").Append(index++).Append("]\r\n");
                foreach (var pair in archive.Strings.Where(p => p.Key / 16 + 1 == resource.Id)) write(pair.Value);
                text.Append("\r\n");
            }
            return new byte[] { 239, 187, 191 }.Concat(Utf8.GetBytes(text.ToString())).ToArray();
        }
        public static void Rebase(string previousEnglishRes, string englishRes, string archivePath, string contextPath, string output, string outputContext, string report)
        {
            string[] outputs = new[] { output, outputContext, report }.Select(Path.GetFullPath).ToArray();
            string[] inputs = new[] { previousEnglishRes, englishRes, archivePath, contextPath }.Select(Path.GetFullPath).ToArray();
            Require(outputs.Distinct(StringComparer.OrdinalIgnoreCase).Count() == 3 && outputs.All(p => !File.Exists(p) && !inputs.Contains(p, StringComparer.OrdinalIgnoreCase)), "Rebase outputs must be three new files, distinct from all inputs");
            var previous = English(File.ReadAllBytes(previousEnglishRes)); var current = English(File.ReadAllBytes(englishRes));
            CheckContext(previous, File.ReadAllText(contextPath, Utf8));
            var oldArchive = ReadArchive(File.ReadAllBytes(archivePath)); Translate(previous, oldArchive);
            var rebased = new Archive { Export = new Dictionary<string, string>(oldArchive.Export), Translation = new Dictionary<string, string>(oldArchive.Translation), StringSections = current.Count(r => r.Type == 6) };
            rebased.Export["PROJECTNAME"] = "dirsync.atp";
            if (rebased.Export["VERSION"] != Version(current)) rebased.Export["TEXTVERSION"] = String.Join(".", Version(current).Split(',').Take(3));
            rebased.Export["VERSION"] = Version(current);
            var notes = new List<string> { "SLT rebase review (LANGID " + oldArchive.Translation["LANGID"] + ")", "Review the archive diff and all entries below before adopting these outputs.", "Added/changed/ambiguous text is reset to English with state 0; no operation is started.", "New context: " + Digest(current), "" };
            var oldDialogs = previous.Where(r => r.Type == 5).ToDictionary(r => r.Id, r => ReadDialog(r.Data));
            foreach (Resource source in current.Where(r => r.Type == 5))
            {
                Dialog dialog = ReadDialog(source.Data); oldDialogs.TryGetValue(source.Id, out Dialog before);
                List<Row> oldRows = before == null ? null : oldArchive.Dialogs[source.Id];
                var rows = new List<Row>();
                Row caption = new Row { Numbers = new[] { (int)dialog.Rect[2], (int)dialog.Rect[3] }, State = 0, Text = dialog.Title.Text };
                if (before != null && before.Title.Text == dialog.Title.Text)
                {
                    caption = CopyRow(oldRows[0]);
                    if (!before.Rect.SequenceEqual(dialog.Rect)) { caption.Numbers = new[] { (int)dialog.Rect[2], (int)dialog.Rect[3] }; notes.Add("LAYOUT dialog " + source.Id); }
                }
                else notes.Add("RESET caption " + source.Id);
                rows.Add(caption);
                bool ambiguousAnonymous = before == null || !before.Controls.Select(ClassKey).SequenceEqual(dialog.Controls.Select(ClassKey));
                var oldControls = before == null ? new Dictionary<int, int>() : Enumerable.Range(0, before.Controls.Count).ToDictionary(i => ControlKey(before, i));
                for (int index = 0; index < dialog.Controls.Count; index++)
                {
                    Control control = dialog.Controls[index]; int key = ControlKey(dialog, index); Row row = OriginalRow(control, key);
                    bool existing = before != null && oldControls.TryGetValue(key, out int unused);
                    if (existing && !(control.Id == UInt32.MaxValue && ambiguousAnonymous))
                    {
                        int oldIndex = oldControls[key]; Control old = before.Controls[oldIndex];
                        if (old.Text.Text == control.Text.Text && old.Text.Ordinal == control.Text.Ordinal && ClassKey(old) == ClassKey(control))
                        {
                            row = CopyRow(oldRows[oldIndex + 1]);
                            if (!old.Rect.SequenceEqual(control.Rect)) { row.Numbers = OriginalRow(control, key).Numbers; notes.Add("LAYOUT control " + source.Id + "/" + key); }
                        }
                        else notes.Add("RESET control " + source.Id + "/" + key);
                        if (old.Style != control.Style || old.ExStyle != control.ExStyle) notes.Add("STYLE control " + source.Id + "/" + key);
                    }
                    else notes.Add("RESET control " + source.Id + "/" + key + (control.Id == UInt32.MaxValue ? " (anonymous identity needs review)" : ""));
                    rows.Add(row);
                }
                if (before != null)
                {
                    if (!previous.Single(r => r.Type == 5 && r.Id == source.Id).Data.SequenceEqual(source.Data)) notes.Add("SOURCE dialog " + source.Id + " (review fonts, styles, layout and identities)");
                    if (before.Style != dialog.Style || before.ExStyle != dialog.ExStyle) notes.Add("STYLE dialog " + source.Id);
                    var keys = Enumerable.Range(0, dialog.Controls.Count).Select(i => ControlKey(dialog, i)).ToHashSet();
                    foreach (int removed in oldControls.Keys.Where(k => !keys.Contains(k))) notes.Add("REMOVED control " + source.Id + "/" + removed);
                }
                rebased.Dialogs.Add(source.Id, rows);
            }
            foreach (int removed in oldDialogs.Keys.Where(k => !rebased.Dialogs.ContainsKey(k))) notes.Add("REMOVED dialog " + removed);
            var oldStrings = ReadStrings(previous); var newStrings = ReadStrings(current);
            foreach (var pair in newStrings.OrderBy(p => p.Key))
            {
                Row row;
                if (oldStrings.TryGetValue(pair.Key, out string original) && original == pair.Value) row = CopyRow(oldArchive.Strings[pair.Key]);
                else { row = new Row { Numbers = new[] { pair.Key }, State = 0, Text = pair.Value }; notes.Add("RESET string " + pair.Key); }
                rebased.Strings.Add(pair.Key, row);
            }
            foreach (int removed in oldStrings.Keys.Where(k => !newStrings.ContainsKey(k))) notes.Add("REMOVED string " + removed);
            Translate(current, rebased); // validate the complete rebased result before writing any output
            WriteIfChanged(output, WriteArchive(rebased, current));
            WriteIfChanged(outputContext, Utf8.GetBytes(Digest(current) + "\n"));
            WriteIfChanged(report, Utf8.GetBytes(String.Join("\n", notes) + "\n"));
        }
    }
}
