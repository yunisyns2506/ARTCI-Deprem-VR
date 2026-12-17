using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Alışveriş sepeti: elle tutulur, sarsıntıda başın üstüne kaldırılır.
/// Yalnızca gerçekten başın üstündeyken korur.
///  VR       : sepeti tutup elini başının üstüne kaldırırsın.
///  Masaüstü : sol tık basılıyken başın üstünde tutulur.
/// Alınan ürünler içine dizilir; sepet ters dönünce hepsi dökülür.
/// </summary>
public class Sepet : ElNesnesi
{
    public static Sepet Ornek;
    public event Action Alinca;
    [Tooltip("Menteşeli iki kulp; sepet ters dönünce kenara katlanır.")]
    public Transform[] kulplar = new Transform[0];
    float katlanma;

    public readonly List<MarketUrunu> icindekiler = new List<MarketUrunu>();
    // İçi 2 cm'lik karelere bölünür; her karede yığının yüksekliği tutulur.
    const int GX = 20, GZ = 13;
    const float Kare = 0.02f, Tavan = 0.30f;
    readonly float[,] yigin = new float[GX, GZ];

    protected override void Awake() { base.Awake(); Ornek = this; }

    /// Nokta sepetin ağzının içinde mi?
    public bool IcindeMi(Vector3 p)
    {
        Vector3 y = transform.InverseTransformPoint(p);
        return transform.up.y > 0.4f && Mathf.Abs(y.x) < 0.26f && Mathf.Abs(y.z) < 0.19f && y.y > -0.04f && y.y < 0.42f;
    }

    /// Ürünü en alçak boşluğa yerleştirir. Yer yoksa false.
    public bool Koy(MarketUrunu u, bool yay)
    {
        Vector3 o = u.olcu;
        float iyi = float.MaxValue, iyiAlt = 0f;
        int bx = 0, bz = 0, bt = -1, bnx = 0, bnz = 0;
        for (int t = 0; t < 4; t++)
        {
            // 0-1: dik, 2-3: sırtüstü yatık; tekler 90 derece dönük
            float ex = t == 0 ? o.x : t == 1 ? o.z : t == 2 ? o.x : o.y, ez = t == 0 ? o.z : t == 1 ? o.x : t == 2 ? o.y : o.x, h = t < 2 ? o.y : o.z;
            int nx = Mathf.CeilToInt(ex / Kare - 0.05f), nz = Mathf.CeilToInt(ez / Kare - 0.05f);
            for (int x = 0; x + nx <= GX; x++)
                for (int z = 0; z + nz <= GZ; z++)
                {
                    float alt = 0f, top = 0f;
                    for (int i = 0; i < nx; i++)
                        for (int j = 0; j < nz; j++) { float y = yigin[x + i, z + j]; top += y; if (y > alt) alt = y; }
                    if (alt + h > Tavan + (alt < 0.01f ? 0.03f : 0f)) continue;
                    // Alçakta dursun, altı boş kalmasın, kenara yaslansın.
                    float p = alt + h * 0.35f + (alt - top / (nx * nz)) * 1.5f + (x + z) * 0.0008f;
                    if (p < iyi) { iyi = p; iyiAlt = alt; bx = x; bz = z; bt = t; bnx = nx; bnz = nz; }
                }
        }
        if (bt < 0) return false;
        float boy = bt < 2 ? o.y : o.z;
        for (int i = 0; i < bnx; i++) for (int j = 0; j < bnz; j++) yigin[bx + i, bz + j] = iyiAlt + boy;
        Vector3 orta = new Vector3((bx + bnx * 0.5f - GX * 0.5f) * Kare, 0.008f + iyiAlt, (bz + bnz * 0.5f - GZ * 0.5f) * Kare);
        Quaternion aci = Quaternion.Euler(0f, bt % 2 == 1 ? 90f : 0f, 0f) * (bt < 2 ? Quaternion.identity : Quaternion.Euler(90f, 0f, 0f));
        // Yatık ürünün pivotu tabanında: merkezi ortaya gelsin.
        Vector3 yer = bt < 2 ? orta : orta + Vector3.up * o.z * 0.5f - aci * Vector3.up * (o.y * 0.5f);
        if (u.Elde) u.EldenBirak();
        u.SepeteGir(this, yer, aci, yay);
        icindekiler.Add(u);
        govde.mass = 0.7f + icindekiler.Count * 0.4f;
        return true;
    }

    /// Masaüstü: bakılan ya da eldeki ürünü sepete koyar; dolduysa söyler.
    public void MasaustuKoy(MarketUrunu u)
    {
        if (!Koy(u, true) && OyunYoneticisi.Ornek != null) OyunYoneticisi.Ornek.Uyar("Sepet doldu.");
    }

    void Dok()
    {
        Vector3 v = govde != null && !govde.isKinematic ? govde.linearVelocity : Vector3.zero;
        for (int i = 0; i < icindekiler.Count; i++) icindekiler[i].Dokul(v);
        icindekiler.Clear();
        Array.Clear(yigin, 0, yigin.Length);
        govde.mass = 0.7f;
    }

    public override void MasaustundeBirak()
    {
        base.MasaustundeBirak();
        // Bırakırken açılan çarpışmalar sepetteki ürünleri uyandırmasın.
        for (int i = 0; i < icindekiler.Count; i++) icindekiler[i].GetComponent<Collider>().enabled = false;
    }

    public bool BasUstunde
    {
        get
        {
            OyuncuDurumu o = OyuncuDurumu.Ornek;
            if (!Elde || o == null || o.kafa == null) return false;
            Vector3 f = transform.TransformPoint(new Vector3(0f, 0.11f, 0f)) - o.KafaKonumu;
            return f.y > 0.06f && new Vector2(f.x, f.z).magnitude < 0.36f;
        }
    }

    protected override void Update()
    {
        base.Update();
        if (icindekiler.Count > 0 && transform.up.y < -0.1f) Dok();
        float h = transform.up.y < 0.2f ? 1f : 0f;
        if (Mathf.Approximately(h, katlanma)) return;
        katlanma = Mathf.MoveTowards(katlanma, h, Time.deltaTime * 4f);
        for (int i = 0; i < kulplar.Length; i++)
            kulplar[i].localRotation = Quaternion.Euler((i == 0 ? -93f : 93f) * Mathf.SmoothStep(0f, 1f, katlanma), 0f, 0f);
    }

    protected override void Alindi()
    {
        kullanimIpucu = "Sol tık basılı: başının üstüne tut   Q: bırak";
        if (Alinca != null) Alinca();
        // Öbür eldeki ürün sepete girer.
        if (!MasaElinde) return;
        MarketUrunu a = SagEl as MarketUrunu, b = SolEl as MarketUrunu;
        if (a != null) MasaustuKoy(a);
        if (b != null) MasaustuKoy(b);
    }

    protected override void MasaustuDurus(out Vector3 konum, out Quaternion aci)
    {
        // Yukarı aşağı bakınca sepet dönmez, gövdeyle birlikte durur.
        Quaternion dik = Quaternion.Inverse(kamera.rotation) * Quaternion.Euler(0f, kamera.eulerAngles.y, 0f);
        bool yukari = Tetik > 0.3f;
        konum = dik * (yukari ? new Vector3(0f, 0.36f, 0.05f) : new Vector3(0.27f, -0.66f, 0.40f));
        aci = dik * Quaternion.Euler(yukari ? 180f : 0f, 90f, 0f);
    }
}
