# Katip - Speech-to-Text ve Text-to-Speech

Yazılı metni sese, mikrofondan alınan konuşmayı metne dönüştüren Windows Forms uygulaması.

## Kullanılan Teknolojiler / NuGet Paketleri
- C#, .NET 8, Windows Forms
- NuGet: `System.Speech` 8.0.0 (metin okuma)
- NuGet: `Vosk` 0.3.38 (konuşma tanıma), `NAudio` 2.2.1 (mikrofon)
- Vosk küçük modelleri: Türkçe ve İngilizce (Apache 2.0)

## Kurulum ve Çalıştırma
1. Windows üzerinde Visual Studio 2022 (".NET masaüstü geliştirme" iş yükü) ve .NET 8 SDK kurulu olmalıdır.
2. Depoyu klonlayın.
3. `.csproj` dosyasını Visual Studio ile açın.
4. `F5` ile derleyip çalıştırın. (Terminalden: proje klasöründe `dotnet run`)

**Gereksinimler**
- 64 bit Windows, hoparlör ve mikrofon
- Windows ayarlarında masaüstü uygulamaları için mikrofon izni
- İlk derlemede NuGet paketleri için internet bağlantısı

**Dil modelleri (derlemeden önce)**
- Dil modellerinin aktif olmaması durumunda
1. İndirin: [Türkçe model](https://alphacephei.com/vosk/models/vosk-model-small-tr-0.3.zip) (35 MB) ve [İngilizce model](https://alphacephei.com/vosk/models/vosk-model-small-en-us-0.15.zip) (40 MB).
2. İki zip dosyasını projedeki `models` klasörüne çıkarın:

```
models/
  vosk-model-small-tr-0.3/
  vosk-model-small-en-us-0.15/
```

Proje ve model klasörü yolunda Türkçe karakter kullanmayın. Konuşma tanıma modeller indirildikten sonra internetsiz çalışır. Konuşma dili için Windows tanıma motoru gerekmez.

## Temel Özellikler
- Metni sesli okuma: Başlat, Duraklat/Devam, Durdur, Temizle
- Mikrofondaki Türkçe veya İngilizce konuşmayı metne aktarma (dil seçimi)
- Mikrofon/motor hatalarında anlaşılır mesaj
- Aktif işlemi gösteren durum çubuğu
- Açılışta mikrofon kullanımı için onay isteme; erişim sorununda Windows mikrofon ayarlarını açma seçeneği
- Mikrofon ses seviyesi göstergesi
- Kilim motifli, Türk kültürü temalı sade arayüz

## Ekran Görüntüleri
![alt text](<Ekran görüntüsü 2026-11-29 103016.png>)

## Bilinen Sınırlamalar / Geliştirme Notları
- `System.Speech` yalnızca Windows'ta çalışır.
- Açılıştaki onay penceresi uygulamanın kendi penceresidir; Windows gizlilik ayarının yerine geçmez. Onay her açılışta yeniden sorulur.
- Küçük Vosk modelleri sözcükleri yanlış tanıyabilir; noktalama ve büyük harf eklemez.
- Dil otomatik algılanmaz; dinlemeden önce seçilmelidir.
- Türkçe metnin doğru okunması, bu kütüphanenin görebildiği bir Türkçe ses yüklü olmasına bağlıdır.

## Öğrenci Bilgileri
- Ad Soyad: SelimYagbasan
- Öğrenci Numarası: 250541111
- Ders: Nesne Tabanlı Programlama (YMH 219)
