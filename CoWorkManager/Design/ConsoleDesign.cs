using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;

namespace CoWorkManager.Design;

/// Исключение для отмены действия по вводу "0" в промпте.
public class CancelledException : Exception { }

public static class ConsoleDesign
{
    public static bool _noColor;
    private static readonly Regex AnsiRegex =
        new(@"\x1b\[[0-9;]*m", RegexOptions.Compiled);

    // ---------- Роли цвета ----------
    public static string Reset   => _noColor ? "" : "\x1b[0m";
    public static string Bold    => _noColor ? "" : "\x1b[1m";
    public static string Muted   => _noColor ? "" : "\x1b[90m";
    public static string Success => _noColor ? "" : "\x1b[92m";
    public static string Danger  => _noColor ? "" : "\x1b[91m";
    public static string Warning => _noColor ? "" : "\x1b[93m";
    public static string Info    => _noColor ? "" : "\x1b[96m";
    public static string Accent1 => _noColor ? "" : "\x1b[94m";
    public static string Accent2 => _noColor ? "" : "\x1b[95m";

    // ---------- Windows VT ----------
    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern IntPtr GetStdHandle(int n);
    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GetConsoleMode(IntPtr h, out uint m);
    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool SetConsoleMode(IntPtr h, uint m);

    public static void Initialize()
    {
        _noColor = Environment.GetEnvironmentVariable("NO_COLOR") is not null;

        try { Console.OutputEncoding = Encoding.UTF8; } catch { }
        try { Console.InputEncoding  = Encoding.UTF8; } catch { }

        if (OperatingSystem.IsWindows())
        {
            var h = GetStdHandle(-11);
            if (GetConsoleMode(h, out var mode))
                SetConsoleMode(h, mode | 0x0004); // ENABLE_VIRTUAL_TERMINAL_PROCESSING
        }
    }

    // ---------- Строковые утилиты ----------
    public static int Vlen(string s) => AnsiRegex.Replace(s ?? "", "").Length;

    public static string Pad(string s, int width, char align)
    {
        s ??= "";
        int gap = Math.Max(0, width - Vlen(s));
        return align switch
        {
            '>' => new string(' ', gap) + s,
            '^' => new string(' ', gap / 2) + s + new string(' ', gap - gap / 2),
            _ => s + new string(' ', gap),
        };
    }

    public static string Color(string text, string role) =>
        _noColor ? text : role + text + Reset;

    public static string B(string text) =>
        _noColor ? text : Bold + text + Reset;

    // ---------- Логотип ----------
    private static readonly string[] Logo =
    {
    " ▄▄▄▄ ▄▄▄▄ █   █ ▄▄▄▄ ▄▄▄▄ █  █   █▄ ▄█ ▄▄▄▄ █  █ ▄▄▄▄ ▄▄▄▄ ▄▄▄▄ ▄▄▄▄",
    "█     █  █ █   █ █  █ █  █ █ █    █ █ █ █  █ ██ █ █  █ █    █    █  █",
    "█     █  █ █ █ █ █  █ ███  ██     █   █ █▀▀█ █ ██ █▀▀█ █ ▀█ █▀▀  ███ ",
    "█     █  █ █▄█▄█ █  █ █  █ █ █    █   █ █  █ █  █ █  █ █  █ █    █  █",
    " ▀▀▀▀ ▀▀▀▀  ▀ ▀  ▀▀▀▀ ▀  ▀ ▀  ▀   ▀   ▀ ▀  ▀ ▀  ▀ ▀  ▀ ▀▀▀▀ ▀▀▀▀ ▀  ▀",
    };
    private static readonly string[] LogoColors =
        { "\x1b[96m", "\x1b[96m", "\x1b[94m", "\x1b[94m", "\x1b[95m" };
    
    public static void PrintLogo()
    {
        for (int i = 0; i < Logo.Length; i++)
            Console.WriteLine(" " + (_noColor ? Logo[i] : LogoColors[i] + Bold + Logo[i] + Reset));
        Console.WriteLine(" " + Muted + "Система бронирования переговорных и рабочих мест" + Reset);
        Console.WriteLine(" " + Muted + new string('-', 48) + Reset);
    }

    // ---------- Сообщения ----------
    public static void SuccessMsg(string t) => Console.WriteLine($"  {Color("✔ ", Success)} {Color(t, Success)}");
    public static void ErrorMsg(string t) => Console.WriteLine($"  {Color("✘ ", Danger)} {Color(t, Danger)}");
    public static void WarningMsg(string t) => Console.WriteLine($"  {Color("⚠ ", Warning)} {Color(t, Warning)}");
    public static void InfoMsg(string t) => Console.WriteLine($"  {Color("ℹ ", Info)}  {Color(t, Info)}");

    // ---------- Меню ----------
    public static string ReadMenuChoice()
    {
        Console.Write($"  {Color("Ваш выбор", Info)}: ");
        return Console.ReadLine()?.Trim() ?? "";
    }

    public static void PrintMenuItems(params (string key, string label)[] items)
    {
        foreach (var (key, label) in items)
        {
            var c = key == "0" ? Danger : Info;
            Console.WriteLine($"  {Bold}{c}[{key}]{Reset}  {label}");
        }
        Console.WriteLine();
    }

    // ---------- Промпты ----------
    public static string Prompt(string question, string? defaultValue = null)
    {
        while (true)
        {
            Console.Write($"  {Color(question, Info)}");
            if (defaultValue is not null)
                Console.Write($" {Muted}[{defaultValue}]{Reset}");
            Console.Write($" {Muted}(0 — отмена){Reset}: ");

            var input = Console.ReadLine();
            if (input is null) throw new OperationCanceledException();

            var t = input.Trim();
            if (t == "0") throw new CancelledException();
            if (string.IsNullOrEmpty(t) && defaultValue is not null) return defaultValue;
            if (!string.IsNullOrEmpty(t)) return t;
        }
    }

    public static int PromptInt(string question, int min, int max, int? def = null)
    {
        while (true)
        {
            var raw = Prompt(question, def?.ToString());
            if (int.TryParse(raw, out var v) && v >= min && v <= max) return v;
            ErrorMsg($"Введите число от {min} до {max}.");
        }
    }

    public static string? PromptOptional(string question, string? defaultValue = null)
    {
        while (true)
        {
            Console.Write($"  {Color(question, Info)}");
            if (defaultValue is not null)
                Console.Write($" {Muted}[{defaultValue}]{Reset}");
            Console.Write($" {Muted}(0 - отмена){Reset}: ");

            var input = Console.ReadLine();
            if (input is null) throw new OperationCanceledException();

            var t = input.Trim();
            if (t == "0") throw new CancelledException();
            if (string.IsNullOrEmpty(t)) return defaultValue;
            return t;
        }
    }

    public static bool Confirm(string question = "Подтвердить?", bool defaultYes = true)
    {
        var def = defaultYes ? "д" : "н";
        while (true)
        {
            Console.Write($"  {Color(question, Info)} {Muted}(д/н) [{def}]{Reset}: ");
            var raw = Console.ReadLine();
            if (raw is null) throw new OperationCanceledException();
            var t = raw.Trim().ToLowerInvariant();
            if (t.Length == 0) return defaultYes;
            if (t is "д" or "да" or "y" or "yes") return true;
            if (t is "н" or "нет" or "n" or "no") return false;
            ErrorMsg("Ответьте «д» или «н».");
        }
    }

    public static void Pause()
    {
        Console.WriteLine();
        Console.Write("  " + Muted + "Нажмите Enter, чтобы продолжить…" + Reset);
        Console.ReadLine();
    }

    // ---------- Таблица ----------
    public static void PrintTable(string[] headers, string[][] rows, char[] aligns, string? title = null)
    {
        if (title is not null)
        {
            Console.WriteLine();
            Console.WriteLine("  " + B(title));
        }
        Console.WriteLine();

        if (rows.Length == 0)
        {
            WarningMsg("Нет данных для отображения.");
            return;
        }

        int n = headers.Length;
        var w = new int[n];
        for (int i = 0; i < n; i++)
        {
            w[i] = Vlen(headers[i]);
            foreach (var r in rows) w[i] = Math.Max(w[i], Vlen(r[i]));
        }

        var sb = new StringBuilder();

        // верх
        sb.Append("  ").Append(Muted).Append('┌');
        for (int i = 0; i < n; i++)
            sb.Append('─', w[i] + 2).Append(i < n - 1 ? '┬' : '┐');
        sb.Append(Reset); Console.WriteLine(sb.ToString());

        // заголовок
        sb.Clear().Append("  ").Append(Muted).Append('│').Append(Reset);
        for (int i = 0; i < n; i++)
            sb.Append(' ').Append(Bold).Append(Info)
              .Append(Pad(headers[i], w[i], '^')).Append(Reset)
              .Append(' ').Append(Muted).Append('│').Append(Reset);
        Console.WriteLine(sb.ToString());

        // разделитель
        sb.Clear().Append("  ").Append(Muted).Append('├');
        for (int i = 0; i < n; i++)
            sb.Append('─', w[i] + 2).Append(i < n - 1 ? '┼' : '┤');
        sb.Append(Reset); Console.WriteLine(sb.ToString());

        // строки
        foreach (var r in rows)
        {
            sb.Clear().Append("  ").Append(Muted).Append('│').Append(Reset);
            for (int i = 0; i < n; i++)
                sb.Append(' ').Append(Pad(r[i], w[i], aligns[i])).Append(' ')
                  .Append(Muted).Append('│').Append(Reset);
            Console.WriteLine(sb.ToString());
        }

        // низ
        sb.Clear().Append("  ").Append(Muted).Append('└');
        for (int i = 0; i < n; i++)
            sb.Append('─', w[i] + 2).Append(i < n - 1 ? '┴' : '┘');
        sb.Append(Reset); Console.WriteLine(sb.ToString());
    }

    // ---------- Полоса заполнения ----------
    public static string ProgressBar(double ratio)
    {
        ratio = Math.Clamp(ratio, 0, 1);
        int filled = (int)Math.Round(ratio * 24);
        int empty = 24 - filled;
        string color = ratio < 0.30 ? Danger : ratio < 0.60 ? Warning : Success;
        return Color(new string('█', filled), color)
            + Muted + new string('░', empty) + Reset;
    }
}