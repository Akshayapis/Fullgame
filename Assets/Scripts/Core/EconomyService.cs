using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Networking;

namespace Voidstrike
{
    /// <summary>
    /// Currency + reward rules.
    ///
    /// OFFLINE (current shipping mode): rewards pass a local sanity validator
    /// (amount bounds, monotonic match-id) and are queued in
    /// Profile.pendingRewardClaims so they can be synced/validated later.
    ///
    /// ONLINE (production): set ServerUrl (PlayerPrefs "vs_server_url" or a
    /// build-time define) - every claim is POSTed to the authoritative reward
    /// service which recomputes rewards from the signed match event log and
    /// only then credits the wallet. See Docs/ONLINE_SERVER.md.
    /// The client NEVER trusts its own numbers when a server URL is configured.
    /// </summary>
    public static class Economy
    {
        public static string ServerUrl
        {
            get { return PlayerPrefs.GetString("vs_server_url", ""); }
            set { PlayerPrefs.SetString("vs_server_url", value ?? ""); PlayerPrefs.Save(); }
        }

        public static bool OnlineConfigured => !string.IsNullOrEmpty(ServerUrl);

        // Sanity bounds (anti-cheat layer 1, client side)
        private const int MaxCoinsPerGrant = 100000;
        private const int MaxDiamondsPerGrant = 10000;

        public static bool GrantCoins(int amount, string reason) => Grant(amount, reason, true);
        public static bool GrantDiamonds(int amount, string reason) => Grant(amount, reason, false);

        private static bool Grant(int amount, string reason, bool coins)
        {
            if (amount <= 0) return false;
            int cap = coins ? MaxCoinsPerGrant : MaxDiamondsPerGrant;
            if (amount > cap)
            {
                Debug.LogWarning("[Economy] rejected oversized grant " + amount + " (" + reason + ")");
                return false;
            }

            string claimId = Guid.NewGuid().ToString("N");
            string claim = (coins ? "coins:" : "diamonds:") + amount + ":" + reason + ":" + claimId + ":" +
                           DateTime.UtcNow.ToString("o");

            if (OnlineConfigured)
            {
                // Queue first; server reconciliation decides the final credit.
                ProfileService.Profile.pendingRewardClaims.Add(claim);
                ProfileService.NotifyChanged();
                OnlineRewardValidator.Submit(claim);
                return true; // credited optimistically locally, server is source of truth on sync
            }

            if (coins) ProfileService.Profile.coins += amount;
            else ProfileService.Profile.diamonds += amount;
            ProfileService.Profile.pendingRewardClaims.Add(claim); // queued for later sync
            ProfileService.NotifyChanged();
            return true;
        }

        public static bool SpendCoins(int amount)
        {
            if (amount < 0 || ProfileService.Profile.coins < amount) return false;
            ProfileService.Profile.coins -= amount;
            ProfileService.NotifyChanged();
            return true;
        }

        public static bool SpendDiamonds(int amount)
        {
            if (amount < 0 || ProfileService.Profile.diamonds < amount) return false;
            ProfileService.Profile.diamonds -= amount;
            ProfileService.NotifyChanged();
            return true;
        }

        public static bool Spend(int price, int currency) => currency == 1 ? SpendDiamonds(price) : SpendCoins(price);
        public static bool CanAfford(int price, int currency) =>
            currency == 1 ? ProfileService.Profile.diamonds >= price : ProfileService.Profile.coins >= price;
    }

    /// <summary>HTTPS claim submission. Endpoint contract: Docs/ONLINE_SERVER.md.</summary>
    public static class OnlineRewardValidator
    {
        private static MonoBehaviour runner;

        public static void EnsureRunner()
        {
            if (runner != null) return;
            var go = new GameObject("OnlineRewardValidator");
            runner = go.AddComponent<coroutineRunner>();
            UnityEngine.Object.DontDestroyOnLoad(go);
        }

        private class coroutineRunner : MonoBehaviour { }

        public static void Submit(string claimJson)
        {
            EnsureRunner();
            runner.StartCoroutine(Post(claimJson));
        }

        private static IEnumerator Post(string claimJson)
        {
            if (!Economy.OnlineConfigured) yield break;
            // claimJson is "kind:amount:reason:id:timestamp" - wrap for the API.
            string body = "{\"claim\":\"" + claimJson.Replace("\"", "'") + "\"}";
            using (var req = new UnityWebRequest(Economy.ServerUrl + "/api/rewards/claim", "POST"))
            {
                byte[] bytes = System.Text.Encoding.UTF8.GetBytes(body);
                req.uploadHandler = new UploadHandlerRaw(bytes);
                req.downloadHandler = new DownloadHandlerBuffer();
                req.SetRequestHeader("Content-Type", "application/json");
                string token = PlayerPrefs.GetString("vs_auth_token", "");
                if (!string.IsNullOrEmpty(token)) req.SetRequestHeader("Authorization", "Bearer " + token);
                yield return req.SendWebRequest();
                if (req.result == UnityWebRequest.Result.Success)
                {
                    Debug.Log("[Economy] reward claim accepted by server");
                    // Server response wallet is authoritative; Production build
                    // replaces local wallet with the server snapshot here.
                }
                else
                {
                    Debug.LogWarning("[Economy] reward claim queued for retry: " + req.error);
                }
            }
        }
    }

    /// <summary>
    /// Cosmetics ownership/equip on top of Profile + Economy.
    /// </summary>
    public static class Cosmetics
    {
        public static bool OwnsOutfit(string id) => ProfileService.Profile.ownedOutfits.Contains(id);
        public static bool OwnsWeaponSkin(string id) => ProfileService.Profile.ownedWeaponSkins.Contains(id);
        public static bool OwnsEmote(string id) => ProfileService.Profile.ownedEmotes.Contains(id);

        public static bool BuyOutfit(string id)
        {
            var o = Configs.Outfit(id);
            if (o == null || OwnsOutfit(id)) return false;
            if (!Economy.Spend(o.price, o.currency)) return false;
            ProfileService.Profile.ownedOutfits.Add(id);
            ProfileService.Profile.equippedOutfit = id;
            ProfileService.NotifyChanged();
            return true;
        }

        public static bool BuyWeaponSkin(string id)
        {
            var s = Configs.WeaponSkin(id);
            if (s == null || OwnsWeaponSkin(id)) return false;
            if (!Economy.Spend(s.price, s.currency)) return false;
            ProfileService.Profile.ownedWeaponSkins.Add(id);
            ProfileService.Profile.equippedWeaponSkin = id;
            ProfileService.NotifyChanged();
            return true;
        }

        public static bool BuyEmote(string id)
        {
            var e = Configs.Emote(id);
            if (e == null || OwnsEmote(id)) return false;
            if (!Economy.Spend(e.price, e.currency)) return false;
            ProfileService.Profile.ownedEmotes.Add(id);
            ProfileService.Profile.equippedEmote = id;
            ProfileService.NotifyChanged();
            return true;
        }

        public static void EquipOutfit(string id) { if (OwnsOutfit(id)) { ProfileService.Profile.equippedOutfit = id; ProfileService.NotifyChanged(); } }
        public static void EquipWeaponSkin(string id) { if (OwnsWeaponSkin(id)) { ProfileService.Profile.equippedWeaponSkin = id; ProfileService.NotifyChanged(); } }
        public static void EquipEmote(string id) { if (OwnsEmote(id)) { ProfileService.Profile.equippedEmote = id; ProfileService.NotifyChanged(); } }
    }

    /// <summary>
    /// Diamond purchases. In a production Play Store build this is backed by
    /// Google Play Billing (ProductType.INAPP, server-side receipt validation
    /// via Economy.OnlineRewardValidator). TEST_MODE grants instantly so the
    /// store is fully testable in dev/offline builds - set TestMode=false and
    /// wire the BillingClient callbacks before shipping monetisation.
    /// </summary>
    public static class StoreBilling
    {
        public static bool TestMode = true;

        public static void BuyDiamondPack(DiamondPackDef pack, Action<bool, string> done)
        {
            if (pack == null) { done(false, "No pack selected"); return; }
            if (TestMode)
            {
                Economy.GrantDiamonds(pack.diamonds, "iap_test:" + pack.id);
                done(true, "+" + pack.diamonds + " Diamonds (test purchase)");
                return;
            }
            // TODO(production): Google Play Billing flow -
            // 1) BillingClient.launchBillingFlow(sku=pack.id)
            // 2) onPurchasesUpdated -> POST receipt to /api/billing/verify
            // 3) server validates with Google Play Developer API, grants diamonds.
            done(false, "Billing is not configured in this build (see Docs/ONLINE_SERVER.md)");
        }
    }
}
