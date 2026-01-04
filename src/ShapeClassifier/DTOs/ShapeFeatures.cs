/*
 * ShapeFeatures.cs
 * 
 * Açıklama: Görüntüden çıkarılan özellikleri temsil eden DTO sınıfı.
 * Bu özellikler ML modeli tarafından sınıflandırma için kullanılır.
 * 
 * Özellikler:
 * - Geometrik: Alan, Çevre, Compactness
 * - Hu Momentleri: 7 adet moment (şekil tanımlayıcı)
 * - Radyal Histogram: Merkez-kenar mesafe dağılımı
 * - Kenar piksel oranı
 * 
 * Yazar: NTP Ödev 7
 * Tarih: 2024
 */

using System.Globalization;
using Microsoft.ML.Data;

namespace ShapeClassifier.DTOs;

/// <summary>
/// Görüntüden çıkarılan özellik vektörü - ML.NET için eğitim/tahmin veri modeli
/// </summary>
public class ShapeFeatures
{
    /// <summary>Görüntü dosya adı (referans için)</summary>
    [LoadColumn(0)]
    public string FileName { get; set; } = string.Empty;
    
    /// <summary>Şekil sınıfı etiketi (Circle, Triangle, Square)</summary>
    [LoadColumn(1)]
    public string Label { get; set; } = string.Empty;
    
    /// <summary>Şeklin alanı (piksel kare)</summary>
    [LoadColumn(2)]
    public float Area { get; set; }
    
    /// <summary>Şeklin çevresi (piksel)</summary>
    [LoadColumn(3)]
    public float Perimeter { get; set; }
    
    /// <summary>Compactness = 4πA/P² (daire için 1'e yakın)</summary>
    [LoadColumn(4)]
    public float Compactness { get; set; }
    
    /// <summary>Kenar piksellerin toplam piksele oranı</summary>
    [LoadColumn(5)]
    public float EdgeRatio { get; set; }
    
    // Hu Momentleri (7 adet) - şekil tanımlayıcıları, dönme/ölçek bağımsız
    [LoadColumn(6)]
    public float Hu1 { get; set; }
    
    [LoadColumn(7)]
    public float Hu2 { get; set; }
    
    [LoadColumn(8)]
    public float Hu3 { get; set; }
    
    [LoadColumn(9)]
    public float Hu4 { get; set; }
    
    [LoadColumn(10)]
    public float Hu5 { get; set; }
    
    [LoadColumn(11)]
    public float Hu6 { get; set; }
    
    [LoadColumn(12)]
    public float Hu7 { get; set; }
    
    // Radyal Histogram (16 bin) - merkez-kenar mesafe dağılımı
    [LoadColumn(13)]
    public float RadialBin0 { get; set; }
    [LoadColumn(14)]
    public float RadialBin1 { get; set; }
    [LoadColumn(15)]
    public float RadialBin2 { get; set; }
    [LoadColumn(16)]
    public float RadialBin3 { get; set; }
    [LoadColumn(17)]
    public float RadialBin4 { get; set; }
    [LoadColumn(18)]
    public float RadialBin5 { get; set; }
    [LoadColumn(19)]
    public float RadialBin6 { get; set; }
    [LoadColumn(20)]
    public float RadialBin7 { get; set; }
    [LoadColumn(21)]
    public float RadialBin8 { get; set; }
    [LoadColumn(22)]
    public float RadialBin9 { get; set; }
    [LoadColumn(23)]
    public float RadialBin10 { get; set; }
    [LoadColumn(24)]
    public float RadialBin11 { get; set; }
    [LoadColumn(25)]
    public float RadialBin12 { get; set; }
    [LoadColumn(26)]
    public float RadialBin13 { get; set; }
    [LoadColumn(27)]
    public float RadialBin14 { get; set; }
    [LoadColumn(28)]
    public float RadialBin15 { get; set; }
    
    /// <summary>
    /// Radyal histogram değerlerini dizi olarak döndürür
    /// </summary>
    public float[] GetRadialHistogram()
    {
        return new float[]
        {
            RadialBin0, RadialBin1, RadialBin2, RadialBin3,
            RadialBin4, RadialBin5, RadialBin6, RadialBin7,
            RadialBin8, RadialBin9, RadialBin10, RadialBin11,
            RadialBin12, RadialBin13, RadialBin14, RadialBin15
        };
    }
    
    /// <summary>
    /// Radyal histogram değerlerini diziden atar
    /// </summary>
    public void SetRadialHistogram(float[] histogram)
    {
        if (histogram.Length >= 16)
        {
            RadialBin0 = histogram[0];
            RadialBin1 = histogram[1];
            RadialBin2 = histogram[2];
            RadialBin3 = histogram[3];
            RadialBin4 = histogram[4];
            RadialBin5 = histogram[5];
            RadialBin6 = histogram[6];
            RadialBin7 = histogram[7];
            RadialBin8 = histogram[8];
            RadialBin9 = histogram[9];
            RadialBin10 = histogram[10];
            RadialBin11 = histogram[11];
            RadialBin12 = histogram[12];
            RadialBin13 = histogram[13];
            RadialBin14 = histogram[14];
            RadialBin15 = histogram[15];
        }
    }
    
    /// <summary>
    /// Hu momentlerini dizi olarak döndürür
    /// </summary>
    public float[] GetHuMoments()
    {
        return new float[] { Hu1, Hu2, Hu3, Hu4, Hu5, Hu6, Hu7 };
    }
    
    /// <summary>
    /// Hu momentlerini diziden atar
    /// </summary>
    public void SetHuMoments(double[] moments)
    {
        if (moments.Length >= 7)
        {
            // Hu momentlerini log transform ile normalize et (daha iyi özellik dağılımı için)
            Hu1 = NormalizeHuMoment(moments[0]);
            Hu2 = NormalizeHuMoment(moments[1]);
            Hu3 = NormalizeHuMoment(moments[2]);
            Hu4 = NormalizeHuMoment(moments[3]);
            Hu5 = NormalizeHuMoment(moments[4]);
            Hu6 = NormalizeHuMoment(moments[5]);
            Hu7 = NormalizeHuMoment(moments[6]);
        }
    }
    
    /// <summary>
    /// Hu momentini normalize eder (-sign(h) * log10(|h|))
    /// </summary>
    private static float NormalizeHuMoment(double h)
    {
        if (Math.Abs(h) < 1e-10)
            return 0f;
        
        return (float)(-Math.Sign(h) * Math.Log10(Math.Abs(h)));
    }
    
    /// <summary>
    /// CSV satırı olarak formatlar (InvariantCulture ile)
    /// </summary>
    public string ToCsvLine()
    {
        var culture = CultureInfo.InvariantCulture;
        var values = new List<string>
        {
            FileName,
            Label,
            Area.ToString("F4", culture),
            Perimeter.ToString("F4", culture),
            Compactness.ToString("F4", culture),
            EdgeRatio.ToString("F4", culture),
            Hu1.ToString("F6", culture),
            Hu2.ToString("F6", culture),
            Hu3.ToString("F6", culture),
            Hu4.ToString("F6", culture),
            Hu5.ToString("F6", culture),
            Hu6.ToString("F6", culture),
            Hu7.ToString("F6", culture)
        };
        
        // Radyal histogram ekle
        var radial = GetRadialHistogram();
        foreach (var bin in radial)
        {
            values.Add(bin.ToString("F6", culture));
        }
        
        return string.Join(",", values);
    }
    
    /// <summary>
    /// CSV başlık satırını döndürür
    /// </summary>
    public static string GetCsvHeader()
    {
        var headers = new List<string>
        {
            "FileName", "Label", "Area", "Perimeter", "Compactness", "EdgeRatio",
            "Hu1", "Hu2", "Hu3", "Hu4", "Hu5", "Hu6", "Hu7"
        };
        
        // Radyal histogram başlıkları
        for (int i = 0; i < 16; i++)
        {
            headers.Add($"RadialBin{i}");
        }
        
        return string.Join(",", headers);
    }
    
    /// <summary>
    /// Toplam özellik sayısını döndürür (Label hariç)
    /// </summary>
    public static int GetFeatureCount() => 22; // 4 geometrik + 7 Hu + 16 radyal - 5 + 7 + 16 = 28 - FileName ve Label hariç = 22
}
