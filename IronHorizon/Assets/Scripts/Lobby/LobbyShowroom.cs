using UnityEngine;
using IronHorizon.Core;
using IronHorizon.Player;
using IronHorizon.Progression;
using IronHorizon.World;

namespace IronHorizon.Lobby
{
    /// <summary>3D lobby showroom: animated character on a turntable with display vehicles.</summary>
    public class LobbyShowroom : MonoBehaviour
    {
        private CharacterRig _character;
        private EmoteController _emote;
        private Transform _characterPlatform;
        private Transform[] _vehiclePlatforms;
        private Vehicle[] _displayVehicles;
        private float _angle;

        public void Build(Transform parent)
        {
            ProfileManager profile = ServiceLocator.Get<ProfileManager>();
            string skin = profile != null ? profile.Data.equippedCharacterSkin : "skin_recon";
            string outfit = profile != null ? profile.Data.equippedOutfit : "outfit_ranger";
            string wpn = profile != null ? profile.Data.equippedWeaponSkin : "wpn_matte";

            // Character pedestal
            GameObject ped = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ped.name = "CharacterPedestal";
            ped.transform.SetParent(parent, false);
            ped.transform.position = new Vector3(0f, 0.25f, 0f);
            ped.transform.localScale = new Vector3(3.4f, 0.5f, 3.4f);
            ped.GetComponent<Renderer>().sharedMaterial = Utilities.GetMaterial("metal", new Color(0.26f, 0.30f, 0.36f), 1f);

            _characterPlatform = new GameObject("CharacterTurntable").transform;
            _characterPlatform.SetParent(parent, false);
            _characterPlatform.position = new Vector3(0f, 0.5f, 0f);

            _character = CharacterRig.Create(_characterPlatform, true, skin, outfit, wpn);
            _character.SetWeaponVisible(true);
            _character.SetGear(ArmorLevel.Level2, ArmorLevel.Level2, 1);
            _emote = _characterPlatform.gameObject.AddComponent<EmoteController>();
            _emote.Initialize(_character);

            // Display vehicles on side platforms
            Vector3[] spots = { new Vector3(-8.5f, 0.25f, -3f), new Vector3(8.5f, 0.25f, -3f), new Vector3(0f, 0.25f, -9f) };
            VehicleType[] types = { VehicleType.Jeep, VehicleType.Buggy, VehicleType.Motorcycle };
            _vehiclePlatforms = new Transform[3];
            _displayVehicles = new Vehicle[3];
            for (int i = 0; i < 3; i++)
            {
                GameObject baseGo = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                baseGo.name = "VehiclePedestal_" + i;
                baseGo.transform.SetParent(parent, false);
                baseGo.transform.position = spots[i];
                baseGo.transform.localScale = new Vector3(5.2f, 0.5f, 5.2f);
                baseGo.GetComponent<Renderer>().sharedMaterial = Utilities.GetMaterial("metal", new Color(0.22f, 0.26f, 0.32f), 1f);

                Transform turntable = new GameObject("VehicleTurntable_" + i).transform;
                turntable.SetParent(parent, false);
                turntable.position = spots[i] + Vector3.up * 0.25f;
                _vehiclePlatforms[i] = turntable;
                _displayVehicles[i] = Vehicle.Create(types[i], turntable.position, 35f + i * 55f, turntable);
                Rigidbody rb = _displayVehicles[i].GetComponent<Rigidbody>();
                if (rb != null) { rb.isKinematic = true; Destroy(rb); }
            }
        }

        public void RefreshCosmetics()
        {
            ProfileManager profile = ServiceLocator.Get<ProfileManager>();
            if (profile == null || _character == null) return;
            _character.ApplyCosmetics(profile.Data.equippedCharacterSkin, profile.Data.equippedOutfit,
                                      profile.Data.equippedWeaponSkin);
            _character.PlayEmote(EmoteId.Wave, 2f);
        }

        public void PlayEmote() { if (_emote != null) _emote.PlayEquipped(); }

        private void Update()
        {
            _angle += Time.deltaTime * 16f;
            if (_characterPlatform != null) _characterPlatform.localRotation = Quaternion.Euler(0f, _angle, 0f);
            if (_character != null) _character.Animate(0f, false, false, false, false, false, false, Time.deltaTime);
            for (int i = 0; i < _vehiclePlatforms.Length; i++)
                if (_vehiclePlatforms[i] != null)
                    _vehiclePlatforms[i].localRotation = Quaternion.Euler(0f, -_angle * (0.5f + i * 0.15f), 0f);
        }
    }
}
