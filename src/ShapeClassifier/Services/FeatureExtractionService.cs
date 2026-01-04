/*
 * FeatureExtractionService.cs
 * 
 * Açıklama: Görüntülerden matematiksel özellik çıkarım servisi.
 * OpenCV ve MathNet.Numerics kullanarak şekil tanımlayıcı özellikler hesaplar.
 * 
 * Çıkarılan Özellikler:
 * 1. Geometrik: Alan, Çevre, Compactness (4πA/P²)
 * 2. Hu Momentleri: 7 adet şekil tanımlayıcı (dönme/ölçek bağımsız)
 * 3. Kenar piksel oranı
 * 4. Radyal Histogram: Merkez-kenar mesafe dağılımı (16 bin)
 * 
 * Yazar: NTP Ödev 7
 * Tarih: 2024
 */

using OpenCvSharp;
using MathNet.Numerics;
using MathNet.Numerics.Statistics;
using ShapeClassifier.DTOs;
using ShapeClassifier.Utils;

namespace ShapeClassifier.Services;

/// <summary>
/// Matematiksel özellik çıkarım servisi
/// </summary>
public class FeatureExtractionService
{
    private readonly AppSettings _settings;
    private readonly string _basePath;
    private readonly ImagePreprocessingService _preprocessor;
    
    public FeatureExtractionService(AppSettings settings, string basePath, 
        ImagePreprocessingService preprocessor)
    {
        _settings = settings;
        _basePath = basePath;
        _preprocessor = preprocessor;
    }
    
    /// <summary>
    /// Tüm işlenmiş görüntülerden özellik çıkarır ve CSV'ye yazar
    /// </summary>
    /// <returns>İşlenen görüntü sayısı</returns>
    public int ExtractAllFeatures()
    {
        try
        {
            Logger.Info("Özellik çıkarımı başlıyor...");
            
            var imagesPath = _settings.Paths.GetImagesPath(_basePath);
            var featuresPath = _settings.Paths.GetFeaturesPath(_basePath);
            
            if (!Directory.Exists(imagesPath))
            {
                Logger.Warning($"Görüntü klasörü bulunamadı: {imagesPath}");
                Logger.Warning("Önce dataset üretmelisiniz (Menü 1)");
                return 0;
            }
            
            // Klasörü oluştur (features.csv için)
            Directory.CreateDirectory(Path.GetDirectoryName(featuresPath)!);
            
            var features = new List<ShapeFeatures>();
            var files = Directory.GetFiles(imagesPath, "*.png");
            int processed = 0;
            
            foreach (var file in files)
            {
                var fileName = Path.GetFileName(file);
                
                // Sınıf etiketini dosya adından çıkar (örn: Circle_001.png -> Circle)
                var label = ExtractLabelFromFileName(fileName);
                
                if (string.IsNullOrEmpty(label))
                {
                    Logger.Warning($"Geçersiz dosya adı formatı: {fileName}");
                    continue;
                }
                
                var feature = ExtractFeatures(file, fileName, label);
                if (feature != null)
                {
                    features.Add(feature);
                    processed++;
                    Logger.Debug($"  {fileName}: Alan={feature.Area:F2}, " +
                        $"Çevre={feature.Perimeter:F2}, Compactness={feature.Compactness:F3}");
                }
            }
            
            // CSV'ye yaz
            WriteFeaturesToCsv(features, featuresPath);
            
            Logger.Success($"Özellikler CSV'ye yazıldı: {featuresPath}");
            Logger.Info($"Toplam {processed} görüntü işlendi, {ShapeFeatures.GetFeatureCount()} özellik çıkarıldı.");
            
            return processed;
        }
        catch (Exception ex)
        {
            Logger.Error("Özellik çıkarım hatası", ex);
            throw;
        }
    }
    
    /// <summary>
    /// Tek bir görüntüden özellik çıkarır
    /// </summary>
    public ShapeFeatures? ExtractFeatures(string imagePath, string fileName, string label)
    {
        try
        {
            using var original = Cv2.ImRead(imagePath, ImreadModes.Grayscale);
            if (original.Empty())
                return null;
            
            // Ön işleme uygula
            using var processed = _preprocessor.ProcessImageMat(original);
            
            return ExtractFeaturesFromMat(processed, fileName, label);
        }
        catch (Exception ex)
        {
            Logger.Error($"Özellik çıkarım hatası: {imagePath}", ex);
            return null;
        }
    }
    
    /// <summary>
    /// Mat nesnesinden özellik çıkarır (tahmin için kullanılır)
    /// </summary>
    public ShapeFeatures? ExtractFeaturesFromMat(Mat processedImage, string fileName = "", string label = "")
    {
        try
        {
            var feature = new ShapeFeatures
            {
                FileName = fileName,
                Label = label
            };
            
            // En büyük konturu bul
            var contour = _preprocessor.GetLargestContour(processedImage);
            if (contour == null || contour.Length < 3)
            {
                Logger.Warning($"Kontur bulunamadı: {fileName}");
                return null;
            }
            
            // 1. Geometrik özellikler
            ExtractGeometricFeatures(contour, processedImage, feature);
            
            // 2. Hu Momentleri
            ExtractHuMoments(processedImage, feature);
            
            // 3. Radyal Histogram
            ExtractRadialHistogram(processedImage, contour, feature);
            
            return feature;
        }
        catch (Exception ex)
        {
            Logger.Error($"Mat özellik çıkarım hatası: {fileName}", ex);
            return null;
        }
    }
    
    /// <summary>
    /// Geometrik özellikler: Alan, Çevre, Compactness, EdgeRatio
    /// </summary>
    private void ExtractGeometricFeatures(Point[] contour, Mat image, ShapeFeatures feature)
    {
        // Alan ve çevre (OpenCV)
        double area = Cv2.ContourArea(contour);
        double perimeter = Cv2.ArcLength(contour, true);
        
        feature.Area = (float)area;
        feature.Perimeter = (float)perimeter;
        
        // Compactness = 4πA / P² (daire için 1.0)
        // MathNet.Numerics sabitlerini kullan
        if (perimeter > 0)
        {
            double compactness = (4 * Constants.Pi * area) / (perimeter * perimeter);
            feature.Compactness = (float)compactness;
        }
        
        // Kenar piksel oranı
        int totalPixels = image.Rows * image.Cols;
        int whitePixels = Cv2.CountNonZero(image);
        feature.EdgeRatio = (float)whitePixels / totalPixels;
    }
    
    /// <summary>
    /// Hu Momentleri (7 adet, dönme/ölçek bağımsız)
    /// </summary>
    private void ExtractHuMoments(Mat image, ShapeFeatures feature)
    {
        // Moments hesapla
        var moments = Cv2.Moments(image, true);
        
        // Hu momentlerini hesapla - OpenCvSharp'ta Moments.HuMoments() dizisini döndürür
        var huMoments = moments.HuMoments();
        
        // Log transform ile normalize et ve ata
        feature.SetHuMoments(huMoments);
    }
    
    /// <summary>
    /// Radyal Histogram: Merkez-kenar mesafe dağılımı
    /// MathNet.Numerics kullanarak histogram hesaplama
    /// </summary>
    private void ExtractRadialHistogram(Mat image, Point[] contour, ShapeFeatures feature)
    {
        int bins = _settings.FeatureExtraction.RadialHistogramBins;
        var histogram = new float[bins];
        
        // Şeklin merkezini bul
        var moments = Cv2.Moments(contour);
        if (Math.Abs(moments.M00) < 1e-10)
        {
            feature.SetRadialHistogram(histogram);
            return;
        }
        
        double cx = moments.M10 / moments.M00;
        double cy = moments.M01 / moments.M00;
        
        // Maksimum mesafeyi bul
        double maxDist = 0;
        var distances = new List<double>();
        
        foreach (var point in contour)
        {
            double dist = Math.Sqrt(Math.Pow(point.X - cx, 2) + Math.Pow(point.Y - cy, 2));
            distances.Add(dist);
            if (dist > maxDist)
                maxDist = dist;
        }
        
        if (maxDist < 1e-10 || distances.Count == 0)
        {
            feature.SetRadialHistogram(histogram);
            return;
        }
        
        // MathNet.Numerics ile histogram hesapla
        // Her kontur noktasını uygun bin'e ata
        double binWidth = maxDist / bins;
        var binCounts = new int[bins];
        
        foreach (var dist in distances)
        {
            int binIndex = (int)(dist / binWidth);
            if (binIndex >= bins) binIndex = bins - 1;
            binCounts[binIndex]++;
        }
        
        // Normalize et (toplam = 1)
        double total = binCounts.Sum();
        if (total > 0)
        {
            for (int i = 0; i < bins; i++)
            {
                histogram[i] = (float)(binCounts[i] / total);
            }
        }
        
        feature.SetRadialHistogram(histogram);
    }
    
    /// <summary>
    /// Dosya adından sınıf etiketini çıkarır
    /// </summary>
    private string ExtractLabelFromFileName(string fileName)
    {
        // Format: ClassName_NNN.png
        var parts = Path.GetFileNameWithoutExtension(fileName).Split('_');
        if (parts.Length >= 1)
        {
            string label = parts[0];
            if (ShapeLabels.IsValid(label))
                return label;
        }
        return string.Empty;
    }
    
    /// <summary>
    /// Özellikleri CSV dosyasına yazar
    /// </summary>
    private void WriteFeaturesToCsv(List<ShapeFeatures> features, string filePath)
    {
        using var writer = new StreamWriter(filePath);
        
        // Başlık satırı
        writer.WriteLine(ShapeFeatures.GetCsvHeader());
        
        // Veri satırları
        foreach (var feature in features)
        {
            writer.WriteLine(feature.ToCsvLine());
        }
    }
    
    /// <summary>
    /// CSV dosyasından özellikleri okur
    /// </summary>
    public List<ShapeFeatures> ReadFeaturesFromCsv()
    {
        var features = new List<ShapeFeatures>();
        var path = _settings.Paths.GetFeaturesPath(_basePath);
        var culture = System.Globalization.CultureInfo.InvariantCulture;
        
        if (!File.Exists(path))
        {
            Logger.Warning($"Özellik dosyası bulunamadı: {path}");
            return features;
        }
        
        var lines = File.ReadAllLines(path);
        
        // İlk satır başlık, atla
        for (int i = 1; i < lines.Length; i++)
        {
            var values = lines[i].Split(',');
            if (values.Length < 29) continue; // Minimum sütun sayısı
            
            try
            {
                var feature = new ShapeFeatures
                {
                    FileName = values[0],
                    Label = values[1],
                    Area = float.Parse(values[2], culture),
                    Perimeter = float.Parse(values[3], culture),
                    Compactness = float.Parse(values[4], culture),
                    EdgeRatio = float.Parse(values[5], culture),
                    Hu1 = float.Parse(values[6], culture),
                    Hu2 = float.Parse(values[7], culture),
                    Hu3 = float.Parse(values[8], culture),
                    Hu4 = float.Parse(values[9], culture),
                    Hu5 = float.Parse(values[10], culture),
                    Hu6 = float.Parse(values[11], culture),
                    Hu7 = float.Parse(values[12], culture)
                };
                
                // Radyal histogram
                var radial = new float[16];
                for (int j = 0; j < 16; j++)
                {
                    radial[j] = float.Parse(values[13 + j], culture);
                }
                feature.SetRadialHistogram(radial);
                
                features.Add(feature);
            }
            catch (Exception ex)
            {
                Logger.Warning($"Satır {i} okunamadı: {ex.Message}");
            }
        }
        
        return features;
    }
    
    /// <summary>
    /// Özellik istatistiklerini hesaplar ve yazdırır
    /// </summary>
    public void PrintFeatureStatistics()
    {
        var features = ReadFeaturesFromCsv();
        if (features.Count == 0)
        {
            Logger.Warning("Özellik verisi bulunamadı.");
            return;
        }
        
        Logger.Header("Özellik İstatistikleri");
        
        // Sınıf dağılımı
        var classCounts = features.GroupBy(f => f.Label)
            .ToDictionary(g => g.Key, g => g.Count());
        
        Logger.Info("Sınıf Dağılımı:");
        foreach (var kv in classCounts)
        {
            Logger.TableRow($"  {kv.Key}", kv.Value.ToString());
        }
        
        // MathNet.Numerics ile istatistikler
        Logger.NewLine();
        Logger.Info("Özellik Aralıkları:");
        
        var areas = features.Select(f => (double)f.Area).ToArray();
        var perimeters = features.Select(f => (double)f.Perimeter).ToArray();
        var compactness = features.Select(f => (double)f.Compactness).ToArray();
        
        Logger.TableRow("Alan (min-max)", 
            $"{areas.Minimum():F2} - {areas.Maximum():F2}");
        Logger.TableRow("Çevre (min-max)", 
            $"{perimeters.Minimum():F2} - {perimeters.Maximum():F2}");
        Logger.TableRow("Compactness (ort)", 
            $"{compactness.Mean():F4} ± {compactness.StandardDeviation():F4}");
        
        // Sınıf bazlı compactness
        Logger.NewLine();
        Logger.Info("Sınıf Bazlı Compactness (ortalama):");
        foreach (var shapeClass in ShapeLabels.All)
        {
            var classCompact = features
                .Where(f => f.Label == shapeClass)
                .Select(f => (double)f.Compactness)
                .ToArray();
            
            if (classCompact.Length > 0)
            {
                Logger.TableRow($"  {shapeClass}", $"{classCompact.Mean():F4}");
            }
        }
    }
}
