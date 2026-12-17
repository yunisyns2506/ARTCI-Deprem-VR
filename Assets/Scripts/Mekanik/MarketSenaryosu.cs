using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Level 3 (Market): deprem bir müşteriyi uzun rafların arasında yakalar. Raflardan uzaklaş, alçak dolabın yanına çök.
/// Elektrik kesilir, ön kapı sıkışır; kalabalığı arka çıkışa yönlendir, raf altında kalanı ve kaybolan çocuğu kurtar.
/// </summary>
public class MarketSenaryosu : MonoBehaviour
{
    public OyunYoneticisi oyun;
    public Seslenme seslenme;

    [Header("Kişiler")]
    public Insan gorevli;        // Murat: market çalışanı
    public Insan kasiyer;
    public Insan anne;
    public Insan cocuk;          // Ali
    public Insan sikisan;        // Hasan Amca: rafın yanında kalır
    public Insan cakmakci;
    public Insan[] kalabalik = new Insan[0];   // ön kapıya yüklenenler

    [Header("Nesneler")]
    public DevrilenRaf[] raflar = new DevrilenRaf[0];
    public DevrilenRaf sikistiranRaf;
    public Light[] tavanIsiklari = new Light[0];
    public Renderer[] panolar = new Renderer[0];
    public Light[] acilIsiklar = new Light[0];
    public GameObject[] karanliktaKapanan = new GameObject[0];
    public Light cakmakAlevi;
    public KirilanCam[] camlar = new KirilanCam[0];
    public Sepet sepet;
    public Transform cikisKapisi;          // menteşe
    public Transform cikisLevhasi;
    public ParticleSystem kimyasalBugu;
    public GameObject kimyasalGol;
    public Bolge toplanma;
    public Vector3[] yolNoktalari = new Vector3[0];

    [Header("Görevler")]
    public Gorev gCikis;
    public Gorev gKalabalik;
    public Gorev gSikisan;
    public Gorev gCocuk;

    static readonly Vector3 OnKapi = new Vector3(-6f, 0f, -6.9f), DepoKapi = new Vector3(8f, 0f, 7.2f), DepoIci = new Vector3(8f, 0f, 9.4f);
    static readonly Vector3 CikisIci = new Vector3(11.0f, 0f, 11.5f), CikisDisi = new Vector3(13.6f, 0f, 11.5f), Toplanma = new Vector3(22f, 0f, 3f);

    YolAgi yol;
    bool sarsintida, karanlik, kapiAcik, kapiAciliyor, camYarasi, rafYarasi, vitrinYarasi, gazYarasi, cakmakSondu, kalabalikDondu, cocukGeliyor, yardimGeldi, kavustu, bildirildi, sepetVar, bitiyor;
    float urunSayaci = 1.5f, cocukSes = 3f, vitrinSuresi;
    readonly List<Vector3> iz = new List<Vector3>();
    int cocukIzi;

    OyuncuDurumu Oyuncu { get { return OyuncuDurumu.Ornek; } }

    static float Yatay(Vector3 a, Vector3 b) { a.y = b.y = 0f; return Vector3.Distance(a, b); }

    void Awake()
    {
        oyun.AsamaDegisti += AsamaDegisti;
        oyun.Bitiyor += Bitiyor;
        sepet.Alinca += SepetAlindi;
        oyun.toplanmaAlani = null;
        if (kimyasalGol != null) kimyasalGol.SetActive(false);
        if (cakmakAlevi != null) cakmakAlevi.enabled = false;
        for (int i = 0; i < acilIsiklar.Length; i++) acilIsiklar[i].enabled = false;
    }

    void Dogru(string olay)
    {
        oyun.DogruYap(olay);
        SesUretici.Cal(SesUretici.Dogru, Oyuncu.KafaKonumu, 0.5f);
    }

    Transform Nokta(Vector3 p)
    {
        Transform t = new GameObject("Nokta").transform;
        t.SetParent(transform, false);
        t.position = p + Vector3.up * 1.4f;
        return t;
    }

    IEnumerator Start()
    {
        yol = new YolAgi(yolNoktalari);
        seslenme.Ekle("Ön kapı sıkışmış! Arka çıkıştan çıkalım!", Nokta(OnKapi), 8f, () => oyun.asama == OyunAsamasi.Tahliye && karanlik && !kalabalikDondu, KalabaligiCevir);
        EylemNoktasi ali = EylemNoktasi.Yap("AliEli", cocuk.transform, cocuk.transform.position, new Vector3(0.7f, 0.6f, 0.7f), "Ali'ye elini uzat", 1.1f);
        ali.transform.localPosition = new Vector3(0f, 0.62f, 0.3f);
        ali.uygun = () => oyun.asama == OyunAsamasi.Tahliye && !cocukGeliyor;
        ali.basladi = () => { cocuk.elVerilen = ali.El; cocuk.Kalk(); cocuk.Don(Oyuncu.AyakKonumu); cocuk.Soyle("Annemi bulacak mıyız?"); };
        ali.bitti = CocuguCagir;
        RafTutamagi();
        seslenme.Ekle("Çakmağı söndür! Gaz sızmış olabilir!", cakmakci.transform, 6f, () => cakmakAlevi.enabled && !cakmakSondu, CakmagiSondur);

        yield return new WaitForSeconds(2f);
        anne.Soyle("Ali, yanımdan ayrılma. Sütü de alalım, çıkalım.");
        yield return new WaitForSeconds(6f);
        if (oyun.asama != OyunAsamasi.Hazirlik) yield break;
        cocuk.Git(1.1f, null, yol.Bul(cocuk.transform.position, new Vector3(4.2f, 0f, -4.6f)));
        cocuk.Soyle("Anne, çikolata da alalım mı?");
        yield return new WaitForSeconds(5f);
        if (oyun.asama != OyunAsamasi.Hazirlik) yield break;
        kasiyer.Soyle("Poşet ister misiniz?");
    }

    // ---------------------------------------------------------------- Sarsıntı
    void AsamaDegisti(OyunAsamasi a)
    {
        if (a == OyunAsamasi.Deprem) StartCoroutine(Sarsinti());
        else if (a == OyunAsamasi.Tahliye) StartCoroutine(Sonrasi());
    }

    void CakmakciCok()
    {
        cakmakci.Git(2.4f, cakmakci.Cok, yol.Bul(cakmakci.transform.position, new Vector3(4.5f, 0f, 5.4f)));
    }

    IEnumerator Sarsinti()
    {
        gorevli.Soyle("Bir dakika... sallanıyor muyuz?");
        yield return new WaitForSeconds(1.8f);
        sarsintida = true;
        gorevli.panik = 0.5f;
        gorevli.Soyle("Deprem! Raflardan uzaklaşın, yere çökün!");
        gorevli.Git(2.6f, gorevli.Cok, yol.Bul(gorevli.transform.position, new Vector3(5.65f, 0f, 3.6f)));
        kasiyer.Cok();
        CakmakciCok();
        foreach (Insan k in kalabalik) k.panik = 1f;
        cocuk.panik = anne.panik = sikisan.panik = cakmakci.panik = 1f;
        yield return new WaitForSeconds(0.8f);
        kalabalik[0].Soyle("Dışarı! Herkes dışarı!");
        for (int i = 0; i < kalabalik.Length; i++)
        {
            Vector3 yer = OnKapi + new Vector3(-0.9f + i * 0.62f, 0f, 0.25f + (i % 2) * 0.45f);
            kalabalik[i].Git(3.1f, null, yol.Bul(kalabalik[i].transform.position, yer));
            yield return new WaitForSeconds(0.35f);
        }
        cocuk.Soyle("Anne!");
        cocuk.Git(2.2f, cocuk.Cok, yol.Bul(cocuk.transform.position, cocukYeri));
        anne.Soyle("Ali! Ali nerede?");
        anne.Git(2.4f, null, yol.Bul(anne.transform.position, OnKapi + new Vector3(1.9f, 0f, 1.2f)));
        yield return new WaitForSeconds(2.6f);
        // Raflar birer birer devrilir.
        for (int i = 0; i < raflar.Length; i++)
        {
            StartCoroutine(RafDevir(raflar[i]));
            yield return new WaitForSeconds(0.55f);
        }
        for (int i = 0; i < camlar.Length; i++) if (camlar[i] != null && i % 2 == 0) camlar[i].Kir();
        yield return new WaitForSeconds(1.6f);
        ElektrikKes();
    }

    public Vector3 cocukYeri = new Vector3(10.8f, 0f, -4.2f);

    IEnumerator RafDevir(DevrilenRaf r)
    {
        r.Devir();
        float t = 0f;
        while (!r.devrildi && t < 5f)
        {
            t += Time.deltaTime;
            if (r.Aci > 30f && !rafYarasi && RafinYolunda(r, Oyuncu.AyakKonumu))
            {
                rafYarasi = true;
                Oyuncu.HasarAl(45f);
                oyun.Ceza("Raf üstüne devrildi! Rafların arasından çık.", "Sarsıntıda uzun rafların arasında kaldın",
                    "Markette sarsıntı başlayınca rafların arasından çık, devrilmeyecek alçak bir dolabın ya da kasa bankosunun yanına çök.");
            }
            yield return null;
        }
        if (r == sikistiranRaf) { sikisan.Yaralan(); sikisan.Soyle("Ayağım! Rafın altında kaldı!"); }
        // Oyuncu rafın altında kaldıysa koridorun başına itilir.
        if (RafinYolunda(r, Oyuncu.AyakKonumu))
        {
            Vector3 p = Oyuncu.AyakKonumu;
            p.z = r.transform.position.z > 2f ? 5.4f : -3.2f;
            OyuncuSecici.Isinla(p, Oyuncu.kafa.eulerAngles.y);
        }
        yield return new WaitForSeconds(0.2f);
        yol.Guncelle();
    }

    static bool RafinYolunda(DevrilenRaf r, Vector3 p)
    {
        Vector3 y = r.transform.parent != null ? r.transform.parent.InverseTransformPoint(p) - r.transform.localPosition : p - r.transform.position;
        float s = -r.eksen.z;     // eksen -z: +x'e devrilir
        return y.x * s > -0.2f && y.x * s < 1.95f && Mathf.Abs(y.z) < 1.3f;
    }

    void ElektrikKes()
    {
        karanlik = true;
        SesUretici.Cal(SesUretici.Tok, Oyuncu.KafaKonumu, 0.8f);
        oyun.deprem.titreyenIsiklar.Clear();
        foreach (Light l in tavanIsiklari) l.enabled = false;
        MaterialPropertyBlock b = new MaterialPropertyBlock();
        b.SetColor("_EmissionColor", Color.black);
        b.SetColor("_BaseColor", new Color(0.5f, 0.5f, 0.5f));
        foreach (Renderer r in panolar) r.SetPropertyBlock(b);
        foreach (Light l in acilIsiklar) l.enabled = true;
        foreach (GameObject g in karanliktaKapanan) g.SetActive(false);
    }

    // ---------------------------------------------------------------- Sarsıntı sonrası
    IEnumerator Sonrasi()
    {
        sarsintida = false;
        if (!karanlik) ElektrikKes();
        if (kimyasalGol != null) kimyasalGol.SetActive(true);
        if (kimyasalBugu != null) kimyasalBugu.Play();
        yield return new WaitForSeconds(1f);
        yol.Guncelle();
        gorevli.Kalk();
        kasiyer.Kalk();
        gorevli.Soyle("Geçti. Sakin olun. Elektrik gitti, yere bakarak yürüyün.");
        kalabalik[0].Soyle("Kapı açılmıyor! İtin!");
        kasiyer.Git(1.7f, null, yol.Bul(kasiyer.transform.position, OnKapi + new Vector3(0.4f, 0f, 1.4f)));
        yield return new WaitForSeconds(3f);
        cakmakci.Kalk();
        cakmakci.Git(1.3f, () => { if (!cakmakSondu) { cakmakAlevi.enabled = true; cakmakci.Soyle("Hiçbir şey görünmüyor. Çakmak yakayım."); } }, yol.Bul(cakmakci.transform.position, new Vector3(7.0f, 0f, 5.9f)));
        yield return new WaitForSeconds(2f);
        anne.Soyle("Oğlum içeride kaldı! Ali!");
    }

    void KalabaligiCevir()
    {
        kalabalikDondu = true;
        gKalabalik.Tamamla();
        StartCoroutine(Cevrilme());
    }

    IEnumerator Cevrilme()
    {
        yield return new WaitForSeconds(0.5f);
        kalabalik[0].Soyle("Arka çıkış mı var? Tamam, önden yürü!");
        List<Insan> l = new List<Insan>(kalabalik);
        l.Add(kasiyer);
        l.Add(anne);
        int i = 0;
        foreach (Insan k in l)
        {
            k.panik = 0.35f;
            Disari(k, 1.6f, i++);
            yield return new WaitForSeconds(0.8f);
        }
    }

    /// Kişi depodan geçip toplanma alanına gider; kapı kapalıysa açar.
    void Disari(Insan k, float hiz, int sira)
    {
        List<Vector3> y = new List<Vector3>(yol.Bul(k.transform.position, DepoKapi));
        y.Add(DepoIci);
        y.Add(CikisIci);
        k.Git(hiz, () =>
        {
            if (!kapiAcik) KapiAc();
            float a = sira * 0.8f + 0.5f;
            k.Git(hiz, () => { k.panik = 0.1f; k.Don(Toplanma); }, CikisDisi, Toplanma + new Vector3(Mathf.Cos(a) * 2.1f, 0f, Mathf.Sin(a) * 2.1f));
        }, y.ToArray());
    }

    void CocuguCagir()
    {
        cocukGeliyor = true;
        gCocuk.Tamamla();
        cocuk.panik = 0.4f;
        cocuk.Soyle("Elimi bırakma, olur mu?");
        OyuncuEli.IkisiniTitret(0.3f, 0.1f);
        iz.Clear();
        cocukIzi = 0;
        cocuk.Git(1.7f, null, yol.Bul(cocuk.transform.position, Oyuncu.AyakKonumu + (cocuk.transform.position - Oyuncu.AyakKonumu).normalized * 0.7f));
    }

    EylemNoktasi rafEli;
    float gicirti;

    /// Devrilen rafın kenarı: oyuncu tutup kaldırır. Tek başına yerinden ancak oynar; görevli gelince kalkar.
    void RafTutamagi()
    {
        rafEli = EylemNoktasi.Yap("RafKenari", sikistiranRaf.transform, sikistiranRaf.transform.position, new Vector3(0.4f, 0.4f, 1.2f), "Rafın kenarını kaldır", 2.6f);
        rafEli.uygun = () => oyun.asama == OyunAsamasi.Tahliye && sikistiranRaf.devrildi && !gSikisan.tamamlandi;
        rafEli.sinir = 0.12f;
        rafEli.basladi = () =>
        {
            SesUretici.Cal(SesUretici.Gicirti, rafEli.transform.position, 0.7f);
            if (!yardimGeldi) RafiKaldir();
        };
        rafEli.ilerledi = o =>
        {
            sikistiranRaf.Kaldir(Mathf.Lerp(sikistiranRaf.sonAci, 48f, o));
            gicirti -= Time.deltaTime;
            if (gicirti <= 0f && o > 0.02f) { gicirti = Random.Range(0.5f, 0.9f); SesUretici.Cal(SesUretici.Gicirti, rafEli.transform.position, 0.35f + 0.4f * o); }
            MasaustuTestKontrol.Sarsil(0.0025f);
        };
        rafEli.bitti = () => StartCoroutine(Kurtuldu());
    }

    /// Tutulacak yer: devrilmiş rafın, sıkışan kişiye yakın yüksek kenarı.
    void RafKenariniBul()
    {
        Vector3 s = sikisan.transform.position;
        Bounds b = sikistiranRaf.kutu.bounds;
        Vector3 dis = s + (Oyuncu != null ? (Oyuncu.AyakKonumu - s).normalized : Vector3.forward) * 0.2f;
        dis.y = 0.85f;
        Vector3 p = sikistiranRaf.kutu.ClosestPoint(dis);
        rafEli.transform.position = new Vector3(p.x, Mathf.Clamp(p.y, 0.6f, 1.15f), p.z);
    }

    void RafiKaldir()
    {
        yardimGeldi = true;
        gorevli.Soyle("Dur, tek başına kalkmaz! Geliyorum.");
        oyun.Uyar("Raf tek başına kalkmıyor. Bırakma, yardım geliyor.");
        Vector3 p = sikisan.transform.position;
        gorevli.Git(2.3f, () =>
        {
            gorevli.Don(p);
            StartCoroutine(Kaldirma());
        }, yol.Bul(gorevli.transform.position, p + new Vector3(0.75f, 0f, 0.45f)));
    }

    IEnumerator Kaldirma()
    {
        gorevli.Soyle("Bir, iki, üç... Kaldır!");
        gorevliEli = new GameObject("GorevliEli").transform;
        gorevliEli.SetParent(sikistiranRaf.transform, true);
        Vector3 y = gorevli.transform.position + gorevli.transform.forward * 0.42f + Vector3.up * 0.8f;
        gorevliEli.position = sikistiranRaf.kutu.ClosestPoint(y);
        gorevli.ikiEl = true;
        gorevli.elVerilen = gorevliEli;
        yield return new WaitForSeconds(0.8f);
        rafEli.sinir = 1f;
        while (!gSikisan.tamamlandi)
        {
            yield return new WaitForSeconds(4f);
            if (!gSikisan.tamamlandi && !rafEli.Tutuluyor) gorevli.Soyle("Öbür ucundan tut, birlikte kaldıralım!");
        }
    }

    Transform gorevliEli;

    IEnumerator Kurtuldu()
    {
        sikisan.Kalk();
        sikisan.topal = true;
        sikisan.Soyle("Çıktım! Allah razı olsun.");
        gSikisan.Tamamla();
        Disari(sikisan, 1.0f, 8);
        yield return new WaitForSeconds(2.2f);
        gorevli.elVerilen = null;
        gorevli.ikiEl = false;
        sikistiranRaf.Kaldir(sikistiranRaf.sonAci);
        SesUretici.Cal(SesUretici.Gumbur, sikistiranRaf.transform.position, 0.5f);
        Disari(gorevli, 1.05f, 9);
    }

    void CakmagiSondur()
    {
        cakmakSondu = true;
        cakmakAlevi.enabled = false;
        cakmakci.Soyle("Haklısın, gaz kaçağı olabilir. Telefonun ışığını açıyorum.");
        Dogru("Karanlıkta çakmak yakan kişiyi durdurdun");
        StartCoroutine(CakmakciCiksin());
    }

    IEnumerator CakmakciCiksin() { yield return new WaitForSeconds(2.5f); Disari(cakmakci, 1.4f, 7); }

    /// Acil çıkış kapısının itme kolu.
    public void KapiAc()
    {
        if (kapiAcik || kapiAciliyor) return;
        if (oyun.asama != OyunAsamasi.Tahliye) { oyun.Uyar("Acil çıkış burası. Yerini aklında tut."); gCikis.Tamamla(); return; }
        kapiAciliyor = true;
        StartCoroutine(KapiDon());
    }

    IEnumerator KapiDon()
    {
        SesUretici.Cal(SesUretici.Tok, cikisKapisi.position, 0.7f);
        float t = 0f;
        Quaternion a = cikisKapisi.localRotation;
        while (t < 1f)
        {
            t += Time.deltaTime / 0.9f;
            if (t > 0.5f) kapiAcik = true;
            cikisKapisi.localRotation = a * Quaternion.Euler(0f, kapiAcisi * Mathf.SmoothStep(0f, 1f, t), 0f);
            yield return null;
        }
    }

    public float kapiAcisi = 100f;

    void SepetAlindi()
    {
        if (sepetVar) return;
        sepetVar = true;
        oyun.Uyar(Masaustu ? "İstersen raftaki ürünlere bakıp [E] ile sepete koyabilirsin." : "İstersen öbür elinle raftan ürün alıp sepete bırakabilirsin.");
    }

    static bool Masaustu { get { return OyuncuSecici.Ornek == null || OyuncuSecici.Ornek.masaustuAcik; } }

    // ---------------------------------------------------------------- Her kare
    void Update()
    {
        if (Oyuncu == null || Oyuncu.kafa == null || Time.deltaTime <= 0f) return;
        Vector3 a = Oyuncu.AyakKonumu;
        if (cakmakAlevi != null && cakmakAlevi.enabled)
        {
            cakmakAlevi.transform.position = cakmakci.transform.position + cakmakci.transform.forward * 0.34f + Vector3.up * 1.28f;
            cakmakAlevi.intensity = 0.9f + 0.35f * Mathf.PerlinNoise(Time.time * 7f, 0.3f);
        }
        if (oyun.asama == OyunAsamasi.Hazirlik) Hazirlik(a);
        else if (oyun.asama == OyunAsamasi.Deprem) Deprem(a);
        else if (oyun.asama == OyunAsamasi.Tahliye) Tahliye(a);
    }

    float bakis;
    void Hazirlik(Vector3 a)
    {
        if (!gCikis.tamamlandi && cikisLevhasi != null)
        {
            Vector3 f = cikisLevhasi.position - Oyuncu.KafaKonumu;
            bool goruyor = f.magnitude < 13f && Vector3.Angle(Oyuncu.kafa.forward, f) < 14f && !Physics.Linecast(Oyuncu.KafaKonumu, cikisLevhasi.position - f.normalized * 0.4f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            bakis = goruyor ? bakis + Time.deltaTime : 0f;
            if (bakis > 0.8f) { gCikis.Tamamla(); oyun.Uyar("Yeşil levha acil çıkışı gösterir: depo kapısından geçilip arka bahçeye çıkılıyor."); }
        }
    }

    static bool RafArasinda(Vector3 a) { return a.x < 2.2f && a.z > -2.6f && a.z < 4.7f; }

    void Deprem(Vector3 a)
    {
        Tutunma.Yakin = Oyuncu.guvenliBolgede;
        if (!sarsintida || Oyuncu.guvenliBolgede) return;
        if (RafArasinda(a))
        {
            urunSayaci -= Time.deltaTime * oyun.deprem.Guc;
            if (urunSayaci <= 0f)
            {
                urunSayaci = Random.Range(1.0f, 1.8f);
                bool korundu = sepet.BasUstunde;
                Oyuncu.HasarAl(korundu ? 2f : 9f);
                if (korundu) sepet.Titret(0.8f, 0.12f);
                SesUretici.Cal(SesUretici.Tok, Oyuncu.KafaKonumu, 0.7f);
                oyun.Uyar(korundu ? "Raftan düşenler sepete çarptı! Rafların arasından çık!"
                    : sepet.Elde ? "Başına ürün düştü! Sepeti başının üstüne kaldır ve rafların arasından çık!" : "Raftan ürün düşüyor! Rafların arasından çık!");
            }
        }
        if (!vitrinYarasi && a.z < -6.4f)
        {
            vitrinSuresi += Time.deltaTime;
            if (vitrinSuresi > 0.9f)
            {
                vitrinYarasi = true;
                for (int i = 0; i < camlar.Length; i++) if (camlar[i] != null) camlar[i].Kir();
                Oyuncu.HasarAl(35f);
                oyun.Ceza("Vitrin camı patladı! Camdan uzaklaş.", "Sarsıntı sürerken ön kapıya koştun",
                    "Sarsıntıda vitrine ve kapıya koşma: cam kırılır, tabela düşer, kalabalık ezer. Olduğun yere yakın, alçak ve sağlam bir şeyin yanına çök.");
            }
        }
    }

    bool disarida;

    void Tahliye(Vector3 a)
    {
        if (rafEli != null && !rafEli.Tutuluyor && rafEli.oran < 0.01f && rafEli.uygun()) RafKenariniBul();
        // Çocuğun sesi
        if (!cocukGeliyor)
        {
            cocukSes -= Time.deltaTime;
            if (cocukSes <= 0f) { cocukSes = Random.Range(7f, 10f); cocuk.Soyle(Random.value < 0.5f ? "Anne! Neredesin?" : "Karanlık... Korkuyorum!"); }
        }
        else if (!kavustu) CocukIzlesin(a);

        // Ön kapıdaki kırık vitrin
        if (!camYarasi && a.z < -6.3f && Mathf.Abs(a.x + 6f) < 2.2f)
        {
            camYarasi = true;
            Oyuncu.HasarAl(20f);
            SesUretici.Cal(SesUretici.CamPatlama, OnKapi + Vector3.up * 2f, 0.9f);
            oyun.Ceza("Kapının üstünden cam düştü! Bu kapı açılmıyor, arka çıkışı kullan.", "Sıkışmış ön kapıyı zorladın",
                "Kapı sıkışmışsa zorlama, altında durma. Her markette yeşil levhayla gösterilen ikinci bir çıkış vardır.");
        }

        // Çamaşır suyu + tuz ruhu: zehirli gaz
        if (a.x > -8.2f && a.x < -6.2f && a.z > -2.2f && a.z < 4.4f)
        {
            Oyuncu.HasarAl(7f * Time.deltaTime);
            if (!gazYarasi)
            {
                gazYarasi = true;
                SesUretici.Cal(SesUretici.Oksuruk, Oyuncu.KafaKonumu, 0.9f);
                oyun.Ceza("Çamaşır suyu ile tuz ruhu karışmış, zehirli gaz çıkıyor! Geri dön.", "Dökülen temizlik malzemelerinin arasına girdin",
                    "Çamaşır suyu ile tuz ruhu karışınca klor gazı çıkar. Keskin koku alırsan oradan uzaklaş, başka koridordan dolaş.");
            }
        }

        if (!disarida && a.x > 13f) { disarida = true; oyun.Uyar("Dışarıdasın. Binadan uzaklaş, toplanma alanına geç."); }
        if (disarida && !bitiyor && Yatay(a, Toplanma) < 4.2f)
        {
            if (cocukGeliyor && !kavustu) StartCoroutine(Kavus());
            else if ((!cocukGeliyor || !gSikisan.tamamlandi) && !bildirildi)
            {
                if (!gorevliCikti) { gorevliCikti = true; gorevli.Isinla(Toplanma + new Vector3(-1.2f, 0f, 1.6f)); gorevli.Dur(); gorevli.Kalk(); gorevli.Don(a); gorevli.Soyle("Herkes çıktı mı? İçeride kalan gördün mü?", 4f); StartCoroutine(EkiplereBildir()); }
            }
            else StartCoroutine(Bitis());
        }
    }

    bool gorevliCikti;

    void CocukIzlesin(Vector3 a)
    {
        if (iz.Count == 0 || Vector3.Distance(iz[iz.Count - 1], a) > 0.4f) iz.Add(a);
        // Yakınken oyuncunun elinden tutar; geride kalırsa bırakır, yetişince yeniden tutar.
        Transform el = OyuncuEli.Yakin(cocuk.transform.position + Vector3.up * 0.7f);
        cocuk.elVerilen = el != null && Vector3.Distance(el.position, cocuk.transform.position + Vector3.up * 0.75f) < 0.95f ? el : null;
        float u = Yatay(cocuk.transform.position, a);
        int son = iz.Count - 1;
        if (cocuk.Yuruyor || son <= cocukIzi || u < 0.85f) return;
        Vector3[] y = new Vector3[son - cocukIzi];
        for (int i = 0; i < y.Length; i++) y[i] = iz[cocukIzi + 1 + i];
        cocukIzi = son;
        cocuk.Git(u > 3.5f ? 2.8f : 1.8f, null, y);
    }

    IEnumerator Kavus()
    {
        kavustu = true;
        cocuk.elVerilen = null;
        if (!kalabalikDondu) { anne.Dur(); anne.Isinla(Toplanma + new Vector3(1.4f, 0f, 1.2f)); }
        else if (Yatay(anne.transform.position, Toplanma) > 4f) { anne.Dur(); anne.Isinla(Toplanma + new Vector3(1.4f, 0f, 1.2f)); }
        anne.Don(cocuk.transform.position);
        anne.Soyle("Ali! Oğlum!");
        cocuk.Soyle("Anne!");
        Vector3 yer = anne.transform.position + (cocuk.transform.position - anne.transform.position).normalized * 0.5f;
        if (Yatay(cocuk.transform.position, Toplanma) > 9f) cocuk.Isinla(Toplanma + Vector3.left * 4f);
        cocuk.Git(3f, () => { cocuk.Don(anne.transform.position); anne.panik = 0.1f; anne.Soyle("Çok teşekkür ederim, onu sen getirdin."); }, yer);
        yield return new WaitForSeconds(4.5f);
    }

    IEnumerator EkiplereBildir()
    {
        yield return new WaitForSeconds(3.5f);
        bildirildi = true;
        if (!cocukGeliyor) oyun.HataYap("Markette kaybolan çocuğu fark etmeden çıktın", "Çıkarken seslen ve dinle; çocuklar saklanır. İçeride kalan olduğunu öğrenirsen geri girme, ekiplere yerini bildir.");
        gorevli.Soyle("Tamam, yerlerini ekiplere söylüyorum. Sen geri girme.");
        Dogru("İçeride kalanlar için geri girmedin, ekipler bilgilendirildi");
    }

    IEnumerator Bitis()
    {
        bitiyor = true;
        yield return new WaitForSeconds(2f);
        oyun.toplanmaAlani = toplanma;
    }

    void Bitiyor(bool basarili)
    {
        Tutunma.Yakin = false;
        if (!basarili) return;
        if (!kalabalikDondu) oyun.HataYap("Ön kapıya yığılanlara arka çıkışı söylemedin", "Kalabalık bildiği kapıya yığılır. Başka çıkış biliyorsan yüksek sesle söyle; herkes daha hızlı çıkar.");
        if (!gSikisan.tamamlandi) oyun.HataYap("Raf altında kalan kişiye yardım çağırmadın", "Ağır eşyayı tek başına kaldırmaya çalışma, en az iki kişi çağır. Kaldıramıyorsanız yerini ekiplere bildir.");
        if (!cakmakSondu && cakmakAlevi != null && cakmakAlevi.enabled) oyun.HataYap("Karanlıkta çakmak yakan kişiyi uyarmadın", "Deprem sonrası çakmak, kibrit ve mum yakma, elektrik düğmesine dokunma; gaz kaçağı patlar. El feneri kullan.");
        if (!rafYarasi && !vitrinYarasi) oyun.DogruYap("Raflardan ve vitrinden uzak durdun");
    }
}
