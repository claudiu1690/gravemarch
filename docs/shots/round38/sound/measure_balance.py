"""Estimate music and foreground levels in the 50-second R38 captain recording. Python 3 + FFmpeg."""

import array
import math
from pathlib import Path
import statistics
import subprocess
import sys


def decode(path, rate, channels):
    # BS.1770 K-weighting at 48 kHz before resampling.
    filters = ("aresample=48000,"
               "biquad=b0=1.53512485958697:b1=-2.69169618940638:b2=1.19839281085285:"
               "a0=1:a1=-1.69065929318241:a2=0.73248077421585,"
               "biquad=b0=1:b1=-2:b2=1:a0=1:a1=-1.99004745483398:a2=0.99007225036621")
    raw = subprocess.check_output(["ffmpeg", "-v", "error", "-i", str(path), "-af", filters,
                                   "-ar", str(rate), "-ac", str(channels), "-f", "f32le", "pipe:1"])
    pcm = array.array("f")
    pcm.frombytes(raw)
    if sys.byteorder != "little":
        pcm.byteswap()
    return pcm


def alignment(reference, capture, probes, candidates):
    points = [(i, capture[i]) for i in probes]

    def correlation(offset):
        cross = sum(value * reference[offset + i] for i, value in points)
        energy = sum(reference[offset + i] ** 2 for i, _ in points)
        return cross / math.sqrt(max(energy, 1e-20))

    return max(candidates, key=correlation)


def measure(directory, track):
    manifest = (directory / "video.txt").read_text().splitlines()
    combat = {int(float(parts[1])) for line in manifest if line.startswith("cue ")
              for parts in [line.split()] if parts[2].split(".")[0] in {"swing", "hit", "cleave", "sigil"}}
    mix = directory / "audio.wav"
    ref = decode(track, 1000, 1)
    cap = decode(mix, 1000, 1)
    windows = range(1, round(len(cap) / 1000) - 2)
    if len(windows) < 10:
        raise ValueError("Recording is too short for music alignment")
    anchors = (2, len(windows)//2, len(windows)-2)
    probes = [i for t in anchors for i in range(t*1000, (t+1)*1000, 16)]
    start = float(next(line.split()[2] for line in manifest if line.startswith("battle start ")))
    with (directory.parent / "sound/session.log").open() as log:
        samples = [dict(pair.split("=", 1) for pair in line.split()[1:]) for line in log
                   if line.startswith("music t=") and " clip=music_iron_drum_low_drone " in line]
    sample = min(samples, key=lambda s: abs(float(s["battleTime"]) - start))
    expected = round(1000 * (float(sample["playhead"]) + start - float(sample["battleTime"])))
    # The drum motif repeats. Constrain waveform correlation to the logged playhead.
    rough = alignment(ref + ref, cap, probes, [(expected+d) % len(ref) for d in range(-3000, 3001)])

    rate = 24000
    stereo = decode(track, rate, 2)
    cap = decode(mix, rate, 2)
    period = len(stereo) // 2
    ref = stereo + stereo
    centre = round(rough * rate / 1000) % period
    probes = [2*i for t in anchors for i in range(t*rate, (t+1)*rate, 37)]
    fine = alignment(ref, cap, probes, [2*((centre+d) % period) for d in range(-48, 49)]) // 2
    gaps, combat_gaps, confidence, offsets = [], [], [], []
    for t in windows:
        start = (fine + t * rate) % period
        chunk = cap[2*t*rate:2*(t+1)*rate]
        # Follow small clock drift while preserving the shared phase of both channels.
        shift = alignment(ref, chunk, range(0, 2*rate, 61),
                          [2*((start+d) % period) for d in range(-36, 37)])
        matched = ref[shift:shift+len(chunk)]
        offsets.append(((shift//2 - start + period//2) % period) - period//2)
        xx = sum(v*v for v in matched)
        yy = sum(v*v for v in chunk)
        xy = sum(x*y for x, y in zip(matched, chunk))
        if xx <= 0 or yy <= 0 or xy <= 0:
            continue
        confidence.append(xy / math.sqrt(xx*yy))
        music_energy = xy*xy / xx
        gap = 10 * math.log10(max(yy-music_energy, 1e-20) / music_energy)
        gaps.append(gap)
        if t in combat:
            combat_gaps.append(gap)
    if len(combat_gaps) < 3 or len(gaps) < 0.9*len(windows) or statistics.median(confidence) < 0.12:
        raise ValueError("Insufficient correlated music or combat windows")
    if sum(abs(d) == 36 for d in offsets) > len(windows)/4:
        raise ValueError("Music alignment drifted beyond the search window")
    print(f"Matched stereo music playhead at capture start {fine/rate:.5f} s")
    for label, values in (("all", gaps), ("hero swing/hit, cleave or Sigil", combat_gaps)):
        p75 = statistics.quantiles(values, n=4, method="inclusive")[2]
        print(f"Estimated non-music minus music | {label} | {len(values)} one-second windows | "
              f"median {statistics.median(values):.2f} dB | P75 {p75:.2f} dB")


if __name__ == "__main__":
    measure(Path(sys.argv[1]), Path(sys.argv[2]))

