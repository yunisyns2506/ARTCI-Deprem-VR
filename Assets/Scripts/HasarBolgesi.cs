using System.Collections.Generic;
using UnityEngine;

public enum HasarTuru
{
    CamKirigi,   // ayakkabısız basınca can azalır
    Duman        // kafa belirli yüksekliğin üstündeyse can azalır (eğilmek gerekir)
}

/// <summary>
/// Oyuncunun ayakları ya da kafası bu kutunun içindeyken can kaybettiren bölge.
/// Başta kapalı olabilir; deprem bitince Etkinlestir() ile açılır.
/// Kutunun boyutu BoxCollider'dan alınır.
/// </summary>
[RequireComponent(typeof(BoxCollider))]
public class HasarBolgesi : MonoBehaviour
{
    public HasarTuru tur = HasarTuru.CamKirigi;
    public float saniyedeHasar = 6f;

    [Tooltip("Duman için: kafa bu yüksekliğin (metre) üstündeyse hasar verir.")]
    public float dumanYuksekligi = 1.25f;

    [Tooltip("Başta açık mı? Kapalıysa Etkinlestir() çağrılana kadar hasar vermez ve görünmez.")]
    public bool baslangictaAcik = false;

    [Tooltip("Bölge açılınca görünecek nesneler (cam kırıkları, duman efekti).")]
    public GameObject gorsel;

    [Header("Durum (otomatik)")]
    public bool acik;
    public bool oyuncuEtkileniyor;

    /// Sahnedeki bütün hasar bölgeleri (ekran efekti duman kontrolü için).
    public static readonly List<HasarBolgesi> Hepsi = new List<HasarBolgesi>();

    BoxCollider kutu;
    bool uyariVerildi;
    float sesSayaci;
    Vector3 sonAyak;

    void OnEnable() { Hepsi.Add(this); }
    void OnDisable() { Hepsi.Remove(this); }

    /// Oyuncu şu an dumanın içinde ve dik mi? (ekran kararır, öksürür)
    public static bool OyuncuDumanda
    {
        get
        {
            for (int i = 0; i < Hepsi.Count; i++)
                if (Hepsi[i] != null && Hepsi[i].tur == HasarTuru.Duman && Hepsi[i].oyuncuEtkileniyor) return true;
            return false;
        }
    }

    void Awake()
    {
        kutu = GetComponent<BoxCollider>();
        kutu.isTrigger = true;
        acik = baslangictaAcik;
        if (gorsel != null) gorsel.SetActive(acik);
    }

    public void Etkinlestir()
    {
        acik = true;
        if (gorsel != null) gorsel.SetActive(true);
    }

    public void Kapat()
    {
        acik = false;
        oyuncuEtkileniyor = false;
        if (gorsel != null) gorsel.SetActive(false);
    }

    void Update()
    {
        oyuncuEtkileniyor = false;
        OyuncuDurumu oyuncu = OyuncuDurumu.Ornek;
        OyunYoneticisi oyun = OyunYoneticisi.Ornek;
        if (!acik || oyuncu == null) return;
        if (oyun != null && !oyun.OyunSuruyor) return;

        if (tur == HasarTuru.CamKirigi)
        {
            if (oyuncu.ayakkabiGiyili) return;
            if (!Iceriyor(oyuncu.AyakKonumu + Vector3.up * 0.05f)) return;
            oyuncuEtkileniyor = true;
            oyuncu.HasarAl(saniyedeHasar * Time.deltaTime);
            // Yürüdükçe cam çıtırtısı
            Vector3 ayak = oyuncu.AyakKonumu;
            sesSayaci -= Time.deltaTime;
            if (sesSayaci <= 0f && (ayak - sonAyak).sqrMagnitude > 0.04f)
            {
                sesSayaci = 0.35f;
                sonAyak = ayak;
                SesUretici.Cal(SesUretici.Cam, ayak, 0.6f);
            }
            if (!uyariVerildi && oyun != null)
            {
                uyariVerildi = true;
                oyun.Uyar("Dikkat! Kırık cam parçalarına bastın, pencere altındaki camların etrafından dolaş.");
                oyun.HataYap("Kırık cam parçalarının üstünden yürüdün",
                    "Depremden sonra kırılan pencere altlarındaki cam kırıklarına basmadan etrafından dolaş.");
            }
        }
        else
        {
            if (!Iceriyor(oyuncu.KafaKonumu)) return;
            if (oyuncu.KafaYuksekligi <= dumanYuksekligi) return;
            oyuncuEtkileniyor = true;
            oyuncu.HasarAl(saniyedeHasar * Time.deltaTime);
            if (!uyariVerildi && oyun != null)
            {
                uyariVerildi = true;
                oyun.Uyar("Duman yukarıda toplanır! Eğilerek ilerle.");
                oyun.HataYap("Dumanlı koridorda dik yürüdün",
                    "Dumanlı ortamda eğilerek, mümkünse ağzını ıslak bir bezle kapatarak ilerle; duman yukarıda toplanır.");
            }
        }
    }

    public bool Iceriyor(Vector3 dunyaNoktasi)
    {
        if (kutu == null) kutu = GetComponent<BoxCollider>();
        Vector3 yerel = transform.InverseTransformPoint(dunyaNoktasi) - kutu.center;
        Vector3 yarim = kutu.size * 0.5f;
        return Mathf.Abs(yerel.x) <= yarim.x && Mathf.Abs(yerel.y) <= yarim.y && Mathf.Abs(yerel.z) <= yarim.z;
    }

    void OnDrawGizmos()
    {
        BoxCollider b = GetComponent<BoxCollider>();
        if (b == null) return;
        Color renk = tur == HasarTuru.CamKirigi ? new Color(0.95f, 0.6f, 0.1f) : new Color(0.5f, 0.5f, 0.55f);
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.color = new Color(renk.r, renk.g, renk.b, 0.15f);
        Gizmos.DrawCube(b.center, b.size);
        Gizmos.color = renk;
        Gizmos.DrawWireCube(b.center, b.size);
    }
}
