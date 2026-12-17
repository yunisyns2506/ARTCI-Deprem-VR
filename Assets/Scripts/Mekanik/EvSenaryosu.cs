using UnityEngine;

/// <summary>
/// Level 2 (Ev) olay örgüsü.
///   1) Karşılama   2) Deprem çantası (8 eşya)   3) Mobilyaları sabitle, kolileri indir (ocağı fark edip kapatan övülür)
///   4) 30 saniye güvenli alan keşfi   5) Deprem: çök, kapan, tutun
///   6) Gaz vanası, şalter, küçük yangın, çantayı al, merdivenden toplanma alanına.
/// Her adımı Türkçe konuşan eğitim asistanı anlatır.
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

    [Header("Deprem çantası ve güvenli alanlar")]
    public AfetCantasi canta;
    public Gorev cantaGorevi;
    public Gorev kesifGorevi;
    [Tooltip("Keşif görevinin bitmesi için gezilecek yeşil halka sayısı.")]
    public int kesifHedefi = 3;
    public Gorev cokGorevi;

    [Header("Görevler")]
    public Gorev yanginGorevi;
    public Gorev vanaGorevi;
    public Gorev salterGorevi;
    [Tooltip("Şalter inince açılan, daireyi karartan hacim.")]
    public UnityEngine.Rendering.Volume[] daireIsigi = new UnityEngine.Rendering.Volume[0];

    bool ocakAcik = true, ocakKapatildi, kapiKarari;
    float denetim, yayilma0;
    bool sabitlemeDendi, camDendi, dogruDendi, artciDendi, kesifDendi;
    float depremSuresi, dogruSure, camSure;
    string kesifBaslik;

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
        oyun.KesifBasladi += KesifBasladi;
        if (kesifGorevi != null) kesifBaslik = kesifGorevi.baslik;
        if (canta != null)
        {
            canta.YanlisEsya += () => EgitimAsistani.De("03_canta_yanlis");
            canta.EsyaKondu += e => { if (canta.Hazir) EgitimAsistani.De("04_canta_bitti"); };
        }
    }

    void Start()
    {
        // Ev ayakkabısı ayağında: cam kırığı bu bölümün konusu değil.
        if (OyuncuDurumu.Ornek != null) OyuncuDurumu.Ornek.ayakkabiGiyili = true;
        EgitimAsistani.De("01_karsilama");
        EgitimAsistani.De("02_canta_basla");
    }

    void KesifBasladi()
    {
        oyun.kesifBekliyor = true;
        kesifDendi = false;
        EgitimAsistani.De("07_kesif_30sn");
    }

    void AsamaDegisti(OyunAsamasi a)
    {
        if (daireKapisi != null) daireKapisi.kilitli = a == OyunAsamasi.Hazirlik;
        if (a == OyunAsamasi.Hazirlik) OcakGorseli();
        else if (a == OyunAsamasi.Deprem) EgitimAsistani.De("08_deprem_basladi", true);
        else if (a == OyunAsamasi.Soru) EgitimAsistani.De("14_bitis_tebrik", true);
        else if (a == OyunAsamasi.Tahliye)
        {
            EgitimAsistani.De("11_tahliye_basla", true);
            YanginiBaslat();
            // Depremden önce yapılmış hazırlıklar da sayılır.
            if (gazVanasi.Sonda && vanaGorevi != null) vanaGorevi.Tamamla();
            if (anaSalter.Sonda && salterGorevi != null) salterGorevi.Tamamla();
        }
    }

    bool hazirlikBitti;

    /// Bütün hazırlık bitince güvenli alan keşfine geçilir.
    void HazirligiDenetle()
    {
        if (hazirlikBitti || oyun.KesifSuruyor) return;
        for (int i = 0; i < mobilyaGorevleri.Length; i++) if (!mobilyaGorevleri[i].tamamlandi) return;
        if (!sabitlemeDendi) { sabitlemeDendi = true; EgitimAsistani.De("06_sabitleme_bitti"); }
        if (agirEsyaGorevi != null && !agirEsyaGorevi.tamamlandi || cantaGorevi != null && !cantaGorevi.tamamlandi) return;
        hazirlikBitti = true;
        oyun.KesfiBaslat();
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
            oyun.DogruYap("Ocakta unutulan tavayı fark edip ocağı kapattın");
            EgitimAsistani.De("05_ocak_odul");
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
    public void AsansoreBasti()
    {
        if (oyun.asama != OyunAsamasi.Tahliye) return;
        EgitimAsistani.De("12_asansor_uyari", true);
        oyun.Ceza("Depremden sonra asansör kullanılmaz! Merdivenden in.", "Deprem sonrası asansör çağırdın",
            "Asansör elektrik kesintisinde ya da artçıda kalabilir; binadan merdivenle çık.");
    }

    /// Sarsıntıda ve artçıda asistanın yönlendirmesi; üç adım birlikte yapılınca görev tamamlanır.
    void SarsintiyiIzle()
    {
        OyuncuDurumu o = OyuncuDurumu.Ornek;
        if (o == null) return;
        if (oyun.KesifSuruyor)
        {
            // Süre, asistan anlatmayı bitirince işlemeye başlar.
            EgitimAsistani s = EgitimAsistani.Ornek;
            if (s != null && s.Son == "07_kesif_30sn") kesifDendi = true;
            if (oyun.kesifBekliyor && (s == null || kesifDendi && !s.Konusuyor)) oyun.kesifBekliyor = false;
            int n = GuvenliAlanHalkasi.KesfedilenSayisi;
            if (kesifGorevi != null && !kesifGorevi.tamamlandi)
            {
                kesifGorevi.baslik = kesifBaslik + "  " + Mathf.Min(n, kesifHedefi) + " / " + kesifHedefi;
                if (n >= kesifHedefi) kesifGorevi.Tamamla();
            }
        }
        else if (oyun.asama == OyunAsamasi.Deprem)
        {
            depremSuresi += Time.deltaTime;
            bool yerinde = o.guvenliBolgede && GuvenliAlanHalkasi.Cok, dogru = yerinde && (GuvenliAlanHalkasi.Kapan || GuvenliAlanHalkasi.Tutun);
            if (dogru) dogruSure += Time.deltaTime;
            if (!dogruDendi && dogruSure > 2f) { dogruDendi = true; EgitimAsistani.De("10_deprem_dogru", true); }
            if (cokGorevi != null && !cokGorevi.tamamlandi && yerinde && GuvenliAlanHalkasi.Kapan && GuvenliAlanHalkasi.Tutun) cokGorevi.Tamamla();
            camSure = GuvenliAlanHalkasi.OyuncuTehlikede ? camSure + Time.deltaTime : 0f;
            if (!camDendi && !yerinde && (camSure > 0.7f || depremSuresi > 9f)) { camDendi = true; EgitimAsistani.De("09_deprem_uyari_cam", true); }
        }
        else if (oyun.ArtciSuruyor && !artciDendi) { artciDendi = true; EgitimAsistani.De("13_artci_uyari", true); }
    }

    void Update()
    {
        SarsintiyiIzle();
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
            HazirligiDenetle();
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
        if (basarili && Tutunma.toplamSure > 5f) oyun.DogruYap("Sarsıntı boyunca sağlam bir yere tutundun");
    }
}
