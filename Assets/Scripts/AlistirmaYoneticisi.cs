using UnityEngine;

/// <summary>
/// Ana menüdeki kısa alıştırma bölümü. Oyuncuya sırayla öğretir:
///   1) Yeşil daireye git (ışınlan / yürü)
///   2) Masadaki feneri al ve yak (tutma + tetik)
///   3) Masanın altına eğil (gerçekten çömel)
///   4) Butona bas (ışınla seçim)
/// </summary>
public class AlistirmaYoneticisi : MonoBehaviour
{
    public Transform baslangicNoktasi;
    public Transform menuNoktasi;
    public Transform hedefDaire;
    public float daireYaricapi = 0.8f;
    public ElAleti fener;
    public Bolge masaAlti;
    public TMPro.TextMeshPro tabela;
    public GameObject tamamIsareti;

    [Header("Durum (otomatik)")]
    public int adim;   // 0 = başlamadı, 1-4 adımlar, 5 = bitti

    static readonly string[] Yonergeler =
    {
        "",
        "ADIM 1 / 4 · HAREKET\n\nYerdeki YEŞİL DAİREYE git.\n\nVR: sağ çubuğu it, ışını daireye tut, bırak (ışınlan)\nya da sol çubukla yürü.\nMasaüstü: W A S D",
        "ADIM 2 / 4 · TUTMA\n\nMasadaki EL FENERİNİ al ve yak.\n\nVR: ışını fenere tut, YAN TUŞA (kavrama) bas = tut,\nTETİĞE bas = yak.\nMasaüstü: fenere bak, E = al, sol tık = yak",
        "ADIM 3 / 4 · EĞİLME\n\nYemek masasının ALTINA gir.\n\nVR: gerçekten çömel, başını masanın altına sok.\nMasaüstü: C tuşunu basılı tut ve yürü.",
        "ADIM 4 / 4 · SEÇME\n\nYeşil butona BAS.\n\nVR: ışını butona tut, YAN TUŞA bas.\nMasaüstü: butona bak, sol tık.",
        "ALIŞTIRMA TAMAM!\n\nArtık hazırsın.\n\"MENÜYE DÖN\" butonuna basıp\nLevel 1'den başlayabilirsin."
    };

    void Start()
    {
        Yaz();
    }

    public void Baslat()
    {
        if (baslangicNoktasi != null) OyuncuSecici.Isinla(baslangicNoktasi.position, baslangicNoktasi.eulerAngles.y);
        adim = 1;
        if (tamamIsareti != null) tamamIsareti.SetActive(false);
        Yaz();
    }

    public void MenuyeDon()
    {
        if (menuNoktasi != null) OyuncuSecici.Isinla(menuNoktasi.position, menuNoktasi.eulerAngles.y);
    }

    public void ButonaBasildi()
    {
        if (adim == 4) Ilerle();
    }

    void Update()
    {
        OyuncuDurumu oyuncu = OyuncuDurumu.Ornek;
        if (oyuncu == null || adim < 1 || adim > 3) return;

        if (adim == 1 && hedefDaire != null)
        {
            Vector3 fark = oyuncu.AyakKonumu - hedefDaire.position;
            fark.y = 0f;
            if (fark.magnitude <= daireYaricapi) Ilerle();
        }
        else if (adim == 2 && fener != null)
        {
            if (fener.elde && fener.acik) Ilerle();
        }
        else if (adim == 3 && masaAlti != null)
        {
            if (masaAlti.oyuncuIceride) Ilerle();
        }
    }

    void Ilerle()
    {
        adim++;
        SesUretici.Cal(adim >= 5 ? SesUretici.Basari : SesUretici.Dogru,
            OyuncuDurumu.Ornek != null ? OyuncuDurumu.Ornek.KafaKonumu : transform.position, 0.7f);
        if (adim >= 5 && tamamIsareti != null) tamamIsareti.SetActive(true);
        Yaz();
    }

    void Yaz()
    {
        if (tabela == null) return;
        tabela.text = adim == 0
            ? "ALIŞTIRMA ALANI\n\nAna menüden \"ALIŞTIRMA\" butonuna bas."
            : Yonergeler[Mathf.Clamp(adim, 0, Yonergeler.Length - 1)];
    }
}
