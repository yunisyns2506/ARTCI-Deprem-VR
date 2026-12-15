using UnityEngine;

/// <summary>
/// Final: Enkaz altı. Oyuncu sıkışmıştır, yürüyemez; enerjisi yavaşça azalır.
/// Kurtarma ekibi bir süre çalışır (gürültü), sonra "SESSİZLİK" ister.
/// Sessizlik anında düdük çalmak ya da boruya vurmak işarettir; 3 işaret duyulunca kurtarılır.
/// Gürültüde işaret vermek boşa enerji harcar; bağırmak çok enerji götürür.
/// </summary>
public class EnkazYoneticisi : MonoBehaviour
{
    public static EnkazYoneticisi Ornek;

    [Header("Kurtarma döngüsü (saniye)")]
    public float enAzGurultu = 6f;
    public float enCokGurultu = 10f;
    public float sessizlikSuresi = 6f;
    public int gerekenIsaret = 3;

    [Header("Enerji")]
    [Tooltip("Saniyede azalan enerji")]
    public float saniyedeEnerji = 0.55f;
    [Tooltip("Ağız-burun kapatılmazsa toz yüzünden eklenen kayıp")]
    public float tozEkKayip = 0.5f;
    public float bagirmaKaybi = 20f;
    public float bosIsaretKaybi = 3f;

    [Header("Bağlantılar")]
    public Gorev agizKapatmaGorevi;
    public Transform kurtarmaSesNoktasi;
    public Light catlakIsigi;
    public ParticleSystem tozEfekti;

    [Header("Durum (otomatik)")]
    public bool sessizlik;
    public int duyulanIsaret;
    public float sayac;

    AudioSource matkap;
    AudioSource siren;
    bool bitti;
    bool gurultuUyarisiVerildi;
    bool ilkSessizlik = true;

    public string DurumYazisi
    {
        get
        {
            if (bitti) return "";
            string durum = sessizlik ? "<<< SESSİZLİK! Şimdi işaret ver >>>" : "Kurtarma ekibi çalışıyor... (gürültü)";
            return durum + "\nDuyulan işaret: " + duyulanIsaret + " / " + gerekenIsaret;
        }
    }

    void Awake()
    {
        Ornek = this;
    }

    void Start()
    {
        OyuncuSecici.HareketiAyarla(false);
        Transform ses = kurtarmaSesNoktasi != null ? kurtarmaSesNoktasi : transform;
        matkap = SesUretici.DonguKaynagi(ses.gameObject, SesUretici.Matkap, 0.5f, true);
        siren = SesUretici.DonguKaynagi(gameObject, SesUretici.Siren, 0.12f, false);
        siren.Play();
        GurultuyeGec(true);
    }

    void GurultuyeGec(bool ilk)
    {
        sessizlik = false;
        sayac = ilk ? 5f : Random.Range(enAzGurultu, enCokGurultu);
        if (matkap != null) matkap.Play();
        if (tozEfekti != null) tozEfekti.Play();
    }

    void SessizligeGec()
    {
        sessizlik = true;
        sayac = sessizlikSuresi * Ilerleme.SureCarpani;
        if (matkap != null) matkap.Stop();
        if (tozEfekti != null) tozEfekti.Stop();
        OyunYoneticisi oyun = OyunYoneticisi.Ornek;
        if (oyun != null)
            oyun.Uyar(ilkSessizlik ? "Dışarıdan bir ses: \"SESSİZLİK! Sesimi duyan var mı?\" Şimdi işaret ver!" : "\"SESSİZLİK!\" Ekip dinliyor...");
        ilkSessizlik = false;
        SesUretici.Cal(SesUretici.Bildirim, OyuncuDurumu.Ornek != null ? OyuncuDurumu.Ornek.KafaKonumu : transform.position, 0.7f);
    }

    void Update()
    {
        if (bitti) return;
        OyunYoneticisi oyun = OyunYoneticisi.Ornek;
        OyuncuDurumu oyuncu = OyuncuDurumu.Ornek;
        if (oyun != null && !oyun.OyunSuruyor)
        {
            Kapat();
            return;
        }

        // Enerji kaybı
        if (oyuncu != null)
        {
            float kayip = saniyedeEnerji;
            if (agizKapatmaGorevi != null && !agizKapatmaGorevi.tamamlandi) kayip += tozEkKayip;
            oyuncu.Harca(kayip * Ilerleme.HasarCarpani * Time.deltaTime);
        }

        // Çatlaktan sızan ışık hafifçe titrer
        if (catlakIsigi != null)
            catlakIsigi.intensity = Mathf.Lerp(catlakIsigi.intensity, (sessizlik ? 0.6f : 0.9f) * (0.8f + 0.4f * Mathf.PerlinNoise(Time.time * 3f, 1f)), 0.1f);

        sayac -= Time.deltaTime;
        if (sayac <= 0f)
        {
            if (sessizlik) GurultuyeGec(false);
            else SessizligeGec();
        }
    }

    /// Düdük ya da boru: doğru işaret yolları.
    public void DudukCal()
    {
        SesUretici.Cal(SesUretici.Duduk, SesNoktasi(), 0.8f);
        IsaretVer("düdük");
    }

    public void BoruyaVur()
    {
        SesUretici.Cal(SesUretici.Vurma, SesNoktasi(), 0.9f);
        IsaretVer("boruya vurma");
    }

    public void Bagir()
    {
        if (bitti) return;
        OyuncuDurumu oyuncu = OyuncuDurumu.Ornek;
        if (oyuncu != null) oyuncu.Harca(bagirmaKaybi);
        OyunYoneticisi oyun = OyunYoneticisi.Ornek;
        if (oyun != null)
            oyun.Ceza(50, "Bağırmak enerjini tüketir ve toz yutarsın! Düdük çal ya da boruya vur.",
                "Enkaz altında bağırdın",
                "Enkaz altında bağırma; enerjin tükenir, toz yutarsın. Düdük çal ya da boruya/duvara vurarak ses ver.");
    }

    void IsaretVer(string yol)
    {
        if (bitti) return;
        OyunYoneticisi oyun = OyunYoneticisi.Ornek;
        OyuncuDurumu oyuncu = OyuncuDurumu.Ornek;

        if (!sessizlik)
        {
            if (oyuncu != null) oyuncu.Harca(bosIsaretKaybi);
            if (oyun != null)
            {
                oyun.Uyar("Gürültüde seni duyamazlar. \"Sessizlik\" anını bekle, enerjini koru.");
                if (!gurultuUyarisiVerildi)
                {
                    gurultuUyarisiVerildi = true;
                    oyun.HataYap("Gürültü varken işaret verip enerjini harcadın",
                        "Kurtarma ekipleri belirli aralıklarla sessizlik ister; işaretini o anda ver, gürültüde enerjini koru.");
                }
            }
            return;
        }

        duyulanIsaret++;
        if (oyuncu != null) oyuncu.PuanEkle(150);
        Invoke("Cevap", 0.8f);

        if (duyulanIsaret >= gerekenIsaret)
        {
            bitti = true;
            if (oyun != null)
            {
                oyun.DogruYap("Sessizlik anında " + yol + " ile işaret verdin");
                oyun.Bitir(true, "Kurtarma ekibi işaretlerini duydu ve seni enkazdan çıkardı!");
            }
            Kapat();
            return;
        }

        if (oyun != null) oyun.Uyar("\"Sesini duyduk! Yerini belirlemek için tekrar ses ver.\" (" + duyulanIsaret + "/" + gerekenIsaret + ")");
        GurultuyeGec(false);
    }

    void Cevap()
    {
        Vector3 nokta = kurtarmaSesNoktasi != null ? kurtarmaSesNoktasi.position : transform.position;
        SesUretici.Cal(SesUretici.Vurma, nokta, 0.6f);
    }

    Vector3 SesNoktasi()
    {
        return OyuncuDurumu.Ornek != null ? OyuncuDurumu.Ornek.KafaKonumu : transform.position;
    }

    void Kapat()
    {
        bitti = true;
        if (matkap != null) matkap.Stop();
        if (siren != null) siren.Stop();
        if (tozEfekti != null) tozEfekti.Stop();
        OyuncuSecici.HareketiAyarla(true);
    }
}
