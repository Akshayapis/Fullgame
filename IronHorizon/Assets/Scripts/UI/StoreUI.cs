using UnityEngine;
using UnityEngine.UI;
using IronHorizon.Audio;
using IronHorizon.Core;
using IronHorizon.Progression;

namespace IronHorizon.UI
{
    /// <summary>Booyah Store with Diamonds, Coins, bundles and cosmetic purchases.</summary>
    public class StoreUI
    {
        public GameObject Panel { get; private set; }
        private Transform _content;
        private MainMenuUI _menu;
        private int _tab; // 0 bundles, 1 skins, 2 weapons, 3 emotes

        public static StoreUI Ensure(Transform parent)
        {
            GameObject go = UIRoot.CenteredPanel(parent, "StorePanel", new Vector2(1560, 820));
            StoreUI ui = new StoreUI();
            ui.Panel = go;
            ui.Build();
            return ui;
        }

        private void Build()
        {
            Transform t = Panel.transform;
            UIRoot.Label(t, "Title", "BOOYAH STORE", new Vector2(0, 355), new Vector2(600, 56), 38, UIRoot.Gold, style: FontStyle.Bold);
            UIRoot.Button(t, "Close", "X", new Vector2(730, 355), new Vector2(58, 58),
                          () => { Panel.SetActive(false); FindMenu().CloseModals(); }, UIRoot.Danger, 28);

            string[] tabs = { "BUNDLES", "CHARACTER", "WEAPONS", "EMOTES" };
            for (int i = 0; i < tabs.Length; i++)
            {
                int idx = i;
                UIRoot.Button(t, "Tab" + i, tabs[i], new Vector2(-560 + i * 285, 285), new Vector2(255, 58),
                              () => { _tab = idx; Refresh(); }, UIRoot.PanelColor, 20);
            }

            _content = new GameObject("StoreContent").transform;
            _content.SetParent(t, false);
            RectTransform rt = _content.gameObject.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.03f, 0.08f);
            rt.anchorMax = new Vector2(0.97f, 0.82f);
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
            PlayerProfile data = profile.Data;

            if (_tab == 0)
            {
                for (int i = 0; i < Catalog.Bundles.Length; i++)
                {
                    StoreBundle b = Catalog.Bundles[i];
                    int col = i % 3, row = i / 3;
                    Vector2 pos = new Vector2(-470 + col * 470, 190 - row * 260);
                    GameObject card = UIRoot.ImageBox(_content, "Bundle_" + b.id, pos, new Vector2(430, 225),
                                                      new Color(0.12f, 0.17f, 0.25f, 0.95f)).gameObject;
                    UIRoot.Label(card.transform, "Name", b.displayName, new Vector2(0, 72), new Vector2(400, 40), 24, UIRoot.Gold, style: FontStyle.Bold);
                    UIRoot.Label(card.transform, "Sub", b.subtitle, new Vector2(0, 32), new Vector2(400, 34), 17, UIRoot.TextColor);
                    string reward = (b.coins > 0 ? "+" + b.coins + " Coins  " : "") +
                                    (b.diamonds > 0 ? "+" + b.diamonds + " Diamonds  " : "") +
                                    (b.xpBoost > 0 ? "+" + b.xpBoost + " XP" : "") +
                                    (!string.IsNullOrEmpty(b.cosmeticId) ? "\nUnlocks " + Catalog.GetCosmetic(b.cosmeticId).displayName : "");
                    UIRoot.Label(card.transform, "Reward", reward, new Vector2(0, -25), new Vector2(400, 60), 17, new Color(0.72f, 0.92f, 0.75f));
                    string priceLabel = (b.currency == Currency.Coins ? b.price + " COINS" : b.price + " DIAMONDS");
                    UIRoot.Button(card.transform, "Buy", priceLabel, new Vector2(0, -82), new Vector2(280, 48),
                                  () => BuyBundle(b.id, profile), b.currency == Currency.Diamonds ? new Color(0.18f, 0.45f, 0.72f) : new Color(0.68f, 0.45f, 0.14f), 19);
                }
            }
            else
            {
                CosmeticCategory cat = _tab == 1 ? CosmeticCategory.CharacterSkin
                                     : _tab == 2 ? CosmeticCategory.WeaponSkin : CosmeticCategory.Emote;
                CosmeticItem[] items = Catalog.GetByCategory(cat);
                for (int i = 0; i < items.Length; i++)
                {
                    CosmeticItem item = items[i];
                    int col = i % 3, row = i / 3;
                    Vector2 pos = new Vector2(-470 + col * 470, 195 - row * 215);
                    GameObject card = UIRoot.ImageBox(_content, "Item_" + item.id, pos, new Vector2(430, 190),
                                                      new Color(0.11f, 0.16f, 0.24f, 0.95f)).gameObject;
                    UIRoot.ImageBox(card.transform, "Swatch", new Vector2(-165, 20), new Vector2(72, 72), item.primaryColor);
                    UIRoot.Label(card.transform, "Name", item.displayName, new Vector2(45, 48), new Vector2(320, 40),
                                 22, Catalog.RarityColor(item.rarity), TextAnchor.MiddleLeft, FontStyle.Bold);
                    UIRoot.Label(card.transform, "Desc", item.description, new Vector2(45, 10), new Vector2(320, 36),
                                 15, UIRoot.TextColor, TextAnchor.MiddleLeft);
                    bool unlocked = data.IsUnlocked(item.id);
                    bool equipped = IsEquipped(data, item.id);
                    string btnText = equipped ? "EQUIPPED" : unlocked ? "EQUIP" :
                                     (item.price + (item.currency == Currency.Coins ? " COINS" : " DIAMONDS"));
                    UIRoot.Button(card.transform, "Action", btnText, new Vector2(0, -62), new Vector2(340, 46),
                                  () => PurchaseOrEquip(item.id, profile),
                                  equipped ? UIRoot.Success : unlocked ? UIRoot.Accent : new Color(0.62f, 0.42f, 0.16f), 19);
                }
            }
        }

        private static bool IsEquipped(PlayerProfile d, string id)
        {
            return d.equippedCharacterSkin == id || d.equippedOutfit == id ||
                   d.equippedWeaponSkin == id || d.equippedEmote == id;
        }

        private void BuyBundle(string id, ProfileManager profile)
        {
            StoreBundle b = Catalog.GetBundle(id);
            if (b == null) return;
            if (!profile.CanAfford(b.currency, b.price))
            {
                FindMenu().ShowToast("NOT ENOUGH " + b.currency.ToString().ToUpperInvariant());
                return;
            }
            profile.PurchaseBundle(id);
            AudioManager audio = ServiceLocator.Get<AudioManager>();
            if (audio != null) audio.Play2D(SoundId.Pickup, 0.7f);
            FindMenu().ShowToast("PURCHASED: " + b.displayName);
            Refresh();
        }

        private void PurchaseOrEquip(string id, ProfileManager profile)
        {
            CosmeticItem item = Catalog.GetCosmetic(id);
            if (item == null) return;
            if (profile.Data.IsUnlocked(id))
            {
                profile.EquipCosmetic(item.category, id);
                FindMenu().ShowToast("EQUIPPED: " + item.displayName);
            }
            else if (profile.CanAfford(item.currency, item.price))
            {
                profile.PurchaseCosmetic(id);
                FindMenu().ShowToast("UNLOCKED: " + item.displayName);
            }
            else FindMenu().ShowToast("NOT ENOUGH CURRENCY");
            AudioManager audio = ServiceLocator.Get<AudioManager>();
            if (audio != null) audio.Play2D(SoundId.UIClick, 0.6f);
            Refresh();
        }
    }
}
