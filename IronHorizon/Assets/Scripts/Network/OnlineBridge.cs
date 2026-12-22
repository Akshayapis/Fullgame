using System.Collections.Generic;
using UnityEngine;
using IronHorizon.Combat;
using IronHorizon.Core;
using IronHorizon.Player;
using IronHorizon.Progression;
using IronHorizon.World;

namespace IronHorizon.Network
{
    /// <summary>Connects offline-built match scene to authoritative server snapshots and remote player avatars.</summary>
    public class OnlineBridge : MonoBehaviour
    {
        private AuthoritativeClient _client;
        private MatchManager _match;
        private readonly Dictionary<string, Transform> _remotes = new Dictionary<string, Transform>();
        private float _inputTimer;

        public static OnlineBridge Ensure(Transform parent)
        {
            GameObject go = new GameObject("OnlineBridge");
            go.transform.SetParent(parent, false);
            return go.AddComponent<OnlineBridge>();
        }

        public void Initialize(MatchManager match)
        {
            _match = match;
            _client = ServiceLocator.Get<AuthoritativeClient>();
            if (_client == null || !_client.IsConnected)
            {
                Debug.LogWarning("[Online] No authoritative connection; running local simulation.");
                return;
            }
            _client.OnSnapshot += HandleSnapshot;
        }

        private void Update()
        {
            if (_client == null || !_client.IsConnected || _match == null || _match.Player == null) return;
            if (_match.Player.Drop != DropState.Grounded) return;

            _inputTimer -= Time.deltaTime;
            if (_inputTimer <= 0f)
            {
                _inputTimer = GameConstants.NetworkTickInterval;
                PlayerController p = _match.Player;
                byte buttons = 0;
                if (p.Controls.IsFiring) buttons |= 1;
                if (p.Controls.IsAiming) buttons |= 2;
                if (p.IsCrouching) buttons |= 4;
                if (p.Controls.JumpPressed) buttons |= 8;
                if (p.Controls.ReloadPressed) buttons |= 16;
                Vector3 aim = p.CameraRig != null ? p.CameraRig.GetAimPoint(p.transform.position, 120f) : p.transform.forward * 100f;
                _client.SendCommand(p.transform.position, p.CameraRig != null ? p.CameraRig.Yaw : 0f, aim, buttons);
            }
        }

        private void HandleSnapshot(MatchSnapshot snap)
        {
            if (_match == null || snap.players == null) return;
            // Reconcile local position gently toward authoritative state
            ProfileManager profile = ServiceLocator.Get<ProfileManager>();
            string localId = profile != null ? profile.Data.playerId : "";
            for (int i = 0; i < snap.players.Length; i++)
            {
                RemotePlayer rp = snap.players[i];
                if (rp == null || string.IsNullOrEmpty(rp.id)) continue;
                if (rp.id == localId)
                {
                    if (_match.Player != null && _match.Player.Health.IsAlive)
                    {
                        Vector3 auth = new Vector3(rp.x, rp.y, rp.z);
                        float delta = Vector3.Distance(auth, _match.Player.transform.position);
                        if (delta > 4f && delta < 25f)
                            _match.Player.transform.position = Vector3.Lerp(_match.Player.transform.position, auth, 0.25f);
                    }
                    continue;
                }
                Transform avatar;
                if (!_remotes.TryGetValue(rp.id, out avatar))
                {
                    GameObject go = new GameObject("Remote_" + rp.id);
                    go.transform.SetParent(transform, false);
                    CharacterRig rig = CharacterRig.Create(go.transform, false);
                    go.AddComponent<HealthComponent>().Initialize(rp.id, rp.name);
                    avatar = go.transform;
                    _remotes[rp.id] = avatar;
                }
                Vector3 target = new Vector3(rp.x, rp.y, rp.z);
                avatar.position = Vector3.Lerp(avatar.position, target, 0.45f);
                avatar.rotation = Quaternion.Euler(0f, rp.yaw, 0f);
                avatar.gameObject.SetActive(rp.alive);
                HealthComponent hc = avatar.GetComponent<HealthComponent>();
                if (hc != null && rp.health < hc.CurrentHealth)
                    hc.ApplyDamage(new DamageInfo(hc.CurrentHealth - rp.health, DamageCause.Weapon, "SERVER", "Remote"));
            }
        }

        private void OnDestroy()
        {
            if (_client != null) _client.OnSnapshot -= HandleSnapshot;
        }
    }
}
