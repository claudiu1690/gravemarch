"""Compile this lane against Unity's cached Bee inputs and run the managed rules checks."""
import os
from pathlib import Path
import subprocess

ROOT = Path(__file__).resolve().parents[1]
DATA = Path("C:/Program Files/Unity/Hub/Editor/6000.6.5f1/Editor/Data")
SDK = DATA / "DotNetSdk"
OUT = ROOT / "Builds/R37RulesCompile"
PROOF = ROOT / "docs/shots/round37/rules/managed"
NEW_SCRIPTS = {
    "Progression", "ProgressionDebug", "BattleRules", "CampaignRules",
    "ShrineGifts", "GMRuleMarkers", "RulesR37Build",
}


def run(command, log, env):
    result = subprocess.run(command, cwd=ROOT, env=env, capture_output=True,
                            encoding="utf-8", errors="replace")
    log.write_text(result.stdout + result.stderr, encoding="utf-8")
    if result.returncode:
        raise RuntimeError(f"{command[0]} failed ({result.returncode}). See {log}")
    return result.stdout.lstrip("\ufeff")


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    PROOF.mkdir(parents=True, exist_ok=True)
    env = dict(os.environ, TEMP=str(OUT), TMP=str(OUT), DOTNET_CLI_HOME=str(OUT),
               DOTNET_CLI_TELEMETRY_OPTOUT="1", DOTNET_SKIP_FIRST_TIME_EXPERIENCE="1")
    compiler = [str(SDK / "dotnet.exe"), str(next(SDK.glob("sdk/*/Roslyn/bincore/csc.dll")))]
    bee = ROOT / "Library/Bee/artifacts"
    summary = []
    for target, assembly in [("E", "Assembly-CSharp"), ("E", "Assembly-CSharp-Editor"),
                             ("P", "Assembly-CSharp")]:
        original = bee / f"1900b0a{target}.dag" / (assembly + ".rsp")
        args = original.read_text(encoding="utf-8-sig").splitlines()
        sources = {arg.strip('"').replace("\\", "/") for arg in args}
        args = [arg for arg in args if not arg.startswith(("-out:", "-refout:"))]
        if assembly.endswith("-Editor"):
            args = [f'-r:"{OUT / "EAssembly-CSharp.dll"}"' if
                    arg.startswith("-r:") and "/Assembly-CSharp.ref.dll" in arg else arg for arg in args]
        for file in sorted((ROOT / "Assets/Gravemarch").rglob("*.cs")):
            path = file.relative_to(ROOT).as_posix()
            if file.stem in NEW_SCRIPTS and path not in sources and ("/Editor/" in path) == assembly.endswith("-Editor"):
                args.append(f'"{path}"')
        name = target + assembly
        args.append(f'-out:"{OUT / (name + ".dll")}"')
        response = OUT / (name + ".rsp")
        response.write_text("\n".join(args), encoding="utf-8-sig")
        log = OUT / (name + ".log")
        output = run([*compiler, "@" + str(response)], log, env)
        summary.append(f"{name}: 0 errors, {sum('warning CS' in line for line in output.splitlines())} compiler warnings")
    references = [arg for arg in (OUT / "EAssembly-CSharp.rsp").read_text(encoding="utf-8-sig").splitlines()
                  if arg.startswith("-r:")]
    checks = OUT / "RulesChecks.exe"
    options = references + ["-nostdlib", "-nowarn:1701", "-target:exe", f'-r:"{OUT / "EAssembly-CSharp.dll"}"',
                            f'-out:"{checks}"', f'"{ROOT / "Tools/RulesR37Checks.cs"}"']
    response = OUT / "checks.rsp"
    response.write_text("\n".join(options), encoding="utf-8-sig")
    run([*compiler, "@" + str(response)], OUT / "checks-build.log", env)
    env["MONO_PATH"] = os.pathsep.join(map(str, [OUT, DATA / "Managed/UnityEngine",
                                                bee / "1900b0aE.dag", ROOT / "Library/ScriptAssemblies"]))
    scene = ROOT / "Assets/Gravemarch/World/Scenes/Conquest_Harrowmark_Wide.unity"
    output = run([str(DATA / "MonoBleedingEdge/bin/mono.exe"), str(checks), str(scene), "-autotest",
                  "-savedir", str(OUT / "save")], OUT / "checks.log", env)
    report = "\n".join(summary) + "\n" + output
    (PROOF / "checks.txt").write_text(report, encoding="utf-8")
    print(report)


if __name__ == "__main__":
    main()
