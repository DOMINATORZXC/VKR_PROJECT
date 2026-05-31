using System;

namespace Shared.Contracts
{
    /// <summary>Помеченный вывод в консоль для демонстрации компонентов в ВКР (скриншоты).</summary>
    public static class ComponentDemoLog
    {
        public static void Banner(string number, string title, string subtitle = null)
        {
            Console.WriteLine();
            Console.WriteLine("================================================================");
            Console.WriteLine("  КОМПОНЕНТ " + number + ". " + title);
            if (!string.IsNullOrWhiteSpace(subtitle))
            {
                Console.WriteLine("  " + subtitle);
            }
            Console.WriteLine("================================================================");
        }

        public static void Step(string number, string message)
        {
            Console.WriteLine("[К" + number + "] " + message);
        }

        public static void Data(string number, string label, string value)
        {
            Console.WriteLine("[К" + number + "]   " + label + ": " + (value ?? "(пусто)"));
        }
    }
}
