using UnityEngine;

/// <summary>
/// Level bitince oyuncunun önünde açılan sonuç paneli:
/// başlık, yıldızlar, puan, açıklama ve Sonraki / Tekrar / Menü butonları.
/// Butonlar EtkilesimNesnesi'dir; sahne kurucu OyunYoneticisi'ne bağlar.
/// </summary>
public class SonucPaneli : MonoBehaviour
{
    public GameObject icerik;
    public TMPro.TextMeshPro baslik;
    public TMPro.TextMeshPro yildizYazisi;
    public TMPro.TextMeshPro govdeYazisi;
    public EtkilesimNesnesi sonrakiButonu;
    public EtkilesimNesnesi tekrarButonu;
    public EtkilesimNesnesi menuButonu;
    public float uzaklik = 1.5f;
    public Renderer[] yildizlar = new Renderer[0];

    void Awake()
    {
        if (icerik != null) icerik.SetActive(false);
    }

    public void Goster(bool basarili, int yildiz, int puan, bool rekor, string aciklama, bool sonrakiVar)
    {
        PanelYerlesimi.OnuneGetir(transform, uzaklik, -0.1f);
        if (icerik != null) icerik.SetActive(true);
        OnuAc();

        if (baslik != null)
        {
            baslik.text = basarili ? "TEBRİKLER!" : "BAŞARISIZ";
            baslik.color = basarili ? new Color(0.45f, 0.95f, 0.5f) : new Color(1f, 0.45f, 0.4f);
        }
        if (yildizYazisi != null)
        {
            yildizYazisi.text = "";
            for (int i = 0; i < yildizlar.Length; i++)
            {
                if (yildizlar[i] == null) continue;
                yildizlar[i].enabled = basarili;
                yildizlar[i].material.color = i < yildiz ? new Color(1f, 0.74f, 0.20f) : new Color(0.20f, 0.23f, 0.28f);
            }
        }
        if (govdeYazisi != null)
        {
            govdeYazisi.text = Karne.SatirlaraBol(aciklama, 52)
                + "\nPuan: " + puan + (rekor ? "  <color=#FFB238>Yeni rekor!</color>" : "")
                + "     Zorluk: " + Ilerleme.ZorlukAdi;
        }

        OyunYoneticisi oyun = OyunYoneticisi.Ornek;
        if (govdeYazisi != null && oyun != null) govdeYazisi.text += Karne.SonucOzeti(oyun.levelNo, 4);
        bool sonLevel = oyun != null && oyun.levelNo >= Ilerleme.LevelSayisi;
        PanelYerlesimi.ButonAyarla(sonrakiButonu, sonLevel ? "KARNE" : "SONRAKİ", sonrakiVar);
    }

    /// Panelin içine ya da önüne giren kişiler görüşü kapatmasın.
    void OnuAc()
    {
        OyuncuDurumu o = OyuncuDurumu.Ornek;
        if (o == null || o.kafa == null) return;
        Vector3 a = o.KafaKonumu, b = transform.position;
        a.y = b.y = 0f;
        Vector3 yon = (b - a).normalized;
        for (int i = Insan.Hepsi.Count - 1; i >= 0; i--)
        {
            Insan k = Insan.Hepsi[i];
            k.Dur();
            Vector3 p = k.transform.position;
            p.y = 0f;
            float u = Vector3.Dot(p - a, yon);
            if (u > -0.2f && u < Vector3.Distance(a, b) + 0.5f && (p - a - yon * u).magnitude < 0.95f) k.gameObject.SetActive(false);
        }
    }
}
