/*
 * PredictionService.cs
 * Tek görüntü tahmini servisi.
 */

using Microsoft.ML;
using OpenCvSharp;
using ShapeClassifier.DTOs;
using ShapeClassifier.Utils;

namespace ShapeClassifier.Services;

public class PredictionService
{
    private readonly AppSettings _settings;
    private readonly string _basePath;
    private readonly ImagePreprocessingService _preprocessor;
    private readonly FeatureExtractionService _featureExtractor;
    private readonly MLContext _mlContext;
    private PredictionEngine<ShapeFeatures, ShapePrediction>? _predictionEngine;
    
    public PredictionService(AppSettings settings, string basePath,
        ImagePreprocessingService preprocessor, FeatureExtractionService featureExtractor,
        MLContext mlContext)
    {
        _settings = settings;
        _basePath = basePath;
        _preprocessor = preprocessor;
        _featureExtractor = featureExtractor;
        _mlContext = mlContext;
    }
    
    public bool LoadModel()
    {
        try
        {
            var modelPath = _settings.Paths.GetModelPath(_basePath);
            
            if (!File.Exists(modelPath))
            {
                Logger.Warning($"Model bulunamadı: {modelPath}");
                return false;
            }
            
            var model = _mlContext.Model.Load(modelPath, out _);
            _predictionEngine = _mlContext.Model.CreatePredictionEngine<ShapeFeatures, ShapePrediction>(model);
            
            Logger.Success("Model yüklendi.");
            return true;
        }
        catch (Exception ex)
        {
            Logger.Error("Model yükleme hatası", ex);
            return false;
        }
    }
    
    public ShapePrediction? PredictFromImage(string imagePath)
    {
        try
        {
            if (_predictionEngine == null && !LoadModel())
                return null;
            
            if (!File.Exists(imagePath))
            {
                Logger.Error($"Görüntü bulunamadı: {imagePath}");
                return null;
            }
            
            Logger.Info("Görüntü işleniyor...");
            
            using var image = Cv2.ImRead(imagePath, ImreadModes.Grayscale);
            if (image.Empty())
            {
                Logger.Error("Görüntü okunamadı.");
                return null;
            }
            
            using var processed = _preprocessor.ProcessImageMat(image);
            
            Logger.Info("Özellikler çıkarılıyor...");
            var features = _featureExtractor.ExtractFeaturesFromMat(processed, 
                Path.GetFileName(imagePath), "");
            
            if (features == null)
            {
                Logger.Error("Özellik çıkarılamadı.");
                return null;
            }
            
            var prediction = _predictionEngine!.Predict(features);
            
            PrintPredictionResult(prediction);
            
            return prediction;
        }
        catch (Exception ex)
        {
            Logger.Error("Tahmin hatası", ex);
            return null;
        }
    }
    
    private void PrintPredictionResult(ShapePrediction prediction)
    {
        Logger.NewLine();
        Logger.Header("TAHMİN SONUCU");
        Logger.TableRow("Tahmin Sınıf", prediction.PredictedLabel);
        Logger.TableRow("Türkçe", ShapeLabels.ToTurkish(prediction.PredictedLabel));
        Logger.TableRow("Güven Skoru", $"{prediction.GetConfidence():P2}");
        
        if (prediction.Score != null)
        {
            Logger.NewLine();
            Logger.Info("Tüm Skorlar:");
            var scores = prediction.GetScoresByClass(ShapeLabels.All);
            foreach (var kv in scores.OrderByDescending(x => x.Value))
            {
                Logger.TableRow($"  {kv.Key}", $"{kv.Value:P2}");
            }
        }
    }
    
    public bool IsModelLoaded() => _predictionEngine != null;
}
