# Proje Raporu: Görüntüden Şekil Sınıflandırma

## 1. Problem Tanımı

### 1.1 Amaç

Bu proje, geometrik şekilleri (daire, üçgen, kare) içeren görüntüleri otomatik olarak sınıflandıran bir makine öğrenmesi sistemi geliştirmeyi amaçlamaktadır.

### 1.2 Motivasyon

Şekil tanıma, bilgisayarlı görü alanında temel bir problemdir. Endüstriyel kalite kontrol, belge analizi, robotik navigasyon gibi alanlarda yaygın kullanımı vardır.

### 1.3 Kapsam

- **Giriş**: 256x256 piksel grayscale görüntüler
- **Çıkış**: 3 sınıflı etiket (Circle, Triangle, Square)
- **Yöntem**: Özellik tabanlı makine öğrenmesi

---

## 2. Yöntem

### 2.1 Veri Üretimi (Sentetik Dataset)

Dış veri bağımlılığını ortadan kaldırmak için sentetik veri üretimi kullanılmıştır:

```
Her sınıf için:
- 30 adet görüntü
- 256x256 piksel, grayscale
- Siyah arka plan, beyaz şekil
- Rastgele döndürme (0-360°)
- Gaussian gürültü (σ=15)
- Rastgele blur (%30 olasılık)
```

### 2.2 Görüntü Ön İşleme Pipeline

```
Ham Görüntü
    ↓
[Grayscale Dönüşüm]
    ↓
[Gaussian Blur (5x5)]  → Gürültü azaltma
    ↓
[Otsu Threshold]       → Adaptif binarizasyon
    ↓
[Morfolojik Close]     → Boşluk doldurma
    ↓
[Morfolojik Open]      → Gürültü temizleme
    ↓
İşlenmiş Görüntü
```

### 2.3 Özellik Çıkarımı

#### Geometrik Özellikler (4 adet)

| Özellik | Formül | Açıklama |
|---------|--------|----------|
| Alan (A) | `contourArea()` | Piksel cinsinden alan |
| Çevre (P) | `arcLength()` | Piksel cinsinden çevre |
| Compactness | `4πA/P²` | Daire için 1.0, diğerleri < 1 |
| EdgeRatio | `whitePixels/totalPixels` | Şekil/görüntü oranı |

#### Hu Momentleri (7 adet)

- Dönme, ölçek ve öteleme bağımsız
- Log-transform ile normalize: `-sign(h) × log₁₀(|h|)`
- Şekil tanımlayıcı olarak güçlü

#### Radyal Histogram (16 bin)

- Şekil merkezinden kontur noktalarına mesafe dağılımı
- Şeklin radyal simetrisini yakalar
- Daire için uniform, köşeli şekiller için tepe noktaları

### 2.4 ML Pipeline (ML.NET)

```
Özellik CSV
    ↓
[Label → Key Mapping]
    ↓
[Feature Concatenation] → 22 boyutlu vektör
    ↓
[MinMax Normalization]  → [0,1] aralığına
    ↓
[SdcaMaximumEntropy]    → Çok sınıflı sınıflandırıcı
    ↓
[Key → Label Mapping]
    ↓
Tahmin
```

**Algoritma**: Stochastic Dual Coordinate Ascent (SDCA)

- L1/L2 regularization ile aşırı öğrenmeyi önler
- Büyük veri setleri için optimize
- Maximum entropy (softmax) çıkış katmanı

---

## 3. Deneyler ve Sonuçlar

### 3.1 Dataset İstatistikleri

| Sınıf | Örnek Sayısı | Train | Test |
|-------|-------------|-------|------|
| Circle | 30 | 24 | 6 |
| Triangle | 30 | 24 | 6 |
| Square | 30 | 24 | 6 |
| **Toplam** | **90** | **72** | **18** |

### 3.2 Model Metrikleri

| Metrik | Değer | Açıklama |
|--------|-------|----------|
| MicroAccuracy | ~0.94 | Genel doğruluk |
| MacroAccuracy | ~0.94 | Sınıf dengeli doğruluk |
| LogLoss | ~0.18 | Kayıp fonksiyonu (düşük = iyi) |

### 3.3 Confusion Matrix (Örnek)

```
              Predicted
Actual     Circle  Triangle  Square
Circle        6        0        0
Triangle      0        5        1
Square        0        0        6
```

### 3.4 Özellik Analizi

**Compactness Değerleri (Ortalama)**:

| Sınıf | Compactness |
|-------|-------------|
| Circle | ~0.98 |
| Triangle | ~0.60 |
| Square | ~0.78 |

Bu değerler şekillerin ayırt edilebilirliğini destekler.

---

## 4. Karşılaşılan Sorunlar ve Çözümler

### 4.1 Gürültü Hassasiyeti

**Sorun**: Yüksek gürültü seviyeleri özellik çıkarımını bozuyordu.
**Çözüm**: Adaptif Gaussian blur ve morfolojik temizleme.

### 4.2 Döndürme Değişkenliği

**Sorun**: Farklı açılarda döndürülmüş şekillerin tanınması.
**Çözüm**: Hu momentleri dönme bağımsız özellikler sağlar.

### 4.3 Boyut Değişkenliği

**Sorun**: Farklı boyutlardaki şekillerin normalize edilmesi.
**Çözüm**: Normalize özellikler (compactness, radyal histogram) ve MinMax scaling.

---

## 5. Geliştirme Önerileri

### 5.1 Kısa Vadeli

1. **Daha fazla sınıf**: Pentagon, altıgen, yıldız eklenmesi
2. **Veri artırma**: Perspective transform, elastic deformation
3. **Cross-validation**: K-fold cross-validation ile model güvenilirliği

### 5.2 Orta Vadeli

1. **Deep Learning**: CNN tabanlı özellik çıkarımı (transfer learning)
2. **Ensemble Methods**: Birden fazla modelin birleştirilmesi
3. **Real-time Processing**: Kamera akışından canlı sınıflandırma

### 5.3 Uzun Vadeli

1. **Multi-shape Detection**: Tek görüntüde birden fazla şekil
2. **Object Detection**: YOLO/SSD ile şekil tespiti
3. **3D Shape Recognition**: Derinlik sensörleri ile 3B şekil tanıma

---

## 6. Sonuç

Bu projede, klasik bilgisayarlı görü teknikleri ile makine öğrenmesini birleştiren bir şekil sınıflandırma sistemi geliştirilmiştir.

**Başarılar**:

- %94+ doğruluk oranı
- Dönme ve ölçek bağımsız tanıma
- Modüler ve genişletilebilir mimari

**Kısıtlamalar**:

- Sadece 3 temel şekil
- Sentetik veri (gerçek dünya verisi yok)
- Tek şekil/görüntü varsayımı

Proje, görüntü işleme ve makine öğrenmesi temellerini gösteren eğitici bir çalışma olarak amacına ulaşmıştır.

---

## Kaynaklar

1. OpenCvSharp4 Documentation
2. ML.NET Documentation
3. MathNet.Numerics Documentation
4. Hu, M.K. "Visual Pattern Recognition by Moment Invariants" (1962)
5. Microsoft ML.NET Tutorials
