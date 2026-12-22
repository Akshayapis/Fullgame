using IronHorizon.Core;

namespace IronHorizon.Combat
{
    [System.Serializable]
    public class AttachmentDefinition
    {
        public AttachmentType type;
        public string displayName;
        public float damageMultiplier = 1f;
        public float spreadMultiplier = 1f;
        public float recoilMultiplier = 1f;
        public int magazineBonus = 0;
        public float reloadMultiplier = 1f;
        public float zoomBonus = 0f;
        public bool suppressed = false;
    }

    public static class AttachmentDatabase
    {
        public static readonly AttachmentDefinition[] All = new AttachmentDefinition[]
        {
            new AttachmentDefinition { type=AttachmentType.RedDot, displayName="Red Dot Sight", spreadMultiplier=0.85f, zoomBonus=6f },
            new AttachmentDefinition { type=AttachmentType.Scope4x, displayName="4x Scope", spreadMultiplier=0.6f, zoomBonus=18f },
            new AttachmentDefinition { type=AttachmentType.Scope8x, displayName="8x Scope", spreadMultiplier=0.4f, zoomBonus=28f },
            new AttachmentDefinition { type=AttachmentType.Suppressor, displayName="Suppressor", spreadMultiplier=0.9f, recoilMultiplier=0.85f, suppressed=true },
            new AttachmentDefinition { type=AttachmentType.ExtendedMag, displayName="Extended Mag", magazineBonus=15, reloadMultiplier=1.08f },
            new AttachmentDefinition { type=AttachmentType.VerticalGrip, displayName="Vertical Grip", recoilMultiplier=0.68f },
            new AttachmentDefinition { type=AttachmentType.LaserSight, displayName="Laser Sight", spreadMultiplier=0.7f }
        };

        public static AttachmentDefinition Get(AttachmentType type)
        {
            return All[(int)type];
        }

        public static bool Has(AttachmentType type, int[] slots)
        {
            if (slots == null) return false;
            for (int i = 0; i < slots.Length; i++)
                if (slots[i] == (int)type) return true;
            return false;
        }
    }
}
