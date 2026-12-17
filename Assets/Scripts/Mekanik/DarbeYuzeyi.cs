using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Elle vurulan yüzey (duvar). VR'da el yüzeye hızla çarpınca, masaüstünde bakıp E'ye basınca vurulur.
/// Her vuruşta ses, toz ve titreşim olur.
/// </summary>
public class DarbeYuzeyi : MonoBehaviour
{
    static readonly List<DarbeYuzeyi> hepsi = new List<DarbeYuzeyi>();
    public string ipucu = "Duvara vur";
    public Vector3 boyut = new Vector3(0.2f, 0.6f, 0.6f);
    public ParticleSystem toz;
    public Func<bool> uygun;
    public event Action<float> Vuruldu;
    float bekle;

    void OnEnable() { hepsi.Add(this); }
    void OnDisable() { hepsi.Remove(this); }

    public static DarbeYuzeyi Bakilan(Transform kamera)
    {
        for (int i = 0; i < hepsi.Count; i++)
        {
            DarbeYuzeyi d = hepsi[i];
            if (d.uygun != null && !d.uygun()) continue;
            Bounds b = new Bounds(Vector3.zero, d.boyut);
            Ray r = new Ray(d.transform.InverseTransformPoint(kamera.position), d.transform.InverseTransformDirection(kamera.forward));
            float u;
            if (b.IntersectRay(r, out u) && u < 1.6f) return d;
        }
        return null;
    }

    public void MasaustuVur(Transform kamera)
    {
        Ray r = new Ray(transform.InverseTransformPoint(kamera.position), transform.InverseTransformDirection(kamera.forward));
        float u;
        new Bounds(Vector3.zero, boyut).IntersectRay(r, out u);
        Vector3 yer = transform.TransformPoint(r.GetPoint(u));
        VrElGorseli.Uzan(yer, true, kamera.InverseTransformPoint(transform.position).x < 0f || Vector3.Dot(transform.position - kamera.position, kamera.right) < 0f);
        StartCoroutine(YumrukInsin(yer));
    }

    /// Vuruş, masaüstü elinin yumruğu duvara değdiği anda sayılır.
    System.Collections.IEnumerator YumrukInsin(Vector3 yer)
    {
        yield return new WaitForSeconds(0.14f);
        Vur(0.8f, yer, null);
    }

    void Update()
    {
        bekle -= Time.deltaTime;
        if (bekle > 0f || OyuncuSecici.Ornek == null || OyuncuSecici.Ornek.masaustuAcik || (uygun != null && !uygun())) return;
        Transform el = OyuncuEli.Yakin(transform.position);
        if (el == null || !new Bounds(Vector3.zero, boyut + Vector3.one * 0.14f).Contains(transform.InverseTransformPoint(el.position))) return;
        float v = OyuncuEli.Hiz(el);
        if (v > 0.8f) Vur(Mathf.Clamp01(v / 2.2f), el.position, el);
    }

    void Vur(float guc, Vector3 yer, Transform el)
    {
        if (bekle > 0f) return;
        bekle = 0.28f;
        SesUretici.Cal(SesUretici.Duvar, yer, 0.45f + guc * 0.55f);
        if (guc > 0.5f) SesUretici.Cal(SesUretici.Tas, yer, 0.12f);
        OyuncuEli.Titret(el, 0.4f + guc * 0.6f, 0.07f);
        MasaustuTestKontrol.Sarsil(0.012f * guc);
        TozSac(toz, yer, transform.right, (int)(4 + guc * 8));
        if (Vuruldu != null) Vuruldu(guc);
    }

    /// Var olan toz sisteminden istenen yerde birkaç parça çıkarır.
    public static void TozSac(ParticleSystem p, Vector3 yer, Vector3 yon, int adet)
    {
        if (p == null) return;
        bool dunya = p.main.simulationSpace == ParticleSystemSimulationSpace.World;
        for (int i = 0; i < adet; i++)
        {
            ParticleSystem.EmitParams e = new ParticleSystem.EmitParams();
            Vector3 v = yon * UnityEngine.Random.Range(0.1f, 0.45f) + UnityEngine.Random.insideUnitSphere * 0.2f + Vector3.down * 0.1f;
            e.position = dunya ? yer : p.transform.InverseTransformPoint(yer);
            e.velocity = dunya ? v : p.transform.InverseTransformDirection(v);
            e.startSize = UnityEngine.Random.Range(0.05f, 0.14f);
            e.startLifetime = UnityEngine.Random.Range(0.7f, 1.6f);
            p.Emit(e, 1);
        }
    }
}
