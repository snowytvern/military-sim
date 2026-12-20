using System;

namespace WeaponSystemModule
{
    public class Target
    {
        public int Health { get; private set; }

        public Target(int health = 100)
        {
            if (health <= 0) throw new ArgumentOutOfRangeException(nameof(health));
            Health = health;
        }

        internal int Hit(int damage)
        {
            int applied = Math.Min(Health, damage);
            Health -= applied;
            return applied;
        }
    }

    public class WeaponSystem
    {
        private readonly float reloadTime;
        private readonly int baseDamage;
        private float lastShotTime;

        private readonly Target trainingTarget;
        public int TargetHealth => trainingTarget.Health;

        public WeaponSystem(float reloadTime, int baseDamage, int targetHealth = 100)
        {
            if (float.IsNaN(reloadTime) || float.IsInfinity(reloadTime) || reloadTime <= 0)
                throw new ArgumentOutOfRangeException(nameof(reloadTime));
            if (baseDamage <= 0)
                throw new ArgumentOutOfRangeException(nameof(baseDamage));
            if (targetHealth <= 0)
                throw new ArgumentOutOfRangeException(nameof(targetHealth));

            this.reloadTime = reloadTime;
            this.baseDamage = baseDamage;
            trainingTarget = new Target(targetHealth);
            lastShotTime = -reloadTime; // Первый выстрел разрешён с нулевой секунды.
        }

        public string TryShoot(float currentTime, bool isHit, bool isAlly = false)
        {
            return ShootAt(currentTime, trainingTarget, isHit, isAlly);
        }

        public string ShootAt(float currentTime, Target target, bool isHit = true, bool isAlly = false)
        {
            if (float.IsNaN(currentTime) || float.IsInfinity(currentTime) || currentTime < 0)
                return "Ошибка: введите неотрицательное время в секундах.";
            if (currentTime < lastShotTime)
                return "Ошибка: время раньше предыдущего выстрела.";
            if (isAlly && !isHit)
                return "Ошибка: промах и попадание в союзника несовместимы.";
            if (target.Health == 0)
                return "Цель уже разрушена.";
            if (currentTime < lastShotTime + reloadTime)
                return "Орудие перезаряжается!";

            // После любого состоявшегося выстрела начинается перезарядка.
            lastShotTime = currentTime;
            if (!isHit)
                return "Промах! Урон не нанесён.";
            if (isAlly)
                return "Это союзник! Урон не нанесён.";

            int damage = target.Hit(baseDamage);
            if (target.Health == 0)
                return $"Попадание! Урон: {damage}. Цель разрушена.";

            return $"Попадание! Урон: {damage}. Прочность цели: {target.Health}.";
        }
    }
}
