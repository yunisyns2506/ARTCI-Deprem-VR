using UnityEngine;

/// <summary>
/// Duvara asılı diegetik görev panosu (referans videodaki gibi).
/// Her görev satırı tamamlanınca sıcak kehribar/gri renkten parlak YEŞİLE döner
/// ve başında [✓] işareti görünür.
/// </summary>
public class GorevPanosu : MonoBehaviour
{
    public TMPro.TextMeshPro baslikYazisi;
    public TMPro.TextMeshPro asamaYazisi;
    public TMPro.TextMeshPro[] satirYazilari = new TMPro.TextMeshPro[0];
    public Renderer[] satirArkalari = new Renderer[0];
    public Gorev[] gorevler = new Gorev[0];

    Material aktifMat;
    Material tamamMat;
    Material bekleyenMat;

    void Awake()
    {
        Shader sh = Shader.Find("Universal Render Pipeline/Unlit");
        if (sh == null) sh = Shader.Find("Unlit/Color");
        aktifMat = new Material(sh) { color = new Color(0.68f, 0.54f, 0.30f, 1f) };
        tamamMat = new Material(sh) { color = new Color(0.16f, 0.58f, 0.30f, 1f) };
        bekleyenMat = new Material(sh) { color = new Color(0.18f, 0.21f, 0.26f, 1f) };
    }

    void Update()
    {
        OyunYoneticisi oyun = OyunYoneticisi.Ornek;
        if (asamaYazisi != null && oyun != null)
        {
            string asamaAd = "HAZIRLIK";
            if (oyun.asama == OyunAsamasi.Deprem) asamaAd = "DEPREM! ÇÖK-KAPAN-TUTUN";
            else if (oyun.asama == OyunAsamasi.Tahliye) asamaAd = "TAHLİYE";
            else if (oyun.asama == OyunAsamasi.Soru) asamaAd = "DEĞERLENDİRME";
            else if (oyun.asama == OyunAsamasi.Basarili) asamaAd = "TAMAMLANDI";
            else if (oyun.asama == OyunAsamasi.Basarisiz) asamaAd = "BAŞARISIZ";
            asamaYazisi.text = "AŞAMA: " + asamaAd;
        }

        bool ilkAktifBulundu = false;
        for (int i = 0; i < gorevler.Length && i < satirYazilari.Length; i++)
        {
            Gorev g = gorevler[i];
            if (g == null) continue;
            bool bitti = g.tamamlandi;
            if (satirYazilari[i] != null)
                satirYazilari[i].text = (bitti ? "[✓] " : "[ ] ") + g.baslik;
            if (i < satirArkalari.Length && satirArkalari[i] != null)
            {
                if (bitti) satirArkalari[i].sharedMaterial = tamamMat;
                else if (!ilkAktifBulundu) { satirArkalari[i].sharedMaterial = aktifMat; ilkAktifBulundu = true; }
                else satirArkalari[i].sharedMaterial = bekleyenMat;
            }
        }
    }
}
