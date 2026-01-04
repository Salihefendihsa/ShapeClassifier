/*
 * ShapePrediction.cs
 * 
 * Açıklama: ML.NET model tahmin sonucunu temsil eden DTO sınıfı.
 * Model bir görüntü için tahmin yaptığında bu sınıf ile sonuç döner.
 * 
 * Yazar: NTP Ödev 7
 * Tarih: 2024
 */

using Microsoft.ML.Data;

namespace ShapeClassifier.DTOs;

/// <summary>
/// ML.NET model tahmin sonucu
/// </summary>
public class ShapePrediction
{
    /// <summary>Tahmin edilen sınıf etiketi (Circle, Triangle, Square)</summary>
    [ColumnName("PredictedLabel")]
    public string PredictedLabel { get; set; } = string.Empty;
    
    /// <summary>Her sınıf için olasılık skorları</summary>
    [ColumnName("Score")]
    public float[]? Score { get; set; }
    
    /// <summary>
    /// En yüksek güven skorunu döndürür
    /// </summary>
    public float GetConfidence()
    {
        if (Score == null || Score.Length == 0)
            return 0f;
        
        return Score.Max();
    }
    
    /// <summary>
    /// Tüm sınıflar için skorları sözlük olarak döndürür
    /// </summary>
    public Dictionary<string, float> GetScoresByClass(string[] classLabels)
    {
        var result = new Dictionary<string, float>();
        
        if (Score == null)
            return result;
        
        for (int i = 0; i < Math.Min(Score.Length, classLabels.Length); i++)
        {
            result[classLabels[i]] = Score[i];
        }
        
        return result;
    }
    
    /// <summary>
    /// Sonucu formatlı string olarak döndürür
    /// </summary>
    public override string ToString()
    {
        return $"Tahmin: {PredictedLabel}, Güven: {GetConfidence():P2}";
    }
}

/// <summary>
/// Sınıf etiketleri enum
/// </summary>
public static class ShapeLabels
{
    public const string Circle = "Circle";
    public const string Triangle = "Triangle";
    public const string Square = "Square";
    
    public static readonly string[] All = { Circle, Triangle, Square };
    
    /// <summary>
    /// Etiketin geçerli olup olmadığını kontrol eder
    /// </summary>
    public static bool IsValid(string label)
    {
        return All.Contains(label, StringComparer.OrdinalIgnoreCase);
    }
    
    /// <summary>
    /// Türkçe etiket döndürür
    /// </summary>
    public static string ToTurkish(string label)
    {
        return label.ToLower() switch
        {
            "circle" => "Daire",
            "triangle" => "Üçgen",
            "square" => "Kare",
            _ => label
        };
    }
}
