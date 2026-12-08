# 🔷 Shape Classifier - ML + Math + Image Processing

[![.NET](https://img.shields.io/badge/.NET-8.0-purple)](https://dotnet.microsoft.com/)
[![OpenCV](https://img.shields.io/badge/OpenCvSharp4-4.9-green)](https://github.com/shimat/opencvsharp)
[![ML.NET](https://img.shields.io/badge/ML.NET-3.0-blue)](https://dotnet.microsoft.com/apps/machinelearning-ai/ml-dotnet)

## 📖 Proje Hakkında

Bu proje, **görüntüden geometrik şekilleri (daire, üçgen, kare) tanıyan** bir makine öğrenmesi uygulamasıdır. Proje şu bileşenleri içerir:

- **Sentetik Veri Üretimi**: Programatik olarak daire, üçgen, kare görüntüleri üretir
- **Görüntü Ön İşleme**: OpenCvSharp4 ile grayscale, blur, threshold, Canny edge detection
- **Matematiksel Özellik Çıkarımı**: MathNet.Numerics ile alan, çevre, compactness, Hu momentleri, radyal histogram
- **ML Sınıflandırma**: ML.NET ile çok sınıflı sınıflandırma modeli eğitimi ve tahmini

## 🛠️ Gereksinimler

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- Windows işletim sistemi (OpenCvSharp4.Windows paketi için)

## 📦 NuGet Paketleri

Proje aşağıdaki NuGet paketlerini kullanır:

| Paket | Sürüm | Açıklama |
|-------|-------|----------|
| OpenCvSharp4 | 4.9.0.* | Görüntü işleme |
| OpenCvSharp4.runtime.win | 4.9.0.* | Windows runtime |
| OpenCvSharp4.Extensions | 4.9.0.* | Ek uzantılar |
| ML.NET | 3.0.* | Makine öğrenmesi |
| MathNet.Numerics | 5.0.* | Matematiksel işlemler |
| Microsoft.Extensions.Configuration.Json | 8.0.* | Yapılandırma |

## 🚀 Kurulum

### 1. Projeyi Klonlayın/İndirin

```bash
cd "NTP ODEV 7"
```

### 2. Bağımlılıkları Yükleyin

```bash
cd src/ShapeClassifier
dotnet restore
```

### 3. Projeyi Derleyin

```bash
dotnet build
```

### 4. Projeyi Çalıştırın

```bash
dotnet run
```

## 📋 Menü Seçenekleri

Program çalıştığında aşağıdaki menü görüntülenir:

```
╔════════════════════════════════════════════════════════════╗
║     SHAPE CLASSIFIER - ML + Image Processing + Math       ║
╠════════════════════════════════════════════════════════════╣
║  [1] Sentetik Dataset Üret                                 ║
║  [2] Görüntü Ön İşleme                                     ║
║  [3] Özellik Çıkarımı (Math)                               ║
║  [4] ML Modeli Eğit                                        ║
║  [5] Test / Değerlendir                                    ║
║  [6] Tek Görüntü Tahmin                                    ║
║  [0] Çıkış                                                 ║
╚════════════════════════════════════════════════════════════╝
```

## 📊 Örnek Kullanım Senaryosu

### Adım 1: Dataset Üretimi
```
Seçiminiz: 1

[INFO] Dataset üretimi başlıyor...
[INFO] Sınıf: Circle, 30 görüntü üretiliyor...
[INFO] Sınıf: Triangle, 30 görüntü üretiliyor...
[INFO] Sınıf: Square, 30 görüntü üretiliyor...
[SUCCESS] Toplam 90 görüntü üretildi: data/images/
```

### Adım 2: Ön İşleme
```
Seçiminiz: 2

[INFO] Görüntü ön işleme başlıyor...
[INFO] İşlenen: data/images/Circle_001.png -> Grayscale -> Blur -> Threshold -> Canny
[SUCCESS] 90 görüntü işlendi, çıktı: data/processed/
```

### Adım 3: Özellik Çıkarımı
```
Seçiminiz: 3

[INFO] Özellik çıkarımı başlıyor...
[INFO] Circle_001.png: Alan=12566.37, Çevre=397.10, Compactness=0.999
[SUCCESS] Özellikler CSV'ye yazıldı: data/features.csv
```

### Adım 4: Model Eğitimi
```
Seçiminiz: 4

[INFO] ML modeli eğitimi başlıyor...
[INFO] Veri yükleniyor: 90 örnek
[INFO] Train/Test split: 72/18 (%80/%20)
[INFO] Algoritma: SdcaMaximumEntropy
[SUCCESS] Model eğitildi ve kaydedildi: models/shape_classifier.zip
```

### Adım 5: Test ve Değerlendirme
```
Seçiminiz: 5

[INFO] Model değerlendirmesi başlıyor...

╔══════════════════════════════════════╗
║          MODEL METRİKLERİ            ║
╠══════════════════════════════════════╣
║  MicroAccuracy:  0.9444              ║
║  MacroAccuracy:  0.9438              ║
║  LogLoss:        0.1823              ║
╚══════════════════════════════════════╝

Confusion Matrix:
              Predicted
Actual     Circle  Triangle  Square
Circle        6        0        0
Triangle      0        5        1
Square        0        0        6
```

### Adım 6: Tek Görüntü Tahmini
```
Seçiminiz: 6
Görüntü yolunu girin: data/images/Circle_015.png

[INFO] Görüntü işleniyor...
[INFO] Özellikler çıkarılıyor...

╔══════════════════════════════════════╗
║           TAHMİN SONUCU              ║
╠══════════════════════════════════════╣
║  Tahmin Edilen Sınıf: Circle         ║
║  Güven Skoru: 0.9821                 ║
╚══════════════════════════════════════╝
```

## 🧪 Testleri Çalıştırma

```bash
cd tests/ShapeClassifier.Tests
dotnet test
```

Beklenen çıktı:
```
Passed!  - Failed:     0, Passed:     3, Skipped:     0, Total:     3
```

## 📁 Proje Yapısı

```
NTP ODEV 7/
├── README.md                           # Bu dosya
├── ShapeClassifier.sln                 # Solution dosyası
├── appsettings.json                    # Yapılandırma dosyası
├── src/
│   └── ShapeClassifier/
│       ├── ShapeClassifier.csproj      # Proje dosyası
│       ├── Program.cs                  # Ana giriş noktası
│       ├── Services/                   # İş mantığı servisleri
│       │   ├── DatasetGeneratorService.cs
│       │   ├── ImagePreprocessingService.cs
│       │   ├── FeatureExtractionService.cs
│       │   ├── MLTrainingService.cs
│       │   └── PredictionService.cs
│       ├── DTOs/                       # Veri transfer nesneleri
│       │   ├── ShapeFeatures.cs
│       │   ├── ShapePrediction.cs
│       │   └── AppSettings.cs
│       └── Utils/
│           └── Logger.cs               # Loglama yardımcısı
├── tests/
│   └── ShapeClassifier.Tests/          # Birim testler
├── models/                             # Eğitilmiş modeller
├── data/                               # Veri dosyaları
│   ├── images/                         # Ham görüntüler
│   ├── processed/                      # İşlenmiş görüntüler
│   └── features.csv                    # Özellik vektörleri
└── docs/
    └── Report.md                       # Proje raporu
```

## ⚙️ Yapılandırma (appsettings.json)

```json
{
  "ImageProcessing": {
    "ImageSize": 256,
    "SamplesPerClass": 30,
    "NoiseLevel": 15,
    "BlurKernelSize": 5,
    "CannyThreshold1": 50,
    "CannyThreshold2": 150
  },
  "FeatureExtraction": {
    "RadialHistogramBins": 16,
    "MorphologyKernelSize": 3
  },
  "MLTraining": {
    "TrainTestSplit": 0.8,
    "MaxIterations": 100
  },
  "Paths": {
    "DataDirectory": "data",
    "ModelsDirectory": "models",
    "ImagesSubDirectory": "images",
    "ProcessedSubDirectory": "processed",
    "FeaturesFile": "features.csv",
    "ModelFile": "shape_classifier.zip"
  }
}
```

## 👨‍💻 Yazar

NTP Ödev 7 - ML + Math + Image Processing Projesi

## 📄 Lisans

Bu proje eğitim amaçlıdır.
