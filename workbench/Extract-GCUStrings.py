"""Parse the CLI metadata (#Strings and #US heaps) from the GCUService dump.

Reads the PE headers to locate the CLI data directory, walks the metadata
root and streams, then prints:

  --names   #Strings heap entries (ASCII member/type/field names)
  --us      #US heap entries (UTF-16 user string literals)

Usage:
  py Extract-GCUStrings.py --names --filter 'TTGP|SPL|SMAPC|PL1'
  py Extract-GCUStrings.py --us --filter 'TTGP|SPL|SMAPC'
"""

from __future__ import annotations

import argparse
import re
import struct
import sys

sys.stdout.reconfigure(encoding="utf-8", errors="replace")


def u16(b: bytes, o: int) -> int:
    return struct.unpack_from("<H", b, o)[0]


def u32(b: bytes, o: int) -> int:
    return struct.unpack_from("<I", b, o)[0]


def find_metadata(data: bytes) -> int | None:
    if len(data) < 0x40:
        return None
    pe = u32(data, 0x3C)
    if data[pe:pe + 4] != b"PE\0\0":
        return None
    opt = pe + 24
    magic = u16(data, opt)
    dd_count = 16 if magic == 0x10B else 15 if magic == 0x20B else 0
    cli_index = 14
    if magic == 0x20B:
        dd = opt + 112
    elif magic == 0x10B:
        dd = opt + 96
    else:
        return None
    if cli_index >= dd_count:
        return None
    cli_rva, cli_size = u32(data, dd + cli_index * 8), u32(data, dd + cli_index * 8 + 4)
    if cli_rva == 0 or cli_size < 72:
        return None
    # CLI header: cb(4) major(2) minor(2) + metadata RVA/size at +8
    meta_rva, meta_size = u32(data, cli_rva + 8), u32(data, cli_rva + 12)
    if data[cli_rva + 4:cli_rva + 8] == b"\0\0\0\0":
        return None
    # map rva -> file offset via section headers
    sections = opt + (240 if magic == 0x20B else 224)
    sec_count = u16(data, pe + 6)
    best = None
    for i in range(sec_count):
        s = sections + i * 40
        vsize, va, raw_size, raw_ptr = u32(data, s + 8), u32(data, s + 12), u32(data, s + 16), u32(data, s + 20)
        if va <= meta_rva < va + max(vsize, raw_size):
            best = raw_ptr + (meta_rva - va)
            break
    if best is None or data[best:best + 4] != b"BSJB":
        return None
    return best


def read_streams(data: bytes, meta: int) -> dict[str, tuple[int, int]]:
    streams: dict[str, tuple[int, int]] = {}
    version_len = u32(data, meta + 12)
    off = meta + 16 + version_len
    off = (off + 3) & ~3
    flags = u16(data, off)
    count = u16(data, off + 2)
    off += 4
    for _ in range(count):
        osize, ooffset = u32(data, off), u32(data, off + 4)
        off += 8
        name_end = data.index(b"\0", off)
        name = data[off:name_end].decode("ascii", errors="replace")
        off = (name_end + 1 + 3) & ~3
        streams[name] = (meta + ooffset, osize)
    return streams


def us_strings(data: bytes, base: int, size: int):
    off = 0
    while off < size:
        start = off
        b0 = data[base + off]
        off += 1
        if b0 == 0:
            continue
        if b0 & 0xC0 == 0xC0:  # 4-byte length
            if off + 3 > size:
                break
            length = ((b0 & 0x3F) << 24) | (data[base + off] << 16) | \
                     (data[base + off + 1] << 8) | data[base + off + 2]
            off += 3
        elif b0 & 0x80:
            if off >= size:
                break
            b1 = data[base + off]
            off += 1
            length = ((b0 & 0x3F) << 8) | b1
        else:
            length = b0
        if off + length > size:
            break
        raw = data[base + off:base + off + length]
        off += length + (length & 1)  # pad to even
        text = raw.decode("utf-16-le", errors="replace")
        # last char high bit is a marker
        if text:
            text = text[:-1] if ord(text[-1]) & 0xFF00 or "\uffff" in text else text
        yield start, text


def strings_heap(data: bytes, base: int, size: int):
    off = 0
    while off < size:
        start = off
        end = data.index(b"\0", base + off, base + size)
        yield start, data[base + off:end].decode("ascii", errors="replace")
        off = end - base + 1


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("dump", nargs="?", default="GCUService.unmapped.exe")
    parser.add_argument("--names", action="store_true", help="dump #Strings entries")
    parser.add_argument("--us", action="store_true", help="dump #US user strings")
    parser.add_argument("--filter", default="TGP|SPL|SPPT|FPPT|SMAPC|PL1|PL2|PL4|Tcc|Whisper|Boost|Duty|Table|Customize|Profile|DeepSleep|Recovery|Charging|BatteryHealth|Lightbar|RGB")
    parser.add_argument("--min", type=int, default=2)
    parser.add_argument("--all", action="store_true", help="dump every entry")
    parser.add_argument("--which-filter", dest="which", choices=("names", "us"), default="us",
                        help="which heap the filter applies to")
    args = parser.parse_args()

    data = open(args.dump, "rb").read()
    meta = find_metadata(data)
    if meta is None:
        print("metadata root not found", file=sys.stderr)
        return 2
    streams = read_streams(data, meta)
    print(f"# metadata root 0x{meta:x} streams={list(streams.keys())}", file=sys.stderr)

    regex = re.compile(args.filter)
    want_names = args.names or (args.all and args.which == "names")
    want_us = args.us or (args.all and args.which == "us")

    if want_names and "#Strings" in streams:
        base, size = streams["#Strings"]
        printed = 0
        for rel, text in strings_heap(data, base, size):
            if args.all or regex.search(text):
                print(f"N 0x{base + rel:08x} {text!r}")
                printed += 1
        print(f"-- {printed} #Strings --", file=sys.stderr)
    if want_us and "#US" in streams:
        base, size = streams["#US"]
        printed = 0
        for rel, text in us_strings(data, base, size):
            if text and len(text) >= args.min and (args.all or regex.search(text)):
                print(f"U 0x{base + rel:08x} {text!r}")
                printed += 1
        print(f"-- {printed} #US --", file=sys.stderr)
    return 0


if __name__ == "__main__":
    raise SystemExit(main())