using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Ana menü: level seçimi (kilitli/açık, yıldızlar), zorluk, oyun modu (VR / masaüstü),
/// Deprem Karnesi ve ilerlemeyi sıfırlama. Butonlar EtkilesimNesnesi'dir.
/// </summary>
public class AnaMenuYoneticisi : MonoBehaviour
{
    public GameObject anaPanel;
    public EtkilesimNesnesi[] levelButonlari = new EtkilesimNesnesi[4];
    public EtkilesimNesnesi zorlukButonu;
    public EtkilesimNesnesi modButonu;
    public EtkilesimNesnesi karneButonu;
    public EtkilesimNesnesi sifirlaButonu;
    public TMPro.TextMeshPro bilgiYazisi;

    [Header("Karne paneli")]
    public GameObject karnePaneli;
    public TMPro.TextMeshPro karneYazisi;

    float sifirlaOnaySayaci;

    void Start()
    {
        Guncelle();
        if (karnePaneli != null) karnePaneli.SetActive(false);
        if (Ilerleme.MenudeKarneGoster)
        {
            Ilerleme.MenudeKarneGoster = false;
            KarneAc();
        }
    }

    void Update()
    {
        if (sifirlaOnaySayaci > 0f)
        {
            sifirlaOnaySayaci -= Time.deltaTime;
            if (sifirlaOnaySayaci <= 0f) Guncelle();
        }
    }

    void Guncelle()
    {
        for (int i = 0; i < levelButonlari.Length; i++)
        {
            int level = i + 1;
            bool acik = Ilerleme.LevelAcikMi(level);
            string yazi = Ilerleme.LevelBasliklari[level].ToUpper();
            if (!acik) yazi += "\nKİLİTLİ";
            else
            {
                int y = Ilerleme.Yildiz(level);
                string yildiz = "";
                for (int k = 0; k < 3; k++) yildiz += k < y ? "* " : "- ";
                yazi += "\n" + yildiz.Trim() + "   En iyi: " + Ilerleme.EnIyiPuan(level);
            }
            PanelYerlesimi.ButonAyarla(levelButonlari[i], yazi, acik);
        }
        PanelYerlesimi.ButonAyarla(zorlukButonu, "ZORLUK: " + Ilerleme.ZorlukAdi.ToUpper(), true);
        PanelYerlesimi.ButonAyarla(modButonu, "MOD: " + (Ilerleme.MasaustuModu ? "MASAÜSTÜ" : "VR GÖZLÜK"), true);
        PanelYerlesimi.ButonAyarla(karneButonu, "DEPREM KARNESİ", true);
        PanelYerlesimi.ButonAyarla(sifirlaButonu, "İLERLEMEYİ SIFIRLA", true);

        if (bilgiYazisi != null)
        {
            int toplamYildiz = 0;
            for (int l = 1; l <= Ilerleme.LevelSayisi; l++) toplamYildiz += Ilerleme.Yildiz(l);
            bilgiYazisi.text = "Toplam yıldız: " + toplamYildiz + " / " + (Ilerleme.LevelSayisi * 3)
                + "\nKolay: daha uzun süre, daha az hasar.  Zor: daha şiddetli deprem.";
        }
    }

    public void LevelSec(int level)
    {
        if (!Ilerleme.LevelAcikMi(level)) return;
        SceneManager.LoadScene(Ilerleme.SahneAdlari[level]);
    }

    public void ZorlukDegistir()
    {
        Ilerleme.Zorluk = (Ilerleme.Zorluk + 1) % 3;
        Guncelle();
    }

    public void ModDegistir()
    {
        Ilerleme.MasaustuModu = !Ilerleme.MasaustuModu;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);   // yeni mod hemen uygulansın
    }

    public void KarneAc()
    {
        if (karneYazisi != null) karneYazisi.text = "DEPREM KARNESİ\n\n" + Karne.MetinOlustur(60);
        if (karnePaneli != null) karnePaneli.SetActive(true);
        if (anaPanel != null) anaPanel.SetActive(false);
    }

    public void KarneKapat()
    {
        if (karnePaneli != null) karnePaneli.SetActive(false);
        if (anaPanel != null) anaPanel.SetActive(true);
        Guncelle();
    }

    public void Sifirla()
    {
        if (sifirlaOnaySayaci <= 0f)
        {
            sifirlaOnaySayaci = 4f;
            PanelYerlesimi.ButonAyarla(sifirlaButonu, "EMİN MİSİN? TEKRAR BAS", true);
            return;
        }
        sifirlaOnaySayaci = 0f;
        Ilerleme.Sifirla();
        Guncelle();
    }

    public void Cik()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
