# SPECTRE for macOS

KUA-145 ports the operator workflow from Windows v0.12.0 (236be91). See [START-HERE.txt](START-HERE.txt) for operation and limitations. Release artifacts are [on GitHub](https://github.com/kuanrz/sofun-village/releases/tag/v0.12.0-mac.1).

## Build and check

Run from the repository root with Python 3.11 and Pillow. The builder checks upstream Electron 45.8.3 ZIPs against pinned GitHub release digests. It stages only named public assets. No private packs, saved rooms or presentation material are copied.

```powershell
py -3.11 -B mac/build.py --test
& .\build\electron\electron.exe build/mac-test --smoke
py -3.11 -B mac/build.py
```

The first two commands run the Windows host check with a temporary data directory and hidden windows. The final command creates both Mac archives and SHA-256 sums under build. It preserves the original Mach-O files, Unix executable bits and framework symlinks. Release bundles contain no test runner.

## Verification checkpoint

The Windows-hosted test covers 33 renders, other views, nine fixtures, calibrated width, clear gaps, clipping rejection, room and picture transfer, duplicate import, recovery, blanking, reapply, restoration, line and grid display, and fullscreen. With the available secondary monitor, synthetic measurements outside tolerance failed and both 2% endpoints passed. Archive checks include both CPU types, helper paths, ZIP CRCs, executable bits, framework links and staged file equality.

The renderer uses Canvas and Web Audio. Its lighting, motion, audio, memory behavior and performance recommendations differ from Windows. Calibration is session-only. Mac builds use the public release list. There is no prior Mac version to restore. This preview does not claim identical operation.

Before promoting, launch on Apple silicon and Intel, test Fn shortcuts, verify blanking silences audio, compare both directions of preset transfer with the Windows executable, test disconnects and matching spans, and check the line, stripes and square with a ruler at native resolution. Check signing and notarization separately.
