#!/usr/bin/env python3
"""Generate Unity prefab YAML files for core gameplay entities with resolved script GUIDs."""
import hashlib
import os

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", "IronHorizon", "Assets"))
PREFABS = os.path.join(ROOT, "Resources", "Prefabs")


def guid(rel):
    return hashlib.md5(("IronHorizon/" + rel).encode("utf-8")).hexdigest()


def prefab(name, script_rels, layer=0):
    go_id = 100000
    tr_id = 100001
    comps = [tr_id]
    blocks = []
    for i, rel in enumerate(script_rels):
        mid = 100002 + i
        comps.append(mid)
        blocks.append(f"""--- !u!114 &{mid}
MonoBehaviour:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_GameObject: {{fileID: {go_id}}}
  m_Enabled: 1
  m_EditorHideFlags: 0
  m_Script: {{fileID: 11500000, guid: {guid(rel)}, type: 3}}
  m_Name: 
  m_EditorClassIdentifier: 
""")
    content = f"""%YAML 1.1
%TAG !u! tag:unity3d.com,2011:
--- !u!1 &{go_id}
GameObject:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  serializedVersion: 6
  m_Component:
""" + "".join(f"  - component: {{fileID: {c}}}\n" for c in comps) + f"""  m_Layer: {layer}
  m_Name: {name}
  m_TagString: Untagged
  m_Icon: {{fileID: 0}}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1
--- !u!4 &{tr_id}
Transform:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_GameObject: {{fileID: {go_id}}}
  serializedVersion: 2
  m_LocalRotation: {{x: 0, y: 0, z: 0, w: 1}}
  m_LocalPosition: {{x: 0, y: 0, z: 0}}
  m_LocalScale: {{x: 1, y: 1, z: 1}}
  m_ConstrainProportionsScale: 0
  m_Children: []
  m_Father: {{fileID: 0}}
  m_LocalEulerAnglesHint: {{x: 0, y: 0, z: 0}}
""" + "".join(blocks)
    path = os.path.join(PREFABS, name + ".prefab")
    with open(path, "w", encoding="utf-8") as f:
        f.write(content)
    print("wrote", path)


def main():
    os.makedirs(PREFABS, exist_ok=True)
    prefab("Combatant", ["Scripts/Combat/DamageSystem.cs", "Scripts/Combat/Firearm.cs"])
    prefab("CharacterRig", ["Scripts/Player/CharacterRig.cs"])
    prefab("LootDrop", ["Scripts/World/LootItem.cs"])
    prefab("Grenade", ["Scripts/Combat/Grenade.cs"])
    prefab("Vehicle", ["Scripts/World/Vehicle.cs"], layer=11)
    prefab("SafeZone", ["Scripts/World/SafeZone.cs"])
    prefab("Airplane", ["Scripts/World/AirplaneDrop.cs"])
    prefab("BattleEffects", ["Scripts/Combat/CombatEffects.cs"])


if __name__ == "__main__":
    main()
