using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using IronHorizon.Audio;
using IronHorizon.Combat;
using IronHorizon.Core;
using IronHorizon.Player;
using IronHorizon.World;

namespace IronHorizon.UI
{
    /// <summary>In-match landscape HUD: minimap, health/armor, ammo, kill feed, zone, prompts, bag, pause and results.</summary>
    public class BattleHUD : MonoBehaviour
    {
        public Canvas Root { get; private set; }
        private MatchManager _match;
        private MinimapUI _minimap;
        private Text _aliveText, _killsText, _zoneText, _phaseText, _ammoText, _weaponText, _attachText,
                    _interactText, _vehicleText, _bannerText, _killFeedText, _healthText, _bagText;
        private Image _healthFill, _armorFill, _damageVignette, _hitMarker;
        private GameObject _pausePanel, _resultsPanel, _bagPanel, _dropPrompt;
        private Text _bagContent;
        private float _bannerUntil, _vignetteAlpha, _hitMarkerAlpha, _minimapTimer;

        public static BattleHUD Ensure(Transform parent)
        {
            GameObject go = new GameObject("BattleHUD");
            go.transform.SetParent(parent, false);
            return go.AddComponent<BattleHUD>();
        }

        public void Initialize(MatchManager match)
        {
            _match = match;
            Root = UIRoot.CreateCanvas("BattleCanvas", 15);
            Transform r = Root.transform;

            _minimap = new MinimapUI(r, match.World, new Vector2(-815, -400), 230f);
            _zoneText = UIRoot.Label(r, "Zone", "ZONE STABLE", new Vector2(-815, -265), new Vector2(250, 34), 18, UIRoot.Accent);
            _aliveText = UIRoot.Label(r, "Alive", "ALIVE 50", new Vector2(-815, 465), new Vector2(250, 40), 24, UIRoot.Gold, FontStyle: FontStyle.Bold);
            _killsText = UIRoot.Label(r, "Kills", "KILLS 0", new Vector2(-815, 420), new Vector2(250, 34), 20, UIRoot.TextColor);
            _phaseText = UIRoot.Label(r, "Phase", match.Mode == GameMode.Practice ? "PRACTICE MODE" : "OFFLINE BATTLE ROYALE",
                                      new Vector2(0, 490), new Vector2(600, 36), 19, UIRoot.Gold);

            _killFeedText = UIRoot.Label(r, "KillFeed", "", new Vector2(720, 420), new Vector2(420, 230), 17,
                                         UIRoot.TextColor, TextAnchor.UpperRight);

            // Health / armor bars bottom-left
            UIRoot.ImageBox(r, "HealthTrack", new Vector2(-790, -430), new Vector2(300, 24), new Color(0.12f, 0.14f, 0.18f, 0.8f));
            _healthFill = UIRoot.ImageBox(r, "HealthFill", new Vector2(-940, -430), new Vector2(300, 24), UIRoot.Success);
            _healthFill.rectTransform.pivot = new Vector2(0f, 0.5f);
            _armorFill = UIRoot.ImageBox(r, "ArmorFill", new Vector2(-940, -395), new Vector2(300, 9), UIRoot.Accent);
            _armorFill.rectTransform.pivot = new Vector2(0f, 0.5f);
            _healthText = UIRoot.Label(r, "HealthVal", "100", new Vector2(-790, -402), new Vector2(120, 28), 19, UIRoot.TextColor);

            // Ammo / weapon bottom-center-right
            _ammoText = UIRoot.Label(r, "Ammo", "15 / 75", new Vector2(560, -415), new Vector2(240, 44), 30, UIRoot.Gold, FontStyle: FontStyle.Bold);
            _weaponText = UIRoot.Label(r, "Weapon", "P18 Sidearm", new Vector2(560, -372), new Vector2(280, 30), 19, UIRoot.TextColor);
            _attachText = UIRoot.Label(r, "Attach", "Standard", new Vector2(560, -345), new Vector2(280, 24), 14, new Color(0.7f, 0.8f, 0.9f));
            _interactText = UIRoot.Label(r, "Interact", "", new Vector2(0, -145), new Vector2(700, 44), 22, UIRoot.Gold);
            _vehicleText = UIRoot.Label(r, "Vehicle", "", new Vector2(0, -230), new Vector2(460, 36), 18, UIRoot.Accent);

            _bannerText = UIRoot.Label(r, "Banner", "", new Vector2(0, 260), new Vector2(900, 70), 38, UIRoot.Gold, FontStyle: FontStyle.Bold);
            _dropPrompt = UIRoot.Panel(r, "DropPrompt", new Vector2(0.25f, 0.12f), new Vector2(0.75f, 0.22f),
                                       new Color(0.05f, 0.08f, 0.14f, 0.65f));
            UIRoot.Label(_dropPrompt.transform, "Prompt", "PRESS JUMP / USE TO LEAVE PLANE", Vector2.zero, new Vector2(900, 60), 28, UIRoot.Gold);

            _damageVignette = UIRoot.ImageBox(r, "DamageVignette", Vector2.zero, new Vector2(2000, 1200), new Color(0.9f, 0.06f, 0.04f, 0f));
            _hitMarker = UIRoot.Label(r, "HitMarker", "X", Vector2.zero, new Vector2(60, 60), 46, Color.white, FontStyle: FontStyle.Bold);

            UIRoot.Button(r, "PauseBtn", "II", new Vector2(910, 485), new Vector2(56, 56),
                          () => match.SetPaused(true), new Color(0.10f, 0.14f, 0.20f, 0.85f), 24);

            BuildBagPanel(r);
            BuildPausePanel(r);
            BuildResultsPanel(r);

            match.OnKillFeed += entry => RefreshKillFeed();
            match.OnAliveChanged += count => { if (_aliveText != null) _aliveText.text = "ALIVE " + count; };
            match.Player.Health.OnDamaged += (info, amount) =>
            {
                if (info.cause == DamageCause.Weapon || info.cause == DamageCause.Grenade)
                {
                    _vignetteAlpha = Mathf.Min(0.55f, 0.18f + amount * 0.004f);
                    _hitMarkerAlpha = 0.85f;
                }
            };
            match.Player.Weapon.OnDealtDamage += info => _hitMarkerAlpha = 0.85f;
            match.Player.OnNearbyLootChanged += item =>
            {
                if (_interactText != null)
                    _interactText.text = item != null ? "[USE] PICK UP " + item.Label.ToUpperInvariant() : "";
            };
            ShowBanner("DROP IN! SURVIVE THE ZONE AND CLAIM BOOYAH", 3.5f);
        }

        private void BuildBagPanel(Transform r)
        {
            _bagPanel = UIRoot.CenteredPanel(r, "BagPanel", new Vector2(820, 700), UIRoot.PanelColor);
            UIRoot.Label(_bagPanel.transform, "Title", "BACKPACK & MEDICAL", new Vector2(0, 295), new Vector2(600, 50), 30, UIRoot.Gold, FontStyle: FontStyle.Bold);
            UIRoot.Button(_bagPanel.transform, "CloseBag", "X", new Vector2(370, 295), new Vector2(52, 52),
                          () => _bagPanel.SetActive(false), UIRoot.Danger, 26);
            _bagContent = UIRoot.Label(_bagPanel.transform, "Content", "", new Vector2(0, 40), new Vector2(740, 450),
                                       20, UIRoot.TextColor, TextAnchor.UpperLeft);
            UIRoot.Button(_bagPanel.transform, "HealMed", "USE MEDKIT", new Vector2(-180, -270), new Vector2(280, 62),
                          () => UseMedical(LootType.Medkit), UIRoot.Success, 20);
            UIRoot.Button(_bagPanel.transform, "HealBand", "USE BANDAGE", new Vector2(180, -270), new Vector2(280, 62),
                          () => UseMedical(LootType.Bandage), UIRoot.Accent, 20);
            _bagPanel.SetActive(false);
        }

        private void UseMedical(LootType type)
        {
            if (_match == null || _match.Player == null) return;
            if (_match.Player.Inventory.UseMedical(type, _match.Player.Health)) RefreshBag();
            else ShowBanner("NO " + (type == LootType.Medkit ? "MEDKIT" : "BANDAGE") + " OR FULL HEALTH", 1.8f);
        }

        private void BuildPausePanel(Transform r)
        {
            _pausePanel = UIRoot.Panel(r, "PausePanel", Vector2.zero, Vector2.one, new Color(0f, 0f, 0f, 0.72f));
            GameObject box = UIRoot.CenteredPanel(_pausePanel.transform, "PauseBox", new Vector2(700, 560));
            UIRoot.Label(box.transform, "Title", "PAUSED", new Vector2(0, 210), new Vector2(500, 60), 42, UIRoot.Gold, FontStyle: FontStyle.Bold);
            UIRoot.Button(box.transform, "Resume", "RESUME", new Vector2(0, 95), new Vector2(420, 70),
                          () => _match.SetPaused(false), UIRoot.Success, 26);
            UIRoot.Button(box.transform, "Settings", "HOW TO PLAY", new Vector2(0, 0), new Vector2(420, 64),
                          () => ShowBanner("STICK WASD MOVE | DRAG LOOK | FIRE/AIM/RELOAD | E LOOT | G GRENADE | DRIVE VEHICLE", 5f),
                          UIRoot.PanelColor, 20);
            UIRoot.Button(box.transform, "Quit", "QUIT TO LOBBY", new Vector2(0, -110), new Vector2(420, 70),
                          () => _match.QuitToLobby(), UIRoot.Danger, 24);
            _pausePanel.SetActive(false);
        }

        private void BuildResultsPanel(Transform r)
        {
            _resultsPanel = UIRoot.Panel(r, "ResultsPanel", Vector2.zero, Vector2.one, new Color(0.02f, 0.04f, 0.08f, 0.88f));
            GameObject box = UIRoot.CenteredPanel(_resultsPanel.transform, "ResultsBox", new Vector2(960, 720), UIRoot.PanelColor);
            UIRoot.Label(box.transform, "Header", "MATCH COMPLETE", new Vector2(0, 290), new Vector2(800, 70), 46, UIRoot.Gold, FontStyle: FontStyle.Bold);
            _resultsSummary = UIRoot.Label(box.transform, "Summary", "", new Vector2(0, 20), new Vector2(840, 390), 28, UIRoot.TextColor);
            UIRoot.Button(box.transform, "Again", "PLAY AGAIN", new Vector2(-190, -285), new Vector2(320, 74),
                          () => { MatchSession.StartBattle(); }, UIRoot.Gold, 25);
            UIRoot.Button(box.transform, "Lobby", "RETURN TO LOBBY", new Vector2(190, -285), new Vector2(320, 74),
                          () => _match.QuitToLobby(), UIRoot.Accent, 23);
            _resultsPanel.SetActive(false);
        }

        private Text _resultsSummary;

        public void ShowResults(MatchResultData res)
        {
            if (_resultsPanel == null) return;
            _resultsPanel.SetActive(true);
            string head = res.Booyah ? "BOOYAH!!  VICTORY ROYALE" : "ELIMINATED  —  RANK #" + res.Placement;
            UIRoot.Label(_resultsPanel.transform.Find("ResultsBox").transform, "HeaderFinal", head,
                         new Vector2(0, 290), new Vector2(900, 70), 40, res.Booyah ? UIRoot.Gold : UIRoot.Danger, FontStyle: FontStyle.Bold);
            RewardSubmission rw = res.Rewards;
            string rewards = rw != null
                ? "\n\nREWARDS\n+" + rw.coinsEarned + " COINS    +" + rw.diamondsEarned + " DIAMONDS    +" + rw.xpEarned + " XP"
                : "";
            _resultsSummary.text = "PLACEMENT: #" + res.Placement + " / " + _match.TotalCombatants +
                                   "\nELIMINATIONS: " + res.Kills +
                                   "\nDAMAGE DEALT: " + Mathf.RoundToInt(res.Damage) +
                                   "\nSURVIVAL TIME: " + Utilities.FormatTime(res.SurvivalSeconds) +
                                   "\nMAP: " + MapDatabase.Get(res.Map).displayName +
                                   rewards +
                                   "\n\n" + (rw != null && rw.serverValidated ? "SERVER-VALIDATED REWARDS" : "OFFLINE REWARDS (SYNC WHEN ONLINE)");
        }

        public void ShowBanner(string text, float duration = 2.5f)
        {
            if (_bannerText == null) return;
            _bannerText.text = text;
            _bannerUntil = Time.unscaledTime + duration;
        }

        public void SetPauseVisible(bool visible)
        {
            if (_pausePanel != null) _pausePanel.SetActive(visible);
        }

        public void AddGunshotPing(Vector2 pos)
        {
            if (_minimap != null) _minimap.AddPing(pos);
        }

        private void RefreshKillFeed()
        {
            if (_killFeedText == null || _match == null) return;
            string text = "";
            for (int i = 0; i < _match.KillFeed.Count; i++)
            {
                KillFeedEntry k = _match.KillFeed[i];
                text += k.Killer + "  [" + k.Weapon + "]  " + k.Victim + "\n";
            }
            _killFeedText.text = text;
        }

        private void RefreshBag()
        {
            if (_bagContent == null || _match == null || _match.Player == null) return;
            PlayerInventory inv = _match.Player.Inventory;
            _bagContent.text =
                "BACKPACK LVL " + inv.BackpackLevel + "   CAPACITY " + inv.UsedCapacity + "/" + inv.Capacity + "\n\n" +
                "MEDKITS: " + inv.Medkits + "\n" +
                "BANDAGES: " + inv.Bandages + "\n" +
                "ENERGY DRINKS: " + inv.EnergyDrinks + "\n" +
                "FRAG GRENADES: " + inv.FragGrenades + "\n" +
                "SMOKE GRENADES: " + inv.SmokeGrenades + "\n\n" +
                "VEST: " + inv.Vest + "\n" +
                "HELMET: " + inv.Helmet + "\n\n" +
                "AMMO\nLIGHT: " + inv.Ammo[0] + "   HEAVY: " + inv.Ammo[1] + "\n" +
                "SHELL: " + inv.Ammo[2] + "   MAGNUM: " + inv.Ammo[3] + "   PISTOL: " + inv.Ammo[4] + "\n\n" +
                (inv.ActiveWeapon != null ? "ACTIVE: " + inv.ActiveWeapon.Definition.displayName + "\n" + inv.ActiveWeapon.AttachmentSummary() : "");
        }

        private void Update()
        {
            if (_match == null || _match.Player == null) return;
            PlayerController player = _match.Player;
            PlayerInventory inv = player.Inventory;

            if (_dropPrompt != null)
                _dropPrompt.SetActive(player.Drop == DropState.InPlane || player.Drop == DropState.Freefall || player.Drop == DropState.Parachute);

            if (_zoneText != null && _match.Zone != null)
            {
                string z = _match.Zone.IsShrinking ? "ZONE SHRINKING " : "NEXT ZONE IN ";
                z += Utilities.FormatTime(_match.Zone.Timer) + " | PHASE " + (_match.Zone.Phase + 1);
                _zoneText.text = z;
                _zoneText.color = _match.Zone.IsShrinking ? UIRoot.Danger : UIRoot.Accent;
            }
            if (_killsText != null)
                _killsText.text = "KILLS " + _match.PlayerKills;

            if (_healthFill != null)
            {
                float hp = player.Health.CurrentHealth / player.Health.MaxHealth;
                _healthFill.rectTransform.sizeDelta = new Vector2(300f * Mathf.Clamp01(hp), 24f);
                _healthFill.color = Color.Lerp(UIRoot.Danger, UIRoot.Success, hp);
                _healthText.text = Mathf.RoundToInt(player.Health.CurrentHealth) + " HP";
                float armor = player.Health.Vest != ArmorLevel.None ? player.Health.VestDurability / 75f : 0f;
                _armorFill.rectTransform.sizeDelta = new Vector2(300f * Mathf.Clamp01(armor), 9f);
            }

            if (inv.ActiveWeapon != null)
            {
                WeaponInstance w = inv.ActiveWeapon;
                _ammoText.text = w.isReloading ? "RELOADING..." : w.ammoInMag + " / " + w.reserveAmmo;
                _weaponText.text = (inv.ActiveSlot + 1) + ". " + w.Definition.displayName;
                _attachText.text = w.AttachmentSummary();
            }
            else _ammoText.text = "NO WEAPON";

            if (player.InVehicle && player.CurrentVehicle != null)
                _vehicleText.text = "DRIVING  " + Mathf.RoundToInt(player.CurrentVehicle.GetComponent<Rigidbody>().velocity.magnitude * 3.6f) +
                                    " KM/H  |  FUEL " + Mathf.RoundToInt(player.CurrentVehicle.Fuel) + "%  |  JUMP TO EXIT";
            else if (player.NearbyVehicle != null)
            {
                _vehicleText.text = "[DRIVE] ENTER " + player.NearbyVehicle.Type.ToString().ToUpperInvariant();
                _interactText.text = _interactText.text.Contains("PICK UP") ? _interactText.text : "[DRIVE] ENTER VEHICLE";
            }
            else _vehicleText.text = "";

            if (_bagPanel != null && _bagPanel.activeSelf) RefreshBag();
            if (player.Controls.InventoryPressed && _bagPanel != null)
            {
                _bagPanel.SetActive(!_bagPanel.activeSelf);
                if (_bagPanel.activeSelf) RefreshBag();
            }

            _minimapTimer -= Time.deltaTime;
            if (_minimapTimer <= 0f)
            {
                _minimapTimer = 0.1f;
                _minimap.UpdateOverlay(player.transform.position, player.CameraRig != null ? player.CameraRig.Yaw : 0f,
                                       _match.Zone, 230f);
            }

            if (_bannerText != null)
            {
                if (Time.unscaledTime > _bannerUntil) _bannerText.text = "";
                else _bannerText.color = new Color(UIRoot.Gold.r, UIRoot.Gold.g, UIRoot.Gold.b,
                                                   Mathf.Clamp01(_bannerUntil - Time.unscaledTime));
            }

            if (_vignetteAlpha > 0f)
            {
                _vignetteAlpha = Mathf.MoveTowards(_vignetteAlpha, 0f, Time.deltaTime * 1.2f);
                _damageVignette.color = new Color(0.9f, 0.06f, 0.04f, _vignetteAlpha);
            }
            if (_hitMarkerAlpha > 0f)
            {
                _hitMarkerAlpha = Mathf.MoveTowards(_hitMarkerAlpha, 0f, Time.deltaTime * 4f);
                _hitMarker.color = new Color(1f, 1f, 1f, _hitMarkerAlpha);
            }
        }
    }
}
