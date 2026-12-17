using UnityEngine;

/// <summary>
/// Çıkarken başın üstünde tutulan sırt çantası. Koruma, çanta gerçekten başın üstünde durduğu sürece vardır.
/// VR: çantayı tutup başının üstüne kaldırırsın. Masaüstü: E al (el başın üstünde tutar), Q bırak.
/// </summary>
public class BasCantasi : ElNesnesi
{
    /// Şu an başı koruyor mu?
    public bool Koruyor { get; private set; }
    Vector3 merkez;

    protected override void Awake()
    {
        base.Awake();
        MeshFilter f = GetComponentInChildren<MeshFilter>();
        merkez = f != null ? transform.InverseTransformPoint(f.transform.TransformPoint(f.sharedMesh.bounds.center)) : Vector3.up * 0.2f;
    }

    protected override void Alindi() { SesUretici.Cal(SesUretici.Kumas, transform.position, 0.6f); }

    protected override void MasaustuDurus(out Vector3 konum, out Quaternion aci)
    {
        // Gövdesi başın üstünde, ön kenarı görüşün üst ucunda görünür.
        aci = Quaternion.Euler(-82f, 0f, 0f);
        konum = new Vector3(0.02f, 0.27f, 0.16f) - aci * merkez;
    }

    public override ElYeri ElDurusu(float s, out Vector3 yer, out Quaternion aci)
    {
        if (!masaustunde) return base.ElDurusu(s, out yer, out aci);
        Vector3 orta = transform.TransformPoint(merkez);
        yer = orta + kamera.right * (s * 0.175f) + kamera.forward * 0.08f - kamera.up * 0.02f;
        aci = Quaternion.LookRotation(kamera.up * 0.9f + kamera.forward * 0.5f - kamera.right * (s * 0.25f), kamera.right * s);
        return ElYeri.Ozel;
    }

    protected override void Update()
    {
        base.Update();
        OyuncuDurumu o = OyuncuDurumu.Ornek;
        if (!Elde || o == null || o.kafa == null) { Koruyor = false; return; }
        Vector3 f = transform.TransformPoint(merkez) - o.kafa.position;
        float yatay = new Vector2(f.x, f.z).magnitude;
        // Çıkışta eşik daha geniştir; el titreyince koruma gidip gelmez.
        Koruyor = masaustunde ? f.y > 0.02f : f.y > (Koruyor ? 0.06f : 0.12f) && yatay < (Koruyor ? 0.42f : 0.34f);
    }
}
