"""Combine a pair of SPECTRE releases without extracting macOS symlinks."""
from contextlib import ExitStack
from copy import copy
from hashlib import sha256, file_digest
from pathlib import Path
import plistlib
import shutil
import struct
import zipfile


ROOT = Path("build")
ARCHES = ("x64", "arm64")
CPUS = (0x01000007, 0x0100000C)
APP = "SPECTRE.app/Contents/"
RES = APP + "Frameworks/Electron Framework.framework/Versions/A/Resources/"
SNAPSHOTS = [RES + "v8_context_snapshot." + arch + ".bin" for arch in ("x86_64", "arm64")]
DEST = ROOT / "SPECTRE-macOS-universal.zip"
THIN_MAGIC = bytes.fromhex("cffaedfe")
FAT_MAGIC = 0xCAFEBABE
ALIGN = 14  # 16 KiB boundaries also accommodate Intel's 4 KiB pages.


def check(ok, label):
    if not ok:
        raise ValueError(label)


def checksum(path):
    with path.open("rb") as stream:
        return file_digest(stream, "sha256").hexdigest()


def merge_binary(inputs, name, output):
    # Apple's fat_header and fat_arch records are big-endian. The two
    # embedded Mach-O payloads, including their load commands, stay intact.
    header = struct.pack(">II", FAT_MAGIC, len(inputs))
    end = 8 + 20 * len(inputs)
    offsets = []
    for z, cpu in zip(inputs, CPUS, strict=True):
        with z.open(name) as src:
            magic, actual, subtype = struct.unpack("<4sII", src.read(12))
        check(magic == THIN_MAGIC and actual == cpu, name)
        offset = (end + (1 << ALIGN) - 1) >> ALIGN << ALIGN
        offsets.append(offset)
        size = z.getinfo(name).file_size
        header += struct.pack(">5I", actual, subtype, offset, size, ALIGN)
        end = offset + size
    output.write(header)
    pos = len(header)
    for z, offset in zip(inputs, offsets, strict=True):
        output.write(bytes(offset - pos))
        with z.open(name) as src:
            shutil.copyfileobj(src, output, 1024 * 1024)
        pos = offset + z.getinfo(name).file_size


def build(inputs, path):
    x, a = inputs
    names = [set(z.namelist()) for z in inputs]
    for i, z in enumerate(inputs):
        check(len(names[i]) == len(z.infolist()), "Duplicate input entry")
        check(names[i] - names[1-i] == {SNAPSHOTS[i]}, "Unexpected architecture-specific resource")
    binaries = []
    with zipfile.ZipFile(path, "w", compression=zipfile.ZIP_DEFLATED) as out:
        for name in x.namelist() + [SNAPSHOTS[1]]:
            src = x if name in names[0] else a
            info = copy(src.getinfo(name))
            info._compresslevel = 3
            if name not in SNAPSHOTS:
                check(info.external_attr == a.getinfo(name).external_attr, name)
                with x.open(name) as f:
                    native = f.read(4) == THIN_MAGIC
                if native:
                    binaries.append(name)
                    with out.open(info, "w") as dst:
                        merge_binary(inputs, name, dst)
                    continue
            data = src.read(name)
            if name not in SNAPSHOTS:
                check(data == a.read(name), "Unmatched resource " + name)
            if name == "START-HERE.txt":
                data = data.replace(b"Choose arm64 for Apple silicon or x64 for Intel.",
                                    b"Universal for Apple silicon and Intel Macs running macOS 13 or later.")
            out.writestr(info, data)
    return binaries


def verify(inputs, path, binaries):
    check(len(binaries) == 14, "Review native dependency changes before packaging")
    with zipfile.ZipFile(path) as z:
        check(z.testzip() is None, "ZIP CRC failure")
        check(set(z.namelist()) == set(inputs[0].namelist()) | {SNAPSHOTS[1]}, "File inventory")
        for name in binaries:
            with z.open(name) as f:
                check(struct.unpack(">II", f.read(8)) == (FAT_MAGIC, 2), name)
                records = [struct.unpack(">5I", f.read(20)) for _ in CPUS]
                for cpu, src, record in zip(CPUS, inputs, records, strict=True):
                    kind, subtype, offset, size, alignment = record
                    check(kind == cpu and alignment == ALIGN and offset % (1 << ALIGN) == 0, name)
                    check(offset >= f.tell() and size == src.getinfo(name).file_size, name)
                    check(not any(f.read(offset - f.tell())), name)
                    with src.open(name) as original:
                        head = f.read(12)
                        check(head == original.read(12) == struct.pack("<4sII", THIN_MAGIC, cpu, subtype), name)
                        remaining = size - 12
                        while remaining:
                            count = min(remaining, 1024 * 1024)
                            block = f.read(count)
                            check(len(block) == count and block == original.read(count), name)
                            remaining -= count
                check(f.read(1) == b"", name)
        for name in z.namelist():
            if name.endswith(".app/Contents/Info.plist"):
                p = plistlib.loads(z.read(name))
                exe = name.removesuffix("Info.plist") + "MacOS/" + p["CFBundleExecutable"]
                check(exe in binaries and z.getinfo(exe).external_attr >> 16 & 0o111, exe)
            if name not in binaries and name != "START-HERE.txt":
                src = inputs[1] if name == SNAPSHOTS[1] else inputs[0]
                check(z.read(name) == src.read(name), name)
                check(z.getinfo(name).external_attr == src.getinfo(name).external_attr, name)


if __name__ == "__main__":
    expected = dict(reversed(line.split()) for line in
                    (ROOT / "SPECTRE-macOS-SHA256.txt").read_text().splitlines())
    temp = DEST.with_suffix(".part")
    with ExitStack() as stack:
        archives = []
        for arch in ARCHES:
            path = ROOT / f"SPECTRE-macOS-{arch}.zip"
            check(checksum(path) == expected[path.name], path.name)
            archives.append(stack.enter_context(zipfile.ZipFile(path)))
        binaries = build(archives, temp)
        verify(archives, temp, binaries)
    temp.replace(DEST)
    digest = checksum(DEST)
    DEST.with_suffix(".sha256").write_text(f"{digest}  {DEST.name}\n", encoding="ascii")
    print(f"Verified {len(binaries)} universal binaries, {len(SNAPSHOTS)} snapshots · {digest}")
