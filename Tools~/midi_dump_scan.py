"""Scan ALWTTT MIDI dumps (LOOP-COMPASES-1, 2026-11-28).

For each .mid: tempo, time signature and, per track, notes per bar, first/last
note and the last event of any type (the one that sets the loop length).
With --after BAR, also lists every event at or past that bar.

    python -I Tools~/midi_dump_scan.py <file.mid> [...] [--after 4]

Dumps: %USERPROFILE%/AppData/LocalLow/ALWTTT Team/ALWTTT25/MidiDumps
(MidiMusicManager.DevDumpMidi, settings.debugDumpMidi). No dependencies.
"""
import struct
import sys


def vlq(b, i):
    v = 0
    while True:
        c = b[i]
        i += 1
        v = (v << 7) | (c & 0x7F)
        if c < 0x80:
            return v, i


def scan(path, after=None):
    b = open(path, "rb").read()
    _fmt, ntr, div = struct.unpack(">HHH", b[8:14])
    i = 14
    tracks, tempo, ts = [], None, (4, 4)
    for t in range(ntr):
        length = struct.unpack(">I", b[i + 4:i + 8])[0]
        j, end = i + 8, i + 8 + length
        i = end
        tick, rs, evs = 0, None, []
        while j < end:
            d, j = vlq(b, j)
            tick += d
            st = b[j]
            if st == 0xFF:
                ty = b[j + 1]
                n, k = vlq(b, j + 2)
                data = b[k:k + n]
                j = k + n
                if ty == 0x51:
                    tempo = int.from_bytes(data, "big")
                if ty == 0x58:
                    ts = (data[0], 2 ** data[1])
                if ty != 0x2F:
                    evs.append((tick, "meta", ty, data))
                continue
            if st in (0xF0, 0xF7):
                n, k = vlq(b, j + 1)
                j = k + n
                continue
            if st & 0x80:
                rs = st
                j += 1
            kind = rs & 0xF0
            n = 1 if kind in (0xC0, 0xD0) else 2
            data = b[j:j + n]
            j += n
            evs.append((tick, "ch", rs, data))
        tracks.append(evs)

    bar = div * 4 * ts[0] / ts[1]
    print(f"{path.replace(chr(92), '/').split('/')[-1]}")
    print(f"  bpm={tempo and round(60e6 / tempo, 1)} ts={ts[0]}/{ts[1]} ppq={div}")
    for t, evs in enumerate(tracks):
        name = next((d.decode("latin1") for _, k, ty, d in evs if k == "meta" and ty in (1, 3)), "")
        ons = [tk for tk, k, s, d in evs if k == "ch" and s & 0xF0 == 0x90 and d[1] > 0]
        per_bar = {}
        for tk in ons:
            per_bar[int(tk // bar)] = per_bar.get(int(tk // bar), 0) + 1
        last = max((tk for tk, *_ in evs), default=0)
        print(f"  trk{t} '{name[:24]}' notes/bar={dict(sorted(per_bar.items()))} "
              f"last_event_bar={last / bar:.3f}")
        if after is not None:
            for tk, k, s, d in evs:
                if tk / bar >= after:
                    what = f"META {s:#x} {d[:24]!r}" if k == "meta" else f"{s & 0xF0:#x} ch{s & 15} {list(d)}"
                    print(f"      bar={tk / bar:.3f} {what}")


if __name__ == "__main__":
    args = sys.argv[1:]
    after = None
    if "--after" in args:
        k = args.index("--after")
        after = float(args[k + 1])
        del args[k:k + 2]
    for p in args:
        scan(p, after)
