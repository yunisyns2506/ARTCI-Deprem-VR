using UnityEngine;

/// <summary>
/// Çök-Kapan-TUTUN'un son adımı: sağlam masanın ayağı. Sarsıntıda tutunan oyuncu çok daha iyi korunur.
/// VR'da ayağı elle kavrarsın; masaüstünde masa altındayken E'ye basılı tutarsın.
/// </summary>
public class Tutunma : MonoBehaviour
{
    public VrTutamak tutamak;
    static int tutanlar;
    static bool masaustu;
    public static float toplamSure;

    public static bool Tutunuyor { get { return tutanlar > 0 || masaustu; } }
    public static void MasaustuTut(bool t) { masaustu = t; }

    /// Masa dışında tutunulabilen bir yerin (tırabzan, kolon) yanında mı? Senaryo ayarlar.
    public static bool Yakin;
    static int sayilan;

    void Update()
    {
        OyunYoneticisi o = OyunYoneticisi.Ornek;
        if (!Tutunuyor || o == null || o.asama != OyunAsamasi.Deprem || Time.frameCount == sayilan) return;
        sayilan = Time.frameCount;
        toplamSure += Time.deltaTime;
    }

    void Awake()
    {
        tutanlar = 0; masaustu = false; toplamSure = 0f; Yakin = false;
        if (tutamak == null) tutamak = GetComponent<VrTutamak>();
        if (tutamak == null) return;
        tutamak.Tutuldu += () => tutanlar++;
        tutamak.Birakildi += () => tutanlar = Mathf.Max(0, tutanlar - 1);
    }
}
