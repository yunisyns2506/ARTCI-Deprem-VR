using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Level 1 (Okul): "Kalabalığa uyma, doğru olanı yap."
/// Menü yok: oyuncu hareket ederek, tutunarak ve seslenerek karar verir. Sınıftakilerin kimi doğru, kimi yanlış davranır.
/// </summary>
public class OkulSenaryosu : MonoBehaviour
{
    public OyunYoneticisi oyun;
    public Seslenme seslenme;

    [Header("Kişiler")]
    public Insan ogretmen;
    public Insan camci;         // Elif: pencereye koşar
    public Insan donan;         // Zeynep: ayakta donup kalır
    public Insan telefoncu;     // Burak: telefonu için geri döner
    public Insan iten;          // Mert: merdivende iter
    public Insan[] dostlar = new Insan[0];      // doğru davranır, oyuncuyu izler
    public Insan[] asansorcu = new Insan[0];
    [Tooltip("Her kişinin sırası altında çökeceği yer (Insan sırasıyla aynı: sinif dizisi).")]
    public Insan[] sinif = new Insan[0];
    public Vector3[] siraAlti = new Vector3[0];
    public Vector3[] koridorYolu = new Vector3[0];   // sıradan sınıfın önüne çıkış noktası

    [Header("Nesneler")]
    public Transform oyuncuSirasi;
    public Oturak oyuncuSandalyesi;
    public BasCantasi canta;
    public KirilanCam pencere;
    public Rigidbody dusecekLamba;
    public Bolge toplanma;

    [Header("Görevler")]
    public Gorev gYer;
    public Gorev gPlan;
    public Gorev gCanta;
    public Gorev gYoklama;
    public Gorev gAcil;

    [Header("Çıkış")]
    public Transform acilKapi;             // menteşe
    public GameObject merdivenEnkazi;
    public GameObject koridorEnkazi;

    const float K = 3.4f;
    static readonly Vector3 Kapi = new Vector3(-3.3f, K, 2.95f), KapiDis = new Vector3(-3.3f, K, 4.55f);
    static readonly Vector3 AsansorOnu = new Vector3(3.2f, K, 5.35f);
    static readonly Vector3 MerdivenOnu = new Vector3(7.1f, K, 5.3f);
    // Arka koridorun ucundaki acil çıkışa giden yol (molozların çevresinden)
    static readonly Vector3[] AcilYol =
    {
        new Vector3(-5.2f, K, 4.7f), new Vector3(-11.6f, K, 5.0f), new Vector3(-11.75f, K, 9.5f), new Vector3(-11.65f, K, 13.2f), new Vector3(-11.4f, K, 15.5f), new Vector3(-5.0f, K, 16.1f),
        new Vector3(-2.4f, K, 16.6f), new Vector3(0.3f, K, 16.5f), new Vector3(2.6f, K, 15.1f), new Vector3(5.2f, K, 15.1f), new Vector3(8.0f, K, 15.6f)
    };
    static readonly Vector3[] AcilMerdiven =
    {
        new Vector3(9.5f, K, 15.65f), new Vector3(9.95f, K, 14.95f), new Vector3(9.95f, 1.7f, 12.45f), new Vector3(10.0f, 1.7f, 11.75f), new Vector3(11.45f, 1.7f, 11.75f), new Vector3(11.45f, 1.7f, 12.45f),
        new Vector3(11.45f, 0f, 14.95f), new Vector3(11.6f, 0f, 15.9f), new Vector3(13.6f, 0f, 14.6f)
    };
    static readonly Vector3 Toplanma = new Vector3(22f, 0f, 3f);

    bool yigilma, ezildi, donanKurtuldu, donanYaralandi, yanaGitti, kapidaVuruldu, camdaVuruldu, asansorKarari, artciOldu, artciSuruyor, telefonBasladi, telefonDurdu, yoklamada, dogruIlk;
    bool dersBitti, merdivenBekleyen, kalabalikDondu, oyuncuCevirdi, merdiveniGordu, acilAcik, acilAciliyor;
    EylemNoktasi acilKolu;
    float kapiSuresi, camSuresi, yanaSuresi, ezilme, kosma, tutunma;
    int cikan;
    readonly List<Vector3> iz = new List<Vector3>();
    Vector3 sonAyak;
    float oyuncuHizi;
    readonly Dictionary<Insan, int> izSirasi = new Dictionary<Insan, int>();
    readonly List<Insan> izleyen = new List<Insan>();

    OyuncuDurumu Oyuncu { get { return OyuncuDurumu.Ornek; } }

    void Awake()
    {
        oyun.AsamaDegisti += AsamaDegisti;
        oyun.Bitiyor += Bitiyor;
        oyun.toplanmaAlani = null;
        if (merdivenEnkazi != null) merdivenEnkazi.SetActive(false);
        if (koridorEnkazi != null) koridorEnkazi.SetActive(false);
    }

    IEnumerator Start()
    {
        for (int i = 0; i < sinif.Length; i++) { sinif[i].hal = InsanHali.Otur; sinif[i].Bak(ogretmen.transform.Find("Bakis")); }
        seslenme.Ekle("Çök! Masanın altına!", donan.transform, 5f, () => oyun.asama == OyunAsamasi.Deprem && donan.hal == InsanHali.Dur && !donanYaralandi && sarsintida, DonanaSeslen);
        seslenme.Ekle("İtişmeyin, sırayla çıkalım!", Nokta(Kapi), 7f, () => yigilma && !ezildi, YigilmayiCoz);
        acilKolu = EylemNoktasi.Yap("AcilKapiKolu", transform, acilKapi.TransformPoint(new Vector3(-0.09f, 1.02f, -0.47f)), new Vector3(0.22f, 0.22f, 0.85f), "Acil çıkış kapısının kolunu it", 0.8f);
        acilKolu.uygun = () => !acilAciliyor && oyun.asama != OyunAsamasi.Deprem;
        acilKolu.basladi = () => SesUretici.Cal(SesUretici.Tok, acilKapi.position + Vector3.up, 0.4f);
        acilKolu.bitti = () => { AcilKapiyiAc(); if (oyun.asama == OyunAsamasi.Hazirlik) oyun.Uyar("Acil çıkış kapısı hiç kilitlenmez, kolunu itince açılır. Şimdi sınıfa dön."); };
        seslenme.Ekle("Merdiven çökmüş! Acil çıkışa gidelim!", Nokta(MerdivenOnu), 8f, () => merdivenBekleyen && !kalabalikDondu && Oyuncu.AyakKonumu.z > 3.4f, KalabaligiCevir);
        seslenme.Ekle("Asansöre binmeyin, acil çıkışa!", Nokta(AsansorOnu), 6.5f, () => asansorBekleyen && !asansorKarari && Oyuncu.AyakKonumu.z > 3.4f, AsansordenCevir);
        seslenme.Ekle("Dur! Binaya girilmez!", telefoncu.transform, 9f, () => telefonBasladi && !telefonDurdu && telefoncu.gameObject.activeSelf, TelefoncuyuDurdur);
        seslenme.Ekle("Buradayım!", ogretmen.transform, 9f, () => yoklamada && !gYoklama.tamamlandi, () => { gYoklama.Tamamla(); ogretmen.Soyle("Gördüm seni, aferin. Sınıf tamam, kimse yerinden ayrılmasın."); StartCoroutine(Bitis()); }).elKaldir = true;

        // Ders başlarken oyuncu kendi sırasında oturuyor.
        yield return null;
        yield return null;
        if (oyuncuSandalyesi != null)
        {
            oyuncuSandalyesi.Oturdu += () => { if (gPlan.tamamlandi) gYer.Tamamla(); };
            oyuncuSandalyesi.Otur();
        }
        yield return new WaitForSeconds(1.5f);
        // Ders: konuşanlar, sözleri ve süreleri
        Insan[] kim = { ogretmen, dostlar[0], ogretmen, asansorcu[0], ogretmen, ogretmen, ogretmen };
        string[] soz =
        {
            "Bugün konumuz deprem. Bu kattan dışarı kaç yoldan çıkılır?",
            "Koridorun sonundaki merdivenden!",
            "Güzel. Peki merdiven depremde hasar görürse, kapanırsa ne yapacağız?",
            "Asansörle ineriz?",
            "Olmaz. Elektrik kesilir, içeride kalırsın. Her binanın ikinci bir yolu vardır: acil çıkış.",
            "Üstünde yeşil levha yanar. Kapısı kilitlenmez, kolunu itince açılır. Bizimki arka koridorda, yangın merdivenine iner.",
            "Yolu kapının yanındaki planda çizili. Sen kalk, planı incele; sonra yerine otur."
        };
        float[] sure = { 5f, 3.2f, 5.2f, 3f, 6.2f, 7f, 5f };
        for (int i = 0; i < soz.Length; i++)
        {
            if (oyun.asama != OyunAsamasi.Hazirlik) yield break;
            if (i == soz.Length - 1) ogretmen.Bak(Oyuncu.kafa);
            kim[i].Soyle(soz[i], sure[i]);
            yield return new WaitForSeconds(sure[i] + 0.3f);
        }
        dersBitti = true;
    }

    Transform Nokta(Vector3 p)
    {
        Transform t = new GameObject("Nokta").transform;
        t.SetParent(transform, false);
        t.position = p + Vector3.up * 1.4f;
        return t;
    }

    static float Yatay(Vector3 a, Vector3 b) { a.y = b.y = 0f; return Vector3.Distance(a, b); }

    void Dogru(string olay)
    {
        oyun.DogruYap(olay);
        SesUretici.Cal(SesUretici.Dogru, Oyuncu.KafaKonumu, 0.5f);
    }

    // ---------------------------------------------------------------- Aşamalar
    bool sarsintida;

    void AsamaDegisti(OyunAsamasi a)
    {
        if (a == OyunAsamasi.Deprem) StartCoroutine(Sarsinti());
        else if (a == OyunAsamasi.Tahliye) StartCoroutine(SarsintiSonrasi());
    }

    public void PlanaBak()
    {
        oyun.Uyar("Planda iki yol var: ana merdiven ve acil çıkış. Kırmızı noktadan yeşil oku takip et, yolu aklında tut.");
        gPlan.Tamamla();
    }

    int Sira(Insan k) { for (int i = 0; i < sinif.Length; i++) if (sinif[i] == k) return i; return 0; }

    /// Kişi sırasının altına girip kapanır.
    void AltaGir(Insan k)
    {
        Vector3 p = siraAlti[Sira(k)];
        k.Bak(null);
        // Sıranın kendi tarafındaki ayağına tutunur.
        float orta = Mathf.Round(p.z / 2.15f) * 2.15f;
        k.TutunYeri(new Vector3(p.x - 0.35f, K + 0.34f, orta + Mathf.Sign(p.z - orta) * 0.54f));
        k.Git(1.3f, () => { k.Cok(); k.Don(p + Vector3.left); }, p);
    }

    IEnumerator Sarsinti()
    {
        for (int i = 0; i < sinif.Length; i++) sinif[i].panik = 0.5f;
        dostlar[0].Soyle("Siz de hissettiniz mi?");
        yield return new WaitForSeconds(1.6f);
        ogretmen.panik = 0.6f;
        ogretmen.Soyle("Deprem! Çök, kapan, tutun!");
        sarsintida = true;
        yield return new WaitForSeconds(0.7f);
        foreach (Insan k in sinif)
        {
            if (k == camci || k == donan) continue;
            StartCoroutine(Gecikmeli(Random.Range(0.1f, 1.4f), k));
        }
        ogretmen.Bak(null);
        ogretmen.Git(1.6f, ogretmen.Cok, new Vector3(-2.7f, K, -0.5f));

        camci.panik = donan.panik = 1f;
        yield return new WaitForSeconds(0.8f);
        camci.Soyle("Dışarıda ne oluyor?");
        camci.Git(2.0f, null, koridorYolu[Sira(camci)], new Vector3(-2.3f, K, -2.85f));
        donan.Kalk();
        donan.Git(1f, null, siraAlti[Sira(donan)] + new Vector3(0.55f, 0f, -0.55f));
        yield return new WaitForSeconds(1.2f);
        donan.Soyle("Ben... ne yapacağım?", 4f);
        yield return new WaitForSeconds(2.2f);
        KoridorCoksun();
        if (pencere != null) pencere.Kir();
        camci.Yaralan();
        camci.Soyle("Ah! Elim kesildi!");
        yield return new WaitForSeconds(4.2f);
        if (!donanKurtuldu && oyun.asama == OyunAsamasi.Deprem)
        {
            if (dusecekLamba != null) { dusecekLamba.isKinematic = false; dusecekLamba.WakeUp(); }
            yield return new WaitForSeconds(0.45f);
            donanYaralandi = true;
            donan.Yaralan();
            donan.Soyle("Ah, başım!");
            oyun.HataYap("Ayakta donup kalan arkadaşına seslenmedin",
                "Yerinden çıkmadan yüksek sesle \"Çök, kapan, tutun!\" diye seslen; panikleyen kişi çoğu zaman net bir komutla harekete geçer.");
        }
    }

    /// Koridorun ucundan gelen gümbürtü: ana merdivenin ağzı çöker, arka koridora dolap ve sıva devrilir.
    void KoridorCoksun()
    {
        if (merdivenEnkazi == null || merdivenEnkazi.activeSelf) return;
        Vector3 a = Oyuncu.AyakKonumu;
        if (a.x > 5.6f && a.z > 5.6f && a.y > 2f)      // molozun içinde kalmasın
        {
            Oyuncu.HasarAl(35f);
            OyuncuSecici.Isinla(new Vector3(4.4f, K, 4.9f), Oyuncu.kafa.eulerAngles.y);
        }
        merdivenEnkazi.SetActive(true);
        if (koridorEnkazi != null) koridorEnkazi.SetActive(true);
        SesUretici.Cal(SesUretici.Gumbur, MerdivenOnu, 1f);
    }

    IEnumerator Gecikmeli(float s, Insan k) { yield return new WaitForSeconds(s); if (oyun.asama == OyunAsamasi.Deprem) AltaGir(k); }

    void DonanaSeslen()
    {
        donanKurtuldu = true;
        donan.panik = 0.5f;
        AltaGir(donan);
        dogruIlk = true;
        if (Oyuncu.guvenliBolgede) Dogru("Yerinden çıkmadan arkadaşına \"Çök!\" diye seslendin");
        else Dogru("Donup kalan arkadaşına \"Çök!\" diye seslendin");
    }

    IEnumerator SarsintiSonrasi()
    {
        sarsintida = false;
        KoridorCoksun();
        yield return new WaitForSeconds(0.8f);
        for (int i = 0; i < sinif.Length; i++) if (sinif[i].hal == InsanHali.Cok) sinif[i].Kalk();
        ogretmen.Kalk();
        ogretmen.Don(new Vector3(0f, K, 0f));
        ogretmen.Soyle("Durdu. Sakin olun, başınızı koruyun.");
        yigilma = true;
        // Dostlar dışında herkes aynı anda kapıya yüklenir.
        int n = 0;
        foreach (Insan k in sinif)
        {
            if (System.Array.IndexOf(dostlar, k) >= 0) continue;
            k.panik = 1f;
            k.hal = InsanHali.Dur;
            k.Bak(null);
            float a = n * 1.25f;
            Vector3 yer = Kapi + new Vector3(Mathf.Cos(a) * (0.25f + n * 0.11f), 0f, -0.1f - Mathf.Abs(Mathf.Sin(a)) * (0.3f + n * 0.12f));
            k.Git(Random.Range(2.4f, 3.2f), null, koridorYolu[Sira(k)], new Vector3(-2.55f, K, koridorYolu[Sira(k)].z), yer);
            n++;
        }
        yield return new WaitForSeconds(1.6f);
        iten.Soyle("Çekilin, çıkıyorum!");
        foreach (Insan d in dostlar) { d.panik = 0.3f; d.Bak(Oyuncu.kafa); }
        dostlar[0].Soyle(dogruIlk ? "Seni izliyorum. Ne yapalım?" : "Kapı tıkandı...");
        yield return new WaitForSeconds(2.4f);
        asansorcu[0].Soyle("İtmeyin! Düşeceğim!");
        float t = 0f;
        while (yigilma && t < 9f) { t += Time.deltaTime; yield return null; }
        if (yigilma) { ogretmen.Soyle("Durun! İtişmeyin, sırayla çıkın!"); yield return new WaitForSeconds(1f); yigilma = false; StartCoroutine(Cikis()); }
    }

    void YigilmayiCoz()
    {
        yigilma = false;
        foreach (Insan k in sinif) k.panik = Mathf.Min(k.panik, 0.45f);
        Dogru("Kapıdaki yığılmayı \"Sırayla çıkalım\" diyerek çözdün");
        ogretmen.Soyle("Evet, sırayla! Koşmak yok.");
        StartCoroutine(Cikis());
    }

    /// Yığılma çözülür: kapıya en yakın olandan başlayarak birer birer çıkılır.
    IEnumerator Cikis()
    {
        List<Insan> s = new List<Insan>();
        foreach (Insan k in sinif) if (System.Array.IndexOf(dostlar, k) < 0) s.Add(k);
        s.Sort((a, b) => Yatay(a.transform.position, Kapi).CompareTo(Yatay(b.transform.position, Kapi)));
        foreach (Insan k in s)
        {
            bool as_ = System.Array.IndexOf(asansorcu, k) >= 0;
            if (as_)
            {
                int i = System.Array.IndexOf(asansorcu, k);
                Vector3 yer = AsansorOnu + new Vector3(-0.55f + i * 0.62f, 0f, 0.15f - (i % 2) * 0.4f);
                Insan kk = k;
                k.Git(2.0f, () => { kk.Don(new Vector3(3.2f, K, 7f)); asansorBekleyen = true; if (kk == asansorcu[0]) kk.Soyle("Asansör daha hızlı, çağırdım bile!"); }, Kapi, KapiDis, yer);
            }
            else
            {
                // Alışkanlıkla bildikleri merdivene koşarlar; orası kapalıdır.
                Vector3 yer = MerdivenOnu + new Vector3(-0.9f + bekleyen.Count * 0.6f, 0f, -0.1f - (bekleyen.Count % 2) * 0.55f);
                Insan kk = k;
                bekleyen.Add(k);
                k.Git(k == camci || k == donan ? 1.5f : 2.0f, () => MerdiveneVardi(kk), Kapi, KapiDis, new Vector3(1.5f, K, 4.5f), yer);
            }
            cikan++;
            yield return new WaitForSeconds(1.1f);
        }
        if (!ezildi) Dogru("Kapıdaki yığılmaya girmeden sıranı bekledin");
        yield return new WaitForSeconds(0.6f);
        ogretmen.Git(1.5f, () => { ogretmen.Don(KapiDis + Vector3.right * 4f); ogretmen.Bak(Oyuncu.kafa); }, new Vector3(-2.4f, K, 1.0f), Kapi, KapiDis + new Vector3(-0.7f, 0f, 0.3f));
        StartCoroutine(OgretmenBeklesin());
        foreach (Insan d in dostlar) Izlet(d);
        dostlar[dostlar.Length - 1].Soyle("Seninle geliyoruz.");
    }

    bool asansorBekleyen;
    readonly List<Insan> bekleyen = new List<Insan>();

    void MerdiveneVardi(Insan k)
    {
        k.Don(new Vector3(7.4f, K, 8f));
        k.panik = 0.8f;
        if (merdivenBekleyen) { if (k == telefoncu) k.Soyle("Şimdi nereden ineceğiz?"); return; }
        merdivenBekleyen = true;
        k.Soyle("Merdiven çökmüş! Buradan inilmiyor!");
        StartCoroutine(OgretmenCevirsin());
    }

    /// Oyuncu merdivenin önünde bekleyenleri acil çıkışa çevirir.
    void KalabaligiCevir()
    {
        oyuncuCevirdi = true;
        Dogru("Kapalı merdivende bekleyenleri acil çıkışa yönlendirdin");
        StartCoroutine(MerdivendenDon());
    }

    IEnumerator MerdivendenDon()
    {
        if (kalabalikDondu) yield break;
        kalabalikDondu = true;
        yield return new WaitForSeconds(0.5f);
        if (bekleyen.Count > 0) bekleyen[0].Soyle("Evet, arka koridordaki kapı! Hadi!");
        foreach (Insan k in bekleyen)
        {
            if (k == iten)
            {
                List<Vector3> y = Yol(k, false);
                y[y.Count - 1] = new Vector3(6.9f, K, 14.9f);      // kapının önünü kapatmaz
                Insan kk = k;
                k.Git(1.5f, () => kk.Don(new Vector3(8.5f, K, 15.6f)), y.ToArray());
            }
            else BahceyeGit(k, k == camci || k == donan ? 1.3f : 1.7f, false);
            yield return new WaitForSeconds(0.8f);
        }
    }

    /// Kimse yönlendirmezse öğretmen toparlar; içeride kimse kalmaz.
    IEnumerator OgretmenCevirsin()
    {
        yield return new WaitForSeconds(40f);
        if (kalabalikDondu && (asansorKarari || !asansorBekleyen)) yield break;
        ogretmen.Soyle("O merdiven kapalı! Herkes arka koridora, acil çıkışa!");
        StartCoroutine(MerdivendenDon());
        if (asansorBekleyen) { asansorBekleyen = false; StartCoroutine(Cevir()); }
    }

    void BahceyeGit(Insan k, float hiz, bool siniftan)
    {
        k.Git(hiz, () => Disari(k, hiz, ToplanmaYeri(Sira(k)), () => { k.panik = 0.1f; k.Don(Toplanma); }), Yol(k, siniftan).ToArray());
    }

    /// Bulunduğu yerden acil çıkış kapısının önüne.
    List<Vector3> Yol(Insan k, bool siniftan)
    {
        List<Vector3> y = new List<Vector3>();
        if (siniftan) { y.Add(Kapi); y.Add(KapiDis); }
        Vector3 p = k.transform.position;
        float kay = Random.Range(-0.18f, 0.18f);
        for (int i = 0; i < AcilYol.Length; i++)
        {
            // Zaten geçilmiş noktalara geri dönülmez.
            if (p.z < 6.5f && i == 0 && p.x < -5.2f) continue;
            if (p.z > 6.5f && i < 2) continue;
            if (p.z > 14f && (i < 5 || AcilYol[i].x < p.x)) continue;
            y.Add(AcilYol[i] + new Vector3(kay, 0f, kay));
        }
        if (y.Count == 0) y.Add(AcilYol[AcilYol.Length - 1]);
        return y;
    }

    /// Kapı kapalıysa açar, yangın merdivenini iner, verilen yere gider.
    void Disari(Insan k, float hiz, Vector3 son, System.Action varinca)
    {
        AcilKapiyiAc();
        List<Vector3> y = new List<Vector3>(AcilMerdiven);
        y.Add(son);
        k.Git(hiz, varinca, y.ToArray());
    }

    /// "İterek aç": kapının iç tarafındaki itme koluna el değince ya da oyuncu kapıya yaslanınca kapı açılır.
    /// Kolu yan tuşla tutup itmek de çalışır (acilKolu).
    void AcilKapiItildiMi(Vector3 ayak)
    {
        if (acilAciliyor || acilKolu == null || !acilKolu.Uygun) return;
        bool itildi = false;
        Vector3 g = acilKapi.InverseTransformPoint(ayak);
        if (g.x > -0.45f && g.x < 0.05f && g.z > -0.95f && g.z < 0f && Mathf.Abs(g.y) < 0.6f) itildi = true;
        VrElGorseli v = VrElGorseli.Ornek;
        if (!itildi && v != null && OyuncuSecici.Ornek != null && !OyuncuSecici.Ornek.masaustuAcik)
            for (int i = 0; i < 2 && !itildi; i++)
            {
                v.ElDurusu(i == 0, out Vector3 avuc, out Quaternion _);
                foreach (Vector3 p in new[] { v.ParmakUcu(i == 0), avuc })
                {
                    Vector3 l = acilKapi.InverseTransformPoint(p);
                    if (l.x > -0.28f && l.x < 0.03f && l.y > 0.65f && l.y < 1.5f && l.z > -0.93f && l.z < -0.02f) { itildi = true; break; }
                }
            }
        if (!itildi) return;
        OyuncuEli.Titret(OyuncuEli.Yakin(acilKapi.position + Vector3.up), 0.7f, 0.12f);
        if (acilKolu.bitti != null) acilKolu.bitti();
    }

    void AcilKapiyiAc()
    {
        if (acilAciliyor) return;
        acilAciliyor = true;
        StartCoroutine(AcilKapiDon());
    }

    IEnumerator AcilKapiDon()
    {
        SesUretici.Cal(SesUretici.Gicirti, acilKapi.position + Vector3.up, 0.7f);
        Quaternion a = acilKapi.localRotation;
        for (float t = 0f; t < 1f;)
        {
            t = Mathf.Min(1f, t + Time.deltaTime / 1.1f);
            acilKapi.localRotation = a * Quaternion.Euler(0f, -97f * Mathf.SmoothStep(0f, 1f, t), 0f);
            yield return null;
        }
        acilAcik = true;
        SesUretici.Cal(SesUretici.Tok, acilKapi.position + Vector3.up, 0.5f);
    }

    static Vector3 ToplanmaYeri(int i)
    {
        float a = i * 0.62f + 0.4f;
        return Toplanma + new Vector3(Mathf.Cos(a) * (1.5f + i % 2 * 0.7f), 0f, Mathf.Sin(a) * (1.5f + i % 2 * 0.7f));
    }

    // ---------------------------------------------------------------- Koridor
    void AsansordenCevir()
    {
        asansorKarari = true;
        asansorBekleyen = false;
        Dogru("Asansöre yönelen arkadaşlarını acil çıkışa çevirdin");
        StartCoroutine(Cevir());
    }

    IEnumerator Cevir()
    {
        yield return new WaitForSeconds(0.5f);
        asansorcu[0].Soyle("Doğru ya! Elektrik giderse içeride kalırız.");
        foreach (Insan k in asansorcu) { k.panik = 0.3f; BahceyeGit(k, 1.5f, false); yield return new WaitForSeconds(0.7f); }
    }

    /// Asansör düğmesine basıldı.
    public void AsansoreBasti()
    {
        if (oyun.asama != OyunAsamasi.Tahliye) { oyun.Uyar("Ders başlıyor, şimdi sınıftan ayrılma."); return; }
        if (asansordeKaldi) return;
        asansordeKaldi = true;
        asansorKarari = true;
        oyun.kalanSure = Mathf.Max(20f, oyun.kalanSure - 40f);
        Oyuncu.HasarAl(25f);
        oyun.Ceza("Asansör iki kat arasında durdu! Kapıyı zorlayıp çıktın, 40 saniye kaybettin.", "Deprem sonrası asansöre yöneldin",
            "Deprem sonrası asansör kullanılmaz: elektrik kesilir, raylar eğrilir, artçıda içeride kalırsın. Merdiveni ya da acil çıkışı kullan.");
    }

    bool asansordeKaldi;

    /// Öğretmen en son çıkar: sınıfın acil çıkışa döndüğünü görünce arkalarından iner.
    IEnumerator OgretmenBeklesin()
    {
        for (float t = 0f; t < 50f && !(kalabalikDondu && (asansorKarari || !asansorBekleyen)); t += Time.deltaTime) yield return null;
        yield return new WaitForSeconds(4f);
        if (yoklamada || oyun.asama != OyunAsamasi.Tahliye) yield break;
        ogretmen.Soyle("Sınıf boş. Sakin yürüyün, ben arkanızdayım.");
        OgretmenInsin(1.4f);
    }

    void OgretmenInsin(float hiz)
    {
        ogretmen.Git(hiz, () => Disari(ogretmen, hiz, Toplanma + new Vector3(-0.2f, 0f, 0.2f), () => { ogretmen.Don(Toplanma + Vector3.left * 5f); ogretmen.panik = 0f; }), Yol(ogretmen, false).ToArray());
    }

    // ---------------------------------------------------------------- Oyuncuyu izleyenler
    void Izlet(Insan k) { if (!izleyen.Contains(k)) { izleyen.Add(k); izSirasi[k] = iz.Count; } }

    void IziGuncelle()
    {
        Vector3 a = Oyuncu.AyakKonumu;
        if (iz.Count == 0 || Vector3.Distance(iz[iz.Count - 1], a) > 0.55f) iz.Add(a);
        for (int i = 0; i < izleyen.Count; i++)
        {
            Insan k = izleyen[i];
            int s = Mathf.Min(izSirasi[k], iz.Count - 1), son = iz.Count - 2 - i * 2;
            float u = Vector3.Distance(k.transform.position, a);
            if (k.Yuruyor || son <= s || u < 1.5f + i * 0.8f) continue;
            Vector3[] y = new Vector3[son - s + 1];
            for (int q = 0; q < y.Length; q++) y[q] = iz[s + q];
            izSirasi[k] = son;
            k.Git(u > 4f ? 2.6f : 1.7f, null, y);
        }
    }

    // ---------------------------------------------------------------- Merdiven ve artçı
    IEnumerator Artci()
    {
        artciOldu = artciSuruyor = true;
        oyun.deprem.ArtciBaslat(0.6f, 8f);
        oyun.Uyar("Artçı sarsıntı!");
        foreach (Insan d in dostlar) d.panik = 0.8f;
        // Arkadan koşan, omuz atıp geçer.
        AcilKapiyiAc();
        iten.Isinla(new Vector3(8.3f, K, 15.6f));
        iten.panik = 1f;
        iten.Soyle("Yürüsenize! Çıkın önümden!");
        Vector3[] y = { new Vector3(9.5f, K, 15.5f), new Vector3(9.55f, K, 14.95f), new Vector3(9.55f, 1.7f, 12.45f), new Vector3(9.7f, 1.7f, 11.4f), new Vector3(11.8f, 1.7f, 11.4f), new Vector3(11.8f, 1.7f, 12.45f), new Vector3(11.8f, 0f, 14.95f), new Vector3(11.9f, 0f, 15.9f), new Vector3(13.6f, 0f, 14.6f), ToplanmaYeri(Sira(iten)) };
        iten.Git(2.9f, () => iten.Don(Toplanma), y);
        bool dustu = false;
        kosma = tutunma = 0f;
        while (oyun.deprem.depremVar)
        {
            float g = oyun.deprem.Guc;
            if (g > 0.35f && oyuncuHizi > 0.45f && !Tutunma.Tutunuyor) kosma += Time.deltaTime;
            if (Tutunma.Tutunuyor) tutunma += Time.deltaTime;
            if (!dustu && kosma > 1.1f)
            {
                dustu = true;
                Oyuncu.HasarAl(30f);
                SesUretici.Cal(SesUretici.Gumbur, Oyuncu.AyakKonumu, 0.8f);
                oyun.Ceza("Basamakta dengeni kaybettin ve düştün! Artçıda dur, tırabzana tutun.", "Artçı sırasında merdivende inmeye devam ettin",
                    "Merdivendeyken sarsıntı olursa olduğun yerde dur, tırabzana tutun, çömel; sarsıntı bitince inmeye devam et.");
            }
            yield return null;
        }
        artciSuruyor = false;
        Tutunma.Yakin = false;
        if (!dustu)
        {
            if (tutunma > 1.5f) { Dogru("Artçıda merdivende durup tırabzana tutundun"); oyun.Uyar("Geçti. Tutunduğun için düşmedin, inmeye devam et."); }
            else { oyun.HataYap("Artçıda merdivende tutunmadan bekledin", "Merdivende sarsıntıya yakalanırsan dur ve tırabzana sıkıca tutun."); oyun.Uyar("Geçti. Bir dahakine tırabzana tutun."); }
        }
        foreach (Insan d in dostlar) d.panik = 0.3f;
    }

    // ---------------------------------------------------------------- Bahçe
    IEnumerator Telefon()
    {
        telefonBasladi = true;
        telefoncu.Dur();
        if (telefoncu.transform.position.x < 14f || telefoncu.transform.position.y > 0.5f) telefoncu.Isinla(new Vector3(16.5f, 0f, 5.4f));
        telefoncu.panik = 0.8f;
        telefoncu.Kalk();
        telefoncu.Soyle("Telefonum! Sırada kaldı, hemen alıp geliyorum!");
        yield return new WaitForSeconds(0.6f);
        telefoncu.Git(2.3f, () =>
        {
            if (telefonDurdu) return;
            telefoncu.gameObject.SetActive(false);
            oyun.HataYap("Telefonu için binaya dönen arkadaşını durdurmadın",
                "Hasar kontrolü yapılmadan binaya hiçbir eşya için girilmez; artçıda bina yıkılabilir. Arkadaşını durdur, öğretmene haber ver.");
            ogretmen.Soyle("Burak içeri mi girdi? Ekiplere haber veriyorum!");
        }, new Vector3(13f, 0f, 6.9f), new Vector3(10.2f, 0f, 7.25f), new Vector3(8.2f, 0f, 7.25f));
    }

    void TelefoncuyuDurdur()
    {
        telefonDurdu = true;
        Dogru("Telefonu için binaya dönen arkadaşını durdurdun");
        telefoncu.Dur();
        telefoncu.Don(Oyuncu.AyakKonumu);
        telefoncu.Soyle("Haklısın... Bir telefon için değmez.");
        telefoncu.panik = 0.1f;
        StartCoroutine(TelefoncuDon());
    }

    IEnumerator TelefoncuDon()
    {
        yield return new WaitForSeconds(2f);
        telefoncu.Git(1.5f, () => telefoncu.Don(Toplanma), ToplanmaYeri(Sira(telefoncu)));
    }

    IEnumerator Yoklama()
    {
        yoklamada = true;
        // Oyuncu geldiğinde geride kalanlar varsa yetişmiş sayılır.
        if (Yatay(ogretmen.transform.position, Toplanma) > 4f)
        {
            ogretmen.Isinla(Toplanma + new Vector3(-3.4f, 0f, 1.5f));
            ogretmen.Git(1.5f, () => ogretmen.Don(Oyuncu.AyakKonumu), Toplanma + new Vector3(-0.2f, 0f, 0.2f));
        }
        else ogretmen.Dur();
        ogretmen.panik = 0f;
        foreach (Insan d in dostlar)
        {
            izleyen.Remove(d);
            d.Dur();
            if (d.transform.position.y > 0.4f || Yatay(d.transform.position, Toplanma) > 9f) d.Isinla(Toplanma + new Vector3(-4.5f, 0f, 1f + Sira(d) * 0.25f));
            d.Git(1.4f, () => d.Don(Toplanma), ToplanmaYeri(Sira(d))); }
        // Merdivenden inmekte olanlar bahçeye varmış sayılır; yoklamada kimse içeride görünmez.
        foreach (Insan k in sinif)
        {
            if (System.Array.IndexOf(dostlar, k) >= 0 || !k.gameObject.activeSelf || k == telefoncu) continue;
            if (k.transform.position.y < 0.4f && Yatay(k.transform.position, Toplanma) < 12f) continue;
            k.Dur();
            k.Kalk();
            k.Isinla(new Vector3(12.4f + Sira(k) * 0.2f, 0f, 15.4f - Sira(k) * 0.55f));
            Insan kk = k;
            k.Git(1.6f, () => { kk.panik = 0.1f; kk.Don(Toplanma); }, ToplanmaYeri(Sira(k)));
        }
        yield return new WaitForSeconds(1.2f);
        ogretmen.Bak(Oyuncu.kafa);
        ogretmen.Soyle("Yoklama alıyorum. Adını duyan ses versin.");
        yield return new WaitForSeconds(3.2f);
        if (gYoklama.tamamlandi) yield break;
        ogretmen.Soyle(dostlar[0].ad + "?", 1.6f);
        yield return new WaitForSeconds(1.2f);
        dostlar[0].Soyle("Buradayım!", 1.8f);
        yield return new WaitForSeconds(1.8f);
        if (gYoklama.tamamlandi) yield break;
        ogretmen.Soyle("Peki sen? Yaralı mısın?", 12f);
    }

    IEnumerator Bitis()
    {
        yield return new WaitForSeconds(3.5f);
        oyun.toplanmaAlani = toplanma;
    }

    void Bitiyor(bool basarili)
    {
        if (!basarili) return;
        if (!asansorKarari) oyun.HataYap("Asansöre yönelen arkadaşlarını uyarmadın", "Deprem sonrası asansöre binilmez. Gördüğün kişileri merdivene ya da acil çıkışa yönlendir.");
        if (merdivenBekleyen && !oyuncuCevirdi) oyun.HataYap("Çöken merdivenin önünde bekleyenlere acil çıkışı söylemedin", "İnsanlar bildikleri yola yığılır. Başka çıkış biliyorsan yüksek sesle söyle; herkes daha hızlı çıkar.");
        if (gCanta.tamamlandi) oyun.DogruYap("Çıkarken başını çantanla korudun");
    }

    float siva = 2f;

    // ---------------------------------------------------------------- Her kare
    void Update()
    {
        if (Oyuncu == null || Oyuncu.kafa == null || Time.deltaTime <= 0f) return;
        Vector3 a = Oyuncu.AyakKonumu;
        oyuncuHizi = Mathf.Lerp(oyuncuHizi, Yatay(a, sonAyak) / Time.deltaTime, 0.15f);
        sonAyak = a;
        AcilKapiItildiMi(a);
        if (oyun.asama == OyunAsamasi.Hazirlik) Hazirlik(a);
        else if (oyun.asama == OyunAsamasi.Deprem) Deprem(a);
        else if (oyun.asama == OyunAsamasi.Tahliye) Tahliye(a);
    }

    /// VR: çanta yoksa iki kol da başın üstünde tutulabilir.
    static bool BasElde()
    {
        Transform l = OyuncuEli.Sol, r = OyuncuEli.Sag;
        if (l == null || r == null) return false;
        Vector3 k = OyuncuDurumu.Ornek.KafaKonumu;
        return l.position.y > k.y - 0.04f && r.position.y > k.y - 0.04f && Yatay(l.position, k) < 0.32f && Yatay(r.position, k) < 0.32f;
    }

    void Hazirlik(Vector3 a)
    {
        if (dersBitti && gYer.tamamlandi && gPlan.tamamlandi) oyun.kalanSure = Mathf.Min(oyun.kalanSure, 6f);
    }

    void Deprem(Vector3 a)
    {
        bool acikta = !Oyuncu.guvenliBolgede;
        if (!sarsintida || !acikta) { kapiSuresi = camSuresi = 0f; return; }
        if (!kapidaVuruldu && (Yatay(a, Kapi) < 1.15f || a.z > 3.4f))
        {
            kapiSuresi += Time.deltaTime;
            if (kapiSuresi > 0.7f)
            {
                kapidaVuruldu = true;
                Oyuncu.HasarAl(40f);
                SesUretici.Cal(SesUretici.Tok, Oyuncu.KafaKonumu, 1f);
                oyun.Ceza("Savrulan kapı sana çarptı! Geri dön, bir sıranın altına gir.", "Sarsıntı sürerken kapıya koştun",
                    "Sarsıntıda kapıya ve merdivene koşma. Yaralanmaların çoğu kaçarken olur; en yakın sıranın altında Çök-Kapan-Tutun yap.");
            }
        }
        if (!camdaVuruldu && a.z < -2.75f)
        {
            camSuresi += Time.deltaTime;
            if (camSuresi > 1f)
            {
                camdaVuruldu = true;
                if (pencere != null) pencere.Kir();
                Oyuncu.HasarAl(30f);
                oyun.Ceza("Cam patladı! Pencereden uzaklaş.", "Sarsıntıda pencerenin yanında durdun",
                    "Sarsıntıda camlar kırılır ve içeri saçılır. Pencereden, dolaptan ve asılı eşyadan uzak dur.");
            }
        }
        if (!yanaGitti && !donanKurtuldu && !donanYaralandi && donan.hal == InsanHali.Dur && Yatay(a, donan.transform.position) < 1.0f && a.x > 0.8f)
        {
            yanaSuresi += Time.deltaTime;
            if (yanaSuresi > 1f && Oyuncu.KafaYuksekligi > 1.2f)
            {
                yanaGitti = true;
                Oyuncu.HasarAl(20f);
                oyun.Ceza("Arkadaşının yanına gidince ikiniz de açıkta kaldınız! Yerinden seslen.", "Sarsıntıda yerinden çıkıp arkadaşının yanına gittin",
                    "Sarsıntı sürerken yer değiştirme. Olduğun yerden yüksek sesle seslenerek yardım et.");
            }
        }
    }

    void Tahliye(Vector3 a)
    {
        IziGuncelle();
        if (canta.Koruyor && !gCanta.tamamlandi) gCanta.Tamamla();

        // Kapıdaki yığılma: içine girilirse ezilme
        if (yigilma && !ezildi && Yatay(a, Kapi) < 1.35f)
        {
            ezilme += Time.deltaTime;
            if (ezilme > 0.9f)
            {
                ezildi = true;
                Oyuncu.HasarAl(30f);
                SesUretici.Cal(SesUretici.Tok, Oyuncu.KafaKonumu, 0.9f);
                oyun.Ceza("Kalabalık seni sıkıştırdı! Geri çekil, sıranı bekle.", "Kapıdaki yığılmanın içine girdin",
                    "Çıkışta itişme. Birkaç saniye beklemek ezilmekten iyidir; sıra ol, koşmadan çık.");
            }
        }
        else ezilme = 0f;

        // Koridorda tavandan sıva dökülür: çanta başı korur.
        if (a.y > 2.5f && a.z > 3.6f && a.x < 9f && !artciSuruyor)
        {
            siva -= Time.deltaTime;
            if (siva <= 0f)
            {
                siva = Random.Range(5f, 8f);
                SesUretici.Cal(SesUretici.Tok, Oyuncu.KafaKonumu, 0.5f);
                if (!canta.Koruyor && !BasElde()) { Oyuncu.HasarAl(6f); oyun.Uyar(canta.Elde ? "Tavandan sıva düştü! Çantanı başının üstünde tut." : "Tavandan sıva düştü! Başını koruyacak bir şeyin yok."); }
            }
        }

        // Merdiven
        if (!merdiveniGordu && a.y > 2.5f && a.x > 4.6f && a.z > 3.6f && a.z < 7f)
        {
            merdiveniGordu = true;
            oyun.Uyar("Ana merdiven çökmüş, buradan inilmez. Derste konuştuğunuz ikinci yolu hatırla.");
        }
        if (!gAcil.tamamlandi && a.y > 2.5f && a.x > 9.2f) gAcil.Tamamla();
        bool merdivende = a.x > 9.1f && a.z > 11f && a.z < 14.9f && a.y < 3.2f;
        if (!artciOldu && merdivende && a.y < 2.95f && a.y > 1.9f) StartCoroutine(Artci());
        Tutunma.Yakin = artciSuruyor && a.x > 9.1f;

        // Bahçe
        if (!telefonBasladi && a.y < 0.3f && a.x > 12.4f)
        {
            StartCoroutine(Telefon());
        }
        if (!yoklamada && Yatay(a, Toplanma) < 3.2f && a.y < 0.6f && (telefonDurdu || !telefoncu.gameObject.activeSelf)) StartCoroutine(Yoklama());
    }
}
