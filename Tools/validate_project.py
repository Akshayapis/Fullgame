#!/usr/bin/env python3
"""Static integrity checks for the Iron Horizon Unity 6 project (no Unity Editor required)."""
import os
import re
import sys

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
UNITY = os.path.join(ROOT, "IronHorizon")
errors = []
warnings = []


def check(cond, msg):
    if not cond:
        errors.append(msg)


def strip_cs_comments_and_strings(text):
    out = []
    i = 0
    n = len(text)
    while i < n:
        c = text[i]
        if c == "/" and i + 1 < n and text[i + 1] == "/":
            while i < n and text[i] != "\n":
                i += 1
        elif c == "/" and i + 1 < n and text[i + 1] == "*":
            i += 2
            while i + 1 < n and not (text[i] == "*" and text[i + 1] == "/"):
                i += 1
            i += 2
        elif c == "@" and i + 1 < n and text[i + 1] == '"':
            i += 2
            while i < n:
                if text[i] == '"':
                    if i + 1 < n and text[i + 1] == '"':
                        i += 2
                        continue
                    i += 1
                    break
                i += 1
        elif c == '"' or c == "'":
            quote = c
            i += 1
            while i < n:
                if text[i] == "\\":
                    i += 2
                    continue
                if text[i] == quote:
                    i += 1
                    break
                i += 1
        else:
            out.append(c)
            i += 1
    return "".join(out)


def check_brackets(path, text):
    cleaned = strip_cs_comments_and_strings(text)
    stack = []
    pairs = {")": "(", "]": "[", "}": "{"}
    for line_no, line in enumerate(cleaned.splitlines(), 1):
        for ch in line:
            if ch in "([{":
                stack.append((ch, line_no))
            elif ch in ")]}":
                if not stack or stack[-1][0] != pairs[ch]:
                    errors.append(f"{path}:{line_no} mismatched '{ch}'")
                    return
                stack.pop()
    if stack:
        errors.append(f"{path}: unclosed {stack[-1][0]} at line {stack[-1][1]}")


def main():
    # Core project files
    required = [
        "IronHorizon/ProjectSettings/ProjectVersion.txt",
        "IronHorizon/ProjectSettings/EditorBuildSettings.asset",
        "IronHorizon/ProjectSettings/ProjectSettings.asset",
        "IronHorizon/ProjectSettings/QualitySettings.asset",
        "IronHorizon/ProjectSettings/InputManager.asset",
        "IronHorizon/Packages/manifest.json",
        "IronHorizon/Assets/Plugins/Android/AndroidManifest.xml",
        "IronHorizon/Assets/Plugins/Android/mainTemplate.gradle",
        "IronHorizon/Assets/Plugins/Android/proguard-user.txt",
        "IronHorizon/Assets/Shaders/IH_VertexColor.shader",
        "IronHorizon/Assets/Resources/UI/logo.png",
        "IronHorizon/Assets/Resources/UI/splash.png",
        "IronHorizon/Assets/Resources/NetworkConfig.txt",
        "IronHorizon/Assets/Resources/Prefabs/Combatant.prefab",
        "IronHorizon/Assets/Resources/Prefabs/Vehicle.prefab",
        "IronHorizon/Assets/Resources/Prefabs/LootDrop.prefab",
        "IronHorizon/Assets/Plugins/Android/res/mipmap-mdpi/app_icon.png",
        "IronHorizon/Assets/Plugins/Android/res/mipmap-xxxhdpi/app_icon.png",
        ".github/workflows/android-build.yml",
        "README.md",
    ]
    for rel in required:
        check(os.path.isfile(os.path.join(ROOT, rel)), "Missing required file: " + rel)

    # C# source integrity
    cs_files = []
    type_names = {}
    for dirpath, _, filenames in os.walk(os.path.join(UNITY, "Assets", "Scripts")):
        for name in filenames:
            if not name.endswith(".cs"):
                continue
            full = os.path.join(dirpath, name)
            rel = os.path.relpath(full, ROOT)
            cs_files.append(rel)
            with open(full, "r", encoding="utf-8") as f:
                text = f.read()
            check_brackets(rel, text)
            for m in re.finditer(r"\b(?:class|struct|interface|enum)\s+([A-Za-z_][A-Za-z0-9_]*)\b", text):
                tname = m.group(1)
                if tname in type_names:
                    warnings.append(f"Duplicate type name '{tname}' in {type_names[tname]} and {rel}")
                else:
                    type_names[tname] = rel

    check(len(cs_files) >= 45, f"Expected >=45 C# scripts, found {len(cs_files)}")

    # Boot flow must register SceneLoader, otherwise GameBootstrap cannot leave Boot.unity.
    bootstrap = open(os.path.join(UNITY, "Assets", "Scripts", "Core", "GameBootstrap.cs"), encoding="utf-8").read()
    check("AddComponent<SceneLoader>()" in bootstrap, "GameBootstrap does not register SceneLoader")

    # Mixed System/UnityEngine using files must qualify ambiguous Object and Random references.
    for rel in cs_files:
        text = open(os.path.join(ROOT, rel), encoding="utf-8").read()
        usings = re.findall(r"^using\s+([\w.]+);", text, re.M)
        if "System" in usings and "UnityEngine" in usings:
            for m in re.finditer(r"(?<![.\w])(Object\.Destroy|Random\s*[.(])", strip_cs_comments_and_strings(text)):
                errors.append(f"{rel}: ambiguous '{m.group(1)}' in file with both System and UnityEngine usings")

    # Scenes & EditorBuildSettings GUIDs
    build_settings = open(os.path.join(UNITY, "ProjectSettings", "EditorBuildSettings.asset"), encoding="utf-8").read()
    for guid in re.findall(r"guid: ([0-9a-fA-F]{32})", build_settings):
        found = False
        for dirpath, _, filenames in os.walk(os.path.join(UNITY, "Assets")):
            for name in filenames:
                if name.endswith(".meta"):
                    with open(os.path.join(dirpath, name), encoding="utf-8") as f:
                        if guid in f.read():
                            found = True
                            break
            if found:
                break
        check(found, "EditorBuildSettings GUID has no .meta: " + guid)

    # Every asset has .meta
    missing_meta = []
    for dirpath, dirnames, filenames in os.walk(os.path.join(UNITY, "Assets")):
        rel_dir = os.path.relpath(dirpath, UNITY)
        if rel_dir != "Assets" and not os.path.isfile(os.path.join(dirpath, ".meta")):
            missing_meta.append(rel_dir)
        for name in filenames:
            if not name.endswith(".meta") and not os.path.isfile(os.path.join(dirpath, name + ".meta")):
                missing_meta.append(os.path.join(rel_dir, name))
    check(not missing_meta, "Missing .meta files: " + ", ".join(missing_meta[:10]))

    # Server files
    for rel in ["IronHorizon/Server/IronHorizon.Server.csproj", "IronHorizon/Server/Program.cs",
                "IronHorizon/Server/AuthoritativeMatchServer.cs", "IronHorizon/Server/RewardValidator.cs"]:
        check(os.path.isfile(os.path.join(ROOT, rel)), "Missing server file: " + rel)

    print(f"Validated {len(cs_files)} C# scripts, {len(type_names)} types.")
    for w in warnings:
        print("WARN:", w)
    if errors:
        for e in errors:
            print("ERROR:", e)
        print(f"FAILED with {len(errors)} error(s)")
        return 1
    print("PROJECT VALIDATION PASSED")
    return 0


if __name__ == "__main__":
    sys.exit(main())
