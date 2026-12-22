using UnityEngine;
using IronHorizon.Core;
using IronHorizon.Progression;

namespace IronHorizon.Player
{
    /// <summary>Procedural articulated humanoid with animated limbs, gear, weapon prop and parachute.</summary>
    public class CharacterRig : MonoBehaviour
    {
        public Transform Head;
        public Transform Torso;
        public Transform ArmL;
        public Transform ArmR;
        public Transform ForearmL;
        public Transform ForearmR;
        public Transform LegL;
        public Transform LegR;
        public Transform ShinL;
        public Transform ShinR;
        public Transform Backpack;
        public Transform VestMesh;
        public Transform HelmetMesh;
        public Transform WeaponProp;
        public Transform Parachute;

        private Material _skinMat;
        private Material _outfitMat;
        private Material _darkMat;
        private Material _helmetMat;
        private Material _vestMat;
        private Material _weaponMat;
        private float _animTime;
        private float _emoteTimer;
        private EmoteId _emote = EmoteId.None;
        private float _recoilOffset;

        public bool IsPlayer { get; set; }

        public static CharacterRig Create(Transform parent, bool isPlayer, string skinId = null, string outfitId = null, string weaponSkinId = null)
        {
            GameObject root = PrefabFactory.Instantiate("CharacterRig", Vector3.zero, Quaternion.identity, parent);
            root.name = "CharacterRig";
            CharacterRig rig = root.GetOrAdd<CharacterRig>();
            rig.IsPlayer = isPlayer;
            rig.Build(skinId, outfitId, weaponSkinId);
            return rig;
        }

        private void Build(string skinId, string outfitId, string weaponSkinId)
        {
            int layer = IsPlayer ? GameConstants.LayerPlayer : GameConstants.LayerBot;
            CosmeticItem skin = Catalog.GetCosmetic(skinId ?? "skin_recon");
            CosmeticItem outfit = Catalog.GetCosmetic(outfitId ?? "outfit_ranger");
            CosmeticItem wpnSkin = Catalog.GetCosmetic(weaponSkinId ?? "wpn_matte");

            Color primary = skin != null ? skin.primaryColor : new Color(0.27f, 0.34f, 0.26f);
            Color secondary = skin != null ? skin.secondaryColor : new Color(0.18f, 0.21f, 0.17f);
            Color packColor = outfit != null ? outfit.primaryColor : new Color(0.30f, 0.33f, 0.25f);
            Color gunColor = wpnSkin != null ? wpnSkin.primaryColor : new Color(0.19f, 0.21f, 0.23f);

            _skinMat = CloneMat(new Color(0.78f, 0.61f, 0.48f));
            _outfitMat = CloneMat(primary);
            _darkMat = CloneMat(secondary);
            _helmetMat = CloneMat(new Color(0.22f, 0.26f, 0.30f));
            _vestMat = CloneMat(new Color(0.24f, 0.28f, 0.32f));
            _weaponMat = CloneMat(gunColor);

            // Hips pivot
            Transform hips = new GameObject("Hips").transform;
            hips.SetParent(transform, false);
            hips.localPosition = new Vector3(0f, 0.95f, 0f);

            Torso = Part("Torso", PrimitiveType.Cube, hips, new Vector3(0, 0.38f, 0), new Vector3(0.56f, 0.72f, 0.32f), _outfitMat, layer, true);
            Head = Part("Head", PrimitiveType.Sphere, Torso, new Vector3(0, 0.58f, 0), new Vector3(0.34f, 0.38f, 0.34f), _skinMat, layer, true);
            Part("Visor", PrimitiveType.Cube, Head, new Vector3(0, 0.03f, 0.14f), new Vector3(0.24f, 0.09f, 0.06f), _darkMat, layer, false);

            HelmetMesh = Part("HelmetMesh", PrimitiveType.Sphere, Head, new Vector3(0, 0.10f, 0), new Vector3(0.38f, 0.32f, 0.38f), _helmetMat, layer, false);
            HelmetMesh.gameObject.SetActive(false);

            VestMesh = Part("VestMesh", PrimitiveType.Cube, Torso, new Vector3(0, 0.02f, 0), new Vector3(0.62f, 0.60f, 0.38f), _vestMat, layer, false);
            VestMesh.gameObject.SetActive(false);

            Backpack = Part("Backpack", PrimitiveType.Cube, Torso, new Vector3(0, 0.04f, -0.24f), new Vector3(0.44f, 0.56f, 0.22f),
                            Utilities.GetSolidMaterial(packColor), layer, false);

            ArmL = Part("ArmL", PrimitiveType.Cube, Torso, new Vector3(-0.38f, 0.24f, 0), new Vector3(0.18f, 0.44f, 0.18f), _outfitMat, layer, false);
            ForearmL = Part("ForearmL", PrimitiveType.Cube, ArmL, new Vector3(0, -0.36f, 0), new Vector3(0.15f, 0.42f, 0.15f), _skinMat, layer, false);
            ArmR = Part("ArmR", PrimitiveType.Cube, Torso, new Vector3(0.38f, 0.24f, 0), new Vector3(0.18f, 0.44f, 0.18f), _outfitMat, layer, false);
            ForearmR = Part("ForearmR", PrimitiveType.Cube, ArmR, new Vector3(0, -0.36f, 0), new Vector3(0.15f, 0.42f, 0.15f), _skinMat, layer, false);

            LegL = Part("LegL", PrimitiveType.Cube, hips, new Vector3(-0.16f, -0.38f, 0), new Vector3(0.21f, 0.68f, 0.22f), _darkMat, layer, false);
            ShinL = Part("ShinL", PrimitiveType.Cube, LegL, new Vector3(0, -0.55f, 0), new Vector3(0.19f, 0.62f, 0.20f), _outfitMat, layer, false);
            LegR = Part("LegR", PrimitiveType.Cube, hips, new Vector3(0.16f, -0.38f, 0), new Vector3(0.21f, 0.68f, 0.22f), _darkMat, layer, false);
            ShinR = Part("ShinR", PrimitiveType.Cube, LegR, new Vector3(0, -0.55f, 0), new Vector3(0.19f, 0.62f, 0.20f), _outfitMat, layer, false);

            WeaponProp = new GameObject("WeaponProp").transform;
            WeaponProp.SetParent(ForearmR, false);
            WeaponProp.localPosition = new Vector3(0f, -0.25f, 0.22f);
            Part("GunBody", PrimitiveType.Cube, WeaponProp, new Vector3(0, 0, 0.35f), new Vector3(0.10f, 0.14f, 0.72f), _weaponMat, layer, false);
            Part("GunBarrel", PrimitiveType.Cylinder, WeaponProp, new Vector3(0, 0.02f, 0.92f), new Vector3(0.05f, 0.5f, 0.05f),
                 Utilities.GetSolidMaterial(new Color(0.30f, 0.32f, 0.36f)), layer, false).localRotation = Quaternion.Euler(90f, 0, 0);
            Part("GunMag", PrimitiveType.Cube, WeaponProp, new Vector3(0, -0.16f, 0.32f), new Vector3(0.08f, 0.22f, 0.12f), _darkMat, layer, false);

            Parachute = new GameObject("Parachute").transform;
            Parachute.SetParent(Torso, false);
            Parachute.localPosition = new Vector3(0f, 2.2f, 0f);
            GameObject canopy = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            canopy.transform.SetParent(Parachute, false);
            canopy.transform.localScale = new Vector3(4.6f, 0.55f, 4.6f);
            canopy.GetComponent<Renderer>().sharedMaterial = Utilities.GetSolidMaterial(new Color(0.86f, 0.52f, 0.18f));
            Object.Destroy(canopy.GetComponent<Collider>());
            for (int s = -1; s <= 1; s += 2)
            {
                GameObject cord = GameObject.CreatePrimitive(PrimitiveType.Cube);
                cord.transform.SetParent(Parachute, false);
                cord.transform.localPosition = new Vector3(s * 1.2f, -0.85f, 0f);
                cord.transform.localScale = new Vector3(0.025f, 1.9f, 0.025f);
                cord.GetComponent<Renderer>().sharedMaterial = Utilities.GetSolidMaterial(Color.white);
                Object.Destroy(cord.GetComponent<Collider>());
            }
            Parachute.gameObject.SetActive(false);
        }

        private static Material CloneMat(Color color)
        {
            return new Material(Utilities.GetSolidMaterial(color));
        }

        private static Transform Part(string name, PrimitiveType type, Transform parent, Vector3 pos, Vector3 scale,
                                      Material mat, int layer, bool collider)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.layer = layer;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            if (!collider) Object.Destroy(go.GetComponent<Collider>());
            return go.transform;
        }

        public void ApplyCosmetics(string skinId, string outfitId, string weaponSkinId)
        {
            CosmeticItem skin = Catalog.GetCosmetic(skinId);
            CosmeticItem outfit = Catalog.GetCosmetic(outfitId);
            CosmeticItem wpn = Catalog.GetCosmetic(weaponSkinId);
            if (skin != null) _outfitMat.color = skin.primaryColor;
            if (outfit != null) Backpack.GetComponent<Renderer>().sharedMaterial.color = outfit.primaryColor;
            if (wpn != null) _weaponMat.color = wpn.primaryColor;
        }

        public void SetGear(ArmorLevel vest, ArmorLevel helmet, int backpackLevel)
        {
            if (VestMesh != null) VestMesh.gameObject.SetActive(vest != ArmorLevel.None);
            if (HelmetMesh != null) HelmetMesh.gameObject.SetActive(helmet != ArmorLevel.None);
            if (Backpack != null)
            {
                float s = 1f + backpackLevel * 0.18f;
                Backpack.localScale = new Vector3(0.44f * s, 0.56f * s, 0.22f * s);
            }
        }

        public void SetWeaponVisible(bool visible)
        {
            if (WeaponProp != null) WeaponProp.gameObject.SetActive(visible);
        }

        public void SetParachute(bool open)
        {
            if (Parachute != null) Parachute.gameObject.SetActive(open);
        }

        public void TriggerRecoil() { _recoilOffset = 1f; }

        public void PlayEmote(EmoteId emote, float duration = 3.5f)
        {
            _emote = emote;
            _emoteTimer = duration;
        }

        public void Animate(float speed, bool aiming, bool crouching, bool prone, bool freefall,
                            bool parachuting, bool driving, float deltaTime)
        {
            _animTime += deltaTime * (2.5f + speed * 1.1f);
            _recoilOffset = Mathf.MoveTowards(_recoilOffset, 0f, deltaTime * 7f);

            float stride = Mathf.Clamp01(speed / 7f);
            float swing = Mathf.Sin(_animTime) * 0.75f * stride;

            if (freefall)
            {
                Torso.localRotation = Quaternion.Euler(62f, 0f, 0f);
                ArmL.localRotation = Quaternion.Euler(-120f, 0f, -25f);
                ArmR.localRotation = Quaternion.Euler(-120f, 0f, 25f);
                LegL.localRotation = Quaternion.Euler(15f, 0f, -10f);
                LegR.localRotation = Quaternion.Euler(20f, 0f, 10f);
            }
            else if (parachuting)
            {
                Torso.localRotation = Quaternion.Euler(8f, 0f, 0f);
                ArmL.localRotation = Quaternion.Euler(-150f, 0f, -18f);
                ArmR.localRotation = Quaternion.Euler(-150f, 0f, 18f);
                LegL.localRotation = Quaternion.Euler(10f + swing * 0.3f, 0f, 0f);
                LegR.localRotation = Quaternion.Euler(10f - swing * 0.3f, 0f, 0f);
            }
            else if (_emoteTimer > 0f)
            {
                _emoteTimer -= deltaTime;
                AnimateEmote();
            }
            else if (driving)
            {
                Torso.localRotation = Quaternion.Euler(5f, 0f, 0f);
                ArmL.localRotation = Quaternion.Euler(-65f, 0f, 0f);
                ArmR.localRotation = Quaternion.Euler(-65f, 0f, 0f);
                LegL.localRotation = Quaternion.Euler(-75f, 0f, 0f);
                LegR.localRotation = Quaternion.Euler(-75f, 0f, 0f);
            }
            else if (prone)
            {
                Torso.localRotation = Quaternion.Euler(82f, 0f, 0f);
                ArmL.localRotation = Quaternion.Euler(-70f, 0f, -10f);
                ArmR.localRotation = Quaternion.Euler(-85f, 0f, 10f);
                LegL.localRotation = Quaternion.Euler(5f, 0f, 0f);
                LegR.localRotation = Quaternion.Euler(5f, 0f, 0f);
            }
            else
            {
                float crouchAngle = crouching ? 0.55f : 0f;
                Torso.localRotation = Quaternion.Euler(crouchAngle * 25f + stride * 5f, 0f, 0f);
                LegL.localRotation = Quaternion.Euler(-crouchAngle * 55f + swing, 0f, 0f);
                LegR.localRotation = Quaternion.Euler(-crouchAngle * 55f - swing, 0f, 0f);
                ShinL.localRotation = Quaternion.Euler(Mathf.Max(0f, -swing) * 0.9f + crouchAngle * 80f, 0f, 0f);
                ShinR.localRotation = Quaternion.Euler(Mathf.Max(0f, swing) * 0.9f + crouchAngle * 80f, 0f, 0f);

                if (aiming)
                {
                    ArmR.localRotation = Quaternion.Euler(-82f - _recoilOffset * 18f, 0f, -8f);
                    ForearmR.localRotation = Quaternion.Euler(-12f, 0f, 0f);
                    ArmL.localRotation = Quaternion.Euler(-70f, 0f, 35f);
                    ForearmL.localRotation = Quaternion.Euler(-30f, 0f, 0f);
                }
                else
                {
                    ArmL.localRotation = Quaternion.Euler(-swing * 0.7f, 0f, 8f);
                    ArmR.localRotation = Quaternion.Euler(swing * 0.4f - 25f - _recoilOffset * 22f, 0f, -8f);
                    ForearmL.localRotation = Quaternion.Euler(-15f, 0f, 0f);
                    ForearmR.localRotation = Quaternion.Euler(-30f, 0f, 0f);
                }
            }
        }

        private void AnimateEmote()
        {
            float t = Time.time * 6f;
            switch (_emote)
            {
                case EmoteId.Wave:
                    ArmR.localRotation = Quaternion.Euler(-150f, 0f, -20f + Mathf.Sin(t) * 28f);
                    ArmL.localRotation = Quaternion.Euler(0f, 0f, 8f);
                    break;
                case EmoteId.Salute:
                    ArmR.localRotation = Quaternion.Euler(-125f, 0f, -40f);
                    ForearmR.localRotation = Quaternion.Euler(-55f, 0f, 0f);
                    break;
                case EmoteId.VictoryDance:
                case EmoteId.Booyah:
                    Torso.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t) * 15f);
                    ArmL.localRotation = Quaternion.Euler(-150f + Mathf.Sin(t) * 30f, 0f, -25f);
                    ArmR.localRotation = Quaternion.Euler(-150f - Mathf.Sin(t) * 30f, 0f, 25f);
                    transform.localPosition = Vector3.up * Mathf.Abs(Mathf.Sin(t * 0.5f)) * 0.18f;
                    break;
                case EmoteId.Taunt:
                    ArmL.localRotation = Quaternion.Euler(-90f, 0f, -45f);
                    ArmR.localRotation = Quaternion.Euler(-90f, 0f, 45f);
                    break;
                default:
                    _emoteTimer = 0f;
                    break;
            }
            if (_emoteTimer <= 0f) { _emote = EmoteId.None; transform.localPosition = Vector3.zero; }
        }
    }
}
