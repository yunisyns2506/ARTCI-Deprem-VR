using UnityEngine;

/// <summary>
/// Level 2 (Ev) olay örgüsü.
///   Öncesi : yüksek mobilyaları vidala, ağır kolileri yere indir. Ocakta yağ ısınıyor; fark edip kapatan ödüllendirilir.
///   Sonrası: ocak açıksa yağ yangını, kapalıysa prizden çıkan küçük yangın. Gaz vanası, şalter, ayakkabı, merdiven.
/// </summary>
public class EvSenaryosu : MonoBehaviour
{
    public OyunYoneticisi oyun;

    [Header("Öncesi")]
    public DevrilenMobilya[] mobilyalar = new DevrilenMobilya[0];
    public Gorev[] mobilyaGorevleri = new Gorev[0];
    public Transform[] agirEsyalar = new Transform[0];
    public Gorev agirEsyaGorevi;
    public float yereYakin = 0.9f;

    [Header("Mutfak")]
    public AtesAlani yangin;
    public AtesHucresi tava;
    public AtesHucresi priz;
    public DonerKol ocakDugmesi;
    public DonerKol gazVanasi;
    public DonerKol mutfakKapisi;
    public GameObject ocakAlevi;
    public ParticleSystem tavaBuhari;
    public DumanKatmani koridorDumani;

    [Header("Elektrik")]
    public DonerKol anaSalter;

    [Header("Çıkış")]
    public DonerKol daireKapisi;
    public GameObject[] ayakkabilar = new GameObject[0];

    [Header("Görevler")]
    public Gorev yanginGorevi;
    public Gorev vanaGorevi;
    public Gorev salterGorevi;
    [Tooltip("Şalter inince açılan, daireyi karartan hacim.")]
    public UnityEngine.Rendering.Volume[] daireIsigi = new UnityEngine.Rendering.Volume[0];
    public Gorev ayakkabiGorevi;

    bool ocakAcik = true, ocakKapatildi, kapiKarari;
    float denetim, yayilma0;

    void Awake()
    {
        if (oyun == null) oyun = FindAnyObjectByType<OyunYoneticisi>();
        oyun.AsamaDegisti += AsamaDegisti;
        if (daireKapisi != null) daireKapisi.sonaGeldi.AddListener(CikarkenUyar);
        oyun.Bitiyor += Bitiyor;
        ocakDugmesi.sonaGeldi.AddListener(() => OcakAyarla(false));
        ocakDugmesi.basaGeldi.AddListener(() => OcakAyarla(true));
        gazVanasi.sonaGeldi.AddListener(VanaKapandi);
        gazVanasi.basaGeldi.AddListener(OcakGorseli);
        anaSalter.sonaGeldi.AddListener(() => Elektrik(false));
        anaSalter.basaGeldi.AddListener(() => Elektrik(true));
        yayilma0 = yangin.yayilmaHizi;
    }

    void AsamaDegisti(OyunAsamasi a)
    {
        if (daireKapisi != null) daireKapisi.kilitli = a == OyunAsamasi.Hazirlik;
        if (a == OyunAsamasi.Hazirlik) OcakGorseli();
        else if (a == OyunAsamasi.Tahliye) YanginiBaslat();
    }

    // ---------------------------------------------------------------- Ocak ve gaz
    bool GazVar { get { return ocakAcik && !gazVanasi.Sonda; } }

    void OcakAyarla(bool acik)
    {
        ocakAcik = acik;
        OcakGorseli();
        if (acik) return;
        yangin.GaziKes();
        if (oyun.asama == OyunAsamasi.Hazirlik && !ocakKapatildi)
        {
            ocakKapatildi = true;
            if (OyuncuDurumu.Ornek != null) OyuncuDurumu.Ornek.PuanEkle(150);
            oyun.DogruYap("Ocakta unutulan tavayı fark edip ocağı kapattın");
            oyun.Uyar("Ocağı kapattın. Başında kimse yokken kızgın yağ yangın demektir.");
        }
    }

    void OcakGorseli()
    {
        bool var = GazVar && !yangin.yaniyor && !yangin.sonduruldu;
        if (ocakAlevi != null) ocakAlevi.SetActive(var);
        if (tavaBuhari == null) return;
        if (var) tavaBuhari.Play(); else tavaBuhari.Stop();
    }

    void VanaKapandi()
    {
        OcakGorseli();
        yangin.GaziKes();
        if (vanaGorevi != null) vanaGorevi.Tamamla();
    }

    void YanginiBaslat()
    {
        bool yag = GazVar;
        tava.beslenen = yag;
        yangin.gazAcik = yag;
        yangin.Tutustur();
        if (!yag && priz != null) priz.siddet = 0.30f;
        OcakGorseli();
        if (yag)
            oyun.HataYap("Deprem başlarken ocak açıktı",
                "Sarsıntı başlar başlamaz, ulaşabiliyorsan ocağı kapat; başında kimse yokken ocağı açık bırakma.");
    }

    // ---------------------------------------------------------------- Elektrik
    void Elektrik(bool acik)
    {
        IsikAnahtari.ElektrikAyarla(acik);
        // Penceresiz koridorda pişirilmiş lamba ışığının payı da gitsin.
        for (int i = 0; i < daireIsigi.Length; i++) if (daireIsigi[i] != null) daireIsigi[i].weight = acik ? 0f : 1f;
        if (!acik && salterGorevi != null) salterGorevi.Tamamla();
    }

    // ---------------------------------------------------------------- Çıkış
    public void AyakkabiGiy()
    {
        if (OyuncuDurumu.Ornek != null) OyuncuDurumu.Ornek.AyakkabiGiy();
        for (int i = 0; i < ayakkabilar.Length; i++) if (ayakkabilar[i] != null) ayakkabilar[i].SetActive(false);
        if (ayakkabiGorevi != null) ayakkabiGorevi.Tamamla();
    }

    public void AsansoreBasti()
    {
        if (oyun.asama != OyunAsamasi.Tahliye) return;
        oyun.Ceza(75, "Depremden sonra asansör kullanılmaz! Merdivenden in.", "Deprem sonrası asansör çağırdın",
            "Asansör elektrik kesintisinde ya da artçıda kalabilir; binadan merdivenle çık.");
    }

    void Update()
    {
        denetim -= Time.deltaTime;
        if (denetim > 0f) return;
        denetim = 0.25f;

        if (oyun.asama == OyunAsamasi.Hazirlik)
        {
            for (int i = 0; i < mobilyalar.Length; i++)
                if (mobilyalar[i].Sabit && !mobilyaGorevleri[i].tamamlandi) mobilyaGorevleri[i].Tamamla();
            if (agirEsyaGorevi != null && !agirEsyaGorevi.tamamlandi)
            {
                bool hepsi = true;
                for (int i = 0; i < agirEsyalar.Length; i++)
                {
                    ElNesnesi e = agirEsyalar[i].GetComponent<ElNesnesi>();
                    if ((e != null && e.Elde) || agirEsyalar[i].position.y > transform.position.y + yereYakin) hepsi = false;
                }
                if (hepsi) agirEsyaGorevi.Tamamla();
            }
        }

        // Kapalı kapı dumanı ve ateşi mutfakta tutar.
        float kapi = mutfakKapisi != null ? mutfakKapisi.oran : 1f;
        yangin.yayilmaHizi = yayilma0 * Mathf.Lerp(0.45f, 1f, kapi);
        if (koridorDumani != null) koridorDumani.kaynakGucu = yangin.yaniyor ? yangin.toplamGuc * 0.35f * kapi : 0f;

        if (oyun.asama == OyunAsamasi.Tahliye && yangin.kontrolsuz && yangin.yaniyor && !yanginGorevi.tamamlandi)
        {
            yanginGorevi.baslik = "Mutfak kapısını kapat ve çık";
            if (kapi < 0.05f) KapiylaSinirla("Büyüyen yangında ısrar etmeyip kapıyı kapattın");
        }
    }

    void KapiylaSinirla(string mesaj)
    {
        kapiKarari = true;
        yanginGorevi.dogruMesaji = mesaj;
        yanginGorevi.Tamamla();
    }

    bool YanginBasibos { get { return yangin.yaniyor && !kapiKarari && mutfakKapisi.oran > 0.05f; } }

    /// Çıkış serbesttir (yanan binaya geri dönülmez); son şans uyarısı daire kapısında verilir.
    void CikarkenUyar()
    {
        if (oyun.asama != OyunAsamasi.Tahliye || !yangin.yaniyor) return;
        if (YanginBasibos) oyun.Uyar("Mutfak hâlâ yanıyor. Söndüremiyorsan kapısını kapatıp öyle çık.");
        else if (!yanginGorevi.tamamlandi) KapiylaSinirla("Yangını kapalı kapının arkasında bırakıp çıktın");
    }

    void Bitiyor(bool basarili)
    {
        if (basarili && YanginBasibos)
            oyun.HataYap("Yangın sürerken mutfak kapısını açık bıraktın",
                "Söndüremediğin yangının kapısını kapat; duman ve alev binaya yayılmaz. Çıktıktan sonra geri dönme, 112'yi ara.");
        if (yangin.sonduruldu)
        {
            if (yangin.NisanOrani > 0.6f) oyun.DogruYap("Söndürücüyü alevin dibine tutup süpürerek kullandın");
            else oyun.HataYap("Tozun çoğunu alevin tepesine sıktın",
                "Söndürücüyü alevin ortasına değil dibine tut, sağa sola süpürerek ilerle.");
        }
        for (int i = 0; i < mobilyalar.Length; i++)
            if (mobilyalar[i].Sabit && !mobilyalar[i].devrildi) oyun.DogruYap(mobilyalar[i].ad + " sabitlendiği için devrilmedi");
        if (basarili && Tutunma.toplamSure > 5f) oyun.DogruYap("Masanın ayağına tutundun");
    }
}
