using UnityEngine;

namespace Voidstrike
{
    /// <summary>Builds a complete fighter (controller + health + inventory + model + weapons).</summary>
    public static class ActorFactory
    {
        public static Combatant Create(string displayName, bool isPlayer, Vector3 pos, Quaternion rot,
                                       int id, OutfitDef outfit, int seed, string weaponSkinId)
        {
            var root = new GameObject("Actor_" + displayName);
            root.transform.position = pos;
            root.transform.rotation = rot;
            root.tag = "Combatant";

            var cc = root.AddComponent<CharacterController>();
            cc.height = 1.8f;
            cc.radius = 0.38f;
            cc.center = new Vector3(0, 0.95f, 0);
            cc.slopeLimit = 50f;
            cc.stepOffset = 0.45f;
            cc.skinWidth = 0.08f;
            cc.minMoveDistance = 0.001f;

            var cb = root.AddComponent<Combatant>();
            cb.Id = id;
            cb.DisplayName = displayName;
            cb.IsPlayer = isPlayer;
            cb.Inv.CurrentIndex = -1; // knife

            var model = CharacterModel.Build(root, outfit ?? Configs.Outfit("default"), seed);
            cb.Model = model;
            model.SetBackpackLevel(1);
            model.SetHelmetLevel(0);

            var wc = root.AddComponent<WeaponController>();
            wc.Self = cb;
            wc.SkinId = weaponSkinId;
            cb.Weapons = wc;
            wc.RefreshModelWeapon();

            int layer = isPlayer ? Layers.Player : Layers.Enemy;
            root.layer = layer;
            Dyn.SetLayerRecursive(root.transform, layer);

            cb.Inv.Changed += () =>
            {
                model.SetHelmetLevel(cb.Inv.HelmetLevel);
                model.SetBackpackLevel(cb.Inv.BackpackLevel);
            };
            return cb;
        }

        /// <summary>Give a fighter a starting pistol loadout (bots, practice mode).</summary>
        public static void GiveStarterGun(Combatant cb, string weaponId)
        {
            var def = Configs.Weapon(weaponId);
            string replaced;
            cb.Inv.AddWeapon(def, out replaced);
            cb.Inv.CurrentIndex = cb.Inv.Weapons.Count - 1;
            cb.Weapons.RefreshModelWeapon();
        }
    }
}
