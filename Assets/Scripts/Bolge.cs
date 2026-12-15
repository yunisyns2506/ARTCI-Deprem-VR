using UnityEngine;

public enum BolgeTuru
{
    GuvenliBolge,     // masa altı: sarsıntıda hasarı azaltır
    CikisKoridoru,    // sarsıntı sürerken buraya girmek = dışarı kaçmak
    ToplanmaAlani     // sarsıntı bittikten sonra ulaşılması gereken yer
}

/// <summary>
/// Kutu şeklinde bir bölge. Oyuncunun KAFASI kutunun içine girince ya da
/// çıkınca OyunYoneticisi'ne haber verir. Kutunun boyutu BoxCollider'dan alınır.
/// (Fizik tetikleyicisi kullanmaz; bu yüzden ışınlanınca da doğru çalışır.)
/// </summary>
[RequireComponent(typeof(BoxCollider))]
public class Bolge : MonoBehaviour
{
    public BolgeTuru tur = BolgeTuru.GuvenliBolge;

    [Tooltip("Hayat Üçgeni gibi üstü açık güvenli alanlarda çömelmek (kafa <= 1.15 m) gerekir.")]
    public bool comelmeGerekli = false;

    [Tooltip("Oyuncu şu an bu bölgenin içinde mi? (otomatik)")]
    public bool oyuncuIceride = false;

    static int aktifGuvenliSayisi;
    BoxCollider kutu;

    void Awake()
    {
        kutu = GetComponent<BoxCollider>();
        kutu.isTrigger = true;
    }

    void OnDisable()
    {
        if (oyuncuIceride && tur == BolgeTuru.GuvenliBolge)
        {
            oyuncuIceride = false;
            aktifGuvenliSayisi = Mathf.Max(0, aktifGuvenliSayisi - 1);
            if (OyuncuDurumu.Ornek != null) OyuncuDurumu.Ornek.guvenliBolgede = aktifGuvenliSayisi > 0;
        }
    }

    void Update()
    {
        OyuncuDurumu oyuncu = OyuncuDurumu.Ornek;
        if (oyuncu == null) return;

        bool iceride = Iceriyor(oyuncu.KafaKonumu) && (!comelmeGerekli || oyuncu.KafaYuksekligi <= 1.15f);
        if (iceride == oyuncuIceride) return;
        oyuncuIceride = iceride;

        if (tur == BolgeTuru.GuvenliBolge)
        {
            aktifGuvenliSayisi = Mathf.Max(0, aktifGuvenliSayisi + (iceride ? 1 : -1));
            oyuncu.guvenliBolgede = aktifGuvenliSayisi > 0;
        }

        if (iceride && OyunYoneticisi.Ornek != null)
            OyunYoneticisi.Ornek.BolgeyeGirildi(tur);
    }

    /// Verilen dünya noktası kutunun içinde mi?
    public bool Iceriyor(Vector3 dunyaNoktasi)
    {
        if (kutu == null) kutu = GetComponent<BoxCollider>();
        Vector3 yerel = transform.InverseTransformPoint(dunyaNoktasi) - kutu.center;
        Vector3 yarim = kutu.size * 0.5f;
        return Mathf.Abs(yerel.x) <= yarim.x
            && Mathf.Abs(yerel.y) <= yarim.y
            && Mathf.Abs(yerel.z) <= yarim.z;
    }

    // Scene panelinde bölgeyi renkli bir kutu olarak gösterir (oyunda görünmez).
    void OnDrawGizmos()
    {
        BoxCollider b = GetComponent<BoxCollider>();
        if (b == null) return;

        Color renk = new Color(0.2f, 0.8f, 0.3f);                                  // güvenli: yeşil
        if (tur == BolgeTuru.CikisKoridoru) renk = new Color(0.9f, 0.25f, 0.2f);   // yasak: kırmızı
        if (tur == BolgeTuru.ToplanmaAlani) renk = new Color(0.2f, 0.5f, 0.95f);   // hedef: mavi

        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.color = new Color(renk.r, renk.g, renk.b, 0.18f);
        Gizmos.DrawCube(b.center, b.size);
        Gizmos.color = renk;
        Gizmos.DrawWireCube(b.center, b.size);
    }
}
