using System;
using UnityEngine;
using IronHorizon.Core;

namespace IronHorizon.Combat
{
    public enum DamageCause { Weapon, Grenade, Fall, Zone, Vehicle, Melee }

    public class DamageInfo
    {
        public float amount;
        public DamageCause cause;
        public string attackerId;
        public string attackerName;
        public bool headshot;
        public Vector3 hitPoint;
        public Vector3 direction;

        public DamageInfo(float amount, DamageCause cause, string attackerId, string attackerName,
                          bool headshot = false, Vector3 hitPoint = default(Vector3), Vector3 direction = default(Vector3))
        {
            this.amount = amount;
            this.cause = cause;
            this.attackerId = attackerId;
            this.attackerName = attackerName;
            this.headshot = headshot;
            this.hitPoint = hitPoint;
            this.direction = direction;
        }
    }

    public interface IDamageable
    {
        bool IsAlive { get; }
        float CurrentHealth { get; }
        Vector3 WorldPosition { get; }
        string EntityId { get; }
        void ApplyDamage(DamageInfo info);
    }

    /// <summary>Health, helmet and vest durability with damage mitigation for every combatant.</summary>
    public class HealthComponent : MonoBehaviour, IDamageable
    {
        public event Action<DamageInfo, float> OnDamaged;
        public event Action<DamageInfo> OnDeath;

        [SerializeField] private float maxHealth = GameConstants.MaxHealth;
        private float _health;
        public ArmorLevel Vest { get; private set; }
        public ArmorLevel Helmet { get; private set; }
        private float _vestDurability;
        private float _helmetDurability;
        private string _entityId;
        private string _displayName;
        private bool _alive = true;

        public bool IsAlive { get { return _alive; } }
        public float CurrentHealth { get { return _health; } }
        public float MaxHealth { get { return maxHealth; } }
        public Vector3 WorldPosition { get { return transform.position; } }
        public string EntityId { get { return _entityId; } set { _entityId = value; } }
        public string DisplayName { get { return _displayName; } set { _displayName = value; } }
        public float VestDurability { get { return _vestDurability; } }
        public float HelmetDurability { get { return _helmetDurability; } }

        private void Awake()
        {
            _health = maxHealth;
        }

        public void Initialize(string entityId, string displayName)
        {
            _entityId = entityId;
            _displayName = displayName;
            _health = maxHealth;
            _alive = true;
            Vest = ArmorLevel.None;
            Helmet = ArmorLevel.None;
            _vestDurability = 0f;
            _helmetDurability = 0f;
        }

        public void EquipVest(ArmorLevel level)
        {
            Vest = level;
            _vestDurability = (int)level * 75f;
        }

        public void EquipHelmet(ArmorLevel level)
        {
            Helmet = level;
            _helmetDurability = (int)level * 60f;
        }

        public void Heal(float amount)
        {
            if (!_alive) return;
            _health = Mathf.Min(maxHealth, _health + amount);
        }

        public void RestoreFull()
        {
            _health = maxHealth;
            _alive = true;
        }

        public void ApplyDamage(DamageInfo info)
        {
            if (!_alive || info == null || info.amount <= 0f) return;

            float amount = info.amount;
            bool armorRelevant = info.cause == DamageCause.Weapon || info.cause == DamageCause.Grenade || info.cause == DamageCause.Vehicle;

            if (armorRelevant && info.headshot && Helmet != ArmorLevel.None && _helmetDurability > 0f)
            {
                float absorb = (int)Helmet * 0.14f + 0.14f; // 28% / 42% / 56%
                float blocked = amount * absorb;
                amount -= blocked;
                _helmetDurability -= blocked * 1.6f;
                if (_helmetDurability <= 0f) { Helmet = ArmorLevel.None; _helmetDurability = 0f; }
            }
            else if (armorRelevant && !info.headshot && Vest != ArmorLevel.None && _vestDurability > 0f)
            {
                float absorb = (int)Vest * 0.14f + 0.10f; // 24% / 38% / 52%
                float blocked = amount * absorb;
                amount -= blocked;
                _vestDurability -= blocked * 1.4f;
                if (_vestDurability <= 0f) { Vest = ArmorLevel.None; _vestDurability = 0f; }
            }

            _health -= amount;
            if (OnDamaged != null) OnDamaged(info, amount);

            if (_health <= 0f)
            {
                _health = 0f;
                _alive = false;
                if (OnDeath != null) OnDeath(info);
            }
        }
    }
}
