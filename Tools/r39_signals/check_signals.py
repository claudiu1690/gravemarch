"""Inspect the rendered player evidence. Pixel maths uses the entire decoded PNG."""
import argparse
from array import array
import json
import math
from pathlib import Path
import re
import struct
import subprocess
import sys

SIZE = (1920, 1080)
RUNS = Path(__file__).resolve().parents[2] / 'docs/shots/round39/signals/runs'
SMALL = (1280, 720)


def pixels(path, size=SIZE):
    wh = subprocess.check_output(["ffprobe", "-v", "error", "-select_streams", "v:0",
                                  "-show_entries", "stream=width,height", "-of", "csv=p=0", str(path)], text=True)
    if tuple(map(int, wh.strip().split(","))) != size:
        raise ValueError(f"Expected {size[0]}x{size[1]}: {path}")
    return subprocess.check_output(["ffmpeg", "-v", "error", "-i", str(path), "-f", "rawvideo",
                                    "-pix_fmt", "rgb24", "-frames:v", "1", "pipe:1"])


def means(data):
    r, g, b = data[::3], data[1::3], data[2::3]
    n = len(r)
    y = (.2126 * sum(r) + .7152 * sum(g) + .0722 * sum(b)) / (255 * n)
    saturation = 0.
    for red, green, blue in zip(r, g, b):
        high = max(red, green, blue)
        if high:
            saturation += (high - min(red, green, blue)) / high
    return y, saturation / n


def ink_height(data, size, box):
    # Measure rendered warm, bright letter faces on the dark strip. Ignore isolated bright pixels.
    w, h = size
    x0, y0, x1, y1 = box
    if not (0 <= x0 < x1 <= w and 0 <= y0 < y1 <= h):
        raise ValueError(f"Lettering outside {size}: {box}")
    required = max(2, round((x1 - x0) * .025))
    tallest = streak = 0
    for y in range(y0, y1):
        row = data[(y*w+x0)*3:(y*w+x1)*3]
        count = sum(r >= 195 and g >= 155 and b <= g + 7 for r, g, b in zip(row[::3], row[1::3], row[2::3]))
        streak = streak + 1 if count >= required else 0
        tallest = max(tallest, streak)
    return tallest


def pair(out, before, after, crop_marker=False):
    filters = ("[0:v]crop=480:320[a];[1:v]crop=480:320[b];[a][b]hstack" if crop_marker else "hstack")
    subprocess.run(["ffmpeg", "-v", "error", "-y", "-i", str(before), "-i", str(after),
                    "-filter_complex", filters, "-frames:v", "1", str(out)], check=True)


def summary_wav(path):
    # The game writes a 44-byte IEEE float WAV. Verify actual data, including every sample.
    with path.open("rb") as src:
        header = src.read(44)
        fmt, channels, rate, _, alignment, bits = struct.unpack_from("<HHIIHH", header, 20)
        size = struct.unpack_from("<I", header, 40)[0]
        if (header[:4], header[8:16], header[36:40], fmt, bits) != (b"RIFF", b"WAVEfmt ", b"data", 3, 32):
            raise ValueError("Expected game IEEE float WAV: " + str(path))
        if size != path.stat().st_size - 44 or size % alignment or alignment != channels * 4:
            raise ValueError("Truncated WAV: " + str(path))
        peak = 0.
        while chunk := src.read(1024 * 1024):
            samples = array("f")
            samples.frombytes(chunk)
            if sys.byteorder != "little":
                samples.byteswap()
            peak = max(peak, max(samples), -min(samples))
    return size // alignment, rate, peak


def movie(folder, start, end, output=None):
    folder = folder / ("video_" + str(start))
    receipt = dict(re.findall(r"(\w+)=([\d.]+)", (folder / "capture.txt").read_text()))
    fps, count = int(receipt["fps"]), int(receipt["frames"])
    frames = sorted(folder.glob("f_*.jpg"))
    if [p.name for p in frames] != [f"f_{i:05}.jpg" for i in range(count)]:
        raise ValueError("Missing, extra or out-of-order frames")
    samples, rate, peak = summary_wav(folder / "mix.wav")
    if (not frames or fps != 30 or abs(float(receipt["start"]) - start) > .2 or
            abs(float(receipt["end"]) - end) > .2 or count < (end - start - .2) * fps or
            abs(samples / rate - count / fps) > 1 / fps or not 0 < peak <= 1 or
            samples != int(receipt["samples"])):
        raise ValueError("Video timing or mix failed: " + str(receipt) + f" peak={peak}")
    pixels(frames[0])
    if output:
        output.parent.mkdir(parents=True, exist_ok=True)
        subprocess.run(["ffmpeg", "-v", "error", "-y", "-framerate", str(fps), "-start_number", "0",
                        "-i", str(folder / "f_%05d.jpg"), "-i", str(folder / "mix.wav"),
                        "-frames:v", str(count), "-c:v", "libx264", "-pix_fmt", "yuv420p",
                        "-c:a", "aac", "-b:a", "192k", "-movflags", "+faststart",
                        str(output)], check=True)
    print(f"video {start}..{end}: {count} frames, {samples} samples per channel, peak {20*math.log10(peak):.2f} dBFS")


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("tag")
    parser.add_argument("--encode", action="store_true")
    parser.add_argument("--reuse", metavar="TAG", help="Read original HUDs and any missing control/video cases from TAG")
    args = parser.parse_args()
    for tag in (args.tag, args.reuse):
        if tag is not None and not re.fullmatch(r"[a-zA-Z0-9_-]+", tag):
            parser.error("Expected a run tag")
    if args.reuse and args.reuse.casefold() == args.tag.casefold():
        parser.error("Use a fresh candidate tag to preserve the reused evidence")
    root = RUNS / args.tag
    if not root.is_dir():
        parser.error("Missing run " + str(root))
    archive = RUNS / args.reuse if args.reuse else root
    if not archive.is_dir():
        parser.error("Missing evidence " + str(archive))
    before_root = archive / "before"
    after_root = root / "after"
    missing = [n for n in ("cold", "heath", "gate", "small") if not (after_root / n / "player.log").is_file()]
    if missing:
        parser.error(f"Missing current Fields runs for {args.tag}: {', '.join(missing)}")

    def after_case(name):
        current = after_root / name
        if current.exists() or name not in ("march", "arena", "keep", "video"):
            return current
        return archive / "after" / name

    errors, metrics, lettering, markers = [], {}, {}, {}

    def check(ok, message):
        if not ok:
            errors.append(message)

    def log(folder):
        data = (folder / "player.log").read_text(encoding="utf-8-sig", errors="replace")
        check("[Signals] restored=True" in data, f"{folder.name}: restoration")
        check(re.search(r"NullReferenceException|MissingReferenceException|Unhandled Exception|^\[Exception\]",
                        data, re.M) is None, f"{folder.name}: player exception")
        return data

    def sound(folder):
        files = list((folder / "sound").glob("battle_*.log"))
        if len(files) != 1:
            raise ValueError("Expected one per-battle soundlog: " + str(folder))
        return files[0].read_text(encoding="utf-8-sig")

    baseline_height = ink_height(pixels(before_root / "cold/proof/captain_banner.png"), SIZE, (907, 212, 1013, 234))
    check(baseline_height > 0, "Original captain subtitle missing from the strip")

    def read_letters(folder, player, size, expected):
        rows = re.findall(r"\[Signals\] lettering kind=(\w+) rect=(-?\d+),(-?\d+),(-?\d+),(-?\d+) rows=(\d+)", player)
        check(sorted(row[0] for row in rows) == sorted(set(expected)), folder.name + ": missing or duplicate line photo")
        heights = {}
        for kind, *coords, line_count in rows:
            box = tuple(map(int, coords))
            w, h = size
            # The reference canvas matches height. The authored full-size band is centred near 18.5% down.
            check(line_count == "1" and .33*w <= box[0] < box[2] <= .67*w and
                  .13*h <= box[1] < box[3] <= .24*h, f"{folder.name}: {kind} outside the strip or wrapped")
            photo = pixels(folder / "proof" / f"line_{kind}.png", size)
            heights[kind] = ink_height(photo, size, box)
            minimum = max(22, baseline_height) if size == SIZE else max(15, math.ceil(baseline_height * 2/3))
            check(heights[kind] >= minimum, f"{folder.name}: {kind} lettering {heights[kind]} px, minimum {minimum}")
        lettering[folder.name] = heights
        print(f"{folder.name} lettering (px): {heights}")

    comparisons = root / "comparisons"
    comparisons.mkdir(exist_ok=True)
    for name, before, after in [
        ("hold", "cold/proof/hud", "cold/proof/hud"),
        ("shrine", "cold/proof/shrine_fading", "cold/proof/shrine_fading"),
        ("captain", "cold/proof/captain_banner", "cold/proof/line_captain"),
        ("province", "cold/proof/province_title", "cold/proof/province_title"),
        *((name, name + "/proof/hud", name + "/proof/hud") for name in ("march", "arena", "keep"))
    ]:
        case, filename = after.split("/", 1)
        a, b = (before_root / before).with_suffix(".png"), (after_case(case) / filename).with_suffix(".png")
        if a.exists() and b.exists():
            pair(comparisons / (name + ".png"), a, b)
        else:
            errors.append("Missing comparison source: " + str(a if not a.exists() else b))

    baseline = log(before_root / "cold")
    check("clock=True bar=True pips=True event=True" in baseline, "Baseline needs the original Hold timer and pips")
    for name in ("march", "arena", "keep"):
        a, b = log(before_root / name), log(after_case(name))
        # Compare the presentation and objective. Clocks, kill totals and road percentages may advance between frames.
        def hud_shape(s):
            row = re.search(r"\[Signals\] hud .*", s)[0]
            row = re.sub(r"\bt=[\d.]+ |kills='[^']*'", "", row)
            return re.sub(r"\d+", "#", row)
        check(hud_shape(a) == hud_shape(b), name + ": control HUD structure or wording differs")
        audio = sound(after_case(name))
        for cue in ("war.horn", "soldier.startle"):
            check(f"signal {cue} requested=0 played=0 dropped=0" in audio, name + ": unexpected " + cue)
        check("[Signals] sky act=" not in b, name + ": unexpected fade")

    for name in ("cold", "heath", "gate", "video"):
        folder = after_case(name)
        player, audio = log(folder), sound(folder)
        is_lord = "lord=True" in player
        expected = ["captain", "shrine", "warden", "surge", "shrine", "elites"]
        if name == "video":
            expected.insert(2, "captain")
        if is_lord:
            expected.append("lord")
        calls = re.findall(r"^horn kind=(\w+) battle=([\d.]+) played=(\w+) clip=(\S+)", audio, re.M)
        events = re.findall(r"\[Signals\] event kind=(\w+) battle=([\d.]+)", player)
        lines = re.findall(r"\[Signals\] line-end kind=(\w+) battle=[\d.]+ duration=([\d.]+) changed=(\w+)", player)
        check([h[0] for h in calls] == expected, name + ": horn kinds/count")
        check([e[0] for e in events] == expected, name + ": actual event kinds/count")
        check([x[0] for x in lines] == expected, name + ": displayed line kinds/count")
        for (kind, start, played, clip), (event, at) in zip(calls, events):
            lead = float(at) - float(start)
            prefix = "close" if kind in ("lord", "warden") else "far"
            check(played == "True" and kind == event and abs(lead - 4) <= .2 and
                  clip.startswith("battle_viking_horn_call_" + prefix + "_"),
                  f"{name}: {kind} lead={lead:.3f} played={played} clip={clip}")
            print(f"{name} {kind}: actual event {at}, horn {start}, lead {lead:.3f} s")
        for kind, duration, changed in lines:
            check(abs(float(duration) - 3) <= .15 and changed == "True", f"{name}: {kind} displayed {duration}s")
        starts = re.findall(r"\[Signals\] line-start kind=(\w+) battle=[\d.]+ text='([^']*)'", player)
        texts = dict(captain="An Ember Captain rises to the east." if name == "gate" else "A Bone Captain rises to the east.",
                     shrine="A shrine stirs to the north.", warden="The Warden comes from the south.",
                     surge="Demons surge from the west." if name == "gate" else "The dead surge from the west.",
                     elites="Elites rise.", lord="The Lord comes.")
        check([x[0] for x in starts] == expected and all(texts[k] == line for k, line in starts),
              name + ": displayed text or screen bearing")
        check(f"signal war.horn requested={len(expected)} played={len(expected)} dropped=0" in audio,
              name + ": horn summary")
        check("signal soldier.startle requested=6 played=5 dropped=1" in audio, name + ": startle budget")
        rattles = [float(t) for t in re.findall(r"^startle battle=[\d.]+ audio=([\d.]+) played=True", audio, re.M)]
        check(len(rattles) == 5 and all(b-a >= .499 for a, b in zip(rattles, rattles[3:])),
              name + ": three-startles rolling limit")
        fades = re.findall(r"\[Signals\] sky act=(\d) begin=([\d.]+) end=[\d.]+ duration=([\d.]+)", player)
        check([x[0] for x in fades] == ["2","3"] and all(
            abs(float(dt) - 6) <= .15 and abs(float(at) - (180 if act == "2" else 315)) <= .2
            for act, at, dt in fades), name + ": act transition or six-second fade")
        if name == "video":
            for start, end in [(90,210), (300,360)]:
                output = None
                if args.encode:
                    output = (folder / "proof" / f"video_{start}" / "hold.mp4" if folder.parent == after_root
                              else root / "encoded" / f"video_{start}.mp4")
                movie(folder / "proof", start, end, output)
            continue
        check("clock=False bar=False pips=False event=False remaining='' road=False objective='HOLD THE FIELD'" in player,
              name + ": Hold plate")
        check(re.search(r"reaping remaining='\d+:\d\d left' visible=True", player), name + ": Reaping countdown")
        read_letters(folder, player, SIZE, expected)
        receipts = re.findall(r"\[Signals\] marker shot=(\w+) remaining=([\d.]+) alpha=([\d.]+) count='(\d+ / \d+)' "
                              r"visible=True center=([\d.]+),([\d.]+) masked=(\d+)", player)
        check([r[0] for r in receipts] == ["shrine_fading", "shrine_dim"], name + ": two visible shrine markers")
        if len(receipts) == 2:
            bright, dim = receipts
            markers[name] = [dict(shot=r[0], alpha=float(r[2]), count=r[3]) for r in receipts]
            check(7 <= float(bright[1]) <= 9 and 1 <= float(dim[1]) <= 4 and
                  float(bright[2]) - float(dim[2]) >= .38 and
                  all(abs(float(r[4])-960) <= 2 and abs(float(r[5])-540) <= 2 and int(r[6]) > 0 for r in receipts),
                  name + ": shrine timing, alpha separation, framing or combat mask")
            first = folder / "proof/shrine_fading.png"
            second = folder / "proof/shrine_dim.png"
            bright_rgb, dim_rgb = pixels(first), pixels(second)
            # The icon is centred in both native frames. Reject identical/blank copies of the marker.
            changed = 0
            for y in range(508, 572):
                for x in range(928, 992):
                    i = (y*SIZE[0] + x)*3
                    if max(abs(bright_rgb[i+c] - dim_rgb[i+c]) for c in range(3)) >= 8:
                        changed += 1
            check(changed >= 64, f"{name}: shrine centre changed in only {changed} pixels")
            pair(comparisons / f"shrine_flicker_{name}.png", first, second, crop_marker=True)
        check("enrage=True ground=True staged=True" in player, name + ": palette witness")
        for shot in ["hud", "palette", "reaping", "shrine_dim", "shrine_fading", *("line_" + k for k in set(expected))]:
            check((folder / "proof" / (shot + ".png")).is_file(), f"{name}: missing {shot}")
        captures = re.findall(r"\[Signals\] fixed act=(\d) t=([\d.]+) (pos=.*? fov=[\d.]+) sun=([\d.]+) ambient=([\d.]+) fog=([\d.]+)", player)
        check(len(captures) == 3 and len({row[2] for row in captures}) == 1, name + ": fixed camera/lens")
        for row, act, at, sun, amb, fog in zip(captures, (1,2,3), (60,210,330), (1,.80,.62), (1,.85,.70), (1,1.15,1.30)):
            check(int(row[0]) == act and abs(float(row[1])-at) <= .2 and all(
                abs(float(row[i]) - float(captures[0][i]) * mul) <= .0001 for i,mul in ((3,sun),(4,amb),(5,fog))),
                f"{name}: act {act} sampling time or light multipliers")
        plates = re.findall(r"\[Signals\] fixed act=\d [^\n]* scenery=(\d+) masked=(\d+)", player)
        check(len(plates) == 3 and len({r[0] for r in plates}) == 1 and all(int(s) > 0 and int(m) > 0 for s,m in plates),
              name + ": authored scenery and gameplay mask for all three plates")
        values = [means(pixels(folder / "proof" / f"sky_{a}.png")) for a in (1,2,3)]
        rel = [100*y / values[0][0] for y,s in values]
        metrics[name] = [dict(act=i+1, brightness=y, saturation=s, percent=rel[i]) for i,(y,s) in enumerate(values)]
        print(name, json.dumps(metrics[name]))
        check(75 <= rel[1] <= 85 and 57 <= rel[2] <= 67, name + ": mean screen brightness")
        check(values[2][1] >= values[0][1], name + ": act 3 saturation")
    small = after_case("small")
    small_log = log(small)
    check("viewport=1280x720" in small_log, "720p player viewport")
    small_lines = re.findall(r"\[Signals\] line-start kind=(\w+) battle=[\d.]+ text='([^']*)'", small_log)
    check(small_lines == [("captain", "A Bone Captain rises to the east."), ("shrine", "A shrine stirs to the north.")],
          "720p captain and shrine wording")
    read_letters(small, small_log, SMALL, ("captain", "shrine"))
    for kind, height in lettering["small"].items():
        check(abs(height - lettering["cold"].get(kind, 0)*2/3) <= 3, f"720p {kind} typography scale")
    sources = dict(before=before_root.parent.name, fields=args.tag,
                   **{n: after_case(n).parent.parent.name for n in ("march", "arena", "keep", "video")})
    report = dict(sources=sources, fields=metrics, baseline_subtitle_px=baseline_height,
                  lettering_px=lettering, shrine=markers, errors=errors)
    (root / "measurements.json").write_text(json.dumps(report, indent=2))
    if errors:
        raise SystemExit("FAIL\n" + "\n".join(errors))
    print("PASS: section 5 numbers, event timing, HUD receipts and capture files. Review the images and mix by eye and ear.")


if __name__ == "__main__":
    main()
