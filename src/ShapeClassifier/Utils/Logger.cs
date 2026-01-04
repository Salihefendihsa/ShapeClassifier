/*
 * Logger.cs
 * 
 * Açıklama: Konsol loglama yardımcı sınıfı.
 * Renkli ve formatlanmış log çıktıları sağlar.
 * 
 * Log Seviyeleri:
 * - INFO: Genel bilgi mesajları (mavi)
 * - SUCCESS: Başarılı işlemler (yeşil)
 * - WARNING: Uyarılar (sarı)
 * - ERROR: Hatalar (kırmızı)
 * - DEBUG: Hata ayıklama (gri)
 * 
 * Yazar: NTP Ödev 7
 * Tarih: 2024
 */

namespace ShapeClassifier.Utils;

/// <summary>
/// Konsol loglama yardımcı sınıfı
/// </summary>
public static class Logger
{
    private static readonly object _lock = new();
    private static bool _debugEnabled = false;
    
    /// <summary>
    /// Debug modunu etkinleştirir/devre dışı bırakır
    /// </summary>
    public static bool DebugEnabled
    {
        get => _debugEnabled;
        set => _debugEnabled = value;
    }
    
    /// <summary>
    /// Bilgi mesajı loglar (mavi)
    /// </summary>
    public static void Info(string message)
    {
        Log("INFO", message, ConsoleColor.Cyan);
    }
    
    /// <summary>
    /// Başarı mesajı loglar (yeşil)
    /// </summary>
    public static void Success(string message)
    {
        Log("SUCCESS", message, ConsoleColor.Green);
    }
    
    /// <summary>
    /// Uyarı mesajı loglar (sarı)
    /// </summary>
    public static void Warning(string message)
    {
        Log("WARNING", message, ConsoleColor.Yellow);
    }
    
    /// <summary>
    /// Hata mesajı loglar (kırmızı)
    /// </summary>
    public static void Error(string message)
    {
        Log("ERROR", message, ConsoleColor.Red);
    }
    
    /// <summary>
    /// Exception ile hata mesajı loglar
    /// </summary>
    public static void Error(string message, Exception ex)
    {
        Log("ERROR", $"{message}: {ex.Message}", ConsoleColor.Red);
        if (_debugEnabled)
        {
            Log("DEBUG", ex.StackTrace ?? "No stack trace", ConsoleColor.DarkGray);
        }
    }
    
    /// <summary>
    /// Debug mesajı loglar (gri) - sadece debug modu açıksa
    /// </summary>
    public static void Debug(string message)
    {
        if (_debugEnabled)
        {
            Log("DEBUG", message, ConsoleColor.DarkGray);
        }
    }
    
    /// <summary>
    /// İlerleme mesajı loglar (magenta)
    /// </summary>
    public static void Progress(string message)
    {
        Log("PROGRESS", message, ConsoleColor.Magenta);
    }
    
    /// <summary>
    /// Boş satır yazdırır
    /// </summary>
    public static void NewLine()
    {
        Console.WriteLine();
    }
    
    /// <summary>
    /// Ayırıcı çizgi yazdırır
    /// </summary>
    public static void Separator(char character = '─', int length = 60)
    {
        Console.WriteLine(new string(character, length));
    }
    
    /// <summary>
    /// Başlık yazdırır (çerçeveli)
    /// </summary>
    public static void Header(string title)
    {
        lock (_lock)
        {
            Console.ForegroundColor = ConsoleColor.White;
            var line = new string('═', title.Length + 4);
            Console.WriteLine($"╔{line}╗");
            Console.WriteLine($"║  {title}  ║");
            Console.WriteLine($"╚{line}╝");
            Console.ResetColor();
        }
    }
    
    /// <summary>
    /// Tablo satırı yazdırır
    /// </summary>
    public static void TableRow(string label, string value, int labelWidth = 20)
    {
        lock (_lock)
        {
            Console.ForegroundColor = ConsoleColor.Gray;
            Console.Write($"  {label.PadRight(labelWidth)}: ");
            Console.ForegroundColor = ConsoleColor.White;
            Console.WriteLine(value);
            Console.ResetColor();
        }
    }
    
    /// <summary>
    /// Metrik değeri yazdırır (özel format)
    /// </summary>
    public static void Metric(string name, double value, string format = "F4")
    {
        lock (_lock)
        {
            Console.ForegroundColor = ConsoleColor.Gray;
            Console.Write($"  {name.PadRight(18)}: ");
            
            // Değere göre renk
            if (value >= 0.9)
                Console.ForegroundColor = ConsoleColor.Green;
            else if (value >= 0.7)
                Console.ForegroundColor = ConsoleColor.Yellow;
            else
                Console.ForegroundColor = ConsoleColor.Red;
            
            Console.WriteLine(value.ToString(format));
            Console.ResetColor();
        }
    }
    
    /// <summary>
    /// Menü öğesi yazdırır
    /// </summary>
    public static void MenuItem(string key, string description)
    {
        lock (_lock)
        {
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.Write($"  [{key}] ");
            Console.ForegroundColor = ConsoleColor.White;
            Console.WriteLine(description);
            Console.ResetColor();
        }
    }
    
    /// <summary>
    /// Ana log metodu
    /// </summary>
    private static void Log(string level, string message, ConsoleColor color)
    {
        lock (_lock)
        {
            var timestamp = DateTime.Now.ToString("HH:mm:ss");
            
            Console.ForegroundColor = ConsoleColor.DarkGray;
            Console.Write($"[{timestamp}] ");
            
            Console.ForegroundColor = color;
            Console.Write($"[{level}] ");
            
            Console.ForegroundColor = ConsoleColor.White;
            Console.WriteLine(message);
            
            Console.ResetColor();
        }
    }
    
    /// <summary>
    /// İlerleme çubuğu gösterir
    /// </summary>
    public static void ProgressBar(int current, int total, string prefix = "")
    {
        lock (_lock)
        {
            int barWidth = 40;
            double progress = (double)current / total;
            int filled = (int)(progress * barWidth);
            
            Console.CursorLeft = 0;
            Console.ForegroundColor = ConsoleColor.Cyan;
            Console.Write($"{prefix} [");
            
            Console.ForegroundColor = ConsoleColor.Green;
            Console.Write(new string('█', filled));
            
            Console.ForegroundColor = ConsoleColor.DarkGray;
            Console.Write(new string('░', barWidth - filled));
            
            Console.ForegroundColor = ConsoleColor.Cyan;
            Console.Write($"] {progress:P0} ({current}/{total})");
            
            Console.ResetColor();
            
            if (current == total)
                Console.WriteLine();
        }
    }
}
