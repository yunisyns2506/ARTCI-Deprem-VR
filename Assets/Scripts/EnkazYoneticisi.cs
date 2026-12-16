using System.Collections;
using UnityEngine;
using UnityEngine.UI;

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
    public float bagirmaKaybi = 15f;
    public float bosIsaretKaybi = 4f;

    [Header("Bağlantılar")]
    public Seslenme seslenme;
    public Gorev gBez, gIsaret, gKomsu;
    public Transform kurtarmaSesNoktasi;
    public ParticleSystem tozEfekti;
    public ParticleSystem artciTozu;
    public GameObject[] kapaklar = new GameObject[0];   // sırayla kaldırılan beton parçaları
    public Light kurtarmaIsigi;
    public Light fener;
    public GameObject elNoktasi;                        // itfaiyecinin eli (EtkilesimNesnesi)
    public VrTutamak elTutamagi;                        // VR: el gerçekten kavranır ve bırakılmaz
    public Transform disariNoktasi;

    [Tooltip("İtfaiyecinin elini uzatırken içeri sokulduğu mesafe (metre).")]
    public float sokulma = 0.95f;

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
    bool basladi, bulundu, kapandi, gurultuUyarisi, komsuSakin, komsuBildirildi, bagirdi, artciOldu, elTutuldu, ilkSessizlik = true, masaustu;
    float komsuSes = 7f, ayaktaKafa = -1f;
    Image perde;

    public string DurumYazisi { get { return ""; } }
    OyunYoneticisi Oyun { get { return OyunYoneticisi.Ornek; } }
    OyuncuDurumu Oyuncu { get { return OyuncuDurumu.Ornek; } }

    void Awake()
    {
        Ornek = this;
        if (kurtarmaIsigi != null) kurtarmaIsigi.enabled = false;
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
        matkap = SesUretici.DonguKaynagi(ses.gameObject, SesUretici.Matkap, 0.4f, true);
        siren = SesUretici.DonguKaynagi(gameObject, SesUretici.Siren, 0.06f, false);

        seslenme.Ekle("Bağırma, gücünü sakla! Sessizliği bekleyelim.", Nokta(komsuSesi.BasKonumu), 6f, () => basladi && !komsuSakin && !bulundu, KomsuyuSakinlestir);
        seslenme.Ekle("Yan tarafta biri daha var!", Nokta(ses.position), 30f, () => bulundu && !komsuBildirildi && !elTutuldu, KomsuyuBildir);
        seslenme.Ekle("İMDAAAT! BURADAYIM!", Nokta(new Vector3(0f, 1.5f, -14f)), 60f, () => basladi && !bagirdi && !bulundu, Bagir);

        yield return null;
        masaustu = OyuncuSecici.Ornek != null && OyuncuSecici.Ornek.masaustuAcik;
        OyuncuSecici.HareketiAyarla(false);
        foreach (MasaustuTestKontrol m in FindObjectsByType<MasaustuTestKontrol>(FindObjectsInactive.Include)) m.comelmeGozYuksekligi = 1.12f;   // otururken öne eğilme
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

    static Transform Nokta(Vector3 p)
    {
        Transform t = new GameObject("SesNoktasi").transform;
        t.position = p;
        return t;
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
        sayac = sessizlikSuresi * Ilerleme.SureCarpani;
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

        Oyuncu.Harca((saniyedeEnerji + (gBez.tamamlandi ? 0f : tozEkKayip)) * Ilerleme.HasarCarpani * Time.deltaTime);

        if (!komsuSakin && !sessizlik)
        {
            komsuSes -= Time.deltaTime;
            if (komsuSes <= 0f) { komsuSes = Random.Range(8f, 11f); komsuSesi.Soyle(Random.value < 0.5f ? "İmdaat! Kurtarın beni!" : "Kimse yok mu?! İmdaat!", 3f); }
        }

        sayac -= Time.deltaTime;
        if (sayac > 0f) return;
        siren.volume = 0.06f;
        if (sessizlik) GurultuyeGec(Random.Range(enAzGurultu, enCokGurultu));
        else SessizligeGec();
    }

    // ---------------------------------------------------------------- Kararlar
    void KomsuyuSakinlestir()
    {
        komsuSakin = true;
        gKomsu.Tamamla();
        StartCoroutine(Cevap(komsuSesi, "Tamam... Adım Nurten. Ayağım sıkıştı. Sesini duymak iyi geldi.", 1f));
    }

    void KomsuyuBildir()
    {
        komsuBildirildi = true;
        Oyun.DogruYap("Ekibe yan tarafta bir kişi daha olduğunu söyledin");
        Oyuncu.PuanEkle(200);
        SesUretici.Cal(SesUretici.Dogru, Oyuncu.KafaKonumu, 0.5f);
        StartCoroutine(Cevap(itfaiyeci.gameObject.activeSelf ? itfaiyeci : ekipSesi, "Anlaşıldı, ikinci ekip ona gidiyor!", 0.8f));
    }

    IEnumerator Cevap(Insan k, string s, float bekle) { yield return new WaitForSeconds(bekle); k.Soyle(s); }

    public void DudukCal() { SesUretici.Cal(SesUretici.Duduk, Oyuncu.KafaKonumu, 0.8f); IsaretVer("düdük çalarak"); }
    public void BoruyaVur() { SesUretici.Cal(SesUretici.Vurma, Oyuncu.KafaKonumu, 0.9f); IsaretVer("boruya vurarak"); }

    public void Bagir()
    {
        if (bulundu || bagirdi) return;
        bagirdi = true;
        Oyuncu.Harca(bagirmaKaybi);
        SesUretici.Cal(SesUretici.Oksuruk, Oyuncu.KafaKonumu, 0.9f);
        Oyun.Ceza(50, "Bağırdın: toz yuttun, gücün azaldı. Düdük çal ya da boruya vur.", "Enkaz altında bağırdın",
            "Enkaz altında bağırma; gücün tükenir, toz yutarsın. Düdük çal ya da boruya, duvara vurarak ses ver.");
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
        Oyuncu.PuanEkle(100);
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
        GurultuyeGec(duyulanIsaret == 1 ? 15f : 9f);
        if (duyulanIsaret == 1 && !artciOldu) StartCoroutine(Artci());
    }

    // ---------------------------------------------------------------- Artçı: başını koru
    IEnumerator Artci()
    {
        artciOldu = true;
        yield return new WaitForSeconds(4.5f);
        if (bulundu || kapandi) yield break;
        Oyun.Uyar(masaustu ? "Artçı! C ile öne eğil, başını koru!" : "Artçı! Öne eğil, başını kollarınla koru!");
        Oyun.deprem.ArtciBaslat(0.35f, 5f);
        if (artciTozu != null) artciTozu.Play();
        SesUretici.Cal(SesUretici.Gumbur, Oyuncu.KafaKonumu, 0.8f);
        float t = 0f, egik = 0f;
        while (t < 5f)
        {
            t += Time.deltaTime;
            if (Oyuncu.KafaYuksekligi < ayaktaKafa - 0.2f) egik += Time.deltaTime;
            yield return null;
        }
        if (egik > 2f) { Oyun.DogruYap("Artçıda öne eğilip başını korudun"); Oyuncu.PuanEkle(100); Oyun.Uyar("Geçti. Başını koruduğun için parçalar sana zarar vermedi."); }
        else
        {
            Oyuncu.HasarAl(12f);
            SesUretici.Cal(SesUretici.Tok, Oyuncu.KafaKonumu, 0.8f);
            Oyun.Ceza(50, "Tavandan düşen parça başına çarptı!", "Artçıda başını korumadın", "Enkaz altında artçı olursa öne eğil, başını ve enseni kollarınla koru.");
        }
    }

    // ---------------------------------------------------------------- Kurtarılma
    IEnumerator Kurtarma()
    {
        sessizlik = false;
        matkap.Stop();
        ekipSesi.Soyle("Duyduk seni! Yerini bulduk, geliyoruz. Kıpırdama!", 5f);
        yield return new WaitForSeconds(4f);
        if (!komsuBildirildi) Oyun.Uyar("Yandaki Nurten Hanım'ı da ekibe haber ver.");
        for (int i = 0; i < kapaklar.Length; i++)
        {
            matkap.Play();
            if (tozEfekti != null) tozEfekti.Play();
            yield return new WaitForSeconds(2.2f);
            matkap.Stop();
            SesUretici.Cal(SesUretici.Tok, kapaklar[i].transform.position, 0.9f);
            yield return ParcaKaldir(kapaklar[i].transform, i);
            if (i == 0) { fener.enabled = true; itfaiyeci.gameObject.SetActive(true); itfaiyeci.Yaralan(); itfaiyeci.Bak(Oyuncu.kafa); }
            if (i == 1) { kurtarmaIsigi.enabled = true; StartCoroutine(IsikAc()); }
        }
        if (tozEfekti != null) tozEfekti.Stop();
        itfaiyeci.Soyle("Seni görüyorum! Geçmiş olsun. Yanında başka kimse var mı?", 5f);
        yield return new WaitForSeconds(5.5f);
        itfaiyeci.Soyle("Sakın kendin çıkmaya çalışma. Elini uzat, yavaşça alıyorum.", 60f);
        Oyun.Uyar(masaustu ? "İtfaiyecinin eline bak, E ile tut." : "İtfaiyecinin uzattığı eli tut.");
        itfaiyeci.ElUzat(elNoktasi.transform);
        elNoktasi.SetActive(true);
        StartCoroutine(Sokul());
        if (!masaustu) yield return ElKavra();
    }

    /// Uzatırken biraz daha içeri sokulur; oturan oyuncunun kolu yetişsin.
    IEnumerator Sokul()
    {
        Transform i = itfaiyeci.transform;
        Vector3 a = i.position, b = a + Vector3.ProjectOnPlane(Oyuncu.KafaKonumu - a, Vector3.up).normalized * sokulma;
        float t = 0f;
        while (t < 1f && !elTutuldu) { t = Mathf.Min(1f, t + Time.deltaTime / 1.6f); i.position = Vector3.Lerp(a, b, Mathf.SmoothStep(0f, 1f, t)); yield return null; }
    }

    /// VR: el bir saniye boyunca bırakılmadan tutulmalı; itfaiyecinin eli tutan eli izler.
    IEnumerator ElKavra()
    {
        Vector3 k0 = elNoktasi.transform.position;
        float sure = 0f, titret = 0f;
        while (!elTutuldu)
        {
            Vector3 hedef = k0;
            if (elTutamagi.Tutuluyor)
            {
                hedef = k0 + Vector3.ClampMagnitude(elTutamagi.El.position - k0, 0.30f);
                sure += Time.deltaTime;
                titret -= Time.deltaTime;
                if (titret <= 0f) { titret = 0.25f; elTutamagi.Titret(0.3f + 0.4f * Mathf.Clamp01(sure), 0.08f); }
                if (sure > 1.2f) { ElTut(); yield break; }
            }
            else if (sure > 0f) { sure = 0f; Oyun.Uyar("Bırakma, elini sıkıca tut."); }
            elNoktasi.transform.position = Vector3.Lerp(elNoktasi.transform.position, hedef, 1f - Mathf.Exp(-12f * Time.deltaTime));
            yield return null;
        }
    }

    IEnumerator ParcaKaldir(Transform p, int no)
    {
        Vector3 k0 = p.position, yon = new Vector3(no % 2 == 0 ? 1.1f : -1.1f, 0.5f, 2.2f);
        Quaternion q0 = p.rotation;
        float t = 0f;
        while (t < 1f)
        {
            t = Mathf.Min(1f, t + Time.deltaTime / 1.5f);
            float s = Mathf.SmoothStep(0f, 1f, t);
            p.position = k0 + new Vector3(yon.x * s * s, yon.y * Mathf.Sin(s * Mathf.PI * 0.8f), yon.z * s);
            p.rotation = q0 * Quaternion.Euler(22f * s, 14f * s * (no % 2 == 0 ? 1f : -1f), 0f);
            yield return null;
        }
        p.gameObject.SetActive(false);
    }

    IEnumerator IsikAc()
    {
        float guc = kurtarmaIsigi.intensity, t = 0f;
        while (t < 1f) { t += Time.deltaTime / 2f; kurtarmaIsigi.intensity = guc * Mathf.Clamp01(t); yield return null; }
    }

    /// İtfaiyecinin eli tutulunca.
    public void ElTut()
    {
        if (elTutuldu) return;
        elTutuldu = true;
        elNoktasi.SetActive(false);
        StartCoroutine(Disari());
    }

    IEnumerator Disari()
    {
        itfaiyeci.Soyle("Tuttum seni. Bitti artık, çıkıyorsun.", 3f);
        Oyun.DogruYap("Ekibin yönlendirmesini bekleyip sakince çıktın");
        yield return Karart(0f, 1f, 1.6f);
        // Dışarısı: ekip, sağlıkçı ve (bildirildiyse) Nurten Hanım
        itfaiyeci.ElUzat(null);
        itfaiyeci.Kalk();
        itfaiyeci.Isinla(disariNoktasi.position + disariNoktasi.right * 1.0f + disariNoktasi.forward * 0.9f);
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
