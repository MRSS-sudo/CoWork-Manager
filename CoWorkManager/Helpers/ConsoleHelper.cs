namespace CoWorkManager.Helpers;

public static class ConsoleHelper
{
    public static void PrintHeader(string title)
    {
        Console.WriteLine();
        Console.WriteLine(new string('=', 66));
        Console.WriteLine($"  {title}");
        Console.WriteLine(new string('=', 66));
    }

    public static string ReadNonEmptyString(string prompt, int maxLength = 200)
    {
        while (true)
        {
            Console.Write(prompt);
            var input = Console.ReadLine();
            if (string.IsNullOrWhiteSpace(input))
            {
                Console.WriteLine("  ! Поле не может быть пустым.");
                continue;
            }
            var trimmed = input.Trim();
            if (trimmed.Length > maxLength)
            {
                Console.WriteLine($"  ! Максимум {maxLength} символов (введено {trimmed.Length}).");
                continue;
            }
            return trimmed;
        }
    }

    public static int ReadInt(string prompt, int min, int max)
    {
        while (true)
        {
            Console.Write(prompt);
            var input = Console.ReadLine();
            if (!int.TryParse(input, out var value))
            {
                Console.WriteLine("  ! Введите целое число.");
                continue;
            }
            if (value < min || value > max)
            {
                Console.WriteLine($"  ! Допустимый диапазон: {min}..{max}.");
                continue;
            }
            return value;
        }
    }

    public static bool ReadConfirmation(string prompt)
    {
        while (true)
        {
            Console.Write(prompt + " (y/n): ");
            var input = Console.ReadLine()?.Trim().ToLowerInvariant();
            if (input is "y" or "yes" or "д" or "да") return true;
            if (input is "n" or "no" or "н" or "нет") return false;
            Console.WriteLine("  ! Ответьте 'y' или 'n'.");
        }
    }
}
