using System;

namespace WeaponSystemModule
{
    public class WeaponSystem
    {
        private readonly float reloadTime;
        private readonly int baseDamage;
        private float lastShotTime;

        public int TargetHealth { get; private set; }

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
            TargetHealth = targetHealth;
            lastShotTime = -reloadTime; // Первый выстрел разрешён с нулевой секунды.
        }

        public string TryShoot(float currentTime, bool isHit, bool isAlly = false)
        {
            if (float.IsNaN(currentTime) || float.IsInfinity(currentTime) || currentTime < 0)
                return "Ошибка: введите неотрицательное время в секундах.";
            if (currentTime < lastShotTime)
                return "Ошибка: время раньше предыдущего выстрела.";
            if (isAlly && !isHit)
                return "Ошибка: промах и попадание в союзника несовместимы.";
            if (TargetHealth == 0)
                return "Цель уже разрушена.";
            if (currentTime < lastShotTime + reloadTime)
                return "Орудие перезаряжается!";

            // После любого состоявшегося выстрела начинается перезарядка.
            lastShotTime = currentTime;
            if (!isHit)
                return "Промах! Урон не нанесён.";
            if (isAlly)
                return "Это союзник! Урон не нанесён.";

            int damage = Math.Min(baseDamage, TargetHealth);
            TargetHealth -= damage;
            if (TargetHealth == 0)
                return $"Попадание! Урон: {damage}. Цель разрушена.";

            return $"Попадание! Урон: {damage}. Прочность цели: {TargetHealth}.";
        }
    }
}
