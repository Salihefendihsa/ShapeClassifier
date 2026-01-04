/*
 * DatasetGeneratorService.cs
 * 
 * Açıklama: Sentetik görüntü veri seti üretim servisi.
 * Daire, üçgen ve kare şekillerini rastgele döndürme, gürültü ve blur ile üretir.
 * 
 * Üretilen Şekiller:
 * - Circle: Rastgele yarıçaplı daireler
 * - Triangle: Rastgele döndürülmüş eşkenar üçgenler
 * - Square: Rastgele döndürülmüş kareler
 * 
 * Her şekle uygulanan efektler:
 * - Rastgele döndürme (0-360 derece)
 * - Gaussian gürültü
 * - Motion blur (opsiyonel)
 * 
 * Yazar: NTP Ödev 7
 * Tarih: 2024
 */

using OpenCvSharp;
using ShapeClassifier.DTOs;
using ShapeClassifier.Utils;

namespace ShapeClassifier.Services;

/// <summary>
/// Sentetik şekil görüntüleri üretim servisi
/// </summary>
public class DatasetGeneratorService
{
    private readonly AppSettings _settings;
    private readonly Random _random;
    private readonly string _basePath;
    
    public DatasetGeneratorService(AppSettings settings, string basePath)
    {
        _settings = settings;
        _basePath = basePath;
        _random = new Random(42); // Tekrarlanabilirlik için sabit seed
    }
    
    /// <summary>
    /// Tüm sınıflar için dataset üretir
    /// </summary>
    /// <returns>Üretilen toplam görüntü sayısı</returns>
    public int GenerateDataset()
    {
        try
        {
            Logger.Info("Dataset üretimi başlıyor...");
            
            // Çıktı klasörünü oluştur
            var outputPath = _settings.Paths.GetImagesPath(_basePath);
            Directory.CreateDirectory(outputPath);
            
            int totalGenerated = 0;
            
            // Her sınıf için görüntüler üret
            foreach (var shapeClass in ShapeLabels.All)
            {
                Logger.Info($"Sınıf: {shapeClass}, {_settings.ImageProcessing.SamplesPerClass} görüntü üretiliyor...");
                
                for (int i = 1; i <= _settings.ImageProcessing.SamplesPerClass; i++)
                {
                    var image = GenerateShapeImage(shapeClass);
                    var fileName = $"{shapeClass}_{i:D3}.png";
                    var filePath = Path.Combine(outputPath, fileName);
                    
                    Cv2.ImWrite(filePath, image);
                    image.Dispose();
                    
                    totalGenerated++;
                    Logger.Debug($"  Üretildi: {fileName}");
                }
                
                Logger.Success($"  {shapeClass} sınıfı tamamlandı.");
            }
            
            Logger.Success($"Toplam {totalGenerated} görüntü üretildi: {outputPath}");
            return totalGenerated;
        }
        catch (Exception ex)
        {
            Logger.Error("Dataset üretim hatası", ex);
            throw;
        }
    }
    
    /// <summary>
    /// Tek bir şekil görüntüsü üretir
    /// </summary>
    private Mat GenerateShapeImage(string shapeClass)
    {
        int size = _settings.ImageProcessing.ImageSize;
        
        // Siyah arka plan oluştur
        var image = new Mat(size, size, MatType.CV_8UC1, Scalar.Black);
        
        // Şekil parametreleri
        int center = size / 2;
        int shapeSize = _random.Next(size / 4, size / 3); // Şekil boyutu
        double rotation = _random.NextDouble() * 360; // Döndürme açısı
        
        // Şekli çiz (beyaz)
        switch (shapeClass.ToLower())
        {
            case "circle":
                DrawCircle(image, center, shapeSize);
                break;
            case "triangle":
                DrawTriangle(image, center, shapeSize, rotation);
                break;
            case "square":
                DrawSquare(image, center, shapeSize, rotation);
                break;
        }
        
        // Efektler uygula
        ApplyEffects(image);
        
        return image;
    }
    
    /// <summary>
    /// Daire çizer
    /// </summary>
    private void DrawCircle(Mat image, int center, int radius)
    {
        // Yarıçapa biraz rastgelelik ekle
        int actualRadius = radius + _random.Next(-10, 10);
        actualRadius = Math.Max(20, actualRadius);
        
        // Merkeze biraz rastgelelik ekle
        int offsetX = _random.Next(-20, 20);
        int offsetY = _random.Next(-20, 20);
        
        Cv2.Circle(image, center + offsetX, center + offsetY, actualRadius, Scalar.White, -1);
    }
    
    /// <summary>
    /// Üçgen çizer (döndürülmüş)
    /// </summary>
    private void DrawTriangle(Mat image, int center, int size, double rotation)
    {
        // Merkeze biraz rastgelelik ekle
        int offsetX = _random.Next(-15, 15);
        int offsetY = _random.Next(-15, 15);
        int cx = center + offsetX;
        int cy = center + offsetY;
        
        // Eşkenar üçgen köşeleri (merkez etrafında)
        double angleRad = rotation * Math.PI / 180;
        var points = new Point[3];
        
        for (int i = 0; i < 3; i++)
        {
            double angle = angleRad + (i * 2 * Math.PI / 3) - Math.PI / 2;
            int x = (int)(cx + size * Math.Cos(angle));
            int y = (int)(cy + size * Math.Sin(angle));
            points[i] = new Point(x, y);
        }
        
        Cv2.FillPoly(image, new[] { points }, Scalar.White);
    }
    
    /// <summary>
    /// Kare çizer (döndürülmüş)
    /// </summary>
    private void DrawSquare(Mat image, int center, int size, double rotation)
    {
        // Merkeze biraz rastgelelik ekle
        int offsetX = _random.Next(-15, 15);
        int offsetY = _random.Next(-15, 15);
        int cx = center + offsetX;
        int cy = center + offsetY;
        
        // Kare köşeleri (merkez etrafında, döndürülmüş)
        double angleRad = rotation * Math.PI / 180;
        var points = new Point[4];
        
        double halfDiag = size * Math.Sqrt(2) / 2;
        for (int i = 0; i < 4; i++)
        {
            double angle = angleRad + (i * Math.PI / 2) + Math.PI / 4;
            int x = (int)(cx + halfDiag * Math.Cos(angle));
            int y = (int)(cy + halfDiag * Math.Sin(angle));
            points[i] = new Point(x, y);
        }
        
        Cv2.FillPoly(image, new[] { points }, Scalar.White);
    }
    
    /// <summary>
    /// Görüntüye gürültü ve blur efektleri uygular
    /// </summary>
    private void ApplyEffects(Mat image)
    {
        int noiseLevel = _settings.ImageProcessing.NoiseLevel;
        
        // Gaussian gürültü ekle
        if (noiseLevel > 0)
        {
            var noise = new Mat(image.Size(), MatType.CV_8UC1);
            Cv2.Randn(noise, Scalar.All(0), Scalar.All(noiseLevel));
            Cv2.Add(image, noise, image);
            noise.Dispose();
        }
        
        // Hafif Gaussian blur (bazı görüntülere)
        if (_random.NextDouble() < 0.3) // %30 olasılıkla
        {
            int kernelSize = _random.Next(1, 3) * 2 + 1; // 3 veya 5
            Cv2.GaussianBlur(image, image, new Size(kernelSize, kernelSize), 0);
        }
    }
    
    /// <summary>
    /// Mevcut dataset'i temizler
    /// </summary>
    public void ClearDataset()
    {
        var imagesPath = _settings.Paths.GetImagesPath(_basePath);
        var processedPath = _settings.Paths.GetProcessedPath(_basePath);
        var featuresPath = _settings.Paths.GetFeaturesPath(_basePath);
        
        if (Directory.Exists(imagesPath))
        {
            foreach (var file in Directory.GetFiles(imagesPath, "*.png"))
            {
                File.Delete(file);
            }
            Logger.Info($"Temizlendi: {imagesPath}");
        }
        
        if (Directory.Exists(processedPath))
        {
            foreach (var file in Directory.GetFiles(processedPath, "*.png"))
            {
                File.Delete(file);
            }
            Logger.Info($"Temizlendi: {processedPath}");
        }
        
        if (File.Exists(featuresPath))
        {
            File.Delete(featuresPath);
            Logger.Info($"Silindi: {featuresPath}");
        }
    }
    
    /// <summary>
    /// Dataset istatistiklerini döndürür
    /// </summary>
    public Dictionary<string, int> GetDatasetStats()
    {
        var stats = new Dictionary<string, int>();
        var imagesPath = _settings.Paths.GetImagesPath(_basePath);
        
        if (!Directory.Exists(imagesPath))
            return stats;
        
        foreach (var shapeClass in ShapeLabels.All)
        {
            var count = Directory.GetFiles(imagesPath, $"{shapeClass}_*.png").Length;
            stats[shapeClass] = count;
        }
        
        return stats;
    }
}
