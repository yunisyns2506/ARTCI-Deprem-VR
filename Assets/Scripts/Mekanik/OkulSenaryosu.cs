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
    public Insan kapici;        // Kerem: kapıya koşar, koridorda düşer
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
    public GameObject canta;
    public KirilanCam pencere;
    public Rigidbody dusecekLamba;
    public Bolge toplanma;

    [Header("Görevler")]
    public Gorev gYer;
    public Gorev gPlan;
    public Gorev gCanta;
    public Gorev gYarali;
    public Gorev gYoklama;

    const float K = 3.4f;
    static readonly Vector3 Kapi = new Vector3(-3.3f, K, 2.95f), KapiDis = new Vector3(-3.3f, K, 4.55f);
    static readonly Vector3 AsansorOnu = new Vector3(3.2f, K, 5.35f);
    static readonly Vector3 YaraliYeri = new Vector3(0.9f, K, 5.65f);
    static readonly Vector3[] Merdiven =
    {
        new Vector3(5.4f, K, 5.0f), new Vector3(7.9f, K, 6.4f), new Vector3(8.2f, K, 8.15f), new Vector3(8.2f, 1.7f, 10.65f), new Vector3(8.0f, 1.7f, 11.3f),
        new Vector3(6.75f, 1.7f, 11.3f), new Vector3(6.6f, 1.7f, 10.6f), new Vector3(6.6f, 0f, 8.1f), new Vector3(7.2f, 0f, 7.25f), new Vector3(10.2f, 0f, 7.25f)
    };
    static readonly Vector3 Toplanma = new Vector3(22f, 0f, 3f);

    bool yigilma, ezildi, donanKurtuldu, donanYaralandi, yanaGitti, kapidaVuruldu, camdaVuruldu, asansorKarari, artciOldu, artciSuruyor, telefonBasladi, telefonDurdu, yoklamada, dogruIlk;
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
    }

    IEnumerator Start()
    {
        for (int i = 0; i < sinif.Length; i++) { sinif[i].hal = InsanHali.Otur; sinif[i].Bak(ogretmen.transform.Find("Bakis")); }
        seslenme.Ekle("Çök! Masanın altına!", donan.transform, 5f, () => oyun.asama == OyunAsamasi.Deprem && donan.hal == InsanHali.Dur && !donanYaralandi && sarsintida, DonanaSeslen);
        seslenme.Ekle("İtişmeyin, sırayla çıkalım!", Nokta(Kapi), 7f, () => yigilma && !ezildi, YigilmayiCoz);
        seslenme.Ekle("Asansöre binmeyin, merdivene!", Nokta(AsansorOnu), 6.5f, () => asansorBekleyen && !asansorKarari && Oyuncu.AyakKonumu.z > 3.4f, AsansordenCevir);
        seslenme.Ekle("Öğretmenim, yaralı var!", kapici.transform, 4.5f, () => oyun.asama == OyunAsamasi.Tahliye && kapici.hal == InsanHali.Yarali && !gYarali.tamamlandi && !yigilma, YaraliyiBildir);
        seslenme.Ekle("Dur! Binaya girilmez!", telefoncu.transform, 9f, () => telefonBasladi && !telefonDurdu && telefoncu.gameObject.activeSelf, TelefoncuyuDurdur);
        seslenme.Ekle("Buradayım!", ogretmen.transform, 9f, () => yoklamada && !gYoklama.tamamlandi, () => { gYoklama.Tamamla(); ogretmen.Soyle("Aferin. Sınıf tamam, kimse yerinden ayrılmasın."); StartCoroutine(Bitis()); });

        yield return new WaitForSeconds(1.2f);
        ogretmen.Soyle("Hoş geldin. Yerine geç, ders başlıyor.");
        ogretmen.Bak(Oyuncu.kafa);
        yield return new WaitForSeconds(7f);
        if (oyun.asama != OyunAsamasi.Hazirlik) yield break;
        ogretmen.Soyle("Bugün konumuz deprem. Bu sınıftan dışarı nasıl çıkılır, bilen var mı?");
        yield return new WaitForSeconds(7f);
        if (oyun.asama != OyunAsamasi.Hazirlik) yield break;
        dostlar[0].Soyle("Kapıdan sağa, koridorun sonunda merdiven.");
        yield return new WaitForSeconds(5f);
        if (oyun.asama != OyunAsamasi.Hazirlik) yield break;
        ogretmen.Soyle("Doğru. Plan kapının yanında asılı, herkes baksın.");
    }

    Transform Nokta(Vector3 p)
    {
        Transform t = new GameObject("Nokta").transform;
        t.SetParent(transform, false);
        t.position = p + Vector3.up * 1.4f;
        return t;
    }

    static float Yatay(Vector3 a, Vector3 b) { a.y = b.y = 0f; return Vector3.Distance(a, b); }

    void Dogru(string olay, int puan)
    {
        oyun.DogruYap(olay);
        if (Oyuncu != null) Oyuncu.PuanEkle(puan);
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
        oyun.Uyar("Kapıdan çık, sağa dön. Koridorun sonunda merdiven var. Toplanma yeri okulun yan bahçesi.");
        gPlan.Tamamla();
    }

    int Sira(Insan k) { for (int i = 0; i < sinif.Length; i++) if (sinif[i] == k) return i; return 0; }

    /// Kişi sırasının altına girip kapanır.
    void AltaGir(Insan k)
    {
        Vector3 p = siraAlti[Sira(k)];
        k.Bak(null);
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
            if (k == kapici || k == camci || k == donan) continue;
            StartCoroutine(Gecikmeli(Random.Range(0.1f, 1.4f), k));
        }
        ogretmen.Bak(null);
        ogretmen.Git(1.6f, ogretmen.Cok, new Vector3(-2.7f, K, -0.5f));

        kapici.panik = camci.panik = donan.panik = 1f;
        kapici.Soyle("Çıkalım buradan! Koşun!");
        kapici.Git(3.4f, KapidaDustu, koridorYolu[Sira(kapici)], Kapi, KapiDis, new Vector3(-1f, K, 5.2f), YaraliYeri);
        yield return new WaitForSeconds(0.8f);
        camci.Soyle("Dışarıda ne oluyor?");
        camci.Git(2.0f, null, koridorYolu[Sira(camci)], new Vector3(-2.3f, K, -2.85f));
        donan.Kalk();
        donan.Git(1f, null, siraAlti[Sira(donan)] + new Vector3(0.55f, 0f, -0.55f));
        yield return new WaitForSeconds(1.2f);
        donan.Soyle("Ben... ne yapacağım?", 4f);
        yield return new WaitForSeconds(2.2f);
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

    IEnumerator Gecikmeli(float s, Insan k) { yield return new WaitForSeconds(s); if (oyun.asama == OyunAsamasi.Deprem) AltaGir(k); }

    void KapidaDustu()
    {
        kapici.Yaralan();
        kapici.Soyle("Ayağım! Kalkamıyorum!");
    }

    void DonanaSeslen()
    {
        donanKurtuldu = true;
        donan.panik = 0.5f;
        AltaGir(donan);
        dogruIlk = true;
        if (Oyuncu.guvenliBolgede) Dogru("Yerinden çıkmadan arkadaşına \"Çök!\" diye seslendin", 150);
        else Dogru("Donup kalan arkadaşına \"Çök!\" diye seslendin", 75);
    }

    IEnumerator SarsintiSonrasi()
    {
        sarsintida = false;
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
            if (k == kapici || System.Array.IndexOf(dostlar, k) >= 0) continue;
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
        Dogru("Kapıdaki yığılmayı \"Sırayla çıkalım\" diyerek çözdün", 125);
        ogretmen.Soyle("Evet, sırayla! Koşmak yok.");
        StartCoroutine(Cikis());
    }

    /// Yığılma çözülür: kapıya en yakın olandan başlayarak birer birer çıkılır.
    IEnumerator Cikis()
    {
        List<Insan> s = new List<Insan>();
        foreach (Insan k in sinif) if (k != kapici && System.Array.IndexOf(dostlar, k) < 0) s.Add(k);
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
            else if (k == iten) { k.Git(1.6f, null, Kapi, KapiDis, new Vector3(4.6f, K, 4.3f)); }
            else BahceyeGit(k, k == camci || k == donan ? 1.2f : 1.7f, true);
            cikan++;
            yield return new WaitForSeconds(1.1f);
        }
        if (!ezildi) Dogru("Kapıdaki yığılmaya girmeden sıranı bekledin", 100);
        yield return new WaitForSeconds(0.6f);
        ogretmen.Git(1.5f, () => { ogretmen.Don(KapiDis + Vector3.right * 4f); ogretmen.Bak(Oyuncu.kafa); }, new Vector3(-2.4f, K, 1.0f), Kapi, KapiDis + new Vector3(-0.7f, 0f, 0.3f));
        foreach (Insan d in dostlar) Izlet(d);
        dostlar[dostlar.Length - 1].Soyle("Seninle geliyoruz.");
    }

    bool asansorBekleyen;

    void BahceyeGit(Insan k, float hiz, bool siniftan)
    {
        List<Vector3> y = new List<Vector3>();
        if (siniftan) { y.Add(Kapi); y.Add(KapiDis); }
        float kay = Random.Range(-0.3f, 0.3f);
        foreach (Vector3 m in Merdiven) y.Add(m + new Vector3(kay, 0f, m.y == K && m.x < 6f ? kay : 0f));
        y.Add(ToplanmaYeri(Sira(k)));
        k.Git(hiz, () => { k.panik = 0.1f; k.Don(Toplanma); }, y.ToArray());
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
        Dogru("Asansöre yönelen arkadaşlarını merdivene çevirdin", 150);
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
        oyun.Ceza(100, "Asansör iki kat arasında durdu! Kapıyı zorlayıp çıktın, 40 saniye kaybettin.", "Deprem sonrası asansöre yöneldin",
            "Deprem sonrası asansör kullanılmaz: elektrik kesilir, raylar eğrilir, artçıda içeride kalırsın. Merdivenden in.");
    }

    bool asansordeKaldi;

    void YaraliyiBildir()
    {
        gYarali.Tamamla();
        ogretmen.Soyle("Geliyorum! Sen sırayı bozma, devam et.");
        ogretmen.Git(2.2f, () =>
        {
            ogretmen.Don(kapici.transform.position);
            ogretmen.Soyle("Tamam Kerem, bana tutun. Yavaşça iniyoruz.");
            StartCoroutine(YaraliylaIn());
        }, KapiDis, YaraliYeri + new Vector3(-0.65f, 0f, -0.35f));
    }

    IEnumerator YaraliylaIn()
    {
        yield return new WaitForSeconds(3f);
        kapici.Kalk();
        kapici.topal = true;
        kapici.panik = 0.2f;
        BahceyeGit(kapici, 1.0f, false);
        OgretmenInsin(1.0f);
    }

    void OgretmenInsin(float hiz)
    {
        List<Vector3> y = new List<Vector3>();
        foreach (Vector3 m in Merdiven) y.Add(m + new Vector3(-0.35f, 0f, m.x < 6f ? -0.5f : 0f));
        y.Add(Toplanma + new Vector3(-0.2f, 0f, 0.2f));
        ogretmen.Git(hiz, () => { ogretmen.Don(Toplanma + Vector3.left * 5f); ogretmen.panik = 0f; }, y.ToArray());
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
        Vector3 b = Oyuncu.AyakKonumu;
        iten.transform.position = new Vector3(8.45f, K, 7.4f);
        iten.panik = 1f;
        iten.Soyle("Yürüsenize! Çıkın önümden!");
        BahceyeGit(iten, 3.0f, false);
        iten.Git(2.9f, () => iten.Don(Toplanma), new Vector3(8.5f, K, 8.15f), new Vector3(8.5f, 1.7f, 10.65f), new Vector3(8.0f, 1.7f, 11.4f), new Vector3(6.6f, 1.7f, 11.2f), new Vector3(6.4f, 1.7f, 10.6f), new Vector3(6.4f, 0f, 8.1f), new Vector3(7.2f, 0f, 7.25f), new Vector3(10.2f, 0f, 7.25f), ToplanmaYeri(Sira(iten)));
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
                oyun.Ceza(100, "Basamakta dengeni kaybettin ve düştün! Artçıda dur, tırabzana tutun.", "Artçı sırasında merdivende inmeye devam ettin",
                    "Merdivendeyken sarsıntı olursa olduğun yerde dur, tırabzana tutun, çömel; sarsıntı bitince inmeye devam et.");
            }
            yield return null;
        }
        artciSuruyor = false;
        Tutunma.Yakin = false;
        if (!dustu)
        {
            if (tutunma > 1.5f) { Dogru("Artçıda merdivende durup tırabzana tutundun", 200); oyun.Uyar("Geçti. Tutunduğun için düşmedin, inmeye devam et."); }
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
        Dogru("Telefonu için binaya dönen arkadaşını durdurdun", 200);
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
        if (!asansorKarari) oyun.HataYap("Asansöre yönelen arkadaşlarını uyarmadın", "Deprem sonrası asansöre binilmez. Gördüğün kişileri merdivene yönlendir.");
        if (gCanta.tamamlandi) oyun.DogruYap("Çıkarken başını çantanla korudun");
    }

    public void CantaAl()
    {
        if (canta != null) canta.SetActive(false);
        basKorunuyor = true;
        gCanta.Tamamla();
        Transform k = Oyuncu.kafa;
        if (cantaGorseli != null && k != null)
        {
            cantaGorseli.SetActive(true);
            cantaGorseli.transform.SetParent(k, false);
            cantaGorseli.transform.localPosition = new Vector3(0f, 0.20f, 0.10f);
            cantaGorseli.transform.localRotation = Quaternion.Euler(-78f, 0f, 0f);
        }
    }

    public GameObject cantaGorseli;
    bool basKorunuyor;
    float siva = 2f;

    // ---------------------------------------------------------------- Her kare
    void Update()
    {
        if (Oyuncu == null || Oyuncu.kafa == null || Time.deltaTime <= 0f) return;
        Vector3 a = Oyuncu.AyakKonumu;
        oyuncuHizi = Mathf.Lerp(oyuncuHizi, Yatay(a, sonAyak) / Time.deltaTime, 0.15f);
        sonAyak = a;
        if (oyun.asama == OyunAsamasi.Hazirlik) Hazirlik(a);
        else if (oyun.asama == OyunAsamasi.Deprem) Deprem(a);
        else if (oyun.asama == OyunAsamasi.Tahliye) Tahliye(a);
    }

    void Hazirlik(Vector3 a)
    {
        if (!gYer.tamamlandi && Yatay(a, oyuncuSirasi.position) < 1.15f)
        {
            gYer.Tamamla();
            ogretmen.Bak(null);
        }
        if (gYer.tamamlandi && gPlan.tamamlandi && Yatay(a, oyuncuSirasi.position) < 1.6f) oyun.kalanSure = Mathf.Min(oyun.kalanSure, 9f);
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
                oyun.Ceza(150, "Savrulan kapı sana çarptı! Geri dön, bir sıranın altına gir.", "Sarsıntı sürerken kapıya koştun",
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
                oyun.Ceza(100, "Cam patladı! Pencereden uzaklaş.", "Sarsıntıda pencerenin yanında durdun",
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
                oyun.Ceza(75, "Arkadaşının yanına gidince ikiniz de açıkta kaldınız! Yerinden seslen.", "Sarsıntıda yerinden çıkıp arkadaşının yanına gittin",
                    "Sarsıntı sürerken yer değiştirme. Olduğun yerden yüksek sesle seslenerek yardım et.");
            }
        }
    }

    void Tahliye(Vector3 a)
    {
        IziGuncelle();

        // Kapıdaki yığılma: içine girilirse ezilme
        if (yigilma && !ezildi && Yatay(a, Kapi) < 1.35f)
        {
            ezilme += Time.deltaTime;
            if (ezilme > 0.9f)
            {
                ezildi = true;
                Oyuncu.HasarAl(30f);
                SesUretici.Cal(SesUretici.Tok, Oyuncu.KafaKonumu, 0.9f);
                oyun.Ceza(100, "Kalabalık seni sıkıştırdı! Geri çekil, sıranı bekle.", "Kapıdaki yığılmanın içine girdin",
                    "Çıkışta itişme. Birkaç saniye beklemek ezilmekten iyidir; sıra ol, koşmadan çık.");
            }
        }
        else ezilme = 0f;

        // Koridorda tavandan sıva dökülür: çanta başı korur.
        if (a.y > 2.5f && a.z > 3.6f && !artciSuruyor)
        {
            siva -= Time.deltaTime;
            if (siva <= 0f)
            {
                siva = Random.Range(5f, 8f);
                SesUretici.Cal(SesUretici.Tok, Oyuncu.KafaKonumu, 0.5f);
                if (!basKorunuyor) { Oyuncu.HasarAl(6f); oyun.Uyar("Tavandan sıva düştü! Başını koruyacak bir şeyin yok."); }
            }
        }

        // Merdiven
        bool merdivende = a.x > 5.6f && a.z > 8.2f && a.y < 3.2f;
        if (!artciOldu && merdivende && a.y < 2.95f && a.y > 1.9f) StartCoroutine(Artci());
        Tutunma.Yakin = artciSuruyor && a.z > 7.9f;

        // Bahçe
        if (!telefonBasladi && a.y < 0.6f && a.x > 10.2f)
        {
            if (kapici.hal == InsanHali.Yarali)
            {
                // Yaralı bildirilmediyse öğretmen kendisi bulur.
                ogretmen.Dur();
            }
            StartCoroutine(Telefon());
        }
        if (!yoklamada && Yatay(a, Toplanma) < 3.2f && a.y < 0.6f && (telefonDurdu || !telefoncu.gameObject.activeSelf)) StartCoroutine(Yoklama());
    }
}
