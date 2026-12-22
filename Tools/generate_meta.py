#!/usr/bin/env python3
"""Create deterministic Unity .meta files (GUIDs) for every asset and folder."""
import hashlib
import os

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", "IronHorizon", "Assets"))

SCENE_GUIDS = {
    "Scenes/Boot.unity": "00000000000000000000000000000001",
    "Scenes/Lobby.unity": "00000000000000000000000000000002",
    "Scenes/BattleGreenland.unity": "00000000000000000000000000000003",
    "Scenes/BattleDesertStorm.unity": "00000000000000000000000000000004",
    "Scenes/BattleSnowfall.unity": "00000000000000000000000000000005",
}


def guid_for(rel_path):
    if rel_path in SCENE_GUIDS:
        return SCENE_GUIDS[rel_path]
    return hashlib.md5(("IronHorizon/" + rel_path).encode("utf-8")).hexdigest()


def meta_content(rel_path, is_dir):
    guid = guid_for(rel_path)
    ext = os.path.splitext(rel_path)[1].lower()
    header = f"fileFormatVersion: 2\nguid: {guid}\n"
    if is_dir:
        return header + "folderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n"
    if ext == ".cs":
        return header + ("MonoImporter:\n  externalObjects: {}\n  serializedVersion: 2\n  defaultReferences: []\n"
                         "  executionOrder: 0\n  icon: {instanceID: 0}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n")
    if ext == ".unity" or ext == ".prefab":
        return header + "DefaultImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n"
    if ext == ".png":
        is_ui = "/UI/" in rel_path
        max_size = 2048 if is_ui else 256
        return header + (
            "TextureImporter:\n  internalIDToNameTable: []\n  externalObjects: {}\n  serializedVersion: 13\n"
            "  mipmaps:\n    mipMapMode: 0\n    enableMipMap: " + ("0" if is_ui else "1") + "\n"
            "    sRGBTexture: 1\n    linearTexture: 0\n    fadeOut: 0\n    borderMipMap: 0\n    mipMapsPreserveCoverage: 0\n"
            "    alphaTestReferenceValue: 0.5\n    mipMapFadeDistanceStart: 1\n    mipMapFadeDistanceEnd: 3\n"
            "  bumpmap:\n    convertToNormalMap: 0\n    externalNormalMap: 0\n    heightScale: 0.25\n    normalMapFilter: 0\n"
            "  isReadable: 0\n  streamingMipmaps: 0\n  streamingMipmapsPriority: 0\n  vTOnly: 0\n"
            "  grayScaleToAlpha: 0\n  generateCubemap: 6\n  cubemapConvolution: 0\n  seamlessCubemap: 0\n"
            f"  textureFormat: 1\n  maxTextureSize: {max_size}\n  textureSettings:\n    serializedVersion: 2\n"
            "    filterMode: 1\n    aniso: 1\n    mipBias: 0\n    wrapU: " + ("1" if is_ui else "0") +
            "\n    wrapV: " + ("1" if is_ui else "0") + "\n    wrapW: 0\n"
            "  nPOTScale: 0\n  lightmap: 0\n  compressionQuality: 50\n  spriteMode: 0\n"
            "  spriteExtrude: 1\n  spriteMeshType: 1\n  alignment: 0\n  spritePivot: {x: 0.5, y: 0.5}\n"
            "  textureType: 0\n  textureShape: 1\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n"
        )
    if ext == ".shader":
        return header + "ShaderImporter:\n  externalObjects: {}\n  defaultTextures: []\n  nonModifiableTextures: []\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n"
    if ext in (".txt", ".json", ".asset"):
        return header + "TextScriptImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n"
    return header + "DefaultImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n"


def main():
    created = 0
    for dirpath, dirnames, filenames in os.walk(ROOT):
        rel_dir = os.path.relpath(dirpath, ROOT).replace(os.sep, "/")
        if rel_dir != ".":
            meta = os.path.join(dirpath, ".meta")
            if not os.path.exists(meta):
                with open(meta, "w", encoding="utf-8") as f:
                    f.write(meta_content(rel_dir, True))
                created += 1
        for name in filenames:
            if name.endswith(".meta"):
                continue
            rel = name if rel_dir == "." else rel_dir + "/" + name
            meta = os.path.join(dirpath, name + ".meta")
            if not os.path.exists(meta):
                with open(meta, "w", encoding="utf-8") as f:
                    f.write(meta_content(rel, False))
                created += 1
    print(f"Generated {created} .meta files")


if __name__ == "__main__":
    main()
