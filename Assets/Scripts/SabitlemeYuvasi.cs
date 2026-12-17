using UnityEngine;

/// <summary>
/// Yüksek mobilyaların (kitaplık, gardırop, dolap) duvar birleşiminde duran
/// yeşil parlak sabitleme yuvası. Oyuncu L-demir aparatını buraya yaklaştırınca
/// (VR'da fiziksel temasla veya masaüstünde F/Sol tıkla) L-demir monte edilir,
/// mobilya sabitlenir (depremde devrilmez!) ve görev ilerler.
/// </summary>
public class SabitlemeYuvasi : MonoBehaviour
{
    public string mobilyaAdi = "Dolap";
    public Rigidbody sabitlenecekMobilya;
    public GameObject hedefGorsel;
    public GameObject takiliDemirGorsel;
    public SabitlemeGorevYoneticisi yonetici;
    public float yakalamaMesafesi = 0.45f;

    public bool sabitlendi;

    void Awake()
    {
        if (takiliDemirGorsel != null) takiliDemirGorsel.SetActive(false);
    }

    void Update()
    {
        if (sabitlendi) return;

        // Hedef yeşil şerit hafifçe nabız gibi parlasın
        if (hedefGorsel != null)
        {
            float s = 1f + 0.08f * Mathf.Sin(Time.time * 4f);
            hedefGorsel.transform.localScale = new Vector3(s, s, 1f);
        }

        // VR'da elde tutulan bir L-demir yaklaşınca otomatik monte et
        LDemirAparati[] demirler = FindObjectsByType<LDemirAparati>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        for (int i = 0; i < demirler.Length; i++)
        {
            LDemirAparati d = demirler[i];
            if (d == null || d.kullanildi) continue;
            if (Vector3.Distance(d.transform.position, transform.position) <= yakalamaMesafesi)
            {
                Sabitle(d);
                return;
            }
        }
    }

    public bool Sabitle(LDemirAparati demir)
    {
        if (sabitlendi) return false;
        sabitlendi = true;
        if (demir != null) demir.Tuket();
        if (hedefGorsel != null) hedefGorsel.SetActive(false);
        if (takiliDemirGorsel != null) takiliDemirGorsel.SetActive(true);

        // Mobilya artık duvara sabitlendi -> depremde devrilmez!
        if (sabitlenecekMobilya != null)
        {
            sabitlenecekMobilya.isKinematic = true;
            sabitlenecekMobilya.linearVelocity = Vector3.zero;
            sabitlenecekMobilya.angularVelocity = Vector3.zero;
        }

        SesUretici.Cal(SesUretici.MetalKucuk, transform.position, 0.7f);
        if (yonetici != null) yonetici.YuvayiTamamla(this);
        return true;
    }
}

/// <summary>
/// Bir sahnedeki tüm sabitleme yuvalarını takip eder, sayacı ve görevi günceller.
/// </summary>
public class SabitlemeGorevYoneticisi : MonoBehaviour
{
    public Gorev gorev;
    public int toplamYuva;
    public int tamamlanan;
    public TMPro.TextMeshPro sayacYazisi;
    string temelBaslik;

    void Start()
    {
        if (gorev != null) temelBaslik = gorev.baslik;
        Guncelle();
    }

    public void YuvayiTamamla(SabitlemeYuvasi yuva)
    {
        tamamlanan++;
        Guncelle();
        OyunYoneticisi oyun = OyunYoneticisi.Ornek;
        if (tamamlanan >= toplamYuva)
        {
            if (gorev != null) gorev.Tamamla();
            if (oyun != null) oyun.Uyar("Harika! Bütün yüksek dolaplar L-demirle duvara sabitlendi.");
        }
        else if (oyun != null)
        {
            oyun.Uyar(yuva.mobilyaAdi + " duvara sabitlendi! (" + tamamlanan + "/" + toplamYuva + ")");
        }
    }

    void Guncelle()
    {
        if (gorev != null && !string.IsNullOrEmpty(temelBaslik))
            gorev.baslik = temelBaslik + " (" + tamamlanan + "/" + toplamYuva + ")";
        if (sayacYazisi != null)
            sayacYazisi.text = "L-DEMİRLER  " + tamamlanan + " / " + toplamYuva;
    }
}
