using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public enum OyunAsamasi
{
    Hazirlik,    // deprem öncesi
    Deprem,      // sarsıntı: güvenli yere geç, dışarı kaçma
    Tahliye,     // sarsıntı bitti: görevleri yap, toplanma alanına git
    Soru,        // toplanma alanında son sorular
    Basarili,
    Basarisiz
}

/// <summary>
/// Bir level'ın akışını yönetir:
///   Hazırlık -> Deprem -> Tahliye (görevler) -> [Sorular] -> Başarılı / Başarısız
/// Süreleri sayar, kazanma-kaybetme koşullarını kontrol eder, yıldızı hesaplar,
/// sonucu kaydeder ve Deprem Karnesi'ne doğru/yanlış kararları yazar.
/// Final level'ı (enkaz altı) kendi yöneticisini kullanır; bu script orada yalnızca
/// sonuç ve kayıt işleri için çalışır.
/// </summary>
public class OyunYoneticisi : MonoBehaviour
{
    public static OyunYoneticisi Ornek;

    [Header("Level")]
    [Range(1, 4)] public int levelNo = 1;
    [TextArea] public string hazirlikMesaji = "Deprem öncesi: tehlikeli eşyaları bul ve seç.";
    [TextArea] public string depremMesaji = "DEPREM! Sağlam bir masanın altına gir. Dışarı kaçma!";
    [TextArea] public string tahliyeMesaji = "Sarsıntı bitti. Toplanma alanına git.";
    [Tooltip("İşaretli değilse level doğrudan tahliye aşamasıyla başlar (deprem yok).")]
    public bool depremVar = true;
    [Tooltip("Sarsıntı sürerken çıkış bölgesine girmek level'ı kaybettirsin mi?")]
    public bool disariKacmakYasak = true;

    [Header("Süreler (saniye, zorluğa göre ölçeklenir)")]
    public float hazirlikSuresi = 45f;
    [Tooltip("Hazırlık süresine rastgele eklenen/çıkarılan saniye: deprem hep aynı anda gelmesin.")]
    public float hazirlikOynama = 0f;
    [Tooltip("Hazırlıkta kalan süre ekranda gösterilmesin (depremin ne zaman olacağı bilinmez).")]
    public bool sureGizli = false;
    [Tooltip("0 = süre sınırı yok")]
    public float tahliyeSuresi = 90f;
    [Tooltip("Can bitince gösterilecek mesaj (boşsa varsayılan).")]
    [TextArea] public string canBitinceMesaji = "";
    [Tooltip("HUD'da 'CAN' yerine yazılacak kelime (final level'ında ENERJİ).")]
    public string canEtiketi = "CAN";

    [Header("Bağlantılar")]
    public DepremYoneticisi deprem;
    public OyuncuDurumu oyuncu;
    public Bolge toplanmaAlani;
    public TehlikeNesnesi[] secilebilirNesneler = new TehlikeNesnesi[0];
    public Gorev[] gorevler = new Gorev[0];
    public Komsu komsu;
    public SoruPaneli soruPaneli;
    public TelefonPaneli telefonPaneli;
    public SonucPaneli sonucPaneli;

    [Header("Rastgele başlangıç noktaları (boşsa oyuncu olduğu yerde başlar)")]
    public Transform[] baslangicNoktalari = new Transform[0];

    [Header("Deprem bitince")]
    public HasarBolgesi[] tahliyedeAcilacaklar = new HasarBolgesi[0];
    public Yangin[] tahliyedeBaslayacaklar = new Yangin[0];
    public GameObject[] tahliyedeGorunecekler = new GameObject[0];
    public GameObject[] tahliyedeGizlenecekler = new GameObject[0];
    [Tooltip("Bunlardan rastgele BİRİ tutuşur (yangının yeri her oyunda değişir).")]
    public Yangin[] rastgeleYanginAdaylari = new Yangin[0];

    [Header("Artçı sarsıntı (tahliye sırasında)")]
    public bool artciVar = false;
    public float artciEnErken = 25f;
    public float artciEnGec = 45f;
    public float artciSuresi = 6f;
    [Range(0.2f, 1f)] public float artciSiddetOrani = 0.55f;

    [Header("Durum (otomatik)")]
    public OyunAsamasi asama = OyunAsamasi.Hazirlik;
    public float kalanSure;
    public string mesaj = "";
    public string uyari = "";
    public int bulunanTehlike;
    public int toplamTehlike;
    public int yanlisSecim;
    public int hataSayisi;
    public int yildiz;
    public bool rekor;

    float uyariSayaci;
    float depremBaslangicZamani;
    bool tepkiOlculdu;
    float guvenliSure;
    float toplamDepremSuresi;
    float toplanmaUyariSayaci;
    float artciSayaci = -1f;
    bool artciSuruyor;
    float artciKorunma;
    float artciGecen;
    int soruDogru, soruToplam;

    /// Aşama her değiştiğinde çağrılır (seviye senaryoları dinler).
    public event System.Action<OyunAsamasi> AsamaDegisti;
    /// Seviye bitmeden hemen önce çağrılır (karneye son kayıtlar için).
    public event System.Action<bool> Bitiyor;

    void AsamayaGec(OyunAsamasi a)
    {
        asama = a;
        if (a == OyunAsamasi.Soru) OyuncuSecici.HareketiAyarla(false);    // panel açıkken yürüyüp içine girilmesin
        if (AsamaDegisti != null) AsamaDegisti(a);
    }

    /// Tahliye sırasında artçı sarsıntı sürüyor mu?
    public bool ArtciSuruyor { get { return artciSuruyor; } }

    public bool OyunSuruyor
    {
        get { return asama == OyunAsamasi.Hazirlik || asama == OyunAsamasi.Deprem || asama == OyunAsamasi.Tahliye; }
    }

    void Awake()
    {
        Ornek = this;
    }

    void Start()
    {
        Karne.LevelBasla(levelNo);

        toplamTehlike = 0;
        for (int i = 0; i < secilebilirNesneler.Length; i++)
            if (secilebilirNesneler[i] != null && secilebilirNesneler[i].gercekTehlike) toplamTehlike++;

        for (int i = 0; i < tahliyedeGorunecekler.Length; i++)
            if (tahliyedeGorunecekler[i] != null) tahliyedeGorunecekler[i].SetActive(false);

        RastgeleBaslangic();

        if (!depremVar)
        {
            TahliyeyiBaslat();
            return;
        }

        AsamayaGec(OyunAsamasi.Hazirlik);
        kalanSure = (hazirlikSuresi + Random.Range(-hazirlikOynama, hazirlikOynama)) * Ilerleme.SureCarpani;
        mesaj = hazirlikMesaji;
        if (kalanSure <= 0.01f) DepremiBaslat();
    }

    void RastgeleBaslangic()
    {
        List<Transform> noktalar = new List<Transform>();
        for (int i = 0; i < baslangicNoktalari.Length; i++)
            if (baslangicNoktalari[i] != null) noktalar.Add(baslangicNoktalari[i]);
        if (noktalar.Count == 0) return;
        Transform secilen = noktalar[Random.Range(0, noktalar.Count)];
        OyuncuSecici.Isinla(secilen.position, secilen.eulerAngles.y);
    }

    void Update()
    {
        if (uyariSayaci > 0f)
        {
            uyariSayaci -= Time.deltaTime;
            if (uyariSayaci <= 0f) uyari = "";
        }
        if (toplanmaUyariSayaci > 0f) toplanmaUyariSayaci -= Time.deltaTime;

        if (asama == OyunAsamasi.Hazirlik)
        {
            kalanSure -= Time.deltaTime;
            if (kalanSure <= 0f) DepremiBaslat();
        }
        else if (asama == OyunAsamasi.Deprem)
        {
            kalanSure = deprem != null ? deprem.kalanSure : 0f;
            toplamDepremSuresi += Time.deltaTime;

            if (oyuncu != null && oyuncu.guvenliBolgede)
            {
                guvenliSure += Time.deltaTime;
                if (!tepkiOlculdu)
                {
                    tepkiOlculdu = true;
                    float tepki = Time.time - depremBaslangicZamani;
                    Karne.TepkiSuresiKaydet(levelNo, tepki);
                    Uyar("Güvendesin, " + tepki.ToString("0.0") + " saniyede korundun. Tutun ve sarsıntı bitene kadar bekle.");
                    mesaj = "Yerinden kalkma. Sıkıca tutun, sarsıntının bitmesini bekle.";
                }
            }

            if (oyuncu != null && oyuncu.CanBitti)
                Bitir(false, "Canın bitti. Sarsıntıda hemen güvenli bir yere geç ve başını koru.");
            else if (deprem == null || !deprem.depremVar)
                DepremBitti();
        }
        else if (asama == OyunAsamasi.Tahliye)
        {
            kalanSure -= Time.deltaTime;
            ArtciGuncelle();

            if (oyuncu != null && oyuncu.CanBitti)
                Bitir(false, string.IsNullOrEmpty(canBitinceMesaji)
                    ? "Canın bitti. Deprem sonrası tehlikelere (cam, ateş, duman) dikkat et." : canBitinceMesaji);
            else if (tahliyeSuresi > 0f && kalanSure <= 0f)
                Bitir(false, "Süre doldu. Deprem sonrası işleri hızlı ve doğru sırayla yapmalısın.");
            else if (toplanmaAlani != null && toplanmaAlani.oyuncuIceride)
                ToplanmaAlaninaVarildi();
        }
    }

    // ------------------------------------------------------------------
    //  Aşama geçişleri
    // ------------------------------------------------------------------

    /// Hazırlık süresini beklemeden depremi başlatır (masaüstünde G tuşu).
    public void DepremiBaslat()
    {
        if (asama != OyunAsamasi.Hazirlik || !depremVar) return;
        AsamayaGec(OyunAsamasi.Deprem);
        mesaj = depremMesaji;
        depremBaslangicZamani = Time.time;
        if (deprem != null)
        {
            deprem.Baslat();
            kalanSure = deprem.kalanSure;
        }
        if (toplamTehlike > 0)
        {
            int kacirilan = toplamTehlike - bulunanTehlike;
            if (kacirilan > 0)
                HataYap("Deprem öncesi " + kacirilan + " tehlikeyi fark etmedin",
                    "Depremden önce dolapları duvara sabitle, ağır eşyaları alt raflara koy, asılı eşyaları sağlamlaştır.");
            else
                DogruYap("Deprem öncesi bütün tehlikeleri buldun");
        }
    }

    void DepremBitti()
    {
        float oran = toplamDepremSuresi > 0f ? guvenliSure / toplamDepremSuresi : 0f;
        if (oran >= 0.5f)
            DogruYap("Sarsıntıda Çök-Kapan-Tutun yaptın");
        else
            HataYap("Sarsıntının çoğunda açıkta kaldın",
                "Çök-Kapan-Tutun: sağlam bir masanın altına gir, başını ve enseni koru, sarsıntı bitene kadar bekle.");
        TahliyeyiBaslat();
    }

    void TahliyeyiBaslat()
    {
        AsamayaGec(OyunAsamasi.Tahliye);
        kalanSure = tahliyeSuresi * Ilerleme.SureCarpani;
        mesaj = tahliyeMesaji;

        for (int i = 0; i < tahliyedeAcilacaklar.Length; i++)
            if (tahliyedeAcilacaklar[i] != null) tahliyedeAcilacaklar[i].Etkinlestir();
        for (int i = 0; i < tahliyedeBaslayacaklar.Length; i++)
            if (tahliyedeBaslayacaklar[i] != null) tahliyedeBaslayacaklar[i].Tutustur();
        for (int i = 0; i < tahliyedeGorunecekler.Length; i++)
            if (tahliyedeGorunecekler[i] != null) tahliyedeGorunecekler[i].SetActive(true);
        for (int i = 0; i < tahliyedeGizlenecekler.Length; i++)
            if (tahliyedeGizlenecekler[i] != null) tahliyedeGizlenecekler[i].SetActive(false);

        // Yangının yeri her oyunda farklı
        int adaySayisi = 0;
        for (int i = 0; i < rastgeleYanginAdaylari.Length; i++) if (rastgeleYanginAdaylari[i] != null) adaySayisi++;
        if (adaySayisi > 0)
        {
            int secim = Random.Range(0, adaySayisi);
            for (int i = 0; i < rastgeleYanginAdaylari.Length; i++)
            {
                if (rastgeleYanginAdaylari[i] == null) continue;
                if (secim == 0) { rastgeleYanginAdaylari[i].Tutustur(); break; }
                secim--;
            }
        }

        if (artciVar && deprem != null) artciSayaci = Random.Range(artciEnErken, artciEnGec);
    }

    void ArtciGuncelle()
    {
        if (deprem == null) return;
        if (artciSuruyor)
        {
            artciGecen += Time.deltaTime;
            if (deprem.OyuncuKorunuyor(oyuncu)) artciKorunma += Time.deltaTime;
            if (!deprem.depremVar)
            {
                artciSuruyor = false;
                if (artciGecen > 0f && artciKorunma / artciGecen >= 0.5f)
                {
                    DogruYap("Artçı sarsıntıda çöküp başını korudun");
                    if (oyuncu != null) oyuncu.PuanEkle(100);
                    Uyar("Artçı geçti. İyi iş, korundun! (+100)");
                }
                else
                {
                    HataYap("Artçı sarsıntıda ayakta ve açıkta kaldın",
                        "Artçı sarsıntılar ana depremden sonra da olur; sarsıntı başlayınca olduğun yerde çök, başını ve enseni koru.");
                    Uyar("Artçı geçti. Bir dahakine hemen çök ve başını koru!");
                }
            }
            return;
        }
        if (artciSayaci < 0f) return;
        artciSayaci -= Time.deltaTime;
        if (artciSayaci > 0f) return;
        artciSayaci = -1f;
        artciSuruyor = true;
        artciGecen = 0f;
        artciKorunma = 0f;
        deprem.ArtciBaslat(artciSiddetOrani, artciSuresi);
        Uyar("ARTÇI SARSINTI! Olduğun yerde çök (C), başını koru!");
    }

    void ToplanmaAlaninaVarildi()
    {
        // Zorunlu görevler yapılmadan bitmez.
        Gorev eksik = null;
        for (int i = 0; i < gorevler.Length; i++)
        {
            Gorev g = gorevler[i];
            if (g != null && g.zorunlu && !g.tamamlandi) { eksik = g; break; }
        }
        if (eksik != null)
        {
            if (toplanmaUyariSayaci <= 0f)
            {
                toplanmaUyariSayaci = 4f;
                Uyar("Daha bitmedi! Önce: " + eksik.baslik);
            }
            return;
        }

        if (komsu != null && !komsu.OyuncununYanindaMi(4.5f))
        {
            if (toplanmaUyariSayaci <= 0f)
            {
                toplanmaUyariSayaci = 4f;
                Uyar(komsu.takipEdiyor ? "Komşunu bekle, geride kaldı." : "Komşun hâlâ içeride! Geri dön ve ona yardım et.");
            }
            return;
        }

        DogruYap("Toplanma alanına ulaştın");
        if (deprem != null && deprem.depremVar) deprem.Durdur();
        artciSuruyor = false;
        artciSayaci = -1f;
        if (soruPaneli != null && soruPaneli.SoruVar)
        {
            AsamayaGec(OyunAsamasi.Soru);
            mesaj = "Toplanma alanındasın. Soruları cevapla.";
            soruPaneli.Baslat();
        }
        else if (telefonPaneli != null)
        {
            AsamayaGec(OyunAsamasi.Soru);
            mesaj = "Toplanma alanındasın. Şimdi 112'yi ara.";
            telefonPaneli.Baslat();
        }
        else
        {
            Bitir(true, "Toplanma alanına güvenle ulaştın.");
        }
    }

    /// SoruPaneli bütün sorular bitince çağırır.
    public void SorularBitti(int dogru, int toplam)
    {
        if (asama != OyunAsamasi.Soru) return;
        soruDogru = dogru;
        soruToplam = toplam;
        if (telefonPaneli != null)
        {
            mesaj = "Şimdi 112'yi ara ve durumu bildir.";
            telefonPaneli.Baslat();
            return;
        }
        Bitir(true, "Toplanma alanına ulaştın. Sorular: " + dogru + " / " + toplam + " doğru.");
    }

    /// TelefonPaneli 112 araması bitince çağırır.
    public void TelefonBitti(int hata)
    {
        if (asama != OyunAsamasi.Soru) return;
        string ek = soruToplam > 0 ? " Sorular: " + soruDogru + " / " + soruToplam + " doğru." : "";
        Bitir(true, "Komşunla birlikte güvendesin ve 112'yi " + (hata == 0 ? "eksiksiz" : "hatalarla") + " aradın." + ek);
    }

    // ------------------------------------------------------------------
    //  Diğer scriptlerin çağırdıkları
    // ------------------------------------------------------------------

    /// Bolge scripti, oyuncu bir bölgeye girdiğinde burayı çağırır.
    public void BolgeyeGirildi(BolgeTuru tur)
    {
        bool disariCikti = (tur == BolgeTuru.CikisKoridoru || tur == BolgeTuru.ToplanmaAlani);
        if (asama == OyunAsamasi.Deprem && disariCikti && disariKacmakYasak)
        {
            HataYap("Sarsıntı sürerken dışarı kaçtın",
                "Sarsıntı sırasında koşma, merdivene ya da dışarı çıkmaya çalışma; bulunduğun yerde Çök-Kapan-Tutun yap.");
            Bitir(false, "Sarsıntı sürerken dışarı kaçtın. Sarsıntı bitene kadar güvenli yerde bekle.");
        }
    }

    /// TehlikeNesnesi, bir nesne seçildiğinde burayı çağırır.
    public void NesneSecildi(TehlikeNesnesi nesne, string bilgi)
    {
        if (nesne != null)
        {
            if (nesne.gercekTehlike) bulunanTehlike++;
            else
            {
                yanlisSecim++;
                HataYap("Zararsız bir eşyayı tehlike sandın", "");
            }
        }
        Uyar(bilgi);
    }

    /// Gorev scripti tamamlanınca burayı çağırır. Sıra atlanırsa ceza verir.
    public void GorevTamamlandi(Gorev gorev)
    {
        Gorev atlanan = null;
        for (int i = 0; i < gorevler.Length; i++)
        {
            Gorev g = gorevler[i];
            if (g == null || g == gorev || g.tamamlandi || g.hazirlikta || gorev.hazirlikta || g.gizli) continue;
            if (g.sira < gorev.sira && (atlanan == null || g.sira < atlanan.sira)) atlanan = g;
        }

        if (atlanan != null)
        {
            if (oyuncu != null) oyuncu.PuanEkle(gorev.puan / 2 - 50);
            HataYap("Sırayı karıştırdın: \"" + gorev.baslik + "\" yapmadan önce \"" + atlanan.baslik + "\" gerekiyordu",
                atlanan.afadOnerisi);
            Uyar("Yapıldı ama sıra yanlış: önce " + atlanan.baslik + ". (-50)");
            SesUretici.Cal(SesUretici.Hata, oyuncu != null ? oyuncu.KafaKonumu : transform.position, 0.5f);
        }
        else
        {
            if (oyuncu != null) oyuncu.PuanEkle(gorev.puan);
            DogruYap(string.IsNullOrEmpty(gorev.dogruMesaji) ? gorev.baslik : gorev.dogruMesaji);
            Uyar((string.IsNullOrEmpty(gorev.dogruMesaji) ? gorev.baslik : gorev.dogruMesaji) + ".  +" + gorev.puan);
            SesUretici.Cal(SesUretici.Dogru, oyuncu != null ? oyuncu.KafaKonumu : transform.position, 0.6f);
        }
    }

    /// Ekranda birkaç saniye görünen uyarı/bilgi yazısı.
    public void Uyar(string metin)
    {
        uyari = metin;
        uyariSayaci = Mathf.Clamp(2.2f + metin.Length * 0.055f, 4f, 9f);   // uzun metin daha uzun kalır
    }

    /// Karneye yanlış karar yazar.
    public void HataYap(string olay, string afadOnerisi)
    {
        hataSayisi++;
        Karne.Ekle(levelNo, false, olay, afadOnerisi);
    }

    /// Karneye doğru karar yazar.
    public void DogruYap(string olay)
    {
        Karne.Ekle(levelNo, true, olay, "");
    }

    /// Puan cezası + karne + uyarı (asansör, bağırmak gibi yanlış hareketler için).
    public void Ceza(int puan, string uyariMetni, string karneOlayi, string afadOnerisi)
    {
        if (oyuncu != null) oyuncu.PuanEkle(-puan);
        Uyar(uyariMetni + (puan > 0 ? "  (-" + puan + ")" : ""));
        HataYap(karneOlayi, afadOnerisi);
        SesUretici.Cal(SesUretici.Hata, oyuncu != null ? oyuncu.KafaKonumu : transform.position, 0.6f);
    }

    // ------------------------------------------------------------------
    //  Bitiş
    // ------------------------------------------------------------------
    public void Bitir(bool basarili, string aciklama)
    {
        if (asama == OyunAsamasi.Basarili || asama == OyunAsamasi.Basarisiz) return;
        if (deprem != null && deprem.depremVar) deprem.Durdur();
        if (Bitiyor != null) Bitiyor(basarili);

        asama = basarili ? OyunAsamasi.Basarili : OyunAsamasi.Basarisiz;
        OyuncuSecici.HareketiAyarla(false);
        kalanSure = 0f;

        // Yapılmadan kalan görevler karneye yazılır.
        for (int i = 0; i < gorevler.Length; i++)
        {
            Gorev g = gorevler[i];
            if (g != null && !g.tamamlandi)
                HataYap("Yapılmadı: " + g.baslik, g.afadOnerisi);
        }

        yildiz = 0;
        int puan = oyuncu != null ? oyuncu.puan : 0;
        if (basarili)
        {
            float canOrani = oyuncu != null ? oyuncu.can / Mathf.Max(1f, oyuncu.maksimumCan) : 1f;
            if (oyuncu != null) oyuncu.PuanEkle(Mathf.RoundToInt(oyuncu.can) * 2);
            puan = oyuncu != null ? oyuncu.puan : 0;

            bool tehlikelerTamam = toplamTehlike == 0 || bulunanTehlike >= Mathf.CeilToInt(toplamTehlike * 0.8f);
            yildiz = 1;
            if (canOrani >= 0.4f && hataSayisi <= 3) yildiz = 2;
            if (canOrani >= 0.7f && hataSayisi <= 1 && tehlikelerTamam) yildiz = 3;

            Ilerleme.LevelAc(levelNo + 1);
            rekor = Ilerleme.SonucKaydet(levelNo, yildiz, puan);
        }

        mesaj = (basarili ? "BAŞARILI! " : "BAŞARISIZ. ") + aciklama;
        uyari = "";
        Vector3 ses = oyuncu != null ? oyuncu.KafaKonumu : transform.position;
        SesUretici.Cal(basarili ? SesUretici.Basari : SesUretici.Hata, ses, 0.8f);

        if (sonucPaneli != null)
            sonucPaneli.Goster(basarili, yildiz, puan, rekor, aciklama, basarili);
    }

    // ------------------------------------------------------------------
    //  Sahne geçişleri (sonuç panelindeki butonlar)
    // ------------------------------------------------------------------
    public void YenidenBaslat()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void SonrakiLevel()
    {
        if (levelNo < Ilerleme.LevelSayisi)
        {
            SceneManager.LoadScene(Ilerleme.SahneAdlari[levelNo + 1]);
        }
        else
        {
            Ilerleme.MenudeKarneGoster = true;
            SceneManager.LoadScene(Ilerleme.SahneAdlari[0]);
        }
    }

    public void AnaMenuyeDon()
    {
        SceneManager.LoadScene(Ilerleme.SahneAdlari[0]);
    }
}
