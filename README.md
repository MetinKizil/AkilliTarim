# Akıllı Zeytin Tarlası

Zeytin yetiştiricisine **"bugün tarlada ne yapmalıyım?"** sorusunun cevabını veren masaüstü uygulaması.
6x6 parsele bölünmüş bir zeytin tarlasını simüle sensörlerle izler, sorunlu parselleri gösterir, gereken su ve
gübre miktarını hesaplar ve onayınızla uygular.

Nesne Tabanlı Programlama dersi dönem projesi (C#, Windows Forms, DevExpress).

![Bugün sayfası: tarla haritası, yapılacaklar listesi ve tarım danışmanı](docs/ekran/bugun.png)

## Özellikler

- **Canlı izleme:** Her parselin nem, azot, fosfor, potasyum, demir, çinko ve pH değeri dakikada bir ölçülür.
  Sensörler simüledir; normal, yağmurlu ve kurak hava seçilebilir.
- **Verim puanı ve uyarılar:** Her parsel 0-100 arası puan alır. İdeal aralığın dışına çıkan değerler "dikkat" veya
  "kritik" olarak işaretlenir.
- **Yapılacaklar listesi:** Sulama, takviye ve saha kontrolü gereken işler önem sırasıyla listelenir.
- **Tek parsel veya toplu işlem:** İhtiyacı olan parseller önerilen miktarla haritada işaretlenir, tek komutla uygulanır.
- **2B harita ve 3B tarla:** 3B görünüm fareyle döndürülür, yakınlaştırılır; parseller üzerinden seçilir.
- **Yapay zekâ danışmanı:** Google Gemini, ölçümleri ve saha notlarını yorumlayıp öncelikli işleri yazar.
- **Kayıtlar:** Saha notları eklenir, düzenlenir, silinir; işlem geçmişi parsele göre süzülür.
- **Raporlar:** Tarla raporu PDF (isteğe bağlı danışman değerlendirmesiyle) veya Excel olarak kaydedilir.

## Ekran görüntüleri

| Toplu sulama | 3B tarla ve parsel detayı |
|---|---|
| ![Sulanacak parseller haritada işaretli](docs/ekran/toplu-sulama.png) | ![3B tarla görünümü ve ölçüm tablosu](docs/ekran/tarla-3b.png) |
| **Sulama ve takviye önerileri** | **Tarım danışmanı (Gemini)** |
| ![Önerilen sulama ve takviye miktarları](docs/ekran/sulama-takviye.png) | ![Gemini tarafından yazılan tarla değerlendirmesi](docs/ekran/danisman.png) |

## Kurulum ve çalıştırma

### Gereksinimler

- Windows 10 veya 11
- Visual Studio 2026 (".NET masaüstü geliştirme" iş yükü) ve .NET 10 SDK
- **DevExpress WinForms 26.1** (lisans veya [30 günlük ücretsiz deneme](https://www.devexpress.com/products/try/)).
  Deneme sürümünde açılışta DevExpress'in bilgi penceresi çıkabilir; kapatıp devam edin.

### Adımlar

1. Repoyu klonlayın.
2. `AkilliTarim.slnx` dosyasını Visual Studio'da açın. NuGet paketleri ilk derlemede indirilir.
3. `AkilliTarim.UI` projesini başlangıç projesi yapıp **F5** ile çalıştırın.

Komut satırından:

```powershell
dotnet run --project AkilliTarim.UI
```

Veritabanı için kurulum gerekmez. İlk açılışta `%LOCALAPPDATA%\AkilliTarim\tarim.db` dosyası oluşturulur ve
36 parsel örnek değerlerle doldurulur. Sıfırdan başlamak için uygulamayı kapatıp bu dosyayı silin.

### Yapay zekâ anahtarı (isteğe bağlı)

Anahtar kodda veya repoda tutulmaz, `GEMINI_API_KEY` ortam değişkeninden okunur.
[Google AI Studio](https://aistudio.google.com/apikey)'dan aldığınız anahtarı şöyle tanımlayın:

```powershell
setx GEMINI_API_KEY "anahtarınız"
```

Ardından Visual Studio'yu ve uygulamayı yeniden başlatın. Varsayılan model `gemini-3.5-flash-lite`;
`GEMINI_MODEL` değişkeniyle değiştirilebilir. Anahtar yoksa veya Gemini'ye ulaşılamazsa uygulama kendi kural tabanlı
analizini gösterir, yani internetsiz de çalışır.

## Teknolojiler

| Alan | Kullanılan |
|---|---|
| Dil ve platform | C#, .NET 10, Windows Forms |
| Arayüz | DevExpress WinForms 26.1 (Grid, Accordion, Chart, RichEdit, Printing), 3B görünüm için WPF |
| Veritabanı | SQLite, Entity Framework Core 10 |
| Yapay zekâ | Google Gemini API (`HttpClient` ile) |
| Test | xUnit |

## Mimari

| Proje | Görev |
|---|---|
| `AkilliTarim.Core` | Modeller, arayüzler, iş kuralları, yapay zekâ servisleri |
| `AkilliTarim.Data` | EF Core ile SQLite veri erişimi |
| `AkilliTarim.UI` | DevExpress arayüzü: sayfalar, formlar, harita kontrolleri, raporlar |
| `AkilliTarim.Tests` | Birim ve veritabanı testleri |

Arayüz ve veri katmanı Core'a bağlıdır; Core hiçbirine bağlı değildir.

### Nesne tabanlı tasarım

| Kavram | Projedeki örnek |
|---|---|
| Soyut sınıf, kalıtım | `Mudahale` → `Sulama`, `Takviye`; `Sayfa` → menüdeki sayfalar |
| Arayüz, çok biçimlilik | `ITarlaDanismani` (Gemini, kural tabanlı, yedekli); `ITarlaGorunumu` (2B, 3B); `ITarlaDeposu`; `ISensorKaynagi` |
| Kapsülleme | `Parsel`, `Gozlem` ve `ParametreAraligi` geçersiz değeri kabul etmez |
| Generic sınıf | `ListeSayfasi<TSatir>`: işlem geçmişi ve saha notlarının ortak temeli |
| Olaylar (gözlemci deseni) | `TarlaOturumu` değişince açık sayfalar kendini yeniler |

### Veritabanı

```mermaid
erDiagram
    Parseller ||--o{ Olcumler : "ölçülür"
    Parseller ||--o{ Mudahaleler : "uygulanır"
    Parseller ||--o{ Gozlemler : "not edilir"
    Parseller {
        int Id PK
        int Numara UK
        int Satir
        int Sutun
        int AgacSayisi
        string Not
    }
    Olcumler {
        int Id PK
        int ParselId FK
        datetime Zaman
        double Nem
        double Azot
        double Fosfor
        double Potasyum
        double Demir
        double Cinko
        double PH
    }
    Mudahaleler {
        int Id PK
        int ParselId FK
        string Tip "Sulama veya Takviye"
        int Mineral "yalnız Takviye"
        double Miktar
        datetime Zaman
    }
    Gozlemler {
        int Id PK
        int ParselId FK
        datetime Tarih
        string Aciklama
    }
    Araliklar {
        int Id PK
        int Tur UK
        double Min
        double Max
        string Birim
    }
```

`Araliklar` her ölçüm türünün ideal alt ve üst sınırını tutar, bu yüzden parsellere bağlı değildir.

## Testler

```powershell
dotnet test AkilliTarim.Tests
```

Testler uyarı ve puan kurallarını, müdahale hesaplarını, veritabanı işlemlerini ve yapay zekâ yedekleme davranışını denetler.

## Rapor ve sunum

Proje raporu [docs/rapor](docs/rapor) klasöründedir (Word ve PDF).
Proje sunumu [docs/sunum](docs/sunum) klasöründedir (PowerPoint ve PDF; konuşma notları slaytlarda).

## Notlar

- Sensör verileri simüledir; ideal aralıklar gösterim amaçlı yaklaşık değerlerdir, gerçek tarım tavsiyesi değildir.
- Geliştirme sırasında yapay zekâ araçlarından kod yardımı alınmıştır.
