using UnityEngine;

/// <summary>
/// Toplanma alanında 112'yi arama: önce tuş takımıyla numara çevrilir,
/// sonra görevliye bilgiler DOĞRU SIRAYLA verilir:
///   1) Açık adres  2) Ne oldu  3) Yaralı sayısı ve durumu  4) Görevli kapatana kadar hatta kal
/// Yanlış numara, yanlış sıra ya da telefonu kapatmak puan götürür ve karneye yazılır.
/// Butonlar EtkilesimNesnesi'dir; sahne kurucu TusaBas(n), Sil(), Ara(), BilgiSec(n)'e bağlar.
/// </summary>
public class TelefonPaneli : MonoBehaviour
{
    [Header("Panel parçaları")]
    public GameObject icerik;
    public GameObject tusTakimi;
    public GameObject bilgiAlani;
    public TMPro.TextMeshPro ekran;
    public EtkilesimNesnesi[] bilgiButonlari = new EtkilesimNesnesi[5];
    public float uzaklik = 1.1f;

    [Header("Bilgiler")]
    public string acilNumara = "112";
    [Tooltip("Doğru sırayla verilecek bilgiler (0-3) ve bir yanlış seçenek (4).")]
    public string[] bilgiler =
    {
        "Adres: Gül Sokak No: 5, Görükle, Nilüfer / Bursa",
        "Deprem oldu, binada hasar ve dumanlı koridor var",
        "1 yaralı: yaşlı komşum, ayağı incinmiş, bilinci açık",
        "Görevli kapatana kadar hatta kalırım",
        "\"Çabuk gelin!\" deyip hemen kapatırım"
    };
    [TextArea] public string[] gorevliSorulari =
    {
        "112 Acil Çağrı Merkezi, dinliyorum.\nAdresiniz nedir?",
        "Tamam. Ne oldu, anlatır mısınız?",
        "Yaralı var mı? Durumu nasıl?",
        "Ekipleri yönlendiriyorum. Lütfen kapatmayın...",
    };

    [Header("Durum (otomatik)")]
    public string numara = "";
    public int adim;           // 0 = numara çevriliyor, 1..4 = konuşma, 5 = bitti
    public int hata;

    int[] yerlesim = { 0, 1, 2, 3, 4 };   // buton -> bilgi eşlemesi (karıştırılır)
    float bitisSayaci = -1f;
    bool yanlisNumaraYazildi, siraHatasiYazildi, kapatmaYazildi;

    void Awake()
    {
        if (icerik != null) icerik.SetActive(false);
    }

    public void Baslat()
    {
        PanelYerlesimi.OnuneGetir(transform, uzaklik, -0.12f);
        if (icerik != null) icerik.SetActive(true);
        numara = "";
        adim = 0;
        hata = 0;
        if (tusTakimi != null) tusTakimi.SetActive(true);
        if (bilgiAlani != null) bilgiAlani.SetActive(false);
        EkranYaz("112'yi ara\n\n" + "_ _ _");
    }

    public void TusaBas(int rakam)
    {
        if (adim != 0 || numara.Length >= 6) return;
        numara += rakam.ToString();
        SesUretici.Cal(SesUretici.TelefonTus, transform.position, 0.5f);
        EkranYaz("Numara:\n\n" + numara);
    }

    public void Sil()
    {
        if (adim != 0 || numara.Length == 0) return;
        numara = numara.Substring(0, numara.Length - 1);
        EkranYaz("Numara:\n\n" + (numara.Length > 0 ? numara : "_ _ _"));
    }

    public void Ara()
    {
        if (adim != 0) return;
        OyunYoneticisi oyun = OyunYoneticisi.Ornek;
        if (numara != acilNumara)
        {
            hata++;
            if (oyun != null)
            {
                if (OyuncuDurumu.Ornek != null) OyuncuDurumu.Ornek.PuanEkle(-20);
                oyun.Uyar("Bu numara acil çağrı numarası değil! (-20)");
                if (!yanlisNumaraYazildi)
                {
                    yanlisNumaraYazildi = true;
                    oyun.HataYap("Yanlış numarayı aradın (" + numara + ")",
                        "Ambulans, itfaiye ve güvenlik için tek acil numara 112'dir.");
                }
            }
            SesUretici.Cal(SesUretici.Hata, transform.position, 0.5f);
            numara = "";
            EkranYaz("Yanlış numara!\n\n_ _ _");
            return;
        }

        SesUretici.Cal(SesUretici.TelefonCalma, transform.position, 0.6f);
        if (oyun != null) oyun.DogruYap("Acil durumda 112'yi aradın");
        adim = 1;
        Karistir();
        if (tusTakimi != null) tusTakimi.SetActive(false);
        if (bilgiAlani != null) bilgiAlani.SetActive(true);
        for (int i = 0; i < bilgiButonlari.Length; i++)
        {
            if (bilgiButonlari[i] == null) continue;
            TMPro.TextMeshPro tm = bilgiButonlari[i].GetComponentInChildren<TMPro.TextMeshPro>(true);
            if (tm != null) tm.text = Karne.SatirlaraBol(bilgiler[yerlesim[i]], 30);
            Renderer r = bilgiButonlari[i].GetComponent<Renderer>();
            if (r != null) r.material.color = bilgiButonlari[i].butonRengi;
        }
        EkranYaz(gorevliSorulari[0]);
    }

    public void BilgiSec(int buton)
    {
        if (adim < 1 || adim > 4 || buton < 0 || buton >= yerlesim.Length) return;
        int bilgi = yerlesim[buton];
        OyunYoneticisi oyun = OyunYoneticisi.Ornek;
        OyuncuDurumu oyuncu = OyuncuDurumu.Ornek;

        if (bilgi == 4)
        {
            hata++;
            if (oyuncu != null) oyuncu.PuanEkle(-40);
            if (oyun != null)
            {
                oyun.Uyar("Telefonu kapatma! Görevli bilgileri almadan yardım yönlendiremez. (-40)");
                if (!kapatmaYazildi)
                {
                    kapatmaYazildi = true;
                    oyun.HataYap("112 görevlisi bilgileri almadan telefonu kapatmaya çalıştın",
                        "112'yi aradığında sakin ol; görevli izin verene kadar telefonu kapatma.");
                }
            }
            SesUretici.Cal(SesUretici.Hata, transform.position, 0.5f);
            return;
        }

        int beklenen = adim - 1;
        if (bilgi != beklenen)
        {
            hata++;
            if (oyuncu != null) oyuncu.PuanEkle(-30);
            if (oyun != null)
            {
                oyun.Uyar("Görevli önce başka bir şey soruyor. Soruyu dinle! (-30)");
                if (!siraHatasiYazildi)
                {
                    siraHatasiYazildi = true;
                    oyun.HataYap("112'ye bilgileri karışık sırayla verdin",
                        "112'ye sırasıyla açık adresi, ne olduğunu, yaralı sayısını ve durumunu söyle; görevli kapatana kadar bekle.");
                }
            }
            SesUretici.Cal(SesUretici.Hata, transform.position, 0.5f);
            return;
        }

        // Doğru bilgi
        if (oyuncu != null) oyuncu.PuanEkle(50);
        SesUretici.Cal(SesUretici.Dogru, transform.position, 0.5f);
        if (bilgiButonlari[buton] != null)
        {
            Renderer r = bilgiButonlari[buton].GetComponent<Renderer>();
            if (r != null) r.material.color = new Color(0.2f, 0.55f, 0.3f);
        }
        adim++;
        if (adim <= 4)
        {
            EkranYaz(gorevliSorulari[adim - 1]);
        }
        else
        {
            adim = 5;
            if (oyun != null && hata == 0) oyun.DogruYap("112'ye bilgileri doğru sırayla verdin");
            EkranYaz("\"Ekipler yolda. Bulunduğunuz yerde,\nbinadan uzakta bekleyin.\"\n\nGörüşme bitti.");
            bitisSayaci = 3f;
        }
    }

    void Update()
    {
        if (bitisSayaci < 0f) return;
        bitisSayaci -= Time.deltaTime;
        if (bitisSayaci > 0f) return;
        bitisSayaci = -1f;
        if (icerik != null) icerik.SetActive(false);
        if (OyunYoneticisi.Ornek != null) OyunYoneticisi.Ornek.TelefonBitti(hata);
    }

    void Karistir()
    {
        for (int i = 0; i < yerlesim.Length; i++) yerlesim[i] = i;
        for (int i = yerlesim.Length - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            int t = yerlesim[i]; yerlesim[i] = yerlesim[j]; yerlesim[j] = t;
        }
    }

    void EkranYaz(string metin)
    {
        if (ekran == null) return;
        string[] satirlar = metin.Split('\n');
        for (int i = 0; i < satirlar.Length; i++) satirlar[i] = Karne.SatirlaraBol(satirlar[i], 30);
        ekran.text = string.Join("\n", satirlar);
    }
}
