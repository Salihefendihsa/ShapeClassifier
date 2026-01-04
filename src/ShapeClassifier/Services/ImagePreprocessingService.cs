/*
 * ImagePreprocessingService.cs
 * 
 * Açıklama: Görüntü ön işleme servisi.
 * Ham görüntüleri ML için hazırlamak üzere çeşitli OpenCV işlemleri uygular.
 * 
 * İşlem Pipeline:
 * 1. Grayscale dönüşümü (zaten grayscale ise atlanır)
 * 2. Gaussian Blur (gürültü azaltma)
 * 3. Binary Threshold (şekli arka plandan ayırma)
 * 4. Canny Edge Detection (kenar tespiti)
 * 5. Morfolojik işlemler (temizleme)
 * 
 * Yazar: NTP Ödev 7
 * Tarih: 2024
 */

using OpenCvSharp;
using ShapeClassifier.DTOs;
using ShapeClassifier.Utils;

namespace ShapeClassifier.Services;

/// <summary>
/// Görüntü ön işleme servisi
/// </summary>
public class ImagePreprocessingService
{
    private readonly AppSettings _settings;
    private readonly string _basePath;
    
    public ImagePreprocessingService(AppSettings settings, string basePath)
    {
        _settings = settings;
        _basePath = basePath;
    }
    
    /// <summary>
    /// Tüm ham görüntüleri işler
    /// </summary>
    /// <returns>İşlenen görüntü sayısı</returns>
    public int ProcessAllImages()
    {
        try
        {
            Logger.Info("Görüntü ön işleme başlıyor...");
            
            var inputPath = _settings.Paths.GetImagesPath(_basePath);
            var outputPath = _settings.Paths.GetProcessedPath(_basePath);
            
            // Klasör kontrolü
            if (!Directory.Exists(inputPath))
            {
                Logger.Warning($"Görüntü klasörü bulunamadı: {inputPath}");
                Logger.Warning("Önce dataset üretmelisiniz (Menü 1)");
                return 0;
            }
            
            Directory.CreateDirectory(outputPath);
            
            var files = Directory.GetFiles(inputPath, "*.png");
            int processed = 0;
            
            foreach (var file in files)
            {
                var fileName = Path.GetFileName(file);
                var outputFile = Path.Combine(outputPath, fileName);
                
                using var result = ProcessImage(file);
                if (result != null)
                {
                    Cv2.ImWrite(outputFile, result);
                    processed++;
                    Logger.Debug($"  İşlendi: {fileName}");
                }
            }
            
            Logger.Success($"{processed} görüntü işlendi, çıktı: {outputPath}");
            return processed;
        }
        catch (Exception ex)
        {
            Logger.Error("Ön işleme hatası", ex);
            throw;
        }
    }
    
    /// <summary>
    /// Tek bir görüntüyü işler ve işlenmiş görüntüyü döndürür
    /// </summary>
    public Mat? ProcessImage(string imagePath)
    {
        try
        {
            using var original = Cv2.ImRead(imagePath, ImreadModes.Grayscale);
            
            if (original.Empty())
            {
                Logger.Warning($"Görüntü okunamadı: {imagePath}");
                return null;
            }
            
            return ProcessImageMat(original);
        }
        catch (Exception ex)
        {
            Logger.Error($"Görüntü işleme hatası: {imagePath}", ex);
            return null;
        }
    }
    
    /// <summary>
    /// Mat nesnesini işler (memory'den)
    /// </summary>
    public Mat ProcessImageMat(Mat input)
    {
        // Grayscale kontrolü
        Mat gray;
        if (input.Channels() > 1)
        {
            gray = new Mat();
            Cv2.CvtColor(input, gray, ColorConversionCodes.BGR2GRAY);
        }
        else
        {
            gray = input.Clone();
        }
        
        // 1. Gaussian Blur
        var blurred = new Mat();
        int kernel = _settings.ImageProcessing.BlurKernelSize;
        Cv2.GaussianBlur(gray, blurred, new Size(kernel, kernel), 0);
        
        // 2. Binary Threshold (Otsu)
        var binary = new Mat();
        Cv2.Threshold(blurred, binary, 0, 255, ThresholdTypes.Binary | ThresholdTypes.Otsu);
        
        // 3. Morfolojik temizleme
        var morphKernel = Cv2.GetStructuringElement(
            MorphShapes.Ellipse, 
            new Size(_settings.FeatureExtraction.MorphologyKernelSize, 
                    _settings.FeatureExtraction.MorphologyKernelSize));
        
        var cleaned = new Mat();
        Cv2.MorphologyEx(binary, cleaned, MorphTypes.Close, morphKernel);
        Cv2.MorphologyEx(cleaned, cleaned, MorphTypes.Open, morphKernel);
        
        // Temizlik
        gray.Dispose();
        blurred.Dispose();
        binary.Dispose();
        morphKernel.Dispose();
        
        return cleaned;
    }
    
    /// <summary>
    /// Canny edge detection uygular
    /// </summary>
    public Mat ApplyCannyEdge(Mat input)
    {
        var edges = new Mat();
        Cv2.Canny(input, edges, 
            _settings.ImageProcessing.CannyThreshold1,
            _settings.ImageProcessing.CannyThreshold2);
        return edges;
    }
    
    /// <summary>
    /// İşlenmiş görüntüden kontur bulur
    /// </summary>
    public Point[][]? FindContours(Mat processedImage)
    {
        Cv2.FindContours(processedImage, out var contours, out _, 
            RetrievalModes.External, ContourApproximationModes.ApproxSimple);
        
        return contours;
    }
    
    /// <summary>
    /// En büyük konturu döndürür
    /// </summary>
    public Point[]? GetLargestContour(Mat processedImage)
    {
        var contours = FindContours(processedImage);
        
        if (contours == null || contours.Length == 0)
            return null;
        
        // En büyük alanı bul
        double maxArea = 0;
        Point[]? largest = null;
        
        foreach (var contour in contours)
        {
            double area = Cv2.ContourArea(contour);
            if (area > maxArea)
            {
                maxArea = area;
                largest = contour;
            }
        }
        
        return largest;
    }
    
    /// <summary>
    /// Görüntü boyutunu yeniden ayarlar
    /// </summary>
    public Mat ResizeImage(Mat input, int targetSize)
    {
        var resized = new Mat();
        Cv2.Resize(input, resized, new Size(targetSize, targetSize));
        return resized;
    }
    
    /// <summary>
    /// İşlenmiş görüntü klasöründeki dosya sayısını döndürür
    /// </summary>
    public int GetProcessedCount()
    {
        var path = _settings.Paths.GetProcessedPath(_basePath);
        if (!Directory.Exists(path))
            return 0;
        
        return Directory.GetFiles(path, "*.png").Length;
    }
    
    /// <summary>
    /// Debug amaçlı tüm işlem adımlarını kaydeder
    /// </summary>
    public void ProcessWithDebugOutput(string imagePath, string debugOutputDir)
    {
        Directory.CreateDirectory(debugOutputDir);
        var baseName = Path.GetFileNameWithoutExtension(imagePath);
        
        using var original = Cv2.ImRead(imagePath, ImreadModes.Grayscale);
        
        // 1. Blur
        var blurred = new Mat();
        int kernel = _settings.ImageProcessing.BlurKernelSize;
        Cv2.GaussianBlur(original, blurred, new Size(kernel, kernel), 0);
        Cv2.ImWrite(Path.Combine(debugOutputDir, $"{baseName}_1_blur.png"), blurred);
        
        // 2. Threshold
        var binary = new Mat();
        Cv2.Threshold(blurred, binary, 0, 255, ThresholdTypes.Binary | ThresholdTypes.Otsu);
        Cv2.ImWrite(Path.Combine(debugOutputDir, $"{baseName}_2_threshold.png"), binary);
        
        // 3. Canny
        var edges = new Mat();
        Cv2.Canny(binary, edges, 
            _settings.ImageProcessing.CannyThreshold1,
            _settings.ImageProcessing.CannyThreshold2);
        Cv2.ImWrite(Path.Combine(debugOutputDir, $"{baseName}_3_canny.png"), edges);
        
        // 4. Morphology
        var morphKernel = Cv2.GetStructuringElement(MorphShapes.Ellipse, new Size(3, 3));
        var morphed = new Mat();
        Cv2.MorphologyEx(binary, morphed, MorphTypes.Close, morphKernel);
        Cv2.ImWrite(Path.Combine(debugOutputDir, $"{baseName}_4_morphed.png"), morphed);
        
        // Temizlik
        blurred.Dispose();
        binary.Dispose();
        edges.Dispose();
        morphKernel.Dispose();
        morphed.Dispose();
        
        Logger.Debug($"Debug çıktıları kaydedildi: {debugOutputDir}");
    }
}
