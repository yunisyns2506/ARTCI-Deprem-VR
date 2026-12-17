using TMPro;
using UnityEngine;

/// <summary>
/// Koridor duvarındaki büyük görev panosu. Solda deprem öncesi, sağda sarsıntı ve sonrası.
/// Biten görevin satırı yeşile döner ve onay işareti belirir; üstte aşama ve kalan süre yazar.
/// </summary>
public class GorevPanosu : MonoBehaviour
{
    [System.Serializable]
    public class Satir
    {
        public Gorev gorev;
        public Renderer arka;
        public TextMeshPro yazi;
        public GameObject onay;
        [HideInInspector] public int durum = -1;
        [HideInInspector] public string son;
    }

    public TextMeshPro asamaYazisi;
    public TextMeshPro sureYazisi;
    public Satir[] satirlar = new Satir[0];

    static readonly Color Bitti = new Color(0.180f, 0.545f, 0.341f), Aktif = new Color(0.13f, 0.27f, 0.42f), Bekleyen = new Color(0.085f, 0.11f, 0.15f);
    static readonly int Renk = Shader.PropertyToID("_BaseColor");
    MaterialPropertyBlock blok;
    float bekle;

    void Update()
    {
        bekle -= Time.deltaTime;
        OyunYoneticisi oyun = OyunYoneticisi.Ornek;
        if (bekle > 0f || oyun == null) return;
        bekle = 0.2f;
        if (blok == null) blok = new MaterialPropertyBlock();

        bool once = oyun.asama == OyunAsamasi.Hazirlik;
        asamaYazisi.text = oyun.KesifSuruyor ? "GÜVENLİ ALANLARI ÖĞREN" : once ? "DEPREM ÖNCESİ" : oyun.asama == OyunAsamasi.Deprem ? "ÇÖK – KAPAN – TUTUN" : oyun.asama == OyunAsamasi.Tahliye ? "TAHLİYE" : "DEĞERLENDİRME";
        asamaYazisi.color = oyun.asama == OyunAsamasi.Deprem ? new Color(1f, 0.42f, 0.32f) : new Color(1f, 0.80f, 0.36f);
        int sn = Mathf.Max(0, Mathf.CeilToInt(oyun.kalanSure));
        sureYazisi.text = !oyun.OyunSuruyor || oyun.asama == OyunAsamasi.Tahliye && oyun.tahliyeSuresi <= 0f ? "" : sn / 60 + ":" + (sn % 60).ToString("00");

        for (int i = 0; i < satirlar.Length; i++)
        {
            Satir s = satirlar[i];
            if (s.gorev == null) continue;
            int d = s.gorev.tamamlandi ? 2 : s.gorev.hazirlikta == once ? 1 : 0;
            if (s.son != s.gorev.baslik) s.yazi.text = s.son = s.gorev.baslik;
            if (d == s.durum) continue;
            s.durum = d;
            blok.SetColor(Renk, d == 2 ? Bitti : d == 1 ? Aktif : Bekleyen);
            s.arka.SetPropertyBlock(blok);
            s.yazi.color = d == 0 ? new Color(0.72f, 0.78f, 0.84f) : Color.white;
            s.onay.SetActive(d == 2);
        }
    }
}
