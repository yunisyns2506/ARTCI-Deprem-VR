using UnityEngine;

/// <summary>
/// Level bitince oyuncunun önünde açılan sonuç paneli:
/// başlık, kısa değerlendirme ve Sonraki / Tekrar / Menü butonları.
/// Butonlar EtkilesimNesnesi'dir; sahne kurucu OyunYoneticisi'ne bağlar.
/// </summary>
public class SonucPaneli : MonoBehaviour
{
    public GameObject icerik;
    public TMPro.TextMeshPro baslik;
    public TMPro.TextMeshPro govdeYazisi;
    public EtkilesimNesnesi sonrakiButonu;
    public EtkilesimNesnesi tekrarButonu;
    public EtkilesimNesnesi menuButonu;
    public float uzaklik = 1.5f;

    void Awake()
    {
        if (icerik != null) icerik.SetActive(false);
    }

    public void Goster(bool basarili, string aciklama, bool sonrakiVar)
    {
        PanelYerlesimi.OnuneGetir(transform, uzaklik, -0.1f);
        if (icerik != null) icerik.SetActive(true);
        OnuAc();

        if (baslik != null)
        {
            baslik.text = basarili ? "BÖLÜM TAMAMLANDI" : "TEKRAR DENEYELİM";
            baslik.color = basarili ? new Color(0.45f, 0.95f, 0.5f) : new Color(1f, 0.70f, 0.22f);
        }
        OyunYoneticisi oyun = OyunYoneticisi.Ornek;
        if (govdeYazisi != null)
            govdeYazisi.text = Karne.SatirlaraBol(aciklama, 52) + (oyun != null ? Karne.SonucOzeti(oyun.levelNo, 3, 4) : "");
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
