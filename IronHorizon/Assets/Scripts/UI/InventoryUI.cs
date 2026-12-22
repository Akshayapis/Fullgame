using UnityEngine;
using IronHorizon.Core;
using IronHorizon.Progression;

namespace IronHorizon.UI
{
    /// <summary>Loadout screen: character skins, outfits, weapon skins and emotes.</summary>
    public class InventoryUI
    {
        public GameObject Panel { get; private set; }
        private Transform _content;
        private int _tab;
        private MainMenuUI _menu;

        public static InventoryUI Ensure(Transform parent)
        {
            GameObject go = UIRoot.CenteredPanel(parent, "LoadoutPanel", new Vector2(1520, 800));
            InventoryUI ui = new InventoryUI();
            ui.Panel = go;
            ui.Build();
            return ui;
        }

        private void Build()
        {
            Transform t = Panel.transform;
            UIRoot.Label(t, "Title", "INVENTORY & LOADOUT", new Vector2(0, 345), new Vector2(700, 56), 36, UIRoot.Gold, style: FontStyle.Bold);
            UIRoot.Button(t, "Close", "X", new Vector2(710, 345), new Vector2(58, 58),
                          () => { Panel.SetActive(false); FindMenu().CloseModals(); }, UIRoot.Danger, 28);
            string[] tabs = { "CHARACTER", "OUTFITS", "WEAPON SKINS", "EMOTES" };
            for (int i = 0; i < tabs.Length; i++)
            {
                int idx = i;
                UIRoot.Button(t, "Tab" + i, tabs[i], new Vector2(-540 + i * 360, 270), new Vector2(330, 56),
                              () => { _tab = idx; Refresh(); }, UIRoot.PanelColor, 20);
            }
            _content = new GameObject("LoadoutContent").transform;
            _content.SetParent(t, false);
            RectTransform rt = _content.gameObject.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.04f, 0.08f);
            rt.anchorMax = new Vector2(0.96f, 0.80f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private MainMenuUI FindMenu()
        {
            if (_menu == null) _menu = Object.FindObjectOfType<MainMenuUI>();
            return _menu;
        }

        public void Refresh()
        {
            if (Panel == null || !Panel.activeSelf) return;
            UIRoot.ClearChildren(_content);
            ProfileManager profile = ServiceLocator.Get<ProfileManager>();
            if (profile == null) return;
            CosmeticCategory cat = (CosmeticCategory)_tab;
            CosmeticItem[] items = Catalog.GetByCategory(cat);
            string equipped = cat == CosmeticCategory.CharacterSkin ? profile.Data.equippedCharacterSkin
                            : cat == CosmeticCategory.Outfit ? profile.Data.equippedOutfit
                            : cat == CosmeticCategory.WeaponSkin ? profile.Data.equippedWeaponSkin
                            : profile.Data.equippedEmote;

            for (int i = 0; i < items.Length; i++)
            {
                CosmeticItem item = items[i];
                int col = i % 3, row = i / 3;
                Vector2 pos = new Vector2(-460 + col * 460, 195 - row * 210);
                GameObject card = UIRoot.ImageBox(_content, "Card_" + item.id, pos, new Vector2(420, 185),
                                                  new Color(0.11f, 0.16f, 0.24f, 0.95f)).gameObject;
                UIRoot.ImageBox(card.transform, "Swatch", new Vector2(-155, 20), new Vector2(72, 72), item.primaryColor);
                UIRoot.Label(card.transform, "Name", item.displayName, new Vector2(45, 45), new Vector2(310, 40),
                             22, Catalog.RarityColor(item.rarity), TextAnchor.MiddleLeft, FontStyle.Bold);
                UIRoot.Label(card.transform, "Rarity", item.rarity + "  |  " + item.description,
                             new Vector2(45, 5), new Vector2(310, 50), 15, UIRoot.TextColor, TextAnchor.MiddleLeft);
                bool unlocked = profile.Data.IsUnlocked(item.id);
                bool isEquipped = equipped == item.id;
                string text = isEquipped ? "EQUIPPED" : unlocked ? "EQUIP" :
                              "BUY " + item.price + (item.currency == Currency.Coins ? " COINS" : " GEMS");
                UIRoot.Button(card.transform, "Btn", text, new Vector2(0, -62), new Vector2(330, 46),
                              () =>
                              {
                                  if (profile.Data.IsUnlocked(item.id)) profile.EquipCosmetic(cat, item.id);
                                  else if (!profile.PurchaseCosmetic(item.id)) FindMenu().ShowToast("NOT ENOUGH CURRENCY");
                                  Refresh();
                              },
                              isEquipped ? UIRoot.Success : unlocked ? UIRoot.Accent : new Color(0.62f, 0.42f, 0.16f), 18);
            }
        }
    }
}
