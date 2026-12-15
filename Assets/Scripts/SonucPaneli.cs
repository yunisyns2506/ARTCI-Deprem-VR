using UnityEngine;

/// <summary>
/// Level bitince oyuncunun önünde açılan sonuç paneli:
/// başlık, yıldızlar, puan, açıklama ve Sonraki / Tekrar / Menü butonları.
/// Butonlar EtkilesimNesnesi'dir; sahne kurucu OyunYoneticisi'ne bağlar.
/// </summary>
public class SonucPaneli : MonoBehaviour
{
    public GameObject icerik;
    public TextMesh baslik;
    public TextMesh yildizYazisi;
    public TextMesh govdeYazisi;
    public EtkilesimNesnesi sonrakiButonu;
    public EtkilesimNesnesi tekrarButonu;
    public EtkilesimNesnesi menuButonu;
    public float uzaklik = 1.6f;

    void Awake()
    {
        if (icerik != null) icerik.SetActive(false);
    }

    public void Goster(bool basarili, int yildiz, int puan, bool rekor, string aciklama, bool sonrakiVar)
    {
        PanelYerlesimi.OnuneGetir(transform, uzaklik, -0.1f);
        if (icerik != null) icerik.SetActive(true);

        if (baslik != null)
        {
            baslik.text = basarili ? "TEBRİKLER!" : "BAŞARISIZ";
            baslik.color = basarili ? new Color(0.45f, 0.95f, 0.5f) : new Color(1f, 0.45f, 0.4f);
        }
        if (yildizYazisi != null)
        {
            string y = "";
            for (int i = 0; i < 3; i++) y += i < yildiz ? "* " : "- ";
            yildizYazisi.text = basarili ? y.Trim() + "\n" + yildiz + " / 3 YILDIZ" : "";
        }
        if (govdeYazisi != null)
        {
            govdeYazisi.text = Karne.SatirlaraBol(aciklama, 34)
                + "\n\nPUAN: " + puan + (rekor ? "   (YENİ REKOR!)" : "")
                + "\nZorluk: " + Ilerleme.ZorlukAdi;
        }

        OyunYoneticisi oyun = OyunYoneticisi.Ornek;
        bool sonLevel = oyun != null && oyun.levelNo >= Ilerleme.LevelSayisi;
        PanelYerlesimi.ButonAyarla(sonrakiButonu, sonLevel ? "KARNE" : "SONRAKİ", sonrakiVar);
    }
}
