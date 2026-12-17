using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>
/// Yerdeki yuvarlak işaret. Yeşil: korunulacak sağlam eşyanın yanı ya da altı (hayat üçgeni).
/// Kırmızı: cam önü ya da sabitlenmemiş dolabın devrileceği yer.
/// Keşif süresinde, depremde ve artçıda görünür. ÇÖK + KAPAN + TUTUN'un üçünü birlikte denetler.
/// </summary>
public class GuvenliAlanHalkasi : MonoBehaviour
{
    public static readonly List<GuvenliAlanHalkasi> Hepsi = new List<GuvenliAlanHalkasi>();

    public bool tehlike;
    public Bolge bolge;
    [Tooltip("Kırmızı halka: bu mobilya sabitlendiyse tehlike kalkar, halka görünmez.")]
    public DevrilenMobilya mobilya;
    public float yaricap = 0.5f;
    public Renderer halka;
    public TextMeshPro etiket;
    public float etiketUzakligi = 4.5f;

    /// Oyuncu keşif sırasında buraya geldi mi?
    public bool kesfedildi;

    static readonly Color Yesil = new Color(0.16f, 1f, 0.42f), Kirmizi = new Color(1f, 0.16f, 0.10f);
    Material mat;
    float gorunme;

    // Sarsıntıda doğru duruş (bütün halkalar için ortak)
    public static bool Cok { get { OyuncuDurumu o = OyuncuDurumu.Ornek; return o != null && o.KafaYuksekligi <= 1.15f; } }
    public static bool Kapan { get { return VrElGorseli.BasKorunuyor; } }
    public static bool Tutun { get { return Tutunma.Tutunuyor; } }
    /// Oyuncu o an görünen bir kırmızı halkanın içinde mi?
    public static bool OyuncuTehlikede
    {
        get
        {
            OyuncuDurumu o = OyuncuDurumu.Ornek;
            if (o == null) return false;
            for (int i = 0; i < Hepsi.Count; i++) if (Hepsi[i].tehlike && Hepsi[i].gorunme > 0.5f && Hepsi[i].Iceride(o.KafaKonumu)) return true;
            return false;
        }
    }

    public static int KesfedilenSayisi
    {
        get { int n = 0; for (int i = 0; i < Hepsi.Count; i++) if (!Hepsi[i].tehlike && Hepsi[i].kesfedildi) n++; return n; }
    }

    void OnEnable() { Hepsi.Add(this); }
    void OnDisable() { Hepsi.Remove(this); }

    void Awake()
    {
        mat = halka.material;
        halka.enabled = false;
        if (etiket != null) etiket.alpha = 0f;
    }

    public bool Iceride(Vector3 p)
    {
        Vector3 f = p - transform.position;
        return f.y > -0.3f && f.y < 2.2f && f.x * f.x + f.z * f.z <= yaricap * yaricap;
    }

    void Update()
    {
        OyunYoneticisi oyun = OyunYoneticisi.Ornek;
        OyuncuDurumu o = OyuncuDurumu.Ornek;
        if (oyun == null || o == null || o.kafa == null) return;
        bool goster = (oyun.KesifSuruyor || oyun.asama == OyunAsamasi.Deprem || oyun.ArtciSuruyor) && !(tehlike && mobilya != null && mobilya.Sabit);
        gorunme = Mathf.MoveTowards(gorunme, goster ? 1f : 0f, Time.deltaTime * 2.5f);
        bool ac = gorunme > 0.001f;
        if (halka.enabled != ac) halka.enabled = ac;

        bool icinde = Iceride(o.KafaKonumu);
        if (!tehlike && oyun.KesifSuruyor && !kesfedildi && Vector3.ProjectOnPlane(o.KafaKonumu - transform.position, Vector3.up).magnitude < yaricap + 0.75f)
        {
            kesfedildi = true;
            SesUretici.Cal(SesUretici.Bildirim, transform.position, 0.45f);
        }
        if (!ac) { if (etiket != null && etiket.alpha > 0f) etiket.alpha = 0f; return; }

        float nabiz = 0.5f + 0.5f * Mathf.Sin(Time.time * (tehlike ? 4.5f : 2.6f));
        float guc = tehlike ? Mathf.Lerp(0.45f, 0.75f, nabiz) : icinde ? 0.42f : Mathf.Lerp(0.60f, 0.95f, nabiz);
        Color c = tehlike ? Kirmizi : Yesil;
        mat.SetColor("_Renk", new Color(c.r, c.g, c.b, guc * gorunme));

        if (etiket == null) return;
        Vector3 y = etiket.transform.position - o.KafaKonumu;
        y.y = 0f;
        float uz = y.magnitude;
        // Yazı, içindeyken gözün önünü kapatmasın.
        etiket.alpha = gorunme * Mathf.Clamp01((etiketUzakligi - uz) * 1.5f) * Mathf.Clamp01((uz - 0.45f) * 4f);
        if (uz > 0.05f) etiket.transform.rotation = Quaternion.LookRotation(y);
    }
}
