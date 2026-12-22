using UnityEngine;

namespace Voidstrike
{
    /// <summary>
    /// Procedural low-poly humanoid (built from primitives - zero asset files).
    /// Animated in code: run cycle, aim/reload/heal poses, crouch/prone,
    /// skydive/parachute poses, death fall and emotes. Outfits repaint the
    /// materials; masks include the Kitsune fox mask players love.
    /// </summary>
    public class CharacterModel : MonoBehaviour
    {
        public enum Pose { Normal, Skydiving, Parachuting }

        private GameObject rootNode;      // applied crouch/prone/death offsets here
        private GameObject torso;
        private GameObject headGroup;
        private GameObject helmetGo;
        private GameObject backpackGo;
        private Transform armL, armR, legL, legR;
        private Transform weaponMount;
        private WeaponModelView weaponView;
        private float walkPhase;
        private bool dead;
        private float deathT;
        private string emoteId;
        private float emoteT;
        private Pose pose = Pose.Normal;
        private float baseY;

        public OutfitDef Outfit { get; private set; }
        public bool IsDead => dead;

        public static readonly Color[] SkinTones =
        {
            new Color(0.96f, 0.76f, 0.58f), new Color(0.88f, 0.62f, 0.44f),
            new Color(0.72f, 0.48f, 0.32f), new Color(0.55f, 0.36f, 0.24f), new Color(0.4f, 0.26f, 0.18f)
        };

        public static CharacterModel Build(GameObject parent, OutfitDef outfit, int seed)
        {
            var go = new GameObject("Model");
            go.transform.SetParent(parent);
            var model = go.AddComponent<CharacterModel>();
            model.BuildInternal(outfit, seed);
            return model;
        }

        private void BuildInternal(OutfitDef outfit, int seed)
        {
            Outfit = outfit;
            var skin = SkinTones[Mathf.Abs(seed) % SkinTones.Length];
            var matShirt = MatLib.Solid(outfit.Shirt, 0.05f, 0.6f);
            var matPants = MatLib.Solid(outfit.Pants, 0.05f, 0.65f);
            var matSkin = MatLib.Solid(skin, 0f, 0.5f);
            var matDark = MatLib.Solid(new Color(0.08f, 0.08f, 0.09f), 0.1f, 0.5f);
            var matHair = MatLib.Solid(new Color(0.05f + (seed % 3) * 0.04f, 0.04f, 0.03f), 0f, 0.8f);

            rootNode = new GameObject("ModelRoot");
            rootNode.transform.SetParent(transform);
            baseY = 0f;

            // pelvis + torso
            Dyn.Box(rootNode, matPants, new Vector3(0, 0.98f, 0), new Vector3(0.42f, 0.28f, 0.26f), "Pelvis");
            torso = Dyn.Box(rootNode, matShirt, new Vector3(0, 1.32f, 0), new Vector3(0.48f, 0.58f, 0.28f), "Torso");
            // chest strap detail
            Dyn.Box(rootNode, matDark, new Vector3(0, 1.38f, 0.15f), new Vector3(0.5f, 0.09f, 0.03f), "Strap");

            // head group (pivot at neck)
            headGroup = new GameObject("HeadGroup");
            headGroup.transform.SetParent(rootNode);
            headGroup.transform.localPosition = new Vector3(0, 1.62f, 0);
            var head = Dyn.Box(headGroup, matSkin, new Vector3(0, 0.16f, 0), new Vector3(0.27f, 0.32f, 0.27f), "Head");
            head.name = "HeadMesh";
            Dyn.Box(headGroup, matHair, new Vector3(0, 0.3f, -0.02f), new Vector3(0.29f, 0.12f, 0.29f), "Hair");
            // head hitbox (name checked by Ballistics for headshots)
            var hitbox = new GameObject("HeadHitbox");
            hitbox.transform.SetParent(headGroup);
            hitbox.transform.localPosition = new Vector3(0, 0.17f, 0);
            var sc = hitbox.AddComponent<SphereCollider>();
            sc.radius = 0.26f;
            sc.isTrigger = false;

            BuildMask(headGroup, outfit.mask);
            // helmet (hidden until equipped)
            helmetGo = new GameObject("Helmet");
            helmetGo.transform.SetParent(headGroup);
            var helmMat = MatLib.Solid(new Color(0.22f, 0.26f, 0.2f), 0.35f, 0.4f);
            Dyn.Mesh(helmetGo, helmMat, MeshLib.Sphere, new Vector3(0, 0.24f, 0), new Vector3(0.38f, 0.3f, 0.38f), "HelmetDome");
            Dyn.Box(helmetGo, helmMat, new Vector3(0, 0.12f, 0.17f), new Vector3(0.34f, 0.04f, 0.14f), "HelmetBrim");
            helmetGo.SetActive(false);

            // backpack (scaled by level)
            backpackGo = new GameObject("Backpack");
            backpackGo.transform.SetParent(rootNode);
            var packMat = MatLib.Solid(new Color(0.3f, 0.34f, 0.2f), 0f, 0.7f);
            Dyn.Box(backpackGo, packMat, new Vector3(0, 1.32f, -0.27f), new Vector3(0.4f, 0.52f, 0.2f), "Pack");
            Dyn.Mesh(backpackGo, MatLib.Solid(new Color(0.55f, 0.5f, 0.38f)), MeshLib.Cylinder,
                new Vector3(0, 1.62f, -0.27f), new Vector3(0.34f, 0.14f, 0.34f), "Bedroll");

            // arms: shoulder pivots, mesh hangs down -Y
            armL = MakeArm(rootNode, -1f, matShirt, matSkin, out var mountL);
            armR = MakeArm(rootNode, +1f, matShirt, matSkin, out var mountR);
            weaponMount = mountR;
            mountL.name = "HandL"; mountR.name = "HandR";

            // legs: hip pivots, mesh hangs down
            legL = MakeLeg(rootNode, -1f, matPants, matDark);
            legR = MakeLeg(rootNode, +1f, matPants, matDark);
            // NOTE: right-handed rule: +Z is character forward
        }

        private void BuildMask(GameObject hg, int mask)
        {
            if (mask == 1)
            {
                // Kitsune fox mask: white face plate, red ears + markings
                var white = MatLib.Solid(new Color(0.95f, 0.94f, 0.9f), 0.1f, 0.35f);
                var red = MatLib.Solid(new Color(0.85f, 0.12f, 0.1f), 0.1f, 0.4f);
                Dyn.Box(hg, white, new Vector3(0, 0.15f, 0.15f), new Vector3(0.24f, 0.3f, 0.05f), "FoxMask");
                foreach (float sx in new float[] { -1f, 1f })
                {
                    var ear = Dyn.Mesh(hg, white, MeshLib.Cone, new Vector3(sx * 0.1f, 0.42f, 0), new Vector3(0.12f, 0.24f, 0.06f), "FoxEar");
                    ear.transform.rotation = Quaternion.Euler(0, 0, sx * -12f);
                    Dyn.Box(hg, red, new Vector3(sx * 0.07f, 0.22f, 0.17f), new Vector3(0.03f, 0.12f, 0.02f), "FoxMark");
                }
                Dyn.Box(hg, red, new Vector3(0, 0.26f, 0.18f), new Vector3(0.05f, 0.05f, 0.02f), "FoxStripe");
            }
            else if (mask == 2)
            {
                // Ghost visor: dark wraparound shades + hood
                var dark = MatLib.Solid(new Color(0.05f, 0.06f, 0.08f), 0.6f, 0.25f);
                Dyn.Box(hg, dark, new Vector3(0, 0.19f, 0.15f), new Vector3(0.28f, 0.09f, 0.06f), "Visor");
                var hood = MatLib.Solid(new Color(0.18f, 0.22f, 0.16f), 0f, 0.8f);
                Dyn.Mesh(hg, hood, MeshLib.Cone, new Vector3(0, 0.3f, -0.03f), new Vector3(0.42f, 0.4f, 0.42f), "Hood");
            }
            else if (mask == 3)
            {
                // Cyclone rider helmet with horns
                var orange = MatLib.Solid(new Color(0.95f, 0.45f, 0.05f), 0.3f, 0.35f);
                Dyn.Mesh(hg, orange, MeshLib.Sphere, new Vector3(0, 0.2f, 0), new Vector3(0.36f, 0.34f, 0.36f), "RiderHelmet");
                var dark = MatLib.Solid(new Color(0.05f, 0.05f, 0.07f), 0.5f, 0.2f);
                Dyn.Box(hg, dark, new Vector3(0, 0.17f, 0.17f), new Vector3(0.26f, 0.08f, 0.06f), "RiderVisor");
                foreach (float sx in new float[] { -1f, 1f })
                {
                    var horn = Dyn.Mesh(hg, orange, MeshLib.Cone, new Vector3(sx * 0.16f, 0.42f, 0), new Vector3(0.09f, 0.3f, 0.09f), "Horn");
                    horn.transform.rotation = Quaternion.Euler(0, 0, sx * -28f);
                }
            }
        }

        private Transform MakeArm(GameObject parent, float side, Material sleeve, Material skin, out Transform handMount)
        {
            var pivot = new GameObject("ArmPivot");
            pivot.transform.SetParent(parent);
            pivot.transform.localPosition = new Vector3(side * 0.31f, 1.55f, 0);
            Dyn.Box(pivot, sleeve, new Vector3(0, -0.24f, 0), new Vector3(0.14f, 0.5f, 0.14f), "UpperArm");
            Dyn.Box(pivot, skin, new Vector3(0, -0.53f, 0), new Vector3(0.11f, 0.12f, 0.11f), "Hand");
            handMount = new GameObject("HandMount");
            handMount.transform.SetParent(pivot);
            handMount.transform.localPosition = new Vector3(0, -0.56f, 0.05f);
            return pivot.transform;
        }

        private Transform MakeLeg(GameObject parent, float side, Material pants, Material boot)
        {
            var pivot = new GameObject("LegPivot");
            pivot.transform.SetParent(parent);
            pivot.transform.localPosition = new Vector3(side * 0.13f, 0.95f, 0);
            Dyn.Box(pivot, pants, new Vector3(0, -0.42f, 0), new Vector3(0.17f, 0.82f, 0.17f), "Leg");
            Dyn.Box(pivot, boot, new Vector3(0, -0.86f, 0.04f), new Vector3(0.17f, 0.1f, 0.28f), "Boot");
            return pivot.transform;
        }

        // ---------------------------------------------------------------- equip visuals
        public void SetHelmetLevel(int lv)
        {
            if (helmetGo != null) helmetGo.SetActive(lv > 0);
        }

        public void SetBackpackLevel(int lv)
        {
            if (backpackGo == null) return;
            float s = lv >= 3 ? 1.2f : lv == 2 ? 1.05f : 0.85f;
            backpackGo.transform.localScale = new Vector3(s, s, s);
        }

        public void SetWeaponView(WeaponModelView view)
        {
            if (weaponView != null) Destroy(weaponView.gameObject);
            weaponView = view;
            if (view != null)
            {
                view.transform.SetParent(weaponMount);
                view.transform.localPosition = new Vector3(0, -0.02f, 0.12f);
                // arm hangs down (-Y); when aimed the arm rotates forward, gun must pitch too
                view.transform.localRotation = Quaternion.Euler(90f, 0, 0);
                view.transform.localScale = Vector3.one;
            }
        }

        public WeaponModelView CurrentWeaponView => weaponView;

        public void SetPose(Pose p) { pose = p; }

        public void PlayEmote(string id, float duration = 3f)
        {
            emoteId = id;
            emoteT = duration;
        }

        public void PlayDeath()
        {
            dead = true;
            deathT = 0f;
        }

        public void Revive()
        {
            dead = false;
            deathT = 0f;
            emoteT = 0f;
            if (rootNode != null)
            {
                rootNode.transform.localPosition = Vector3.zero;
                rootNode.transform.localRotation = Quaternion.identity;
            }
        }

        // ---------------------------------------------------------------- animation
        /// <param name="speedNorm">0 idle .. 1 sprint</param>
        /// <param name="aimPitchDeg">camera pitch while aiming (deg, +up)</param>
        public void Animate(float dt, float speedNorm, bool aiming, float aimPitchDeg,
                            bool reloading, bool crouching, bool proning, bool healing, float meleeSwing01)
        {
            if (rootNode == null) return;

            if (dead)
            {
                deathT += dt;
                float k = Mathf.Clamp01(deathT / 0.55f);
                float ease = 1f - (1f - k) * (1f - k);
                rootNode.transform.localRotation = Quaternion.Euler(-88f * ease, 0, 0);
                rootNode.transform.localPosition = new Vector3(0, baseY - 0.12f * ease, 0);
                return;
            }

            walkPhase += dt * (2f + speedNorm * 9f) * (speedNorm > 0.02f ? 1f : 0f);
            float swing = Mathf.Sin(walkPhase) * (0.25f + speedNorm * 0.75f);

            // default pose values
            float legLX = swing * 0.85f, legRX = -swing * 0.85f;
            float armLX = -swing * 0.7f, armRX = swing * 0.7f;
            float armLZ = 0.12f, armRZ = -0.12f;
            float rootY = baseY + Mathf.Abs(Mathf.Sin(walkPhase)) * 0.05f * speedNorm;
            float torsoPitch = speedNorm * 0.16f;
            float headPitch = 0f;

            if (pose == Pose.Skydiving)
            {
                legLX = 0.25f; legRX = 0.35f;
                armLX = -0.4f; armRX = -0.5f;
                armLZ = 1.25f; armRZ = -1.25f; // arms spread wide
                rootNode.transform.localRotation = Quaternion.Euler(0.5f, 0, 0);
            }
            else if (pose == Pose.Parachuting)
            {
                legLX = 0.15f; legRX = 0.15f;
                armLX = -2.6f; armRX = -2.6f; // hands up holding risers
                armLZ = 0.5f; armRZ = -0.5f;
                rootNode.transform.localRotation = Quaternion.identity;
            }
            else
            {
                rootNode.transform.localRotation = Quaternion.identity;
            }

            if (proning)
            {
                rootNode.transform.localRotation = Quaternion.Euler(-82f, 0, 0);
                rootNode.transform.localPosition = new Vector3(0, baseY - 0.55f, 0.3f);
                legLX = legRX = 0.05f;
                armLX = aiming ? -1.5f : -0.3f;
                armRX = aiming ? -1.5f : -0.3f;
                armLZ = aiming ? 0.5f : 0.2f;
                armRZ = aiming ? -0.5f : -0.2f;
                headPitch = -aimPitchDeg * 0.5f;
            }
            else if (crouching)
            {
                rootY = baseY - 0.48f;
                legLX = 0.9f; legRX = 0.9f;
                torsoPitch = 0.35f;
                if (aiming) { armRX = -1.35f; armLX = -1.1f; armLZ = 0.45f; armRZ = -0.15f; }
                else if (healing) { armLX = -0.9f; armRX = -0.9f; }
            }
            else if (aiming)
            {
                float pitchRad = -aimPitchDeg * Mathf.Deg2Rad;
                armRX = -1.45f + pitchRad;
                armRZ = -0.12f;
                armLX = -1.2f + pitchRad * 0.8f;
                armLZ = 0.55f;
                legLX *= 0.35f; legRX *= 0.35f;
                torsoPitch = -pitchRad * 0.35f;
                headPitch = -aimPitchDeg * 0.55f;
            }
            else if (reloading)
            {
                armRX = -0.5f;
                armLX = -0.9f + Mathf.Sin(Time.time * 14f) * 0.35f;
            }
            else if (healing)
            {
                armLX = -0.85f + Mathf.Sin(Time.time * 6f) * 0.08f;
                armRX = -0.85f - Mathf.Sin(Time.time * 6f) * 0.08f;
            }

            if (meleeSwing01 > 0f && meleeSwing01 < 1f)
            {
                float k = meleeSwing01;
                armRX = Mathf.Lerp(-0.4f, -2.2f, k < 0.4f ? k / 0.4f : 1f - (k - 0.4f) / 0.6f);
                torsoPitch += 0.2f;
            }

            // emotes override arms/torso
            if (emoteT > 0f)
            {
                emoteT -= dt;
                float t = Time.time;
                switch (emoteId)
                {
                    case "wave":
                        armRX = -2.7f; armRZ = -0.4f + Mathf.Sin(t * 9f) * 0.35f;
                        armLX = 0.1f; legLX = legRX = 0.05f;
                        break;
                    case "dance":
                        rootY += Mathf.Abs(Mathf.Sin(t * 7f)) * 0.14f;
                        armLX = -1.2f + Mathf.Sin(t * 7f) * 0.7f;
                        armRX = -1.2f - Mathf.Sin(t * 7f) * 0.7f;
                        legLX = Mathf.Sin(t * 7f) * 0.3f; legRX = -Mathf.Sin(t * 7f) * 0.3f;
                        if (rootNode != null) rootNode.transform.localRotation = Quaternion.Euler(0, Mathf.Sin(t * 3.5f) * 0.5f, Mathf.Sin(t * 7f) * 0.12f);
                        break;
                    case "hero":
                        armLX = -2.9f; armRX = -2.9f; armLZ = 0.7f; armRZ = -0.7f;
                        headPitch = -14f;
                        break;
                    case "spray":
                        armRX = -1.4f + Mathf.Sin(t * 16f) * 0.3f;
                        armLX = -1.1f;
                        torsoPitch = 0.15f;
                        break;
                    default:
                        armRX = -2.7f; armRZ = -0.4f + Mathf.Sin(t * 9f) * 0.35f;
                        break;
                }
            }

            legL.localRotation = Quaternion.Euler(Mathf.Rad2Deg * legLX * 0.8f, 0, 0);
            legR.localRotation = Quaternion.Euler(Mathf.Rad2Deg * legRX * 0.8f, 0, 0);
            if (armL != null) armL.localRotation = Quaternion.Euler(Mathf.Rad2Deg * armLX, 0, Mathf.Rad2Deg * armLZ);
            if (armR != null) armR.localRotation = Quaternion.Euler(Mathf.Rad2Deg * armRX, 0, Mathf.Rad2Deg * armRZ);
            if (torso != null) torso.transform.localRotation = Quaternion.Euler(Mathf.Rad2Deg * torsoPitch, 0, 0);
            if (headGroup != null) headGroup.transform.localRotation = Quaternion.Euler(headPitch, 0, 0); // headPitch is in degrees

            if (!proning)
            {
                rootNode.transform.localPosition = new Vector3(0, rootY, 0);
                if (emoteId != "dance" || emoteT <= 0f)
                {
                    if (pose == Pose.Normal) rootNode.transform.localRotation = Quaternion.identity;
                }
            }
        }
    }
}
