using System;
using System.Globalization;
using System.Text;

namespace WeaponSystemModule
{
    class Training
    {
        static void Main() => Run();

        public static void Run()
        {
            Console.OutputEncoding = Encoding.UTF8;
            WeaponSystem gun = new WeaponSystem(reloadTime: 2.0f, baseDamage: 50);

            Console.WriteLine("Прочность цели: 100. Урон: 50. Перезарядка: 2 с.");
            Console.WriteLine("Введите время в секундах и код через пробел, например 0 1.");
            Console.WriteLine("0 - промах, 1 - цель, 2 - союзник. Для выхода нажмите Enter.");

            while (gun.TargetHealth > 0)
            {
                Console.Write("> ");
                var line = Console.ReadLine();
                if (string.IsNullOrWhiteSpace(line))
                    break;

                string[] parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length != 2 ||
                    !float.TryParse(parts[0].Replace(',', '.'), NumberStyles.Float,
                                    CultureInfo.InvariantCulture, out float time) ||
                    !int.TryParse(parts[1], out int code) || code < 0 || code > 2)
                {
                    Console.WriteLine("Ошибка: нужны время и код 0, 1 или 2.");
                    continue;
                }

                bool isHit = code != 0;
                bool isAlly = code == 2;
                Console.WriteLine(gun.TryShoot(time, isHit, isAlly));
            }
        }
    }
}
