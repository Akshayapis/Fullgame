using UnityEngine;

namespace Voidstrike
{
    /// <summary>Built gun view-model. Forward is +Z, origin at the grip/receiver.</summary>
    public class WeaponModelView : MonoBehaviour
    {
        public Transform Muzzle;
        public WeaponDef Def;
    }

    /// <summary>Procedural gun meshes per weapon kind, tinted by the equipped skin.</summary>
    public static class WeaponModels
    {
        public static WeaponModelView Build(WeaponDef def, WeaponSkinDef skin)
        {
            var go = new GameObject("Gun_" + def.id);
            var view = go.AddComponent<WeaponModelView>();
            view.Def = def;
            var skinMat = skin != null
                ? MatLib.Solid(skin.Color, skin.metallic, 0.35f)
                : MatLib.Solid(new Color(0.16f, 0.17f, 0.18f), 0.4f, 0.3f);
            var darkMat = MatLib.Solid(new Color(0.09f, 0.09f, 0.1f), 0.5f, 0.3f);
            var woodMat = MatLib.Textured(ProceduralTextures.Planks(), 0f, 0.5f);

            Transform muzzle = null;
            switch (def.Kind)
            {
                case WeaponKind.Shotgun: muzzle = BuildShotgun(go, skinMat, darkMat, woodMat); break;
                case WeaponKind.Sniper: muzzle = BuildSniper(go, skinMat, darkMat); break;
                case WeaponKind.SMG: muzzle = BuildSMG(go, skinMat, darkMat); break;
                case WeaponKind.Pistol: muzzle = BuildPistol(go, skinMat, darkMat); break;
                case WeaponKind.LMG: muzzle = BuildLMG(go, skinMat, darkMat); break;
                case WeaponKind.DMR: muzzle = BuildDMR(go, skinMat, darkMat); break;
                case WeaponKind.Melee: muzzle = BuildKnife(go, skinMat); break;
                default: muzzle = BuildRifle(go, skinMat, darkMat); break;
            }
            view.Muzzle = muzzle;
            return view;
        }

        private static Transform Barrel(GameObject root, Material mat, float r, float len, float zStart, float y = 0.03f)
        {
            var b = Dyn.Mesh(root, mat, MeshLib.Cylinder, new Vector3(0, y, zStart + len / 2f),
                new Vector3(r * 2f, len, r * 2f), "Barrel");
            b.transform.localRotation = Quaternion.Euler(90f, 0, 0);
            var tip = new GameObject("Muzzle");
            tip.transform.SetParent(root);
            tip.transform.localPosition = new Vector3(0, y, zStart + len);
            return tip.transform;
        }

        private static void GripAndMag(GameObject root, Material dark, float gripY = -0.14f, float magLen = 0.16f)
        {
            var grip = Dyn.Box(root, dark, new Vector3(0, gripY, -0.08f), new Vector3(0.05f, 0.16f, 0.07f), "Grip");
            grip.transform.localRotation = Quaternion.Euler(18f, 0, 0);
            var mag = Dyn.Box(root, dark, new Vector3(0, -0.13f, 0.1f), new Vector3(0.045f, magLen, 0.08f), "Mag");
            mag.transform.localRotation = Quaternion.Euler(-10f, 0, 0);
        }

        private static Transform BuildRifle(GameObject root, Material skin, Material dark)
        {
            Dyn.Box(root, skin, Vector3.zero, new Vector3(0.07f, 0.11f, 0.52f), "Receiver");
            Dyn.Box(root, dark, new Vector3(0, 0.01f, 0.3f), new Vector3(0.06f, 0.07f, 0.3f), "Handguard");
            Dyn.Box(root, dark, new Vector3(0, -0.02f, -0.34f), new Vector3(0.06f, 0.09f, 0.22f), "Stock");
            Dyn.Box(root, dark, new Vector3(0, 0.09f, 0.08f), new Vector3(0.03f, 0.06f, 0.05f), "RearSight");
            Dyn.Box(root, dark, new Vector3(0, 0.085f, 0.42f), new Vector3(0.02f, 0.05f, 0.02f), "FrontPost");
            GripAndMag(root, dark);
            return Barrel(root, dark, 0.022f, 0.24f, 0.42f);
        }

        private static Transform BuildSMG(GameObject root, Material skin, Material dark)
        {
            Dyn.Box(root, skin, Vector3.zero, new Vector3(0.07f, 0.1f, 0.38f), "Receiver");
            Dyn.Box(root, dark, new Vector3(0, -0.01f, -0.26f), new Vector3(0.055f, 0.08f, 0.16f), "Stock");
            Dyn.Box(root, dark, new Vector3(0, 0.08f, 0.05f), new Vector3(0.025f, 0.05f, 0.04f), "Sight");
            GripAndMag(root, dark, -0.13f, 0.22f);
            Dyn.Box(root, dark, new Vector3(0, -0.09f, 0.22f), new Vector3(0.04f, 0.13f, 0.05f), "Foregrip");
            return Barrel(root, dark, 0.02f, 0.16f, 0.28f);
        }

        private static Transform BuildShotgun(GameObject root, Material skin, Material dark, Material wood)
        {
            Dyn.Box(root, skin, new Vector3(0, 0, -0.05f), new Vector3(0.075f, 0.1f, 0.42f), "Receiver");
            Dyn.Box(root, wood, new Vector3(0, -0.02f, -0.32f), new Vector3(0.07f, 0.11f, 0.2f), "Stock");
            Dyn.Box(root, wood, new Vector3(0, -0.045f, 0.28f), new Vector3(0.065f, 0.06f, 0.18f), "Pump");
            Dyn.Box(root, dark, new Vector3(0, 0.08f, 0.3f), new Vector3(0.02f, 0.045f, 0.02f), "Bead");
            GripAndMag(root, dark, -0.12f, 0.08f);
            return Barrel(root, dark, 0.042f, 0.34f, 0.22f, 0.035f);
        }

        private static Transform Scope(GameObject root, Material dark, float z, float len = 0.3f, float r = 0.032f, float y = 0.11f)
        {
            var s = Dyn.Mesh(root, dark, MeshLib.Cylinder, new Vector3(0, y, z), new Vector3(r * 2f, len, r * 2f), "Scope");
            s.transform.localRotation = Quaternion.Euler(90f, 0, 0);
            var glassMat = MatLib.Solid(new Color(0.4f, 0.75f, 0.9f), 0.8f, 0.15f);
            var g = Dyn.Mesh(root, glassMat, MeshLib.Cylinder, new Vector3(0, y, z + len / 2f + 0.005f), new Vector3(r * 1.7f, 0.015f, r * 1.7f), "ScopeGlass");
            g.transform.localRotation = Quaternion.Euler(90f, 0, 0);
            Dyn.Box(root, dark, new Vector3(0, 0.06f, z), new Vector3(0.03f, 0.06f, 0.05f), "ScopeMount");
            return s.transform;
        }

        private static Transform BuildSniper(GameObject root, Material skin, Material dark)
        {
            Dyn.Box(root, skin, Vector3.zero, new Vector3(0.07f, 0.1f, 0.55f), "Receiver");
            Dyn.Box(root, dark, new Vector3(0, -0.01f, 0.36f), new Vector3(0.055f, 0.06f, 0.34f), "Forend");
            Dyn.Box(root, skin, new Vector3(0, -0.03f, -0.36f), new Vector3(0.065f, 0.12f, 0.24f), "Stock");
            Dyn.Mesh(root, dark, MeshLib.Sphere, new Vector3(0.055f, 0.03f, -0.02f), new Vector3(0.04f, 0.04f, 0.04f), "Bolt");
            Scope(root, dark, 0.02f, 0.36f, 0.036f, 0.12f);
            GripAndMag(root, dark, -0.13f, 0.12f);
            return Barrel(root, dark, 0.018f, 0.42f, 0.5f, 0.02f);
        }

        private static Transform BuildDMR(GameObject root, Material skin, Material dark)
        {
            Dyn.Box(root, skin, Vector3.zero, new Vector3(0.07f, 0.1f, 0.5f), "Receiver");
            Dyn.Box(root, dark, new Vector3(0, 0, 0.3f), new Vector3(0.06f, 0.065f, 0.26f), "Handguard");
            Dyn.Box(root, dark, new Vector3(0, -0.02f, -0.32f), new Vector3(0.06f, 0.09f, 0.2f), "Stock");
            Scope(root, dark, 0.0f, 0.26f, 0.03f, 0.105f);
            GripAndMag(root, dark, -0.13f, 0.15f);
            return Barrel(root, dark, 0.02f, 0.3f, 0.4f, 0.02f);
        }

        private static Transform BuildLMG(GameObject root, Material skin, Material dark)
        {
            Dyn.Box(root, skin, Vector3.zero, new Vector3(0.09f, 0.14f, 0.6f), "Receiver");
            Dyn.Box(root, dark, new Vector3(0, -0.16f, 0.05f), new Vector3(0.13f, 0.18f, 0.3f), "BoxMag");
            Dyn.Box(root, dark, new Vector3(0, 0.11f, 0.0f), new Vector3(0.03f, 0.05f, 0.42f), "CarryHandle");
            Dyn.Box(root, dark, new Vector3(0, -0.02f, -0.38f), new Vector3(0.07f, 0.1f, 0.22f), "Stock");
            GripAndMag(root, dark, -0.15f, 0.1f);
            var bipod1 = Dyn.Box(root, dark, new Vector3(-0.05f, -0.09f, 0.42f), new Vector3(0.02f, 0.18f, 0.02f), "Bipod");
            bipod1.transform.localRotation = Quaternion.Euler(0, 0, 18f);
            var bipod2 = Dyn.Box(root, dark, new Vector3(0.05f, -0.09f, 0.42f), new Vector3(0.02f, 0.18f, 0.02f), "Bipod2");
            bipod2.transform.localRotation = Quaternion.Euler(0, 0, -18f);
            return Barrel(root, skin, 0.026f, 0.26f, 0.44f, 0.03f);
        }

        private static Transform BuildPistol(GameObject root, Material skin, Material dark)
        {
            Dyn.Box(root, skin, new Vector3(0, 0.02f, 0.02f), new Vector3(0.055f, 0.08f, 0.24f), "Slide");
            Dyn.Box(root, dark, new Vector3(0, -0.05f, 0.0f), new Vector3(0.05f, 0.06f, 0.18f), "Frame");
            var grip = Dyn.Box(root, dark, new Vector3(0, -0.14f, -0.05f), new Vector3(0.05f, 0.17f, 0.08f), "Grip");
            grip.transform.localRotation = Quaternion.Euler(16f, 0, 0);
            Dyn.Box(root, dark, new Vector3(0, 0.075f, 0.12f), new Vector3(0.015f, 0.03f, 0.015f), "FrontSight");
            var tip = new GameObject("Muzzle");
            tip.transform.SetParent(root);
            tip.transform.localPosition = new Vector3(0, 0.02f, 0.16f);
            return tip.transform;
        }

        private static Transform BuildKnife(GameObject root, Material skin)
        {
            var bladeMat = MatLib.Solid(new Color(0.75f, 0.78f, 0.82f), 0.85f, 0.25f);
            var blade = Dyn.Box(root, bladeMat, new Vector3(0, 0, 0.2f), new Vector3(0.015f, 0.055f, 0.34f), "Blade");
            blade.transform.localRotation = Quaternion.Euler(-4f, 0, 0);
            Dyn.Box(root, skin, new Vector3(0, 0, -0.02f), new Vector3(0.035f, 0.045f, 0.13f), "Handle");
            var tip = new GameObject("Muzzle");
            tip.transform.SetParent(root);
            tip.transform.localPosition = new Vector3(0, 0, 0.38f);
            return tip.transform;
        }
    }
}
