#!/usr/bin/env python3
"""Lightweight source/project checks that run before the licensed Unity build."""
import json
import re
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
errors = []


def require_file(relative):
    path = ROOT / relative
    if not path.is_file() or path.stat().st_size == 0:
        errors.append(f"Missing or empty required file: {relative}")
    return path


def strip_csharp_noncode(source):
    out = []
    i = 0
    state = "code"
    while i < len(source):
        ch = source[i]
        nxt = source[i + 1] if i + 1 < len(source) else ""
        if state == "code":
            if ch == "/" and nxt == "/":
                state = "line_comment"
                out.extend("  ")
                i += 2
                continue
            if ch == "/" and nxt == "*":
                state = "block_comment"
                out.extend("  ")
                i += 2
                continue
            if ch == '"':
                state = "string"
                out.append(" ")
            elif ch == "'":
                state = "char"
                out.append(" ")
            else:
                out.append(ch)
        elif state == "line_comment":
            if ch == "\n":
                state = "code"
                out.append("\n")
            else:
                out.append(" ")
        elif state == "block_comment":
            if ch == "*" and nxt == "/":
                out.extend("  ")
                state = "code"
                i += 2
                continue
            out.append("\n" if ch == "\n" else " ")
        else:
            terminator = '"' if state == "string" else "'"
            if ch == "\\":
                out.append(" ")
                if i + 1 < len(source):
                    out.append("\n" if source[i + 1] == "\n" else " ")
                    i += 2
                    continue
            elif ch == terminator:
                state = "code"
                out.append(" ")
            else:
                out.append("\n" if ch == "\n" else " ")
        i += 1
    if state in ("block_comment", "string", "char"):
        errors.append(f"Unterminated C# {state}")
    return "".join(out)


def check_delimiters(path):
    source = path.read_text(encoding="utf-8")
    code = strip_csharp_noncode(source)
    pairs = {"}": "{", ")": "(", "]": "["}
    stack = []
    line = 1
    for ch in code:
        if ch == "\n":
            line += 1
        elif ch in "({[":
            stack.append((ch, line))
        elif ch in ")}]":
            if not stack or stack[-1][0] != pairs[ch]:
                errors.append(f"Unbalanced delimiter {ch} in {path.relative_to(ROOT)}:{line}")
                return
            stack.pop()
    if stack:
        token, start_line = stack[-1]
        errors.append(f"Unclosed delimiter {token} in {path.relative_to(ROOT)}:{start_line}")


required = [
    "Assets/Scenes/Main.unity",
    "Assets/Scenes/Main.unity.meta",
    "Assets/Scripts/StreetRacerBootstrap.cs",
    "Assets/Scripts/StreetRacerBootstrap.cs.meta",
    "Assets/Scripts/RoadCourse.cs",
    "Assets/Scripts/VehicleController.cs",
    "Assets/Scripts/RaceDirector.cs",
    "Assets/Scripts/GameUI.cs",
    "Assets/Scripts/PlayerProfile.cs",
    "Assets/Scripts/Localization.cs",
    "Assets/Scripts/AudioDirector.cs",
    "Assets/Editor/AndroidBuild.cs",
    "ProjectSettings/ProjectVersion.txt",
    "ProjectSettings/EditorBuildSettings.asset",
    "Packages/manifest.json",
    ".github/workflows/android.yml",
    "Assets/Resources/NotoSansArabic-Regular.ttf",
    "Assets/Resources/FONT-LICENSE.txt",
    "README.md",
    "Documentation/BUILD_REPORT.md",
]
for item in required:
    require_file(item)

for path in sorted((ROOT / "Assets/Scripts").glob("*.cs")):
    check_delimiters(path)
for path in sorted((ROOT / "Assets/Editor").glob("*.cs")):
    check_delimiters(path)

try:
    manifest = json.loads((ROOT / "Packages/manifest.json").read_text(encoding="utf-8"))
    if not isinstance(manifest, dict):
        errors.append("Packages/manifest.json must contain a JSON object")
    else:
        dependencies = manifest.get("dependencies", {})
        if not isinstance(dependencies, dict) or dependencies.get("com.unity.ugui") != "1.0.0":
            errors.append("Packages/manifest.json must include com.unity.ugui 1.0.0 for runtime UI")
except Exception as exc:
    errors.append(f"Invalid Packages/manifest.json: {exc}")

scene = (ROOT / "Assets/Scenes/Main.unity").read_text(encoding="utf-8") if (ROOT / "Assets/Scenes/Main.unity").exists() else ""
script_meta = (ROOT / "Assets/Scripts/StreetRacerBootstrap.cs.meta").read_text(encoding="utf-8") if (ROOT / "Assets/Scripts/StreetRacerBootstrap.cs.meta").exists() else ""
scene_guid = re.search(r"guid:\s*([0-9a-f]{32})", script_meta)
if not scene_guid or scene_guid.group(1) not in scene:
    errors.append("Main.unity does not reference the StreetRacerBootstrap script GUID")

bootstrap = (ROOT / "Assets/Scripts/StreetRacerBootstrap.cs").read_text(encoding="utf-8") if (ROOT / "Assets/Scripts/StreetRacerBootstrap.cs").exists() else ""
if 'com.amir.streetracer' not in (ROOT / "Assets/Editor/AndroidBuild.cs").read_text(encoding="utf-8"):
    errors.append("Android package identifier is missing from the build entry point")
if "StreetRacer.StreetRacerBootstrap" not in (ROOT / "Assets/Editor/AndroidBuild.cs").read_text(encoding="utf-8"):
    errors.append("Build entry point does not verify the runtime bootstrap type")
if "targetFrameRate = lowSpecDevice ? 30 : 60" not in bootstrap:
    errors.append("Adaptive 30/60 FPS target is missing")

for expected, file_name in [
    ("Neon City", "Assets/Scripts/RoadCourse.cs"),
    ("Industrial District", "Assets/Scripts/RoadCourse.cs"),
    ("Mountain Highway", "Assets/Scripts/RoadCourse.cs"),
    ("Downtown Night", "Assets/Scripts/RoadCourse.cs"),
    ("Coastal Highway", "Assets/Scripts/RoadCourse.cs"),
]:
    text = (ROOT / file_name).read_text(encoding="utf-8")
    if expected not in text:
        errors.append(f"Track catalog is missing: {expected}")

workflow = (ROOT / ".github/workflows/android.yml").read_text(encoding="utf-8") if (ROOT / ".github/workflows/android.yml").exists() else ""
for secret in ("UNITY_LICENSE", "UNITY_EMAIL", "UNITY_PASSWORD"):
    if secret not in workflow:
        errors.append(f"GitHub Actions workflow is missing required Unity secret reference: {secret}")
if "python3 Tools/validate_project.py" not in workflow:
    errors.append("GitHub Actions workflow must run the project validator before building")
if "path: Builds/StreetRacer.apk" not in workflow:
    errors.append("GitHub Actions workflow must upload Builds/StreetRacer.apk")

race_source = (ROOT / "Assets/Scripts/RaceDirector.cs").read_text(encoding="utf-8")
if "marker.CrossedStart = true;" not in race_source:
    errors.append("RaceDirector must synchronize the crossed-start marker used by the lap HUD")

if errors:
    print("STREET RACER static validation failed:")
    for error in errors:
        print(" - " + error)
    sys.exit(1)

print("STREET RACER static validation passed: required project files, metadata, UGUI dependency, runtime entry point, five track names, lap HUD state, Unity secret references, workflow validation/artifact steps, and C# delimiter balance are present.")
print("This is a source-structure check; Unity compilation, APK building, and device runtime testing still require a licensed Unity Android build environment.")
