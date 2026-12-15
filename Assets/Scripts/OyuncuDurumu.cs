using UnityEngine;

/// <summary>
/// Oyuncunun canını, puanını ve vücut bilgilerini tutar.
/// Diğer scriptler oyuncuya  OyuncuDurumu.Ornek  üzerinden ulaşır.
/// Final level'ında "can" yerine "enerji" olarak kullanılır.
/// </summary>
public class OyuncuDurumu : MonoBehaviour
{
    public static OyuncuDurumu Ornek;

    [Header("Can")]
    public float maksimumCan = 100f;
    public float can = 100f;

    [Header("Puan")]
    public int puan = 0;

    [Header("Durum (oyun sırasında otomatik değişir)")]
    [Tooltip("Oyuncunun kafası güvenli bir bölgenin (masa altı) içinde mi?")]
    public bool guvenliBolgede = false;
    [Tooltip("Level 2: oyuncu ayakkabılarını giydi mi?")]
    public bool ayakkabiGiyili = false;
    [Tooltip("Son anlarda alınan hasar (ekranın kızarması için, otomatik azalır).")]
    public float hasarBirikimi = 0f;

    [Tooltip("Boş bırakılırsa sahnedeki ana kamera kullanılır.")]
    public Transform kafa;

    [Tooltip("Oyuncunun kök nesnesi (VR oyuncusu ya da masaüstü oyuncusu). OyuncuSecici doldurur.")]
    public Transform govde;

    public bool CanBitti
    {
        get { return can <= 0f; }
    }

    public Vector3 KafaKonumu
    {
        get { return kafa != null ? kafa.position : transform.position; }
    }

    /// Oyuncunun ayaklarının yerdeki konumu (kafanın altı).
    public Vector3 AyakKonumu
    {
        get
        {
            Vector3 k = KafaKonumu;
            float y = govde != null ? govde.position.y : 0f;
            return new Vector3(k.x, y, k.z);
        }
    }

    /// Kafanın yerden yüksekliği (eğilme / çömelme kontrolü için).
    public float KafaYuksekligi
    {
        get { return KafaKonumu.y - (govde != null ? govde.position.y : 0f); }
    }

    /// Bakış yönünün yatay kısmı.
    public Vector3 YatayBakis
    {
        get
        {
            Vector3 ileri = kafa != null ? kafa.forward : Vector3.forward;
            ileri.y = 0f;
            if (ileri.sqrMagnitude < 0.001f) ileri = Vector3.forward;
            return ileri.normalized;
        }
    }

    void Awake()
    {
        Ornek = this;
        can = maksimumCan;
    }

    void Update()
    {
        if (kafa == null || !kafa.gameObject.activeInHierarchy)
        {
            Camera kamera = Camera.main;
            if (kamera != null) kafa = kamera.transform;
        }
        hasarBirikimi = Mathf.MoveTowards(hasarBirikimi, 0f, Time.deltaTime * Mathf.Max(1f, hasarBirikimi * 2f));
    }

    public void HasarAl(float miktar)
    {
        if (miktar <= 0f) return;
        float gercek = miktar * Ilerleme.HasarCarpani;
        can = Mathf.Max(0f, can - gercek);
        hasarBirikimi += gercek;
    }

    /// Zorluktan etkilenmeyen azaltma (enerji harcama gibi).
    public void Harca(float miktar)
    {
        if (miktar <= 0f) return;
        can = Mathf.Max(0f, can - miktar);
    }

    /// Level 2: ayakkabıları giy (cam kırıkları artık zarar vermez).
    public void AyakkabiGiy()
    {
        ayakkabiGiyili = true;
    }

    public void PuanEkle(int miktar)
    {
        puan = Mathf.Max(0, puan + miktar);
    }
}
