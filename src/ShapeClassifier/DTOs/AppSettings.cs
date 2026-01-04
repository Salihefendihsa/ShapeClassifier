/*
 * AppSettings.cs
 * 
 * Açıklama: appsettings.json dosyasından okunan yapılandırma değerlerini
 * temsil eden DTO sınıfları. Tüm parametreler bu sınıflar aracılığıyla erişilir.
 * 
 * Yazar: NTP Ödev 7
 * Tarih: 2024
 */

namespace ShapeClassifier.DTOs;

/// <summary>
/// Ana yapılandırma sınıfı - tüm alt bölümleri içerir
/// </summary>
public class AppSettings
{
    public ImageProcessingSettings ImageProcessing { get; set; } = new();
    public FeatureExtractionSettings FeatureExtraction { get; set; } = new();
    public MLTrainingSettings MLTraining { get; set; } = new();
    public PathSettings Paths { get; set; } = new();
}

/// <summary>
/// Görüntü işleme parametreleri
/// </summary>
public class ImageProcessingSettings
{
    /// <summary>Görüntü boyutu (kare, piksel)</summary>
    public int ImageSize { get; set; } = 256;
    
    /// <summary>Her sınıf için üretilecek örnek sayısı</summary>
    public int SamplesPerClass { get; set; } = 30;
    
    /// <summary>Gürültü seviyesi (0-255)</summary>
    public int NoiseLevel { get; set; } = 15;
    
    /// <summary>Gaussian blur kernel boyutu (tek sayı)</summary>
    public int BlurKernelSize { get; set; } = 5;
    
    /// <summary>Canny edge detection alt eşik</summary>
    public double CannyThreshold1 { get; set; } = 50;
    
    /// <summary>Canny edge detection üst eşik</summary>
    public double CannyThreshold2 { get; set; } = 150;
}

/// <summary>
/// Özellik çıkarım parametreleri
/// </summary>
public class FeatureExtractionSettings
{
    /// <summary>Radyal histogram bin sayısı</summary>
    public int RadialHistogramBins { get; set; } = 16;
    
    /// <summary>Morfolojik işlem kernel boyutu</summary>
    public int MorphologyKernelSize { get; set; } = 3;
}

/// <summary>
/// ML eğitim parametreleri
/// </summary>
public class MLTrainingSettings
{
    /// <summary>Train/Test bölme oranı (0-1)</summary>
    public double TrainTestSplit { get; set; } = 0.8;
    
    /// <summary>Maksimum iterasyon sayısı</summary>
    public int MaxIterations { get; set; } = 100;
}

/// <summary>
/// Dosya ve klasör yolları
/// </summary>
public class PathSettings
{
    /// <summary>Ana veri klasörü</summary>
    public string DataDirectory { get; set; } = "data";
    
    /// <summary>Model klasörü</summary>
    public string ModelsDirectory { get; set; } = "models";
    
    /// <summary>Ham görüntüler alt klasörü</summary>
    public string ImagesSubDirectory { get; set; } = "images";
    
    /// <summary>İşlenmiş görüntüler alt klasörü</summary>
    public string ProcessedSubDirectory { get; set; } = "processed";
    
    /// <summary>Özellik CSV dosya adı</summary>
    public string FeaturesFile { get; set; } = "features.csv";
    
    /// <summary>Model dosya adı</summary>
    public string ModelFile { get; set; } = "shape_classifier.zip";
    
    // Hesaplanan tam yollar
    public string GetImagesPath(string basePath) => 
        Path.Combine(basePath, DataDirectory, ImagesSubDirectory);
    
    public string GetProcessedPath(string basePath) => 
        Path.Combine(basePath, DataDirectory, ProcessedSubDirectory);
    
    public string GetFeaturesPath(string basePath) => 
        Path.Combine(basePath, DataDirectory, FeaturesFile);
    
    public string GetModelPath(string basePath) => 
        Path.Combine(basePath, ModelsDirectory, ModelFile);
}
