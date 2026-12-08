/*
 * Program.cs
 * Ana giriş noktası - Konsol menü uygulaması
 */

using Microsoft.Extensions.Configuration;
using ShapeClassifier.DTOs;
using ShapeClassifier.Services;
using ShapeClassifier.Utils;

namespace ShapeClassifier;

class Program
{
    private static AppSettings _settings = new();
    private static string _basePath = "";
    
    // Servisler
    private static DatasetGeneratorService? _datasetService;
    private static ImagePreprocessingService? _preprocessService;
    private static FeatureExtractionService? _featureService;
    private static MLTrainingService? _mlService;
    private static PredictionService? _predictionService;
    
    static void Main(string[] args)
    {
        try
        {
            Initialize();
            RunMainLoop();
        }
        catch (Exception ex)
        {
            Logger.Error("Kritik hata", ex);
            Console.WriteLine("\nDevam etmek için bir tuşa basın...");
            Console.ReadKey();
        }
    }
    
    static void Initialize()
    {
        // Çalışma dizinini belirle
        _basePath = AppDomain.CurrentDomain.BaseDirectory;
        
        // Eğer bin klasöründeysek, proje köküne git
        if (_basePath.Contains("bin"))
        {
            _basePath = Path.GetFullPath(Path.Combine(_basePath, "..", "..", "..", "..", ".."));
        }
        
        Logger.Info($"Çalışma dizini: {_basePath}");
        
        // Yapılandırmayı yükle
        LoadConfiguration();
        
        // Servisleri oluştur
        CreateServices();
        
        // Gerekli klasörleri oluştur
        EnsureDirectories();
        
        Logger.Success("Uygulama başlatıldı.");
    }
    
    static void LoadConfiguration()
    {
        try
        {
            var configPath = Path.Combine(_basePath, "appsettings.json");
            
            if (!File.Exists(configPath))
            {
                Logger.Warning($"Yapılandırma dosyası bulunamadı: {configPath}");
                Logger.Info("Varsayılan ayarlar kullanılıyor.");
                return;
            }
            
            var config = new ConfigurationBuilder()
                .SetBasePath(_basePath)
                .AddJsonFile("appsettings.json", optional: true)
                .Build();
            
            config.Bind(_settings);
            
            Logger.Info("Yapılandırma yüklendi.");
            Logger.Debug($"  ImageSize: {_settings.ImageProcessing.ImageSize}");
            Logger.Debug($"  SamplesPerClass: {_settings.ImageProcessing.SamplesPerClass}");
        }
        catch (Exception ex)
        {
            Logger.Warning($"Yapılandırma yükleme hatası: {ex.Message}");
            Logger.Info("Varsayılan ayarlar kullanılıyor.");
        }
    }
    
    static void CreateServices()
    {
        _datasetService = new DatasetGeneratorService(_settings, _basePath);
        _preprocessService = new ImagePreprocessingService(_settings, _basePath);
        _featureService = new FeatureExtractionService(_settings, _basePath, _preprocessService);
        _mlService = new MLTrainingService(_settings, _basePath);
        _predictionService = new PredictionService(_settings, _basePath, 
            _preprocessService, _featureService, _mlService.GetMLContext());
    }
    
    static void EnsureDirectories()
    {
        Directory.CreateDirectory(_settings.Paths.GetImagesPath(_basePath));
        Directory.CreateDirectory(_settings.Paths.GetProcessedPath(_basePath));
        Directory.CreateDirectory(Path.Combine(_basePath, _settings.Paths.ModelsDirectory));
    }
    
    static void RunMainLoop()
    {
        while (true)
        {
            ShowMenu();
            var choice = Console.ReadLine()?.Trim() ?? "";
            
            Logger.NewLine();
            
            switch (choice)
            {
                case "1":
                    GenerateDataset();
                    break;
                case "2":
                    PreprocessImages();
                    break;
                case "3":
                    ExtractFeatures();
                    break;
                case "4":
                    TrainModel();
                    break;
                case "5":
                    EvaluateModel();
                    break;
                case "6":
                    PredictSingle();
                    break;
                case "0":
                    Logger.Info("Çıkış yapılıyor...");
                    return;
                default:
                    Logger.Warning("Geçersiz seçim!");
                    break;
            }
            
            Logger.NewLine();
            Console.WriteLine("Devam etmek için Enter'a basın...");
            Console.ReadLine();
        }
    }
    
    static void ShowMenu()
    {
        Console.Clear();
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine("╔════════════════════════════════════════════════════════════╗");
        Console.WriteLine("║     SHAPE CLASSIFIER - ML + Image Processing + Math       ║");
        Console.WriteLine("╠════════════════════════════════════════════════════════════╣");
        Console.ResetColor();
        
        Logger.MenuItem("1", "Sentetik Dataset Üret");
        Logger.MenuItem("2", "Görüntü Ön İşleme");
        Logger.MenuItem("3", "Özellik Çıkarımı (Math)");
        Logger.MenuItem("4", "ML Modeli Eğit");
        Logger.MenuItem("5", "Test / Değerlendir");
        Logger.MenuItem("6", "Tek Görüntü Tahmin");
        Logger.MenuItem("0", "Çıkış");
        
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine("╚════════════════════════════════════════════════════════════╝");
        Console.ResetColor();
        
        ShowStatus();
        
        Console.Write("\nSeçiminiz: ");
    }
    
    static void ShowStatus()
    {
        Logger.NewLine();
        Logger.Info("Durum:");
        
        var stats = _datasetService?.GetDatasetStats() ?? new Dictionary<string, int>();
        int totalImages = stats.Values.Sum();
        int processedCount = _preprocessService?.GetProcessedCount() ?? 0;
        bool modelExists = _mlService?.ModelExists() ?? false;
        bool featuresExist = File.Exists(_settings.Paths.GetFeaturesPath(_basePath));
        
        Logger.TableRow("  Görüntüler", totalImages > 0 ? $"{totalImages} adet" : "Yok");
        Logger.TableRow("  İşlenmiş", processedCount > 0 ? $"{processedCount} adet" : "Yok");
        Logger.TableRow("  Özellikler", featuresExist ? "Mevcut" : "Yok");
        Logger.TableRow("  Model", modelExists ? "Eğitilmiş" : "Yok");
    }
    
    static void GenerateDataset()
    {
        Logger.Header("DATASET ÜRETİMİ");
        
        Console.Write("Mevcut veriyi temizlemek ister misiniz? (E/H): ");
        var answer = Console.ReadLine()?.Trim().ToUpper();
        
        if (answer == "E")
        {
            _datasetService?.ClearDataset();
        }
        
        _datasetService?.GenerateDataset();
    }
    
    static void PreprocessImages()
    {
        Logger.Header("GÖRÜNTÜ ÖN İŞLEME");
        _preprocessService?.ProcessAllImages();
    }
    
    static void ExtractFeatures()
    {
        Logger.Header("ÖZELLİK ÇIKARIMI");
        _featureService?.ExtractAllFeatures();
        _featureService?.PrintFeatureStatistics();
    }
    
    static void TrainModel()
    {
        Logger.Header("MODEL EĞİTİMİ");
        _mlService?.TrainModel();
    }
    
    static void EvaluateModel()
    {
        Logger.Header("MODEL DEĞERLENDİRME");
        _mlService?.EvaluateModel();
    }
    
    static void PredictSingle()
    {
        Logger.Header("TEK GÖRÜNTÜ TAHMİNİ");
        
        Console.Write("Görüntü yolunu girin: ");
        var path = Console.ReadLine()?.Trim() ?? "";
        
        if (string.IsNullOrEmpty(path))
        {
            Logger.Warning("Yol boş olamaz!");
            return;
        }
        
        // Göreceli yolu mutlak yola çevir
        if (!Path.IsPathRooted(path))
        {
            path = Path.Combine(_basePath, path);
        }
        
        _predictionService?.PredictFromImage(path);
    }
}
