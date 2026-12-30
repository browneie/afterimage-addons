#!/usr/bin/env python3
"""Builds, checks and lists the add-ons.

  build.py check            is every addon.json right?
  build.py mac [id ...]     build/<id>-<version>-mac.zip      (on a Mac with Xcode's command line tools)
  build.py windows [id ...] build/<id>-<version>-windows.zip  (anywhere with the .NET 10 SDK)
  build.py mac new          only the ones whose version isn't in afterimage.json yet (also: windows new)
  build.py list             put the zips from build/ in downloads/ and in afterimage.json, keeping what's listed for the others
"""
import hashlib, json, os, re, shutil, subprocess, sys, zipfile
from pathlib import Path

ROOT = Path(__file__).resolve().parent
BUILD = ROOT / "build"
DOWNLOADS = "https://raw.githubusercontent.com/browneie/afterimage-addons/main/downloads/"
REQUIRED = {"id": str, "name": str, "version": str, "author": str, "description": str, "place": str}
OPTIONAL = {"button": str, "icon": str, "input": str, "extension": str, "width": int, "fps": (int, float), "maxSeconds": (int, float), "copy": bool, "formats": list, "feature": str, "systems": list}


def manifests():
    return {p.parent.name: json.loads(p.read_text("utf-8")) for p in sorted(ROOT.glob("addons/*/addon.json"))}


def problems(folder, a):
    for key, kind in REQUIRED.items():
        if not isinstance(a.get(key), kind) or not a[key]:
            yield f'"{key}" is missing'
    for key, value in a.items():
        if key not in REQUIRED and key not in OPTIONAL:
            yield f'"{key}" isn\'t something Afterimage knows'
        elif key in OPTIONAL and not isinstance(value, OPTIONAL[key]):
            yield f'"{key}" has the wrong kind of value'
    if folder in ("new", "blur"):
        yield "that id is taken"
    if a.get("id") != folder or not re.fullmatch(r"[a-z0-9][a-z0-9-]{0,39}", folder):
        yield '"id" has to be the folder\'s name: small letters, numbers and dashes'
    if not re.fullmatch(r"\d+\.\d+\.\d+", str(a.get("version"))):
        yield '"version" has to look like 1.0.0'
    if a.get("place") not in ("clip", "trim", "settings"):
        yield '"place" has to be "clip" or "trim"'
    if len(str(a.get("name"))) > 30 or len(str(a.get("description"))) > 120:
        yield "the name can have 30 letters, and the description 120"
    if "feature" in a or a.get("place") == "settings":
        if a.get("place") != "settings" or a.get("feature") not in ("keys", "phone", "recap", "obs"):
            yield '"place": "settings" and "feature" are only for parts of Afterimage itself'
        return
    if "formats" in a:
        if a["place"] != "trim" or not set(a["formats"]) <= {"h264", "hevc", "av1", "uhd"}:
            yield '"formats" can have "h264", "hevc", "av1" and "uhd", with "place": "trim"'
        return
    if a.get("input") not in ("clip", "frames", "sound"):
        yield '"input" has to be "clip", "frames" or "sound"'
    if not a.get("button") or len(a["button"]) > 20:
        yield '"button" is what the button says, in up to 20 letters'
    if not re.fullmatch(r"[a-z0-9]{1,5}", str(a.get("extension"))):
        yield '"extension" is the new file\'s, like "mp3"'
    if not (ROOT / "addons" / folder / "mac").is_dir() and not (ROOT / "addons" / folder / "windows").is_dir():
        yield "there's no mac or windows folder"


def check():
    bad = [f"addons/{f}: {p}" for f, a in manifests().items() for p in problems(f, a)]
    print("\n".join(bad) or f"{len(manifests())} add-ons are right")
    return not bad


def run(*args, **more):
    print("+", *args)
    subprocess.run([str(a) for a in args], check=True, **more)


def build(system, addon, a):
    source, out = ROOT / "addons" / addon / system, BUILD / system / addon
    if system not in a.get("systems", ("mac", "windows")) or not source.is_dir() and "formats" not in a and "feature" not in a:
        return
    shutil.rmtree(out, ignore_errors=True)
    out.mkdir(parents=True)
    shutil.copy(ROOT / "addons" / addon / "addon.json", out)
    if source.is_dir() and system == "mac":
        parts = []
        for cpu in ("arm64", "x86_64"):
            parts.append(BUILD / f"{addon}-{cpu}")
            run("swiftc", "-O", "-target", f"{cpu}-apple-macos15.0", *sorted(source.glob("*.swift")), "-o", parts[-1])
        run("lipo", "-create", *parts, "-output", out / "run")
        run("strip", "-S", out / "run")
        run("codesign", "--force", "--sign", "-", out / "run")
    elif source.is_dir():
        run("dotnet", "publish", source / "Addon.csproj", "-c", "Release", "-o", out, "-p:DebugType=none", "-p:ContinuousIntegrationBuild=true", "-nologo", "-v", "q")
        if not (out / "run.dll").exists():
            sys.exit(f"addons/{addon}/windows didn't make a run.dll")
    file = BUILD / f"{addon}-{a['version']}-{system}.zip"
    file.unlink(missing_ok=True)
    with zipfile.ZipFile(file, "w", zipfile.ZIP_DEFLATED) as z:
        for path in sorted(p for p in out.rglob("*") if p.is_file()):
            info = zipfile.ZipInfo(str(path.relative_to(out)).replace(os.sep, "/"))
            info.external_attr = (0o100755 if path.name == "run" else 0o100644) << 16  # without the 0o100000, macOS ignores the rest
            info.compress_type = zipfile.ZIP_DEFLATED
            z.writestr(info, path.read_bytes())
    print(file.relative_to(ROOT), file.stat().st_size, "bytes")


def unlisted():
    old = {a["id"]: a["version"] for a in json.loads((ROOT / "afterimage.json").read_text("utf-8")).get("addons", [])}
    return {f: a for f, a in manifests().items() if old.get(f) != a["version"]}


def write_list():
    path = ROOT / "afterimage.json"
    listed = json.loads(path.read_text("utf-8"))
    old = {a["id"]: a for a in listed.get("addons", [])}
    listed["addons"] = []
    for addon, a in manifests().items():
        # A version that's out is never replaced: people already have it.
        if addon in old and old[addon]["version"] == a["version"]:
            listed["addons"].append(old[addon])
            continue
        # Merged while this was building: the next run has it.
        if not list(BUILD.glob(f"{addon}-{a['version']}-*.zip")):
            listed["addons"] += [old[addon]] if addon in old else []
            continue
        for system in ("mac", "windows"):
            file = BUILD / f"{addon}-{a['version']}-{system}.zip"
            if file.exists():
                (ROOT / "downloads").mkdir(exist_ok=True)
                shutil.copy(file, ROOT / "downloads")
                a[system] = {"url": DOWNLOADS + file.name, "sha256": hashlib.sha256(file.read_bytes()).hexdigest(), "size": file.stat().st_size}
        listed["addons"].append(a)
    path.write_text(json.dumps(listed, indent=2, ensure_ascii=False) + "\n", "utf-8")


if __name__ == "__main__":
    what, only = (sys.argv + ["check"])[1], sys.argv[2:]
    if what in ("mac", "windows"):
        for addon, a in (unlisted() if only == ["new"] else manifests()).items():
            if only in ([], ["new"]) or addon in only:
                build(what, addon, a)
    elif what == "list":
        write_list()
    elif not check():
        sys.exit(1)
