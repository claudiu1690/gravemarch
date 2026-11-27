"""Build the pre-Signals player using the prepared field assets in this lane."""
from pathlib import Path
import hashlib
import json
import subprocess
import sys
import uuid

ROOT = Path(__file__).resolve().parents[2]
SEAM = "74880b8fea25ad7242a680128387963a9bacf61a"
FILES = ["Core/Scripts/BattleSky.cs", "Audio/GMAudio.cs", "Audio/GMAudio.Events.cs",
         "Audio/Resources/GMSoundBank.asset",
         *["UI/Scripts/" + name + ".cs" for name in
           ("GMBattleHud", "GMBannerView", "GMPlaceMarkers", "GMObjectiveMarker")]]
FILES = ["Assets/Gravemarch/" + f for f in FILES]
digest = lambda data: hashlib.sha256(data).hexdigest()


def original(path):
    return subprocess.check_output(["git", "cat-file", "blob", SEAM + ":" + path], cwd=ROOT)


def restore(folder):
    manifest = json.loads((folder / "receipt.json").read_text())
    if set(manifest) != set(FILES):
        raise RuntimeError("Invalid baseline receipt " + str(folder))
    conflicts = []
    for name in FILES:
        target = ROOT / name
        candidate = (folder / name).read_bytes()
        receipt = manifest[name]
        if digest(candidate) != receipt["candidate"]:
            conflicts.append("Damaged candidate backup: " + name)
            continue
        if digest(target.read_bytes()) not in receipt.values():
            conflicts.append("Concurrent edit preserved for " + name + ". Verified backup: " + str(folder / name))
            continue
        try:
            target.write_bytes(candidate)
            if target.read_bytes() != candidate:
                raise IOError("Byte verification failed")
        except OSError as exc:
            conflicts.append(f"Restore failed for {name}: {exc}")
    if conflicts:
        raise RuntimeError("\n".join(conflicts))


def main():
    backups = ROOT / "Builds" / "r39_signals_baseline_sources"
    if len(sys.argv) == 3 and sys.argv[1] == "recover":
        folder = (backups / sys.argv[2]).resolve()
        if folder.parent != backups:
            raise ValueError("Expected a baseline receipt folder name")
        restore(folder)
        return
    if len(sys.argv) != 1:
        raise ValueError("Use no arguments, or recover <receipt folder>")
    if not (ROOT / "Tools/RunUnity.ps1").is_file():
        raise ValueError("Expected the script inside the Signals lane")
    head = subprocess.check_output(["git", "rev-parse", "HEAD"], cwd=ROOT, text=True).strip()
    if head != SEAM:
        raise ValueError("Baseline command belongs to the unmerged round 39 seam copy")
    # The prepared scenes are working-tree inputs. Stage only the eight owned production files.
    # Leave the new, opt-in observer in both builds so the same bot can photograph both versions.
    folder = backups / uuid.uuid4().hex
    manifest, old = {}, {}
    for name in FILES:
        target = ROOT / name
        data = target.read_bytes()
        blob = original(name)
        if b"\r\n" in data:
            blob = blob.replace(b"\r\n", b"\n").replace(b"\n", b"\r\n")
        backup = folder / name
        backup.parent.mkdir(parents=True, exist_ok=True)
        backup.write_bytes(data)
        if backup.read_bytes() != data:
            raise IOError("Backup verification failed: " + name)
        old[name] = blob
        manifest[name] = dict(candidate=digest(data), baseline=digest(blob))
    (folder / "receipt.json").write_text(json.dumps(manifest, indent=2))
    print("Verified source backup", folder, flush=True)
    try:
        for name in FILES:
            (ROOT / name).write_bytes(old[name])
            if digest((ROOT / name).read_bytes()) != manifest[name]["baseline"]:
                raise IOError("Baseline verification failed: " + name)
        subprocess.run(["powershell", "-NoProfile", "-ExecutionPolicy", "Bypass", "-File",
                        str(ROOT / "Tools/RunUnity.ps1"), "-projectPath", str(ROOT),
                        "-Method", "Gravemarch.CoreEditor.GMR39Signals.Before",
                        "-Log", "Builds/r39_signals_before_build.log",
                        "-SaveDir", "Builds/testsave_r39_signals/editor_before"], cwd=ROOT, check=True)
    finally:
        restore(folder)
        print("Verified candidate sources restored", flush=True)


if __name__ == "__main__":
    main()
