using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Bir L demirin takılabileceği yer: mobilyanın üstü ile duvarın birleştiği köşe.
/// Demir yaklaştırılınca soluk kalıbı görünür, bırakılınca oturur; sonra vidaları matkapla sıkılır.
/// </summary>
public class MobilyaSabitleme : MonoBehaviour
{
    public static readonly List<MobilyaSabitleme> Hepsi = new List<MobilyaSabitleme>();

    public DevrilenMobilya mobilya;
    [Tooltip("Takılı demirin görseli (vidalar içinde).")]
    public GameObject takili;
    [Tooltip("Demir yaklaşınca görünen yarı saydam kalıp.")]
    public GameObject kalip;
    public Vida[] vidalar = new Vida[0];
    public float yakalama = 0.16f;

    bool takildi;

    public bool DemirTakili { get { return takildi; } }

    /// 0: demir yok, 1: bütün vidalar sıkı.
    public float Saglamlik
    {
        get
        {
            if (!takildi || vidalar.Length == 0) return 0f;
            float t = 0f;
            for (int i = 0; i < vidalar.Length; i++) t += vidalar[i].ilerleme;
            return t / vidalar.Length;
        }
    }

    void OnEnable() { Hepsi.Add(this); }
    void OnDisable() { Hepsi.Remove(this); }

    void Awake()
    {
        if (takili != null) takili.SetActive(false);
        if (kalip != null) kalip.SetActive(false);
    }

    static LDemir[] demirler;
    static float tarama;

    void Update()
    {
        if (takildi) return;
        if (demirler == null || Time.time > tarama)
        {
            tarama = Time.time + 1f;
            demirler = FindObjectsByType<LDemir>(FindObjectsInactive.Exclude);
        }
        bool goster = false;
        for (int i = 0; i < demirler.Length; i++)
        {
            LDemir d = demirler[i];
            if (d == null || !d.gameObject.activeInHierarchy) continue;
            bool elde = d.Elde, yeni = !elde && Time.time - d.BirakmaZamani < 0.4f;
            if (!elde && !yeni) continue;
            if (d.MasaElinde) { goster |= Bakiliyor(2.2f); continue; }
            if (Vector3.Distance(d.transform.position, transform.position) > yakalama) continue;
            if (elde) goster = true;
            else { Tak(d); return; }
        }
        if (kalip != null && kalip.activeSelf != goster) kalip.SetActive(goster);
    }

    public bool Bakiliyor(float uzaklik)
    {
        OyuncuDurumu o = OyuncuDurumu.Ornek;
        if (o == null || o.kafa == null) return false;
        Vector3 y = transform.position - o.kafa.position;
        return y.magnitude < uzaklik && Vector3.Angle(y, o.kafa.forward) < 14f && Goruluyor(o.kafa.position);
    }

    static readonly RaycastHit[] carpan = new RaycastHit[8];

    /// Demirin yan panele oturduğu yer bu gözden görünüyor mu? (Rafların arkasından, kör takılmasın.)
    public bool Goruluyor(Vector3 goz)
    {
        Vector3 yan = vidalar.Length > 1 ? -vidalar[1].transform.forward : Vector3.zero;
        Vector3 v = transform.position + yan * 0.05f + transform.forward * 0.04f - goz;
        int n = Physics.RaycastNonAlloc(goz, v.normalized, carpan, v.magnitude - 0.03f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < n; i++)
        {
            Transform t = carpan[i].transform;
            if (t.IsChildOf(transform) || t.GetComponentInParent<ElNesnesi>() != null || t.GetComponentInParent<CharacterController>() != null) continue;
            return false;
        }
        return true;
    }

    public void Tak(LDemir d)
    {
        if (takildi) return;
        takildi = true;
        if (d != null) { d.EldenBirak(); d.gameObject.SetActive(false); }
        if (kalip != null) kalip.SetActive(false);
        if (takili != null) takili.SetActive(true);
        SesUretici.Cal(SesUretici.MetalKucuk, transform.position, 0.8f);
        if (OyunYoneticisi.Ornek != null) OyunYoneticisi.Ornek.Uyar("L demir yerinde. Şimdi vidaları matkapla sık.");
    }

    public void VidaSikildi()
    {
        if (Saglamlik < 1f || mobilya == null) return;
        mobilya.DurumBildir();
    }
}
