# SPDX-FileCopyrightText: 2026 Michal Várady
# SPDX-License-Identifier: GPL-2.0-or-later
"""Independently check the production SLT against compiled EN/CS resources."""
import argparse
from copy import deepcopy
from pathlib import Path
import re

from pe_resources import model

ROOT = Path(__file__).resolve().parents[2]
TRANSLATION = ROOT / "localization/czech"


def quoted(text):
    # Translator's text representation leaves quotation marks literal; this
    # is a line-oriented archive, not CSV (do not use csv.reader here).
    for char, escape in (("\\", "\\\\"), ("\a", "\\a"), ("\b", "\\b"),
                         ("\f", "\\f"), ("\n", "\\n"), ("\r", "\\r"),
                         ("\t", "\\t"), ("\v", "\\v")):
        text = text.replace(char, escape)
    return text


def parse(text):
    sections = {}
    current = None
    for line in text.lstrip("\ufeff").splitlines():
        if not line:
            continue
        if line.startswith("[") and line.endswith("]"):
            current = line[1:-1]
            if current in sections:
                raise ValueError("Duplicate section: " + current)
            sections[current] = []
        elif current is None:
            raise ValueError("Data outside archive section")
        else:
            sections[current].append(line)
    return sections


def ui_rows(rows):
    result = []
    for row in rows:
        prefix, separator, text = row.partition(',"')
        if not separator or not text.endswith('"'):
            raise ValueError("Malformed archive UI row")
        numbers = [int(n) for n in prefix.split(',')]
        if numbers[-1] not in (0, 1):
            raise ValueError("Unexpected translation state")
        result.append((numbers[:-1], text[:-1]))
    return result


def validate(text, english, czech, mapping):
    sections = parse(text)
    if set(sections.get("TRANSLATION", [])) != {
            "LANGID,1029", 'AUTHOR,"Michal Várady"',
            'WEB,"github.com/majklvi/salamander-directory-sync"', 'COMMENT,"Česká verze"'}:
        raise ValueError("Czech LANGID/translation metadata changed")
    if set(sections.get("EXPORTINFO", [])) != {
            'PROJECTNAME,"dirsync.atp"', 'TEXTVERSION,"0.4.1 (x64)"', 'VERSION,"0,4,1,197"'}:
        raise ValueError("Archive must match the 0.4.1 resource version")
    allowed = {"EXPORTINFO", "TRANSLATION"}
    checks = 0
    for resource in czech:
        if resource["language"] != 1029:
            raise ValueError("Non-Czech UI resource")
        typ, name, data = resource["type"], resource["name"], resource["data"]
        if typ == 5:
            section = f"DIALOG {name}"
            expected = [(data["rect"][2:], quoted(data["title"]))]
            controls = deepcopy(data["controls"])
            for entry in mapping[str(name)]:
                control = controls[entry["index"]]
                if control["id"] != entry["original"] or entry["original"] != 0xffffffff:
                    raise ValueError("Stale anonymous-control mapping")
                if any(c["id"] == entry["proxy"] for c in controls):
                    raise ValueError("Proxy collision")
                control["id"] = entry["proxy"]
            expected += [([c["id"], *c["rect"]], quoted(c["text"])) for c in controls]
            if ui_rows(sections.get(section, [])) != expected:
                raise ValueError("Dialog text/geometry/control order differs: " + section)
            allowed.add(section)
            checks += len(expected)
        elif typ not in (6,):
            raise ValueError("Extend the prototype validator for new menu/accelerator resources")
    strings = {}
    for section, rows in sections.items():
        if not re.fullmatch(r"STRINGTABLE \d+", section):
            continue
        allowed.add(section)
        for numbers, text in ui_rows(rows):
            if len(numbers) != 1 or numbers[0] in strings:
                raise ValueError("Invalid/duplicate string identity")
            strings[numbers[0]] = text
    expected = {}
    czech_blocks = {r["name"]: r["data"] for r in czech if r["type"] == 6}
    for resource in english:
        if resource["type"] != 6:
            continue
        name = resource["name"]
        for index, original in enumerate(resource["data"]):
            if original:
                expected[(name - 1) * 16 + index] = quoted(czech_blocks[name][index])
    if strings != expected:
        raise ValueError("Archive string IDs/text/escapes/placeholders differ from compiled resources")
    if set(sections) != allowed:
        raise ValueError("Unexpected archive sections")
    return checks + len(expected)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--directory", type=Path, default=ROOT / "out/bin/Release_x64/dirsync")
    parser.add_argument("--archive", type=Path, default=TRANSLATION / "dirsync.slt")
    args = parser.parse_args()
    english = model(args.directory / "lang/english.slg")
    czech = model(args.directory / "lang/czech.slg")
    text = args.archive.read_text(encoding="utf-8-sig")
    mapping = {str(r["name"]): [dict(index=i, original=c["id"], proxy=60000+i)
                               for i, c in enumerate(r["data"]["controls"]) if c["id"] == 0xffffffff]
               for r in english if r["type"] == 5}
    count = validate(text, english, czech, mapping)
    # Ensure the acceptance check rejects the losses this prototype guards
    # against, rather than just accepting a syntactically readable archive.
    mutations = (text.replace("LANGID,1029", "LANGID,1033", 1),
                 text.replace('60000,8,9,52,10,1,"&Levý adresář:"\n', "", 1),
                 text.replace("{overwrites}", "{overwrite}", 1),
                 text.replace('610,490,1,"', '610,491,1,"', 1))
    for mutated in mutations:
        if mutated == text:
            raise ValueError("Stale negative acceptance fixture")
        try:
            validate(mutated, english, czech, mapping)
        except ValueError:
            pass
        else:
            raise ValueError("Corrupted archive was accepted")
    print(f"SLT resource identity PASS: {count} UI rows; 4 corruption cases rejected; no Translator dependency.")


if __name__ == "__main__":
    main()
