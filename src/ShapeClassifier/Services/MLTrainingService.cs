/*
 * MLTrainingService.cs
 * ML.NET model eğitim servisi.
 */

using Microsoft.ML;
using Microsoft.ML.Data;
using ShapeClassifier.DTOs;
using ShapeClassifier.Utils;

namespace ShapeClassifier.Services;

public class MLTrainingService
{
    private readonly AppSettings _settings;
    private readonly string _basePath;
    private readonly MLContext _mlContext;
    
    private readonly string[] _featureColumns = new[]
    {
        "Area", "Perimeter", "Compactness", "EdgeRatio",
        "Hu1", "Hu2", "Hu3", "Hu4", "Hu5", "Hu6", "Hu7",
        "RadialBin0", "RadialBin1", "RadialBin2", "RadialBin3",
        "RadialBin4", "RadialBin5", "RadialBin6", "RadialBin7",
        "RadialBin8", "RadialBin9", "RadialBin10", "RadialBin11",
        "RadialBin12", "RadialBin13", "RadialBin14", "RadialBin15"
    };
    
    public MLTrainingService(AppSettings settings, string basePath)
    {
        _settings = settings;
        _basePath = basePath;
        _mlContext = new MLContext(seed: 42);
    }
    
    public bool TrainModel()
    {
        try
        {
            Logger.Info("ML modeli eğitimi başlıyor...");
            
            var featuresPath = _settings.Paths.GetFeaturesPath(_basePath);
            var modelPath = _settings.Paths.GetModelPath(_basePath);
            
            if (!File.Exists(featuresPath))
            {
                Logger.Warning($"Özellik dosyası bulunamadı: {featuresPath}");
                return false;
            }
            
            Directory.CreateDirectory(Path.GetDirectoryName(modelPath)!);
            
            Logger.Info($"Veri yükleniyor: {featuresPath}");
            var dataView = _mlContext.Data.LoadFromTextFile<ShapeFeatures>(
                featuresPath, separatorChar: ',', hasHeader: true);
            
            var rowCount = dataView.GetColumn<string>("Label").Count();
            Logger.Info($"Toplam örnek: {rowCount}");
            
            var split = _mlContext.Data.TrainTestSplit(dataView, 
                testFraction: 1 - _settings.MLTraining.TrainTestSplit);
            
            Logger.Info("Model eğitiliyor (SdcaMaximumEntropy)...");
            var pipeline = BuildPipeline();
            var model = pipeline.Fit(split.TrainSet);
            
            _mlContext.Model.Save(model, dataView.Schema, modelPath);
            Logger.Success($"Model kaydedildi: {modelPath}");
            
            return true;
        }
        catch (Exception ex)
        {
            Logger.Error("Model eğitim hatası", ex);
            return false;
        }
    }
    
    public void EvaluateModel()
    {
        try
        {
            Logger.Info("Model değerlendirmesi başlıyor...");
            
            var featuresPath = _settings.Paths.GetFeaturesPath(_basePath);
            var modelPath = _settings.Paths.GetModelPath(_basePath);
            
            if (!File.Exists(modelPath) || !File.Exists(featuresPath))
            {
                Logger.Warning("Model veya özellik dosyası bulunamadı.");
                return;
            }
            
            var model = _mlContext.Model.Load(modelPath, out _);
            var dataView = _mlContext.Data.LoadFromTextFile<ShapeFeatures>(
                featuresPath, separatorChar: ',', hasHeader: true);
            
            var split = _mlContext.Data.TrainTestSplit(dataView, 
                testFraction: 1 - _settings.MLTraining.TrainTestSplit);
            
            var predictions = model.Transform(split.TestSet);
            // LabelKey sütununu kullanarak değerlendirme yap
            var metrics = _mlContext.MulticlassClassification.Evaluate(predictions, labelColumnName: "LabelKey");
            
            Logger.NewLine();
            Logger.Header("MODEL METRİKLERİ");
            Logger.Metric("MicroAccuracy", metrics.MicroAccuracy);
            Logger.Metric("MacroAccuracy", metrics.MacroAccuracy);
            Logger.Metric("LogLoss", metrics.LogLoss);
            
            PrintConfusionMatrix(predictions);
        }
        catch (Exception ex)
        {
            Logger.Error("Değerlendirme hatası", ex);
        }
    }
    
    private IEstimator<ITransformer> BuildPipeline()
    {
        return _mlContext.Transforms.Conversion
            .MapValueToKey(outputColumnName: "LabelKey", inputColumnName: "Label") // Label -> LabelKey
            .Append(_mlContext.Transforms.Concatenate("Features", _featureColumns))
            .Append(_mlContext.Transforms.NormalizeMinMax("Features"))
            .Append(_mlContext.MulticlassClassification.Trainers.SdcaMaximumEntropy(
                labelColumnName: "LabelKey", // Trainer LabelKey kullanacak
                featureColumnName: "Features",
                maximumNumberOfIterations: _settings.MLTraining.MaxIterations))
            .Append(_mlContext.Transforms.Conversion.MapKeyToValue("PredictedLabel"));
    }
    
    private void PrintConfusionMatrix(IDataView predictions)
    {
        Logger.NewLine();
        Logger.Info("Confusion Matrix:");
        
        var list = _mlContext.Data.CreateEnumerable<ConfusionEntry>(predictions, false).ToList();
        var labels = ShapeLabels.All;
        var matrix = new int[3, 3];
        var map = labels.Select((l, i) => (l, i)).ToDictionary(x => x.l, x => x.i);
        
        foreach (var e in list)
        {
            if (map.TryGetValue(e.Label, out int a) && map.TryGetValue(e.PredictedLabel, out int p))
                matrix[a, p]++;
        }
        
        Console.Write("           ");
        foreach (var l in labels) Console.Write($"{l,10}");
        Console.WriteLine();
        
        for (int i = 0; i < 3; i++)
        {
            Console.Write($"{labels[i],10} ");
            for (int j = 0; j < 3; j++)
                Console.Write($"{matrix[i, j],10}");
            Console.WriteLine();
        }
    }
    
    public bool ModelExists() => File.Exists(_settings.Paths.GetModelPath(_basePath));
    public MLContext GetMLContext() => _mlContext;
    public string GetModelPath() => _settings.Paths.GetModelPath(_basePath);
}

internal class ConfusionEntry
{
    [LoadColumn(1)] public string Label { get; set; } = "";
    [ColumnName("PredictedLabel")] public string PredictedLabel { get; set; } = "";
}
