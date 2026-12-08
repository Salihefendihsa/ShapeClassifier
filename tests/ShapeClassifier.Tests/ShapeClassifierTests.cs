/*
 * ShapeClassifierTests.cs
 * Birim testler - özellik vektörü, dataset üretimi, model yükleme
 */

using Xunit;
using ShapeClassifier.DTOs;
using ShapeClassifier.Services;

namespace ShapeClassifier.Tests;

public class ShapeClassifierTests
{
    private readonly AppSettings _settings;
    private readonly string _testBasePath;
    
    public ShapeClassifierTests()
    {
        _settings = new AppSettings();
        _testBasePath = Path.Combine(Path.GetTempPath(), "ShapeClassifierTests");
        Directory.CreateDirectory(_testBasePath);
    }
    
    /// <summary>
    /// Test 1: Özellik vektör boyutu sabit mi?
    /// </summary>
    [Fact]
    public void FeatureVector_ShouldHaveCorrectDimension()
    {
        // Arrange
        var feature = new ShapeFeatures();
        
        // Act
        var huMoments = feature.GetHuMoments();
        var radialHistogram = feature.GetRadialHistogram();
        
        // Assert
        Assert.Equal(7, huMoments.Length); // 7 Hu momenti
        Assert.Equal(16, radialHistogram.Length); // 16 radyal bin
        Assert.Equal(22, ShapeFeatures.GetFeatureCount()); // Toplam özellik sayısı
    }
    
    /// <summary>
    /// Test 2: Dataset üretimi sayısı doğru mu?
    /// </summary>
    [Fact]
    public void DatasetGenerator_ShouldProduceCorrectNumberOfImages()
    {
        // Arrange
        var testSettings = new AppSettings
        {
            ImageProcessing = new ImageProcessingSettings
            {
                ImageSize = 128,
                SamplesPerClass = 5,
                NoiseLevel = 10
            },
            Paths = new PathSettings
            {
                DataDirectory = "test_data",
                ImagesSubDirectory = "images"
            }
        };
        
        var generator = new DatasetGeneratorService(testSettings, _testBasePath);
        
        // Act
        int generated = generator.GenerateDataset();
        var stats = generator.GetDatasetStats();
        
        // Assert
        Assert.Equal(15, generated); // 3 sınıf * 5 örnek
        Assert.Equal(5, stats["Circle"]);
        Assert.Equal(5, stats["Triangle"]);
        Assert.Equal(5, stats["Square"]);
        
        // Cleanup
        generator.ClearDataset();
    }
    
    /// <summary>
    /// Test 3: Model yükleme kontrolü
    /// </summary>
    [Fact]
    public void ModelExists_ShouldReturnFalse_WhenNoModelTrained()
    {
        // Arrange
        var testSettings = new AppSettings
        {
            Paths = new PathSettings
            {
                ModelsDirectory = "test_models",
                ModelFile = "nonexistent.zip"
            }
        };
        
        var mlService = new MLTrainingService(testSettings, _testBasePath);
        
        // Act
        bool exists = mlService.ModelExists();
        
        // Assert
        Assert.False(exists);
    }
    
    /// <summary>
    /// Test 4: CSV başlık formatı doğru mu?
    /// </summary>
    [Fact]
    public void CsvHeader_ShouldHaveCorrectFormat()
    {
        // Act
        var header = ShapeFeatures.GetCsvHeader();
        var columns = header.Split(',');
        
        // Assert
        Assert.Equal("FileName", columns[0]);
        Assert.Equal("Label", columns[1]);
        Assert.Equal("Area", columns[2]);
        Assert.Equal("Compactness", columns[4]);
        Assert.Contains("Hu1", header);
        Assert.Contains("RadialBin15", header);
        Assert.Equal(29, columns.Length); // 2 meta + 4 geo + 7 Hu + 16 radyal
    }
    
    /// <summary>
    /// Test 5: Sınıf etiketleri geçerli mi?
    /// </summary>
    [Fact]
    public void ShapeLabels_ShouldBeValid()
    {
        // Assert
        Assert.True(ShapeLabels.IsValid("Circle"));
        Assert.True(ShapeLabels.IsValid("triangle"));
        Assert.True(ShapeLabels.IsValid("SQUARE"));
        Assert.False(ShapeLabels.IsValid("Pentagon"));
        
        Assert.Equal(3, ShapeLabels.All.Length);
        Assert.Equal("Daire", ShapeLabels.ToTurkish("Circle"));
        Assert.Equal("Üçgen", ShapeLabels.ToTurkish("Triangle"));
        Assert.Equal("Kare", ShapeLabels.ToTurkish("Square"));
    }
}
