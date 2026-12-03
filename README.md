# Akıllı Zeytin Tarlası

Nesne Tabanlı Programlama dönem projesi. 6x6 parsele bölünmüş hayali bir zeytin tarlasında,
simüle sensör verileri (nem, N, P, K, demir, çinko, pH) izlenir, uyarı ve verim puanı üretilir,
sulama/takviye uygulanır.

## Durum
Geliştirme aşamasında: veri modeli, SQLite veritabanı, simülasyon, uyarı kuralları, CRUD işlemleri ve yapay zeka analiz servisi hazır.
Sırada DevExpress arayüzü var.

## Yapay zeka analizi
Anlık uyarılar eşik kurallarıyla üretilir. Toplu analiz için Google Gemini API kullanılır.
Anahtar kodda veya repoda tutulmaz, `GEMINI_API_KEY` ortam değişkeninden okunur
(model `GEMINI_MODEL` ile değiştirilebilir). Anahtar yoksa ya da bağlantı kurulamazsa
kural tabanlı analiz gösterilir.

## Teknolojiler
C#, .NET 10, Windows Forms, Entity Framework Core, SQLite, xUnit Google Gemini API (DevExpress eklenecek)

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
