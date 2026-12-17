using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Rafı dolduran tek parça ürün ağı. Hangi ürünün nerede olduğunu bilir; alınan ürün ağdan silinir,
/// yerine elde tutulan gerçek ürün gelir. Arkasındaki ürün açığa çıkar, üst üste duranlardan önce üstteki alınır.
/// </summary>
public class UrunRafi : MonoBehaviour
{
    static readonly List<UrunRafi> hepsi = new List<UrunRafi>();

    [HideInInspector] public Vector4[] yerler;   // ürünün tabanı (yerel) ve yatay dönüşü
    [HideInInspector] public byte[] turler;
    [HideInInspector] public int[] koseBas;      // ağdaki ilk köşe; son eleman toplam
    [HideInInspector] public int[] ustundeki;    // -1: üstü boş

    bool[] alindi;
    Mesh ag;
    List<Vector3> koseler, asil;
    Renderer ciz;

    void Awake() { ciz = GetComponent<Renderer>(); alindi = new bool[yerler.Length]; }
    void OnEnable() { hepsi.Add(this); }
    void OnDisable() { hepsi.Remove(this); }
    void OnDestroy() { if (ag != null) Destroy(ag); }

    Vector3 Olcu(int i) { return UrunDeposu.Ornek.olculer[turler[i]]; }

    /// Yerel noktayı ürünün kendi eksenlerine çevirir (merkez orijinde).
    Vector3 Cevir(int i, Vector3 yerel, float sin, float cos)
    {
        Vector4 y = yerler[i];
        float x = yerel.x - y.x, z = yerel.z - y.z;
        return new Vector3(x * cos - z * sin, yerel.y - y.y - Olcu(i).y * 0.5f, x * sin + z * cos);
    }

    int Ustteki(int i) { while (ustundeki[i] >= 0 && !alindi[ustundeki[i]]) i = ustundeki[i]; return i; }

    /// Bakış çizgisindeki ilk ürün; yoksa -1.
    public static int Bakilan(Transform kamera, float uzak, out UrunRafi raf)
    {
        raf = null;
        if (!UrunDeposu.Acik) return -1;
        Ray isin = new Ray(kamera.position, kamera.forward);
        RaycastHit c;
        float en = uzak;
        // Rafın çarpışma kutusu ürünlerin biraz önündedir; araya giren kişi ya da duvar ise engeldir.
        if (Physics.Raycast(isin, out c, uzak, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) en = Mathf.Min(uzak, c.distance + 0.35f);
        int no = -1;
        for (int r = 0; r < hepsi.Count; r++)
        {
            UrunRafi u = hepsi[r];
            float g;
            if (!u.ciz.bounds.IntersectRay(isin, out g) || g > en) continue;
            Vector3 o = u.transform.InverseTransformPoint(isin.origin), d = u.transform.InverseTransformDirection(isin.direction);
            for (int i = 0; i < u.yerler.Length; i++)
            {
                if (u.alindi[i]) continue;
                float a = u.yerler[i].w * Mathf.Deg2Rad, s = Mathf.Sin(a), k = Mathf.Cos(a);
                Vector3 p = u.Cevir(i, o, s, k), q = new Vector3(d.x * k - d.z * s, d.y, d.x * s + d.z * k), b = u.Olcu(i) * 0.5f + Vector3.one * 0.008f;
                float t0 = 0f, t1 = en;
                for (int e = 0; e < 3 && t0 <= t1; e++)
                {
                    if (Mathf.Abs(q[e]) < 1e-5f) { if (Mathf.Abs(p[e]) > b[e]) t1 = -1f; continue; }
                    float x0 = (-b[e] - p[e]) / q[e], x1 = (b[e] - p[e]) / q[e];
                    if (x0 > x1) { float w = x0; x0 = x1; x1 = w; }
                    if (x0 > t0) t0 = x0;
                    if (x1 < t1) t1 = x1;
                }
                if (t0 > t1 || t0 >= en) continue;
                en = t0; no = i; raf = u;
            }
        }
        return no < 0 ? -1 : raf.Ustteki(no);
    }

    /// Verilen noktaya (VR eli) en yakın ürün; yoksa -1.
    public static int Yakin(Vector3 p, float uzak, out UrunRafi raf)
    {
        raf = null;
        int no = -1;
        for (int r = 0; r < hepsi.Count; r++)
        {
            UrunRafi u = hepsi[r];
            if (u.ciz.bounds.SqrDistance(p) > uzak * uzak) continue;
            for (int i = 0; i < u.yerler.Length; i++)
            {
                if (u.alindi[i] || (u.ustundeki[i] >= 0 && !u.alindi[u.ustundeki[i]])) continue;
                float d = u.Uzaklik(i, p);
                if (d < uzak) { uzak = d; no = i; raf = u; }
            }
        }
        return no;
    }

    public float Uzaklik(int i, Vector3 p)
    {
        float a = yerler[i].w * Mathf.Deg2Rad;
        Vector3 y = Cevir(i, transform.InverseTransformPoint(p), Mathf.Sin(a), Mathf.Cos(a)), b = Olcu(i) * 0.5f;
        return new Vector3(Mathf.Max(0f, Mathf.Abs(y.x) - b.x), Mathf.Max(0f, Mathf.Abs(y.y) - b.y), Mathf.Max(0f, Mathf.Abs(y.z) - b.z)).magnitude;
    }

    public string Ad(int i) { return UrunDeposu.Adlar[turler[i]]; }

    /// Ürünü raftan çıkarır, aynı yerde gerçek bir ürün üretir.
    public MarketUrunu Al(int i)
    {
        alindi[i] = true;
        Goster(i, false);
        Vector4 y = yerler[i];
        return UrunDeposu.Ornek.Uret(turler[i], transform.TransformPoint(new Vector3(y.x, y.y, y.z)), transform.rotation * Quaternion.Euler(0f, y.w, 0f));
    }

    public void GeriKoy(int i) { alindi[i] = false; Goster(i, true); }

    void Goster(int i, bool gorunur)
    {
        if (ag == null)
        {
            MeshFilter f = GetComponent<MeshFilter>();
            asil = new List<Vector3>();
            f.sharedMesh.GetVertices(asil);
            koseler = new List<Vector3>(asil);
            ag = Instantiate(f.sharedMesh);
            ag.MarkDynamic();
            f.sharedMesh = ag;
        }
        Vector3 nokta = asil[koseBas[i]];
        for (int k = koseBas[i]; k < koseBas[i + 1]; k++) koseler[k] = gorunur ? asil[k] : nokta;
        ag.SetVertices(koseler, 0, koseler.Count, UnityEngine.Rendering.MeshUpdateFlags.DontRecalculateBounds);
    }
}
