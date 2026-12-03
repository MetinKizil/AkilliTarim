# Akıllı Zeytin Tarlası

Nesne Tabanlı Programlama dönem projesi. 6x6 parsele bölünmüş hayali bir zeytin tarlasında,
simüle sensör verileri (nem, N, P, K, demir, çinko, pH) izlenir, uyarı ve verim puanı üretilir,
sulama/takviye uygulanır.

## Durum
Geliştirme aşamasında: veri modeli, SQLite veritabanı, simülasyon ve uyarı kuralları hazır.
Sırada DevExpress arayüzü ve yapay zeka analizi var.

## Teknolojiler
C#, .NET 10, Windows Forms, Entity Framework Core, SQLite, xUnit (DevExpress ve Gemini API eklenecek)

## Katmanlar
| Proje | Görev |
|---|---|
| AkilliTarim.Core | Modeller, arayüzler, iş mantığı |
| AkilliTarim.Data | SQLite veri erişimi |
| AkilliTarim.UI | Masaüstü arayüzü |
| AkilliTarim.Tests | Testler |

## Çalıştırma
```
dotnet test
dotnet run --project AkilliTarim.UI
```
Veritabanı ilk açılışta `%LOCALAPPDATA%\AkilliTarim\tarim.db` olarak oluşturulur.

## Yapay zeka kullanımı
Geliştirme sırasında yapay zeka araçlarından kod yardımı alınmıştır.
