namespace AkilliTarim.Core.Modeller;

public record Uyari(int ParselNumara, OlcumTuru Tur, UyariSeviyesi Seviye, string Mesaj);

public record ParselDurumu(Parsel Parsel, SensorOlcum Olcum, int VerimPuani, IReadOnlyList<Uyari> Uyarilar);
