using UnityEngine;
using IronHorizon.Core;
using IronHorizon.Progression;

namespace IronHorizon.Player
{
    /// <summary>Triggers equipped emotes on characters in the lobby or during matches.</summary>
    public class EmoteController : MonoBehaviour
    {
        private CharacterRig _rig;
        private ProfileManager _profile;
        private float _cooldown;

        public void Initialize(CharacterRig rig)
        {
            _rig = rig;
            _profile = ServiceLocator.Get<ProfileManager>();
        }

        public void PlayEquipped()
        {
            if (_profile == null) _profile = ServiceLocator.Get<ProfileManager>();
            if (_rig == null || _cooldown > 0f || _profile == null) return;
            string id = _profile.Data.equippedEmote;
            EmoteId emote = EmoteId.None;
            switch (id)
            {
                case "emote_wave": emote = EmoteId.Wave; break;
                case "emote_salute": emote = EmoteId.Salute; break;
                case "emote_victory": emote = EmoteId.VictoryDance; break;
                case "emote_booyah": emote = EmoteId.Booyah; break;
            }
            if (emote == EmoteId.None) return;
            _rig.PlayEmote(emote, 3.2f);
            _cooldown = 3.5f;
            AudioManager audio = ServiceLocator.Get<AudioManager>();
            if (audio != null) audio.Play2D(SoundId.UIClick, 0.4f);
        }

        public void Play(EmoteId emote, float duration = 3f)
        {
            if (_rig != null) _rig.PlayEmote(emote, duration);
        }

        private void Update()
        {
            if (_cooldown > 0f) _cooldown -= Time.deltaTime;
        }
    }
}
