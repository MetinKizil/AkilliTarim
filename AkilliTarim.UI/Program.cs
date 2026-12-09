using System.IO;
using AkilliTarim.Core.Servisler;
using AkilliTarim.Data;

namespace AkilliTarim.UI;

static class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();
        DevExpress.LookAndFeel.UserLookAndFeel.Default.SetSkinStyle(DevExpress.LookAndFeel.SkinStyle.WXI);
        try
        {
            string klasor = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AkilliTarim");
            Directory.CreateDirectory(klasor);
            var secenekler = VeritabaniKurucu.Secenekler(Path.Combine(klasor, "tarim.db"));
            VeritabaniKurucu.Hazirla(secenekler, Random.Shared);

            var servis = new TarlaServisi(new EfTarlaDeposu(secenekler), new SimuleSensor(Random.Shared));
            Application.Run(new AnaForm(servis));
        }
        catch (Exception hata)
        {
            MessageBox.Show($"Uygulama başlatılamadı:\n{hata.Message}", "Akıllı Tarım",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
