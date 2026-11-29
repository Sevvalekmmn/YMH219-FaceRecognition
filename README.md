# YMH219 - OpenCV ile Yüz Algılama ve Tanıma

Nesne Tabanlı Programlama dersi kapsamında geliştirilmiş, OpenCvSharp kullanan
bir Windows Forms uygulaması. Kameradan veya seçilen görüntü dosyasından yüz
bölgelerini algılar, dikdörtgen ile işaretler ve yerel örnek kümesi üzerinde
eğitilen LBPH modeli ile kişi etiketi tahmin eder.

![Yüz tanıma](docs/screenshots/02-yuz-tanima.png)

## Kullanılan Teknolojiler

- C# / .NET 10 (`net10.0-windows`)
- Windows Forms (`PictureBox` ile görüntü gösterimi)
- **OpenCvSharp4** (NuGet) — OpenCV'nin .NET sarmalayıcısı
- **OpenCvSharp4.Extensions** — `Mat` ↔ `Bitmap` dönüşümü
- **OpenCvSharp4.runtime.win** — Windows yerel kütüphaneleri
- Haar Cascade (`haarcascade_frontalface_default.xml`) ile yüz algılama
- LBPH (Local Binary Patterns Histograms) ile yüz tanıma

## Kurulum ve Çalıştırma

```bash
git clone https://github.com/<kullanici-adin>/YMH219-FaceRecognition.git
cd YMH219-FaceRecognition
dotnet restore
dotnet run
```

Proje **x64** olarak yapılandırılmıştır (OpenCV yerel kütüphaneleri nedeniyle).
Visual Studio ile `YMH219.FaceRecognition.csproj` dosyasını açıp **F5** ile
çalıştırabilirsiniz.

## Kullanım

1. **Kamerayı Başlat** ile web kamerasını açın veya **Görüntü Seç** ile bir
   fotoğraf yükleyin.
2. Algılanan yüzler yeşil dikdörtgen ile işaretlenir.
3. **Etiket (kişi adı)** alanına isim yazıp **Örnek Ekle** ile o yüzü örnek
   kümesine kaydedin. Her kişi için birkaç farklı örnek ekleyin.
4. En az **iki farklı etiket** için örnek ekledikten sonra **Modeli Eğit**
   butonuna basın.
5. Bundan sonra yüzler etiket ve güven skoru ile gösterilir.

Örnekler `samples/<Etiket>/*.png` klasörlerinde, eğitilmiş model
`models/face_model.yml` dosyasında saklanır.

## Uygulamanın Temel Özellikleri

- Kameradan canlı görüntü veya dosyadan görüntü işleme.
- Haar Cascade ile yüz algılama ve dikdörtgen ile işaretleme.
- LBPH ile yerel örnek kümesinden eğitim ve etiket tahmini.
- Algılanan/tahmin edilen etiket ve güven skoru arayüzde gösterilir.
- Kamera Başlat / Durdur ve Görüntü Seç işlevleri.
- Kamera veya model dosyası bulunamadığında anlaşılır hata mesajı.
- `OpenCVException`, `IOException` ve yetki hataları için hata yönetimi.

## Sınıf Tasarımı

| Sınıf | Sorumluluk |
| --- | --- |
| `MainForm` | Arayüz, kamera döngüsü, çizim ve kullanıcı etkileşimi |
| `FaceDetectionService` | Haar Cascade ile yüz algılama |
| `FaceRecognitionService` | Örnek kaydetme, LBPH eğitimi, tahmin ve model yükleme/kaydetme |
| `DemoDataBuilder` | Demo örnek kümesini ve modeli üretme aracı |

## Ekran Görüntüleri

### Yüz algılama
![Yüz algılama](docs/screenshots/01-yuz-algilama.png)

### Yüz tanıma (LBPH)
![Yüz tanıma](docs/screenshots/02-yuz-tanima.png)

## Demo Verisi ve Kaynak Bilgisi

Depoda çalışır durumda bir tanıma demosu bulunması için `docs/demo/` altında iki
kamuya açık portre fotoğrafı ve bunlardan üretilmiş örnek yüz kümesi yer alır:

- `obama.jpg`, `biden.jpg`: resmî Beyaz Saray portreleri (kamu malı),
  [ageitgey/face_recognition](https://github.com/ageitgey/face_recognition)
  örnekleri üzerinden alınmıştır.
- `samples/` altındaki görüntüler bu fotoğraflardan otomatik üretilmiştir
  (`--prepare-samples` aracı).

Kendi demo kümenizi oluşturmak için:

```bash
dotnet run -- --prepare-samples docs/demo
```

## Kapsam ve Güvenlik Sınırı

Bu çalışma yalnızca ders kapsamında, yerel ve gönüllü örneklerle yapılmıştır.
Görüntüler ağ üzerinden gönderilmez, arka planda toplanmaz ve gerçek kişilerin
izinsiz takibi için kullanılmaz.

## Bilinen Sınırlamalar / Geliştirme Notları

- Haar Cascade yüzleri önden ve yeterli ışıkta daha iyi algılar; profil
  görüntülerde başarı oranı düşer.
- LBPH, ışık ve poz değişimlerine duyarlıdır; kişi başına birden fazla örnek
  eklenmesi doğruluğu artırır.
- Tanıma güven skoru 100 üzerinden gösterilir; düşük skorlar "bilinmeyen"
  olarak değerlendirilebilir.
- Aynı karede birden fazla yüz işaretlenir, ancak örnek ekleme en büyük yüzü
  kullanır.

## Öğrenci Bilgileri

- **Ad Soyad:** _(doldurulacak)_
- **Öğrenci No:** _(doldurulacak)_
- **Ders:** YMH 219 - Nesne Tabanlı Programlama
