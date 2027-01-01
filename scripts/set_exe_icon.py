#!/usr/bin/env python3
"""Puts an icon into an exported Windows .exe (docs/design/distribution.md -> "Icon").

  scripts/set_exe_icon.py build/windows/ArpgGame.exe assets/ui/icon.ico

Godot does it with rcedit, a Windows program that on Linux needs Wine. Its export template already carries an icon in every
size, so this writes ours over them, size by size, without moving a byte of the rest. It fails, and leaves the file as it
was, if a size is missing in the .ico or does not fit in the place of the old one.
"""
from __future__ import annotations

import struct
import sys
from pathlib import Path

RT_ICON, RT_GROUP_ICON = 3, 14


def resources(exe: bytearray):
    """Yields (type, id, place of its data entry in the file, place of its data) for every resource."""
    pe = struct.unpack_from("<I", exe, 0x3C)[0]
    if exe[:2] != b"MZ" or exe[pe:pe + 4] != b"PE\0\0":
        raise SystemExit("not a Windows program")
    sections, optional = struct.unpack_from("<H", exe, pe + 6)[0], struct.unpack_from("<H", exe, pe + 20)[0]
    start = pe + 24
    directory = start + (112 if struct.unpack_from("<H", exe, start)[0] == 0x20B else 96) + 2 * 8
    table = [struct.unpack_from("<4I", exe, start + optional + 40 * i + 8) for i in range(sections)]

    def place(rva: int) -> int:
        for size, at, raw_size, raw in table:
            if at <= rva < at + max(size, raw_size):
                return rva - at + raw
        raise SystemExit("broken resource table")

    root = place(struct.unpack_from("<I", exe, directory)[0])

    def walk(at: int, path: tuple):
        named, ids = struct.unpack_from("<2H", exe, at + 12)
        for i in range(named + ids):
            key, where = struct.unpack_from("<2I", exe, at + 16 + 8 * i)
            if where >> 31:
                yield from walk(root + (where & 0x7FFFFFFF), (*path, key))
            else:
                yield path[0], path[1], root + where, place(struct.unpack_from("<I", exe, root + where)[0])

    yield from walk(root, ())


def set_icon(exe: bytearray, ico: bytes) -> list[int]:
    ours = {}
    for i in range(struct.unpack_from("<H", ico, 4)[0]):
        width, _, _, _, planes, bits, size, at = struct.unpack_from("<4B2H2I", ico, 6 + 16 * i)
        ours[width or 256] = (planes, bits, ico[at:at + size])
    found = list(resources(exe))
    icons = {name: (entry, data) for kind, name, entry, data in found if kind == RT_ICON}
    done = []
    for kind, _, _, group in found:
        if kind != RT_GROUP_ICON:
            continue
        for i in range(struct.unpack_from("<H", exe, group + 4)[0]):
            line = group + 6 + 14 * i
            width, name = exe[line] or 256, struct.unpack_from("<H", exe, line + 12)[0]
            if width not in ours:
                raise SystemExit(f"the .ico has no picture of {width} pixels")
            planes, bits, picture = ours[width]
            entry, data = icons[name]
            room = struct.unpack_from("<I", exe, entry + 4)[0]
            if len(picture) > room:
                raise SystemExit(f"the picture of {width} pixels takes {len(picture)} bytes and there is room for {room}")
            exe[data:data + room] = picture.ljust(room, b"\0")
            struct.pack_into("<I", exe, entry + 4, len(picture))
            exe[line + 2] = 0
            struct.pack_into("<2HI", exe, line + 4, planes, bits, len(picture))
            done.append(width)
    if not done:
        raise SystemExit("the program has no icon to replace")
    return done


if __name__ == "__main__":
    if len(sys.argv) != 3:
        raise SystemExit(__doc__)
    path = Path(sys.argv[1])
    program = bytearray(path.read_bytes())
    sizes = set_icon(program, Path(sys.argv[2]).read_bytes())
    path.write_bytes(program)
    print(f"{path}: icon set in {', '.join(map(str, sizes))} pixels")
