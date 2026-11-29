# SPDX-FileCopyrightText: 2026 Michal Várady
# SPDX-License-Identifier: GPL-2.0-or-later
"""Resource-only helpers for the optional Translator prototype; no UI automation."""
import argparse
import base64
import ctypes as C
from ctypes import wintypes as W
import json
from pathlib import Path
import shutil
import struct


def resources(path):
    dll = C.WinDLL("kernel32", use_last_error=True)
    dll.LoadLibraryExW.argtypes = [W.LPCWSTR, W.HANDLE, W.DWORD]
    dll.LoadLibraryExW.restype = W.HMODULE
    dll.FreeLibrary.argtypes = [W.HMODULE]
    dll.FindResourceExW.argtypes = [W.HMODULE, C.c_void_p, C.c_void_p, W.WORD]
    dll.FindResourceExW.restype = W.HRSRC
    dll.LoadResource.argtypes = [W.HMODULE, W.HRSRC]
    dll.LoadResource.restype = W.HGLOBAL
    dll.LockResource.argtypes = [W.HGLOBAL]
    dll.LockResource.restype = C.c_void_p
    dll.SizeofResource.argtypes = [W.HMODULE, W.HRSRC]
    dll.SizeofResource.restype = W.DWORD
    name_cb = C.WINFUNCTYPE(W.BOOL, W.HMODULE, C.c_void_p, C.c_void_p, C.c_ssize_t)
    lang_cb = C.WINFUNCTYPE(W.BOOL, W.HMODULE, C.c_void_p, C.c_void_p, W.WORD, C.c_ssize_t)
    dll.EnumResourceNamesW.argtypes = [W.HMODULE, C.c_void_p, name_cb, C.c_ssize_t]
    dll.EnumResourceLanguagesW.argtypes = [W.HMODULE, C.c_void_p, C.c_void_p, lang_cb, C.c_ssize_t]
    module = dll.LoadLibraryExW(str(Path(path).resolve()), None, 0x22)
    if not module:
        raise C.WinError(C.get_last_error())
    found = []
    errors = []
    try:
        for typ in (4, 5, 6, 9, 16):
            @name_cb
            def on_name(mod, res_type, name, unused):
                @lang_cb
                def on_lang(mod, res_type, name, lang, unused):
                    try:
                        key = int(name) if int(name) <= 65535 else C.wstring_at(name)
                        handle = dll.FindResourceExW(mod, res_type, name, lang)
                        size = dll.SizeofResource(mod, handle)
                        data = dll.LockResource(dll.LoadResource(mod, handle))
                        if not data or not size:
                            raise C.WinError(C.get_last_error())
                        found.append((typ, key, lang, C.string_at(data, size)))
                    except Exception as error:
                        errors.append(str(error))
                    return True
                if not dll.EnumResourceLanguagesW(mod, res_type, name, on_lang, 0):
                    errors.append("EnumResourceLanguages failed")
                return True
            if not dll.EnumResourceNamesW(module, C.c_void_p(typ), on_name, 0):
                if C.get_last_error() != 1813:  # resource type absent
                    raise C.WinError(C.get_last_error())
        if errors:
            raise ValueError(errors)
        return sorted(found, key=lambda row: (row[0], str(row[1]), row[2]))
    finally:
        dll.FreeLibrary(module)


def update(path, changes):
    dll = C.WinDLL("kernel32", use_last_error=True)
    dll.BeginUpdateResourceW.argtypes = [W.LPCWSTR, W.BOOL]
    dll.BeginUpdateResourceW.restype = W.HANDLE
    dll.UpdateResourceW.argtypes = [W.HANDLE, C.c_void_p, C.c_void_p, W.WORD, C.c_void_p, W.DWORD]
    dll.EndUpdateResourceW.argtypes = [W.HANDLE, W.BOOL]
    handle = dll.BeginUpdateResourceW(str(Path(path).resolve()), False)
    if not handle:
        raise C.WinError(C.get_last_error())
    committed = False
    try:
        for typ, name, lang, blob in changes:
            if not isinstance(name, int):
                raise ValueError("Prototype expects numeric UI resource names")
            memory = C.create_string_buffer(blob)
            if not dll.UpdateResourceW(handle, C.c_void_p(typ), C.c_void_p(name), lang, memory, len(blob)):
                raise C.WinError(C.get_last_error())
        committed = True
    finally:
        if not dll.EndUpdateResourceW(handle, not committed):
            raise C.WinError(C.get_last_error())


def dialog(blob):
    if struct.unpack_from("<HH", blob) != (1, 65535):
        raise ValueError("Prototype expects DIALOGEX")
    help_id, ex_style, style, count, x, y, width, height = struct.unpack_from("<IIIHhhhh", blob, 4)
    at = 26

    def value():
        nonlocal at
        word = struct.unpack_from("<H", blob, at)[0]
        at += 2
        if word == 65535:
            ordinal = struct.unpack_from("<H", blob, at)[0]
            at += 2
            return {"ordinal": ordinal}
        units = []
        while word:
            units.append(word)
            word = struct.unpack_from("<H", blob, at)[0]
            at += 2
        return struct.pack("<" + "H" * len(units), *units).decode("utf-16-le")

    result = dict(help=help_id, ex_style=ex_style, style=style, rect=[x, y, width, height],
                  menu=value(), window_class=value(), title=value())
    if style & 0x40:
        result["font"] = list(struct.unpack_from("<HHBB", blob, at))
        at += 6
        result["font_name"] = value()
    controls = []
    offsets = []
    for index in range(count):
        at = (at + 3) & ~3
        help_id, ex_style, style, x, y, width, height, control_id = struct.unpack_from("<IIIhhhhI", blob, at)
        offsets.append(at + 20)
        at += 24
        control = dict(id=control_id, help=help_id, ex_style=ex_style, style=style,
                       rect=[x, y, width, height], window_class=value(), text=value())
        extra_size = struct.unpack_from("<H", blob, at)[0]
        at += 2
        if extra_size:
            raise ValueError("Unexpected control creation data")
        controls.append(control)
    result["controls"] = controls
    return result, offsets


def model(path):
    result = []
    for typ, name, lang, blob in resources(path):
        if typ == 16:  # Translator deliberately updates translation metadata/CRC
            continue
        if typ == 5:
            data = dialog(blob)[0]
        elif typ == 6:
            strings = []
            at = 0
            for _ in range(16):
                size = struct.unpack_from("<H", blob, at)[0]
                at += 2
                strings.append(blob[at:at+size*2].decode("utf-16-le"))
                at += size * 2
            data = strings
        else:
            data = base64.b64encode(blob).decode("ascii")
        result.append(dict(type=typ, name=name, language=lang, data=data))
    return result


def prepare(english, czech, output):
    output = Path(output)
    output.mkdir(parents=True, exist_ok=False)
    mapping = {}
    for source, locale in ((english, "english"), (czech, "czech")):
        target = output / (locale + ".slg")
        shutil.copy2(source, target)
        changes = []
        current = {}
        for typ, name, lang, blob in resources(target):
            if typ != 5:
                continue
            parsed, offsets = dialog(blob)
            mutable = bytearray(blob)
            used = {c["id"] for c in parsed["controls"]}
            entries = []
            for index, control in enumerate(parsed["controls"]):
                if control["id"] == 0xffffffff:
                    proxy = 60000 + index
                    if proxy in used or proxy >= 65535:
                        raise ValueError("Proxy ID collision")
                    struct.pack_into("<I", mutable, offsets[index], proxy)
                    entries.append(dict(index=index, original=control["id"], proxy=proxy))
            current[str(name)] = entries
            changes.append((typ, name, lang, bytes(mutable)))
        if locale == "english":
            mapping = current
        elif mapping != current:
            raise ValueError("English/Czech anonymous controls differ")
        update(target, changes)
    (output / "control-ids.json").write_text(json.dumps(mapping, indent=2)+"\n", encoding="utf-8")
    print("Prepared Translator-only proxies:", sum(map(len, mapping.values())))


def restore(path, mapping_path):
    mapping = json.loads(Path(mapping_path).read_text(encoding="utf-8"))
    changes = []
    inventory = resources(path)
    if {str(name) for typ, name, _, _ in inventory if typ == 5} != set(mapping):
        raise ValueError("Translator dialog inventory changed")
    for typ, name, lang, blob in inventory:
        if typ != 5:
            continue
        parsed, offsets = dialog(blob)
        mutable = bytearray(blob)
        if len({e["proxy"] for e in mapping[str(name)]}) != len(mapping[str(name)]):
            raise ValueError("Duplicate proxy mapping")
        for entry in mapping[str(name)]:
            if entry["original"] != 0xffffffff or not 0 < entry["proxy"] < 65535:
                raise ValueError("Invalid anonymous-control mapping")
            if parsed["controls"][entry["index"]]["id"] != entry["proxy"]:
                raise ValueError("Translator control order/identity changed")
            struct.pack_into("<I", mutable, offsets[entry["index"]], entry["original"])
        changes.append((typ, name, lang, bytes(mutable)))
    update(path, changes)


def emit_res(path, output):
    output = Path(output)
    output.mkdir(parents=True, exist_ok=False)
    # Standard Win32 .res header plus complete numeric UI/version resources.
    # RC treats reserved numeric types as DIALOG/STRINGTABLE grammar, so raw
    # binary templates must be supplied to LINK as a .res, not a custom RC type.
    result = bytearray(struct.pack("<IIHHHHIHHII", 0, 32, 65535, 0, 65535, 0, 0, 0, 0, 0, 0))
    for typ, name, lang, blob in resources(path):
        if not isinstance(name, int):
            raise ValueError("Unexpected resource name")
        result += struct.pack("<IIHHHHIHHII", len(blob), 32, 65535, typ, 65535, name, 0, 0x1030, lang, 0, 0)
        result += blob
        result += bytes((-len(result)) % 4)
    (output / "imported.res").write_bytes(result)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("action", choices=("prepare", "model", "restore", "emit-res", "compare"))
    parser.add_argument("paths", nargs="+")
    args = parser.parse_args()
    if args.action == "prepare":
        prepare(*args.paths)
    elif args.action == "model":
        Path(args.paths[1]).write_text(json.dumps(model(args.paths[0]), ensure_ascii=False, indent=2)+"\n", encoding="utf-8")
    elif args.action == "restore":
        restore(*args.paths)
    elif args.action == "compare":
        if model(args.paths[0]) != model(args.paths[1]):
            raise ValueError("UI resource model differs (text, language, identity, geometry or styles)")
        print("UI resource identity PASS (VERSIONINFO translation metadata excluded).")
    else:
        emit_res(*args.paths)
