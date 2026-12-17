using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

/// <summary>
/// Final (Enkaz): oyuncu yıkılan binanın altında küçük bir boşlukta sıkışmıştır, yürüyemez.
/// Ekip çalışırken (gürültü) gücünü korur; "SESSİZLİK" anında düdük çalar ya da boruya vurur.
/// Üç işaret duyulunca ekip enkazı açar, oyuncu sakin kalıp itfaiyecinin elini tutar ve dışarı çıkar.
/// </summary>
public class EnkazYoneticisi : MonoBehaviour
{
    public static EnkazYoneticisi Ornek;

    [Header("Kurtarma döngüsü (saniye)")]
    public float enAzGurultu = 8f;
    public float enCokGurultu = 11f;
    public float sessizlikSuresi = 8f;
    public int gerekenIsaret = 3;

    [Header("Enerji")]
    public float saniyedeEnerji = 0.26f;
    [Tooltip("Ağız-burun kapatılmazsa toz yüzünden eklenen kayıp")]
    public float tozEkKayip = 0.45f;
    public float bosIsaretKaybi = 4f;

    [Header("Bağlantılar")]
    public Gorev gBez, gIsaret, gKomsu;
    public Transform kurtarmaSesNoktasi;
    public ParticleSystem tozEfekti;
    public ParticleSystem artciTozu;
    public ParticleSystem vuruTozu;
    public Transform[] taslar = new Transform[0];       // açıklığı kapatan taşlar: itfaiyeci sırayla elleriyle çeker
    public Vector3[] tasBoyu = new Vector3[0];
    public Vector3[] tasYeri = new Vector3[0];          // taşın yana bırakıldığı yer
    public Rigidbody[] kirintilar = new Rigidbody[0];   // taş oynarken dökülen küçük parçalar
    public KurtarmaciBeden kurtarmaci;
    public Transform kurtarmaciYeri;                    // diz çöktüğü yer, öne bakar
    public Transform tavan;                             // çöken döşeme: artçıda iner
    public Rigidbody[] cakillar = new Rigidbody[0];
    public DarbeYuzeyi komsuDuvari;
    public Light kurtarmaIsigi;
    public Light fener;
    public GameObject elNoktasi;                        // itfaiyecinin eli (EtkilesimNesnesi)
    public VrTutamak elTutamagi;                        // VR: el gerçekten kavranır ve bırakılmaz
    public Transform disariNoktasi;

    [Header("Kişiler")]
    public Insan ekipSesi;       // görünmez: dışarıdaki ses
    public Insan komsuSesi;      // görünmez: duvarın arkasındaki kazazede
    public Insan itfaiyeci;
    public Insan itfaiyeci2;
    public Insan saglikci;
    public Insan komsu;          // dışarıda kurtarılmış hâli

    [Header("Durum (otomatik)")]
    public bool sessizlik;
    public int duyulanIsaret;
    public float sayac;

    AudioSource matkap, siren;
    bool basladi, bulundu, kapandi, gurultuUyarisi, komsuSakin, komsuBildirildi, artciOldu, elTutuldu, ilkSessizlik = true;
    static bool masaustu { get { return OyuncuSecici.Ornek != null && OyuncuSecici.Ornek.masaustuAcik; } }
    float komsuSes = 5f, ayaktaKafa = -1f, sonVurus = -10f;
    int vurus, acilan, kirinti;
    float isikGucu;
    const int IlkAcilan = 3;                            // ikinci işaretten sonra çekilen taş sayısı
    bool duvarIpucu, soruldu;
    AudioLowPassFilter bogukluk;
    Image perde;

    public string DurumYazisi { get { return ""; } }
    OyunYoneticisi Oyun { get { return OyunYoneticisi.Ornek; } }
    OyuncuDurumu Oyuncu { get { return OyuncuDurumu.Ornek; } }

    void Awake()
    {
        Ornek = this;
        if (kurtarmaIsigi != null) { isikGucu = kurtarmaIsigi.intensity; kurtarmaIsigi.intensity = 0f; kurtarmaIsigi.enabled = false; }
        if (fener != null) fener.enabled = false;
        if (elNoktasi != null) elNoktasi.SetActive(false);
    }

    IEnumerator Start()
    {
        foreach (Insan i in new[] { ekipSesi, komsuSesi }) if (i != null) foreach (Renderer r in i.GetComponentsInChildren<Renderer>(true)) if (r.GetComponentInParent<Canvas>() == null) r.enabled = false;
        ekipSesi.BalonHepUstte(); komsuSesi.BalonHepUstte(); itfaiyeci.BalonHepUstte();
        itfaiyeci.gameObject.SetActive(false);
        komsu.gameObject.SetActive(false);
        Transform ses = kurtarmaSesNoktasi != null ? kurtarmaSesNoktasi : transform;
        matkap = SesUretici.DonguKaynagi(ses.gameObject, SesUretici.Matkap, 0.55f, true);
        bogukluk = SesUretici.Bogukla(matkap, 700f);      // arada metrelerce moloz var; ekip yaklaştıkça netleşir
        siren = SesUretici.DonguKaynagi(gameObject, SesUretici.Siren, 0.06f, false);

        komsuDuvari.ipucu = "Duvara vur";
        komsuDuvari.uygun = () => basladi && !elTutuldu && (!komsuSakin || sessizlik || (soruldu && !komsuBildirildi));
        komsuDuvari.Vuruldu += DuvaraVuruldu;

        yield return null;
        OyuncuSecici.HareketiAyarla(false);
        foreach (MasaustuTestKontrol m in FindObjectsByType<MasaustuTestKontrol>(FindObjectsInactive.Include)) m.comelmeGozYuksekligi = 1.22f;   // otururken öne eğilme
        PerdeKur(1f);
        SesUretici.Cal(SesUretici.Gumbur, Oyuncu.KafaKonumu, 0.5f);
        yield return new WaitForSeconds(1.2f);
        yield return Karart(1f, 0f, 3f);
        SesUretici.Cal(SesUretici.Oksuruk, Oyuncu.KafaKonumu, 0.5f);
        siren.Play();
        basladi = true;
        GurultuyeGec(5f);
        ayaktaKafa = Oyuncu.KafaYuksekligi;
    }

    // ---------------------------------------------------------------- Gürültü / sessizlik
    void GurultuyeGec(float sure)
    {
        sessizlik = false;
        sayac = sure;
        matkap.Play();
        if (tozEfekti != null) tozEfekti.Play();
    }

    void SessizligeGec()
    {
        sessizlik = true;
        sayac = sessizlikSuresi;
        matkap.Stop();
        siren.volume = 0.02f;
        if (tozEfekti != null) tozEfekti.Stop();
        ekipSesi.Soyle(ilkSessizlik ? "SESSİZLİK! Sesimi duyan var mı?" : "SESSİZLİK! Dinliyoruz...", 4f);
        Oyun.Uyar(ilkSessizlik ? "Ekip dinliyor. Şimdi düdüğü çal ya da demirle boruya vur!" : "Ekip dinliyor. İşaret ver!");
        ilkSessizlik = false;
        SesUretici.Cal(SesUretici.Bildirim, Oyuncu.KafaKonumu, 0.5f);
    }

    void Update()
    {
        if (!basladi || kapandi || Oyun == null || Oyuncu == null || Time.deltaTime <= 0f) return;
        if (!Oyun.OyunSuruyor) { Kapat(); return; }
        if (bulundu) return;

        Oyuncu.Harca((saniyedeEnerji + (gBez.tamamlandi ? 0f : tozEkKayip)) * Time.deltaTime);

        if (!komsuSakin && !sessizlik)
        {
            komsuSes -= Time.deltaTime;
            if (komsuSes <= 0f)
            {
                komsuSes = Random.Range(8f, 11f);
                komsuSesi.Soyle(Random.value < 0.5f ? "İmdaat! Kurtarın beni!" : "Kimse yok mu?! İmdaat!", 3f);
                SesUretici.Cal(SesUretici.Duvar, DuvarArkasi, 0.35f, 0.85f);
                if (!duvarIpucu) { duvarIpucu = true; StartCoroutine(DuvarIpucu()); }
            }
        }

        sayac -= Time.deltaTime;
        if (sayac > 0f) return;
        siren.volume = 0.06f;
        if (sessizlik) GurultuyeGec(Random.Range(enAzGurultu, enCokGurultu));
        else SessizligeGec();
    }

    // ---------------------------------------------------------------- Kararlar
    Vector3 DuvarArkasi { get { return komsuDuvari.transform.position + Vector3.left * 0.5f; } }

    IEnumerator DuvarIpucu()
    {
        yield return new WaitForSeconds(2.8f);
        if (!komsuSakin) Oyun.Uyar("Duvarın arkasında biri var, bağırıp gücünü tüketiyor. Duvara iki kez vur: yalnız olmadığını bilsin.");
    }

    /// Oyuncu soldaki duvara eliyle vurdu: önce komşuyla haberleşme, sessizlikte işaret.
    void DuvaraVuruldu(float guc)
    {
        if (!basladi || kapandi) return;
        vurus = Time.time - sonVurus < 3f ? vurus + 1 : 1;
        sonVurus = Time.time;
        if (!komsuSakin) { if (vurus >= 2) { vurus = 0; KomsuyuSakinlestir(); } return; }
        if (soruldu && !komsuBildirildi) { if (vurus >= 2) { vurus = 0; KomsuyuBildir(); } return; }
        if (!sessizlik || vurus < 2) return;
        vurus = 0;
        if (guc < 0.35f) Oyun.Uyar("Çok hafif vurdun, duyulmadı. Daha sert vur.");
        else IsaretVer("duvara vurarak");
    }

    /// Duvarın arkasından gelen karşılık: tok vuruşlar, her birinde duvardan toz dökülür.
    IEnumerator KomsuVursun(int kac)
    {
        for (int i = 0; i < kac; i++)
        {
            SesUretici.Cal(SesUretici.Duvar, DuvarArkasi, 0.8f, 0.82f);
            DarbeYuzeyi.TozSac(vuruTozu, komsuDuvari.transform.position + new Vector3(0.03f, Random.Range(-0.1f, 0.15f), Random.Range(-0.15f, 0.2f)), Vector3.right, 6);
            MasaustuTestKontrol.Sarsil(0.003f);
            yield return new WaitForSeconds(0.42f);
        }
    }

    void KomsuyuSakinlestir()
    {
        komsuSakin = true;
        gKomsu.Tamamla();
        StartCoroutine(KomsuCevabi());
    }

    IEnumerator KomsuCevabi()
    {
        yield return new WaitForSeconds(0.9f);
        yield return KomsuVursun(3);
        yield return new WaitForSeconds(0.5f);
        komsuSesi.Soyle("Duydum seni! Yalnız değilmişim... Adım Nurten. Tamam, bağırmıyorum.", 5f);
    }

    void KomsuyuBildir()
    {
        komsuBildirildi = true;
        StartCoroutine(Bildirme());
    }

    IEnumerator Bildirme()
    {
        yield return new WaitForSeconds(0.8f);
        yield return KomsuVursun(3);
        yield return new WaitForSeconds(0.4f);
        itfaiyeci.Soyle("Duydum! Duvarın arkasında biri daha var. İkinci ekip ona gidiyor!", 4.5f);
        Oyun.DogruYap("Duvara vurup yandaki kazazedenin yerini ekibe duyurdun");
        SesUretici.Cal(SesUretici.Dogru, Oyuncu.KafaKonumu, 0.5f);
    }

    public void DudukCal() { IsaretVer("düdük çalarak"); }

    public void BoruyaVur(float guc)
    {
        if (guc >= 0.35f) IsaretVer("boruya vurarak");
        else if (sessizlik) Oyun.Uyar("Çok hafif vurdun, duyulmadı. Daha sert vur.");
    }

    void IsaretVer(string yol)
    {
        if (!basladi || bulundu || kapandi) return;
        if (!sessizlik)
        {
            Oyuncu.Harca(bosIsaretKaybi);
            Oyun.Uyar("Makineler çalışırken seni duyamazlar. Sessizliği bekle, gücünü koru.");
            if (!gurultuUyarisi)
            {
                gurultuUyarisi = true;
                Oyun.HataYap("Gürültü varken işaret verip gücünü harcadın",
                    "Kurtarma ekipleri belirli aralıklarla sessizlik ister; işaretini o anda ver, gürültüde dinlen.");
            }
            return;
        }
        duyulanIsaret++;
        SesUretici.Cal(SesUretici.Dogru, Oyuncu.KafaKonumu, 0.35f);
        if (duyulanIsaret >= gerekenIsaret)
        {
            bulundu = true;
            gIsaret.Tamamla();
            Oyun.DogruYap("Sessizlik anında " + yol + " yerini belli ettin");
            StartCoroutine(Kurtarma());
            return;
        }
        ekipSesi.Soyle(duyulanIsaret == 1 ? "Bir ses var! Tekrar ses ver!" : "Yaklaştık! Bir kez daha!", 4f);
        bogukluk.cutoffFrequency = duyulanIsaret == 1 ? 1300f : 2400f;
        GurultuyeGec(duyulanIsaret == 1 ? 15f : 13.5f);
        if (duyulanIsaret == 2) StartCoroutine(DelikAc());
        if (duyulanIsaret == 1 && !artciOldu) StartCoroutine(Artci());
    }

    /// İkinci işaretten sonra itfaiyeci üstteki taşları çeker: dışarının ışığı ve feneri görünür.
    IEnumerator DelikAc()
    {
        yield return new WaitForSeconds(2.2f);
        if (kapandi) yield break;
        KurtarmaciGelsin();
        while (acilan < IlkAcilan && !bulundu && !kapandi) yield return TasCek(acilan++);
        if (!bulundu && !kapandi) itfaiyeci.Soyle("Bir boşluk açtık! Işığı görüyor musun?", 3.5f);
        kurtarmaci.bak = Oyuncu.kafa;
        calisiyor = false;
    }

    bool calisiyor;

    void KurtarmaciGelsin()
    {
        calisiyor = true;
        if (itfaiyeci.gameObject.activeSelf) return;
        itfaiyeci.gameObject.SetActive(true);
        itfaiyeci.Yaralan();                  // kendi başına yürümesin; duruşu KurtarmaciBeden hesaplar
        kurtarmaci.Basla(kurtarmaciYeri.position, kurtarmaciYeri.forward);
        fener.enabled = true;
    }

    // ---------------------------------------------------------------- Artçı: başını koru
    IEnumerator Artci()
    {
        artciOldu = true;
        yield return new WaitForSeconds(4.5f);
        if (bulundu || kapandi) yield break;
        Oyun.Uyar(masaustu ? "Artçı! C ile öne eğil, sağ tıkla ellerini başına götür!" : "Artçı! Öne eğil, iki elinle başını koru!");
        Oyun.deprem.ArtciBaslat(0.35f, 5f);
        if (artciTozu != null) artciTozu.Play();
        SesUretici.Cal(SesUretici.Gocuk, tavan.position, 0.9f);
        SesUretici.Cal(SesUretici.Gicirti, tavan.position, 0.8f, 0.7f);
        StartCoroutine(TavanInsin());
        float t = 0f, egik = 0f;
        while (t < 5f)
        {
            t += Time.deltaTime;
            if (Oyuncu.KafaYuksekligi < ayaktaKafa - 0.16f || VrElGorseli.BasKorunuyor) egik += Time.deltaTime;     // öne eğilmek ya da elleri başa götürmek
            yield return null;
        }
        if (egik > 2f) { Oyun.DogruYap("Artçıda başını korudun"); Oyun.Uyar("Geçti. Başını koruduğun için parçalar sana zarar vermedi."); }
        else
        {
            Oyuncu.HasarAl(12f);
            SesUretici.Cal(SesUretici.Tok, Oyuncu.KafaKonumu, 0.8f);
            Oyun.Ceza("Tavandan düşen parça başına çarptı!", "Artçıda başını korumadın", "Enkaz altında artçı olursa öne eğil, başını ve enseni kollarınla koru.");
        }
    }

    /// Döşeme sarsıntıyla birkaç santim oturur, altından çakıl dökülür.
    IEnumerator TavanInsin()
    {
        Vector3 k0 = tavan.position;
        Quaternion q0 = tavan.rotation;
        float t = 0f;
        int c = 0;
        while (t < 1f)
        {
            t = Mathf.Min(1f, t + Time.deltaTime / 4.2f);
            // Kademe kademe iner: tutunur, kayar, yine tutunur.
            float a = t >= 1f ? 1f : (Mathf.Floor(t * 4f) + Mathf.SmoothStep(0f, 1f, Mathf.Repeat(t * 4f, 1f) / 0.35f)) / 4f;
            tavan.position = k0 + Vector3.down * 0.045f * a + Random.insideUnitSphere * 0.0025f * (1f - t);
            tavan.rotation = q0 * Quaternion.Euler(0.8f * a, 0f, -0.5f * a);
            while (c < cakillar.Length && t > c / (float)cakillar.Length * 0.85f)
            {
                Rigidbody r = cakillar[c++];
                r.gameObject.SetActive(true);
                r.isKinematic = false;
                r.angularVelocity = Random.insideUnitSphere * 5f;
                if (c % 3 == 0) SesUretici.Cal(SesUretici.Tas, r.position, 0.35f);
            }
            yield return null;
        }
    }

    // ---------------------------------------------------------------- Kurtarılma
    IEnumerator Kurtarma()
    {
        sessizlik = false;
        matkap.Stop();
        ekipSesi.Soyle("Duyduk seni! Yerini bulduk, geliyoruz. Kıpırdama!", 5f);
        yield return new WaitForSeconds(4f);
        bogukluk.cutoffFrequency = 5000f;
        while (calisiyor) yield return null;      // elindeki taşı bitirsin
        KurtarmaciGelsin();
        while (acilan < taslar.Length) yield return TasCek(acilan++);
        kurtarmaci.Dinlen(0); kurtarmaci.Dinlen(1);
        kurtarmaci.bak = Oyuncu.kafa;
        if (tozEfekti != null) tozEfekti.Stop();
        itfaiyeci.Soyle("Seni görüyorum! Geçmiş olsun. Yanında başka kimse var mı?", 5f);
        soruldu = true;
        yield return new WaitForSeconds(2.5f);
        if (!komsuBildirildi) Oyun.Uyar("Yan duvara iki kez vur: Nurten Hanım karşılık versin, ekip yerini duysun.");
        float bekle = 0f;
        while (!komsuBildirildi && bekle < 14f) { bekle += Time.deltaTime; yield return null; }
        yield return new WaitForSeconds(komsuBildirildi ? 7.5f : 0.5f);
        itfaiyeci.Soyle("Sakın kendin çıkmaya çalışma. Elini uzat, yavaşça alıyorum.", 60f);
        Oyun.Uyar(masaustu ? "İtfaiyecinin eline bak, E ile tut." : "İtfaiyecinin uzattığı eli tut.");
        elNoktasi.SetActive(true);
        BoxCollider elKutu = elNoktasi.GetComponent<BoxCollider>();
        if (elKutu != null) elKutu.enabled = masaustu;
        yield return ElKavra();
    }

    // ---------------------------------------------------------------- Taşların elle çekilmesi
    /// İki eliyle tutar, oynatıp gevşetir, kendine çeker, yana bırakır. Eller taşa bağlıdır; gövde elleri izler.
    IEnumerator TasCek(int no)
    {
        Transform t = taslar[no];
        Vector3 boy = tasBoyu[no], on = kurtarmaci.On, yan = kurtarmaci.Sag, p0 = t.position, geri = -on;
        Quaternion q0 = t.rotation;
        kurtarmaci.bak = t;

        // Avuçlar taşın iki yanında, parmaklar ön kenarı kavrar.
        Vector3[] ey = new Vector3[2];
        Quaternion[] eq = new Quaternion[2];
        for (int i = 0; i < 2; i++)
        {
            float s = i == 0 ? -1f : 1f;
            Vector3 yer = p0 + yan * (s * (boy.x * 0.46f + 0.004f)) + geri * (boy.z * 0.05f) + Vector3.up * boy.y * (i == 0 ? 0.12f : 0.02f);
            Quaternion aci = Quaternion.LookRotation(on - yan * (s * 0.22f) + Vector3.up * (i == 0 ? 0.10f : -0.05f), yan * s + Vector3.up * 0.35f);
            ey[i] = t.InverseTransformPoint(yer);
            eq[i] = Quaternion.Inverse(q0) * aci;
        }
        System.Action<float, float> tut = (kapama, sure) => { for (int i = 0; i < 2; i++) kurtarmaci.ElKoy(i, t.TransformPoint(ey[i]), t.rotation * eq[i], kapama, sure); };
        float z = 0f;
        for (tut(8f, 0.15f); z < 0.95f && !(kurtarmaci.Yetisti(0, 0.02f) && kurtarmaci.Yetisti(1, 0.02f)); z += Time.deltaTime) yield return null;
        SesUretici.Cal(SesUretici.Tok, p0, 0.22f, 1.2f);
        tut(30f, 0.04f);
        yield return new WaitForSeconds(0.14f);

        // Sıkışmış taş: iki yana oynatır, her seferinde biraz daha gelir.
        float agir = Mathf.Clamp01(boy.x * boy.y * boy.z / 0.016f), sure2 = 0.40f + 0.30f * agir, ton = Mathf.Lerp(1.15f, 0.85f, agir);
        kurtarmaci.zorlanma = 0.5f + 0.5f * agir;
        SesUretici.Cal(SesUretici.Surtme, p0, 0.55f, ton);
        DarbeYuzeyi.TozSac(vuruTozu, p0 + on * boy.z * 0.5f, on, 3);
        KirintiDok(p0 + on * boy.z * 0.4f + Vector3.up * boy.y * 0.4f, on, 1);
        for (float u = 0f; u < 1f;)
        {
            u = Mathf.Min(1f, u + Time.deltaTime / sure2);
            float sal = Mathf.Sin(u * Mathf.PI * 4f) * (1f - 0.25f * u);
            t.SetPositionAndRotation(p0 + geri * (0.020f * u * u + 0.004f * Mathf.Abs(sal)) + yan * 0.005f * sal, Quaternion.AngleAxis(3.2f * sal, Vector3.up) * Quaternion.AngleAxis(1.6f * Mathf.Sin(u * 19f) * u, on) * q0);
            tut(32f, 0f);
            yield return null;
        }

        // Kurtulur: önce direnir, sonra kayarak gelir.
        Vector3 p1 = t.position, p2 = p0 + geri * (0.30f + boy.z * 0.5f) + Vector3.up * 0.035f;
        Quaternion q1 = t.rotation, q2 = Quaternion.AngleAxis(-9f, yan) * q0;
        SesUretici.Cal(SesUretici.Tas, p0, 0.55f, ton);
        DarbeYuzeyi.TozSac(vuruTozu, p0, on + Vector3.down * 0.4f, 5);
        KirintiDok(p0 + Vector3.up * boy.y * 0.45f, on, 2);
        MasaustuTestKontrol.Sarsil(0.003f);
        acilanOran = (no + 1f) / taslar.Length;
        kurtarmaIsigi.enabled = true;
        float cek = 0.50f + 0.22f * agir;
        for (float u = 0f; u < 1f;)
        {
            u = Mathf.Min(1f, u + Time.deltaTime / cek);
            float a = u * u * (3f - 2f * u);
            a = Mathf.Lerp(a, u * u, 0.35f);
            t.SetPositionAndRotation(Vector3.Lerp(p1, p2, a) + Vector3.up * 0.02f * Mathf.Sin(a * Mathf.PI), Quaternion.Slerp(q1, q2, a));
            kurtarmaIsigi.intensity = Mathf.MoveTowards(kurtarmaIsigi.intensity, isikGucu * acilanOran, Time.deltaTime * isikGucu);
            tut(32f, 0f);
            yield return null;
        }

        // Yana döner, yere bırakır.
        Vector3 son = tasYeri[no], ara = Vector3.Lerp(p2, son, 0.45f) + Vector3.up * 0.09f + geri * 0.05f;
        Quaternion q3 = Quaternion.AngleAxis(Vector3.Dot(son - p2, yan) > 0f ? 38f : -38f, Vector3.up) * q0;
        kurtarmaci.zorlanma = 0.35f;
        float tasi = 0.62f;
        for (float u = 0f; u < 1f;)
        {
            u = Mathf.Min(1f, u + Time.deltaTime / tasi);
            float a = Mathf.SmoothStep(0f, 1f, u);
            t.SetPositionAndRotation(Vector3.Lerp(Vector3.Lerp(p2, ara, a), Vector3.Lerp(ara, son, a), a), Quaternion.Slerp(q2, q3, a));
            tut(32f, 0f);
            yield return null;
        }
        SesUretici.Cal(SesUretici.Tok, son, 0.45f, 0.75f);
        SesUretici.Cal(SesUretici.Tas, son, 0.25f);
        kurtarmaci.zorlanma = 0f;
        tut(6f, 0.12f);
        yield return new WaitForSeconds(0.10f);
        kurtarmaci.Dinlen(0, 0.22f); kurtarmaci.Dinlen(1, 0.22f);
        yield return new WaitForSeconds(0.12f);
    }

    float acilanOran;

    /// Taş oynarken kenarından birkaç küçük parça içeri yuvarlanır.
    void KirintiDok(Vector3 yer, Vector3 yon, int adet)
    {
        Vector3 on2 = kurtarmaci.On;
        for (int i = 0; i < adet && kirinti < kirintilar.Length; i++)
        {
            Rigidbody r = kirintilar[kirinti++];
            r.transform.position = yer + kurtarmaci.Sag * Random.Range(-0.11f, 0.11f) + on2 * Random.Range(0f, 0.08f) + Random.insideUnitSphere * 0.03f;
            r.gameObject.SetActive(true);
            r.isKinematic = false;
            r.linearVelocity = yon * Random.Range(0.25f, 0.6f) + Random.insideUnitSphere * 0.15f;
            r.angularVelocity = Random.insideUnitSphere * 9f;
        }
    }

    // ---------------------------------------------------------------- Uzanan el
    static readonly Vector3 Destek = new Vector3(0.40f, 0.27f, 1.12f);     // sol eliyle eşiğe yaslanır

    /// İtfaiyeci sağ elini uzatır; oyuncu tutunca avuçlar kenetlenir. Bir saniyeden biraz uzun tutulursa çıkarılır.
    IEnumerator ElKavra()
    {
        Transform h = elNoktasi.transform;
        Vector3 k0 = h.position, on = kurtarmaci.On, yan = kurtarmaci.Sag;
        Quaternion acik = Quaternion.LookRotation(on + Vector3.down * 0.05f - yan * 0.12f, yan * 0.85f + Vector3.down * 0.45f);      // avuç içe ve yukarı dönük
        Transform kenet = new GameObject("Kenet").transform;
        float sure = 0f, titret = 0f, t = 0f;
        kurtarmaci.bak = Oyuncu.kafa;
        kurtarmaci.ElKoy(0, Destek, Quaternion.LookRotation(on + yan * 0.35f, Vector3.up), 14f, 0.30f, 0.15f);
        while (sure < 1.25f)
        {
            t += Time.deltaTime;
            bool tutuldu = masaustu ? masaTuttu : elTutamagi.Tutuluyor || VrElYakala(h.position);
            Vector3 nefes = Vector3.up * 0.006f * Mathf.Sin(t * 1.9f) + on * 0.012f * Mathf.Sin(t * 1.1f);
            if (tutuldu)
            {
                Vector3 py; Quaternion pq;
                if (masaustu)
                {
                    // Masaüstü eli avuca gider.
                    Vector3 omuz = Oyuncu.kafa.position + Oyuncu.kafa.right * 0.18f + Vector3.down * 0.25f;
                    kenet.position = omuz + Vector3.ClampMagnitude(k0 + nefes - omuz, 0.60f);       // kolun yettiği yer; kalanını o uzanır
                    kenet.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(k0 - omuz, Vector3.up).normalized + Vector3.up * 0.05f, Vector3.Cross(Vector3.up, k0 - omuz).normalized * 0.9f + Vector3.up * 0.35f);
                    VrElGorseli.MasaustuKenet = kenet;
                }
                bool solEl = !masaustu && OyuncuEli.Sol != null && elTutamagi.El != null && elTutamagi.El.IsChildOf(OyuncuEli.Sol);
                if (VrElGorseli.Ornek != null) VrElGorseli.Ornek.ElDurusu(solEl, out py, out pq);
                else { py = k0; pq = kenet.rotation; }
                py = k0 + Vector3.ClampMagnitude(py - k0, 0.32f);
                // Avuç avuca: sırtlar dışta, parmaklar birbirini çapraz kavrar. Sol el tutulursa üstten kavranır.
                Quaternion hq = solEl ? Quaternion.LookRotation(on - yan * 0.35f + Vector3.down * 0.1f, Vector3.up * 0.9f + yan * 0.4f)
                    : Quaternion.LookRotation(-(pq * Vector3.forward) + Vector3.down * 0.25f, -(pq * Vector3.up));
                kurtarmaci.ElKoy(1, py + pq * Vector3.up * -0.012f, hq, 34f, sure < 0.15f ? 0.08f : 0.02f);
                h.position = Vector3.Lerp(h.position, py, 1f - Mathf.Exp(-14f * Time.deltaTime));
                if (sure == 0f) SesUretici.Cal(SesUretici.Kumas, k0, 0.5f);
                sure += Time.deltaTime;
                titret -= Time.deltaTime;
                if (titret <= 0f) { titret = 0.25f; elTutamagi.Titret(0.3f + 0.4f * Mathf.Clamp01(sure), 0.08f); }
            }
            else
            {
                if (sure > 0f) { sure = 0f; Oyun.Uyar("Bırakma, elini sıkıca tut."); }
                h.position = Vector3.Lerp(h.position, k0 + nefes, 1f - Mathf.Exp(-10f * Time.deltaTime));
                kurtarmaci.ElKoy(1, h.position, acik, 12f, t < 1.2f ? 0.26f : 0.08f);
            }
            yield return null;
        }
        elTutuldu = true;
        StartCoroutine(Disari());
    }

    bool masaTuttu;

    /// VR'da oyuncu elini uzatmadan önce kavramaya basmışsa da avuç yaklaşınca tutmayı başlatır.
    bool VrElYakala(Vector3 elYeri)
    {
        if (elTutamagi == null || elTutamagi.interactionManager == null) return false;
        Transform[] eller = { OyuncuEli.Sag, OyuncuEli.Sol };
        for (int i = 0; i < 2; i++)
        {
            Transform k = eller[i];
            if (k == null || ElAleti.VrTutulan(k) != null || ElNesnesi.VrTutulan(k) != null) continue;
            NearFarInteractor n = k.GetComponentInChildren<NearFarInteractor>(true);
            if (n == null || !n.isActiveAndEnabled || n.hasSelection || !n.selectInput.ReadIsPerformed()) continue;
            if ((k.position - elYeri).sqrMagnitude > 0.20f * 0.20f) continue;
            if (!elTutamagi.IsSelectableBy((IXRSelectInteractor)n)) continue;
            elTutamagi.interactionManager.SelectEnter((IXRSelectInteractor)n, (IXRSelectInteractable)elTutamagi);
            if (elTutamagi.Tutuluyor) return true;
        }
        return false;
    }

    /// Masaüstü: itfaiyecinin eline E ile uzanıldı.
    public void ElTut() { masaTuttu = true; }

    IEnumerator Disari()
    {
        itfaiyeci.Soyle("Tuttum seni. Bitti artık, çıkıyorsun.", 3f);
        Oyun.DogruYap("Ekibin yönlendirmesini bekleyip sakince çıktın");
        // El bırakılmadan, yavaşça çekilir.
        Transform h = elNoktasi.transform;
        Vector3 c0 = h.position;
        StartCoroutine(Karart(0f, 1f, 1.9f));
        for (float u = 0f; u < 1f;)
        {
            u = Mathf.Min(1f, u + Time.deltaTime / 1.95f);
            if (masaustu && VrElGorseli.MasaustuKenet != null)
            {
                Vector3 c = c0 - kurtarmaci.On * 0.10f * Mathf.SmoothStep(0f, 1f, u);
                VrElGorseli.MasaustuKenet.position = c;
                kurtarmaci.ElKoy(1, c + VrElGorseli.MasaustuKenet.up * -0.012f, Quaternion.LookRotation(-VrElGorseli.MasaustuKenet.forward + Vector3.down * 0.25f, -VrElGorseli.MasaustuKenet.up), 34f, 0.02f);
            }
            else if (!masaustu && elTutamagi != null && elTutamagi.Tutuluyor && VrElGorseli.Ornek != null)
            {
                bool solEl = OyuncuEli.Sol != null && elTutamagi.El != null && elTutamagi.El.IsChildOf(OyuncuEli.Sol);
                Vector3 py; Quaternion pq;
                VrElGorseli.Ornek.ElDurusu(solEl, out py, out pq);
                py = c0 + Vector3.ClampMagnitude(py - c0, 0.32f);
                Quaternion hq = solEl ? Quaternion.LookRotation(kurtarmaci.On - kurtarmaci.Sag * 0.35f + Vector3.down * 0.1f, Vector3.up * 0.9f + kurtarmaci.Sag * 0.4f)
                    : Quaternion.LookRotation(-(pq * Vector3.forward) + Vector3.down * 0.25f, -(pq * Vector3.up));
                kurtarmaci.ElKoy(1, py + pq * Vector3.up * -0.012f, hq, 34f, 0.02f);
            }
            yield return null;
        }
        if (elTutamagi != null) elTutamagi.Birak();
        if (VrElGorseli.MasaustuKenet != null) Destroy(VrElGorseli.MasaustuKenet.gameObject);
        elNoktasi.SetActive(false);
        if (ElAleti.MasaustundeTutulan != null) ElAleti.MasaustundeTutulan.MasaustundeBirak();
        // Dışarısı: ekip, sağlıkçı ve (bildirildiyse) Nurten Hanım
        kurtarmaci.enabled = false;
        itfaiyeci.Kalk();
        itfaiyeci.Isinla(disariNoktasi.position + disariNoktasi.right * 1.05f + disariNoktasi.forward * 1.15f);
        itfaiyeci.Bak(Oyuncu.kafa);
        saglikci.Isinla(disariNoktasi.position + disariNoktasi.right * -0.55f + disariNoktasi.forward * 1.45f);
        saglikci.Bak(Oyuncu.kafa);
        komsu.gameObject.SetActive(true);
        OyuncuSecici.Isinla(disariNoktasi.position, disariNoktasi.eulerAngles.y);
        yield return null;
        itfaiyeci.Don(Oyuncu.AyakKonumu);
        saglikci.Don(Oyuncu.AyakKonumu);
        komsu.Don(Oyuncu.AyakKonumu);
        yield return new WaitForSeconds(0.6f);
        yield return Karart(1f, 0f, 2.2f);
        saglikci.Soyle("Geçmiş olsun. Otur, önce seni muayene edelim.", 4.5f);
        yield return new WaitForSeconds(4.5f);
        komsu.Soyle(komsuBildirildi || komsuSakin ? "Beni sen sakinleştirdin. Sağ ol evladım." : "Bizi de buldular, şükür.", 4.5f);
        yield return new WaitForSeconds(4.5f);
        if (!komsuBildirildi)
            Oyun.HataYap("Yandaki kazazedeyi ekibe bildirmedin", "Kurtarıldığında ya da ekiple konuşabildiğinde, içeride sesini duyduğun herkesi ve yerini söyle.");
        Oyun.Bitir(true, "Sakin kaldın, gücünü korudun ve yerini ekibe duyurdun.");
        Kapat();
    }

    // ---------------------------------------------------------------- Siyah perde
    void PerdeKur(float a)
    {
        GameObject g = new GameObject("Perde", typeof(RectTransform));
        g.transform.SetParent(Oyuncu.kafa, false);
        g.transform.localPosition = new Vector3(0f, 0f, 0.14f);
        g.transform.localScale = Vector3.one * 0.001f;
        Canvas c = g.AddComponent<Canvas>();
        c.renderMode = RenderMode.WorldSpace;
        c.sortingOrder = 90;
        ((RectTransform)g.transform).sizeDelta = new Vector2(900f, 900f);
        perde = g.AddComponent<Image>();
        perde.raycastTarget = false;
        Material m = new Material(perde.material);
        m.SetInt("unity_GUIZTestMode", (int)UnityEngine.Rendering.CompareFunction.Always);
        perde.material = m;
        perde.color = new Color(0f, 0f, 0f, a);
    }

    IEnumerator Karart(float a, float b, float sure)
    {
        perde.enabled = true;
        float t = 0f;
        while (t < 1f)
        {
            t = Mathf.Min(1f, t + Time.deltaTime / sure);
            perde.color = new Color(0f, 0f, 0f, Mathf.SmoothStep(a, b, t));
            yield return null;
        }
        perde.enabled = b > 0.01f;
    }

    void Kapat()
    {
        kapandi = true;
        if (matkap != null) matkap.Stop();
        if (siren != null) siren.Stop();
        if (tozEfekti != null) tozEfekti.Stop();
    }
}
