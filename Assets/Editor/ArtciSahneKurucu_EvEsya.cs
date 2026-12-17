// =====================================================================
//  ARTÇI — Level 2 EV: eşyalar (mutfak, banyo, odalar, küçük ayrıntılar)
// =====================================================================

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public static partial class ArtciSahneKurucu
{
    class EvEsyasi
    {
        public DevrilenMobilya kitaplik, gardirop;
        public readonly List<Transform> koliler = new List<Transform>();
        public readonly Dictionary<string, KeyValuePair<Light, Renderer>> odaLambalari = new Dictionary<string, KeyValuePair<Light, Renderer>>();
        public readonly List<DonerKol> dolaplar = new List<DonerKol>();
        public DonerKol ocak, vana, salter;
        public GameObject ocakAlevi;
        public AkuluMatkap matkap;
        public readonly List<GameObject> demirler = new List<GameObject>();
        public ParticleSystem buhar;
        public AtesAlani yangin;
        public Sondurucu sondurucu;
    }

    static Vector3 V(float x, float y, float z) { return new Vector3(x, EY + y, z); }

    // =================================================================
    //  Yerleştirme yardımcıları
    // =================================================================
    static Bounds AgSiniri(GameObject g) { return g.GetComponent<MeshFilter>().sharedMesh.bounds; }

    /// Yerinden oynamayan mobilya.
    static GameObject SabitEsya(string model, Vector3 k, float yAci, Transform g, bool carpisma = true)
    {
        GameObject o = EkModel(model.Replace("Model_", ""), model, k, yAci, g);
        if (carpisma)
        {
            Bounds b = AgSiniri(o);
            BoxCollider c = o.AddComponent<BoxCollider>();
            c.center = b.center; c.size = b.size;
        }
        ArtciYapi.Duragan(o);
        return o;
    }

    // ad, kayma (m), yatma (derece)
    static readonly (string ad, float kayma, float egilme)[] sarsilirlar =
    {
        ("Berjer", 0.10f, 3.2f), ("Koltuk", 0.05f, 1.1f), ("OrtaSehpa", 0.10f, 1.6f), ("Saksi", 0.06f, 5f), ("Komodin", 0.05f, 2.6f), ("Yatak", 0.035f, 0.7f),
        ("YemekMasasi", 0.04f, 0.9f), ("MutfakMasasi", 0.04f, 1.2f), ("CalismaMasasi", 0.04f, 1.1f), ("AlcakKitaplik", 0.045f, 2.0f), ("TvUnitesi", 0.04f, 0.9f)
    };

    /// Ağır ama duvara bağlı olmayan mobilya ve perdeler de sarsıntıda sallansın.
    public static int SarsilanlariKur(Transform g)
    {
        int n = 0;
        foreach (MeshRenderer r in g.GetComponentsInChildren<MeshRenderer>(true))
        {
            GameObject o = r.gameObject;
            bool perde = o.name.StartsWith("Perde_") && !o.name.EndsWith("Korniş");
            int i = System.Array.FindIndex(sarsilirlar, q => q.ad == o.name);
            Bounds b = r.bounds;
            if (o.transform.parent != g || !perde && (i < 0 || b.size.y < 0.1f)) continue;      // aynı adlı halılar yerde kalır
            UnityEditor.GameObjectUtility.SetStaticEditorFlags(o, UnityEditor.GameObjectUtility.GetStaticEditorFlags(o)
                & ~(UnityEditor.StaticEditorFlags.BatchingStatic | UnityEditor.StaticEditorFlags.OccluderStatic | UnityEditor.StaticEditorFlags.OccludeeStatic));
            Sarsilan s = o.GetComponent<Sarsilan>();
            if (s == null) s = o.AddComponent<Sarsilan>();
            s.yari = b.extents;
            s.asili = perde;
            s.dayanak = new Vector3(b.center.x, perde ? b.max.y : b.min.y, b.center.z);
            if (perde) { s.egilme = 2.2f; s.icYon = b.center.z > 0f ? Vector3.back : Vector3.forward; }
            else
            {
                s.kayma = sarsilirlar[i].kayma;
                s.egilme = sarsilirlar[i].egilme;
                Rigidbody f = o.GetComponent<Rigidbody>();
                if (f == null) f = o.AddComponent<Rigidbody>();
                f.isKinematic = true;
                f.interpolation = RigidbodyInterpolation.Interpolate;
            }
            n++;
        }
        return n;
    }

    /// Duvara asılı eşya: sırtı duvara değer, merkezi verilen noktaya gelir; sarsıntıda düşebilir.
    static GameObject DuvaraAs(string model, Vector3 nokta, float yAci, float kutle, Transform g)
    {
        GameObject o = EkModel(model.Replace("Model_", ""), model, nokta, yAci, g);
        Bounds b = AgSiniri(o);
        o.transform.position = nokta - o.transform.rotation * new Vector3(b.center.x, b.center.y, b.min.z - 0.004f);
        BoxCollider c = o.AddComponent<BoxCollider>();
        c.center = b.center; c.size = b.size;
        if (kutle <= 0f) { ArtciYapi.Duragan(o); return o; }
        Rigidbody r = o.AddComponent<Rigidbody>();
        r.mass = kutle;
        r.isKinematic = true;
        dusecekler.Add(r);
        o.AddComponent<CarpmaHasari>();
        string[] ad;
        if (esyaAdlari.TryGetValue(model, out ad)) ElleTasinir(o, ad[0], ad[1]);
        return o;
    }

    /// Masa: altına girilebilsin diye tabla ve dört ayak ayrı çarpışma kutusu. Ayakların yeri modelden ölçülür.
    static GameObject MasaKoy(string model, Vector3 k, float yAci, Transform g, out Vector3[] ayaklar)
    {
        GameObject o = EkModel(model.Replace("Model_", ""), model, k, yAci, g);
        Mesh m = o.GetComponent<MeshFilter>().sharedMesh;
        Bounds b = m.bounds;
        BoxCollider t = o.AddComponent<BoxCollider>();
        t.center = new Vector3(b.center.x, b.max.y - 0.03f, b.center.z);
        t.size = new Vector3(b.size.x, 0.06f, b.size.z);
        Vector3[] v = m.vertices;
        ayaklar = new Vector3[4];
        for (int i = 0; i < 4; i++)
        {
            float sx = (i & 1) == 0 ? -1f : 1f, sz = (i & 2) == 0 ? -1f : 1f;
            Vector3 mn = Vector3.one * 99f, mx = Vector3.one * -99f;
            for (int n = 0; n < v.Length; n++)
            {
                if (v[n].y > b.size.y * 0.45f || (v[n].x - b.center.x) * sx < b.extents.x * 0.3f || (v[n].z - b.center.z) * sz < b.extents.z * 0.3f) continue;
                mn = Vector3.Min(mn, v[n]); mx = Vector3.Max(mx, v[n]);
            }
            Vector3 c = mn.x > 90f ? new Vector3(b.center.x + sx * b.extents.x * 0.9f, 0f, b.center.z + sz * b.extents.z * 0.9f) : (mn + mx) * 0.5f;
            Vector3 s = mn.x > 90f ? Vector3.one * 0.07f : mx - mn;
            BoxCollider a = o.AddComponent<BoxCollider>();
            a.center = new Vector3(c.x, b.size.y * 0.5f, c.z);
            a.size = new Vector3(Mathf.Clamp(s.x, 0.04f, 0.16f), b.size.y - 0.07f, Mathf.Clamp(s.z, 0.04f, 0.16f));
            ayaklar[i] = o.transform.TransformPoint(new Vector3(c.x, b.size.y * 0.5f, c.z));
        }
        ArtciYapi.Duragan(o);
        return o;
    }

    /// Masa altı: güvenli bölge ve tutunulabilen ayak.
    static void MasaAltiGuvenli(string ad, Vector3 merkez, Vector3 boyut, Vector3 ayak, Transform g)
    {
        BolgeYap(ad, BolgeTuru.GuvenliBolge, merkez, boyut, g);
        Transform t = Bos(ad + "_Ayak", g, Vector3.zero, Quaternion.identity);
        t.position = ayak;
        VrTutamak v = TutamakYap(t.gameObject, Vector3.zero, new Vector3(0.18f, 0.66f, 0.18f));
        t.gameObject.AddComponent<Tutunma>().tutamak = v;
    }

    /// Masif meşe yemek masası: pahlı tabla, kuşak ve aşağı incelen ayaklar.
    static Vector3[] YemekMasasiYap(Vector3 k, Vector2 b, Transform g)
    {
        ArtciYapi y = new ArtciYapi("YemekMasasi", g, false);
        Material m = Yuzey("MasaMese", "Doku_Mese", 1.83f, new Color(0.95f, 0.90f, 0.84f), 0.7f, 0.75f);
        float hx = b.x * 0.5f, hz = b.y * 0.5f;
        y.Kutu(m, k + new Vector3(-hx, 0.715f, -hz), k + new Vector3(hx, 0.755f, hz), 0.008f);
        y.Kutu(m, k + new Vector3(-hx + 0.10f, 0.635f, -hz + 0.085f), k + new Vector3(hx - 0.10f, 0.716f, -hz + 0.107f), 0.002f);
        y.Kutu(m, k + new Vector3(-hx + 0.10f, 0.635f, hz - 0.107f), k + new Vector3(hx - 0.10f, 0.716f, hz - 0.085f), 0.002f);
        y.Kutu(m, k + new Vector3(-hx + 0.085f, 0.635f, -hz + 0.10f), k + new Vector3(-hx + 0.107f, 0.716f, hz - 0.10f), 0.002f);
        y.Kutu(m, k + new Vector3(hx - 0.107f, 0.635f, -hz + 0.10f), k + new Vector3(hx - 0.085f, 0.716f, hz - 0.10f), 0.002f);
        y.Carpisma(k + Vector3.up * 0.70f, new Vector3(b.x, 0.11f, b.y));
        Vector3[] a = new Vector3[4];
        for (int i = 0; i < 4; i++)
        {
            float sx = (i & 1) == 0 ? -1f : 1f, sz = (i & 2) == 0 ? -1f : 1f;
            Vector3 u = k + new Vector3(sx * (hx - 0.09f), 0f, sz * (hz - 0.09f));
            Vector3[,] p = new Vector3[3, 8];
            float[] yy = { 0f, 0.62f, 0.716f }, w = { 0.024f, 0.037f, 0.037f };
            for (int r = 0; r < 3; r++)
                for (int c = 0; c < 4; c++)
                {
                    float q = w[r], h = 0.007f;
                    Vector2[] ks = { new Vector2(1, 1), new Vector2(-1, 1), new Vector2(-1, -1), new Vector2(1, -1) };
                    Vector2 t = (c & 1) == 0 ? new Vector2(0f, -h * ks[c].y) : new Vector2(-h * ks[c].x, 0f), t2 = (c & 1) == 0 ? new Vector2(-h * ks[c].x, 0f) : new Vector2(0f, -h * ks[c].y);
                    p[r, c * 2] = u + new Vector3(ks[c].x * q + t.x, yy[r], ks[c].y * q + t.y);
                    p[r, c * 2 + 1] = u + new Vector3(ks[c].x * q + t2.x, yy[r], ks[c].y * q + t2.y);
                }
            y.Izgara(m, p, true, Vector2.one);
            y.Carpisma(u + Vector3.up * 0.33f, new Vector3(0.075f, 0.66f, 0.075f));
            a[i] = u + Vector3.up * 0.34f;
        }
        y.Bitir();
        return a;
    }

    static void HaliYap(string ad, Vector3 merkez, Vector2 boyut, Color c, Transform g)
    {
        ArtciYapi y = new ArtciYapi(ad, g, false);
        Material m = Yuzey("Hali_" + ad, "Doku_YunHali", 0.27f, c, 1f, 0.2f), k = Yuzey("HaliKenar_" + ad, "Doku_YunHali", 0.27f, new Color(c.r * 0.6f, c.g * 0.6f, c.b * 0.6f), 1f, 0.2f);
        Vector3 b = new Vector3(boyut.x, 0.012f, boyut.y);
        y.KutuM(k, merkez + Vector3.up * 0.006f, b, 0.005f);
        y.KutuM(m, merkez + Vector3.up * 0.0075f, b - new Vector3(0.16f, 0f, 0.16f), 0.002f);
        y.Bitir();
    }

    /// Panel radyatör. x: duvar X boyunca mı, n: duvar yüzü, yon: odanın yönü.
    static void RadyatorYap(string ad, bool x, float a0, float a1, float n, int yon, Transform g)
    {
        ArtciYapi y = new ArtciYapi(ad, g, false);
        Material m = Duz("Radyator", new Color(0.95f, 0.95f, 0.94f), 0.62f), kr = Duz("Krom", new Color(0.82f, 0.83f, 0.85f), 0.92f, 1f);
        Cita(y, m, x, a0, a1, EY + 0.16f, EY + 0.74f, n + yon * 0.04f, n + yon * 0.10f, 0.008f);
        int k = Mathf.RoundToInt((a1 - a0) / 0.05f);
        for (int i = 1; i < k; i++)
        {
            float a = Mathf.Lerp(a0, a1, i / (float)k);
            Cita(y, m, x, a - 0.014f, a + 0.014f, EY + 0.20f, EY + 0.70f, n + yon * 0.098f, n + yon * 0.106f, 0.004f);
        }
        y.Boru(m, 0.009f, 8, Pn(x, a1 + 0.05f, EY + 0.01f, n + yon * 0.07f), Pn(x, a1 + 0.05f, EY + 0.24f, n + yon * 0.07f), Pn(x, a1 - 0.01f, EY + 0.24f, n + yon * 0.07f));
        y.Boru(kr, 0.02f, 12, Pn(x, a1 + 0.05f, EY + 0.24f, n + yon * 0.07f), Pn(x, a1 + 0.05f, EY + 0.30f, n + yon * 0.07f));
        y.Bitir();
    }

    /// Priz / anahtar.
    static void PrizYap(ArtciYapi y, bool x, float a, float yk, float n, int yon, bool anahtar)
    {
        Material m = Duz("PrizBeyazi", new Color(0.95f, 0.95f, 0.94f), 0.6f), k = Duz("VidaYuvasi", new Color(0.05f, 0.05f, 0.05f), 0.2f);
        Cita(y, m, x, a - 0.04f, a + 0.04f, EY + yk - 0.04f, EY + yk + 0.04f, n, n + yon * 0.009f, 0.003f);
        if (anahtar) Cita(y, m, x, a - 0.026f, a + 0.026f, EY + yk - 0.026f, EY + yk + 0.026f, n + yon * 0.008f, n + yon * 0.013f, 0.002f);
        else
        {
            y.Torna(m, Vector3.zero, 3, 1f, new Vector2(0f, 0f), new Vector2(0f, 0f));
            foreach (float d in new[] { -0.0095f, 0.0095f })
                Cita(y, k, x, a + d - 0.0025f, a + d + 0.0025f, EY + yk - 0.0025f, EY + yk + 0.0025f, n + yon * 0.0085f, n + yon * 0.0096f, 0f);
        }
    }

    static void PerdeTakimi(string ad, bool x, float a0, float a1, float n, int yon, Color renk, int tohum, Transform g, bool sag = true)
    {
        ArtciYapi y = new ArtciYapi(ad + "_Korniş", g, false);
        Material ks = Duz("Korniş", new Color(0.30f, 0.29f, 0.28f), 0.5f, 0.6f);
        y.Boru(ks, 0.011f, 10, Pn(x, a0 - 0.32f, EY + 2.50f, n + yon * 0.11f), Pn(x, a1 + (sag ? 0.32f : 0.04f), EY + 2.50f, n + yon * 0.11f));
        foreach (float a in new[] { a0 - 0.25f, a1 + (sag ? 0.25f : -0.02f) }) y.Boru(ks, 0.007f, 8, Pn(x, a, EY + 2.50f, n), Pn(x, a, EY + 2.50f, n + yon * 0.11f));
        y.Bitir();
        Material tul = Yuzey("Tul", "Doku_Keten", 0.27f, new Color(1f, 1f, 0.99f, 0.34f), 0.4f, 0.1f);
        SeffafYap(tul, 0.34f);
        tul.SetFloat("_Cull", 0f);
        Material kumas = Yuzey("Perde_" + ad, "Doku_Keten", 0.27f, renk, 0.8f, 0.15f);
        kumas.SetFloat("_Cull", 0f);
        kumas.doubleSidedGI = true;
        PerdeYap(ad + "_Tul", tul, x, a0 - 0.05f, a1 + (sag ? 0.05f : 0f), EY + 2.49f, EY + 0.04f, n + yon * 0.085f, 0.018f, 0.11f, tohum, g, yon);
        PerdeYap(ad + "_Sol", kumas, x, a0 - 0.30f, a0 + 0.06f, EY + 2.49f, EY + 0.03f, n + yon * 0.135f, 0.035f, 0.10f, tohum + 3, g, yon);
        if (sag) PerdeYap(ad + "_Sag", kumas, x, a1 - 0.06f, a1 + 0.30f, EY + 2.49f, EY + 0.03f, n + yon * 0.135f, 0.035f, 0.10f, tohum + 7, g, yon);
    }

    static Light OdaLambasi(string ad, float x, float z, float guc, float menzil, EvEsyasi e, Transform g, bool gorsel = true)
    {
        // Aşağı bakan geniş koni: nokta ışık tavanda bembeyaz bir leke yapıyordu.
        Light l = IcIsik(ad, V(x, 2.60f, z), g, new Color(1f, 0.90f, 0.77f), menzil + 0.5f, guc * 1.15f, true);
        l.type = LightType.Spot;
        l.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        l.spotAngle = 168f;
        l.innerSpotAngle = 70f;
        l.lightmapBakeType = LightmapBakeType.Mixed;
        l.shadows = LightShadows.Soft;
        l.shadowStrength = 0.9f;
        e.odaLambalari[ad] = new KeyValuePair<Light, Renderer>(l, gorsel ? LambaYap(ad + "_Armatur", V(x, 2.7f, z), g) : null);
        return l;
    }

    // =================================================================
    //  Mutfak
    // =================================================================
    static void Kapak(ArtciYapi y, Material m, float x0, float x1, float y0, float y1, float z, bool kulpUstte)
    {
        Material kr = Duz("Krom", new Color(0.82f, 0.83f, 0.85f), 0.92f, 1f);
        y.Kutu(m, V(x0 + 0.002f, y0 + 0.002f, z), V(x1 - 0.002f, y1 - 0.002f, z + 0.019f), 0.002f);
        float ky = kulpUstte ? y1 - 0.045f : y0 + 0.045f, kx = (x0 + x1) * 0.5f, h = Mathf.Min(0.09f, (x1 - x0) * 0.3f);
        y.Boru(kr, 0.005f, 8, V(kx - h, ky, z + 0.018f), V(kx - h, ky, z + 0.040f));
        y.Boru(kr, 0.005f, 8, V(kx + h, ky, z + 0.018f), V(kx + h, ky, z + 0.040f));
        y.Boru(kr, 0.0055f, 10, V(kx - h - 0.02f, ky, z + 0.040f), V(kx + h + 0.02f, ky, z + 0.040f));
    }

    static void MutfakDose(EvEsyasi e, Transform g)
    {
        const float X0 = -0.93f, X1 = 2.93f, ZA = -5f, ZO = -4.42f;          // ön yüz z
        const float FX = 2.15f;                                              // fırın/ocak ekseni
        Material beyaz = Duz("MutfakLake", new Color(0.93f, 0.93f, 0.91f), 0.62f), mese = Yuzey("MutfakMese", "Doku_Mese", 1.83f, Color.white, 0.7f, 0.7f);
        Material tez = Yuzey("TezgahGranit", "Doku_Granit", 1.4f, new Color(0.30f, 0.30f, 0.31f), 0.2f, 1f), govde = Duz("MutfakGovde", new Color(0.82f, 0.81f, 0.79f), 0.35f);
        Material siyah = Duz("SiyahCam", new Color(0.018f, 0.018f, 0.020f), 0.95f), inox = Duz("Inox", new Color(0.66f, 0.67f, 0.68f), 0.70f, 1f), kr = Duz("Krom", new Color(0.82f, 0.83f, 0.85f), 0.92f, 1f);
        Material dokum = Duz("DokumDemir", new Color(0.035f, 0.035f, 0.035f), 0.28f, 0.3f), baza = Duz("Baza", new Color(0.12f, 0.12f, 0.12f), 0.4f);

        ArtciYapi y = new ArtciYapi("MutfakTezgahi", g, false);
        // Alt dolaplar
        y.Kutu(baza, V(X0, 0f, ZA), V(X1, 0.10f, ZO - 0.05f));
        // İçi boş gövde: yan, taban, arka ve raf levhaları
        const float LV = 0.009f;
        float[] bolme = { X0 + LV, -0.40f, 0.05f, 0.50f, 1.10f, 1.85f, 2.45f, X1 - LV };
        foreach (float bx in bolme)
        {
            y.Kutu(govde, V(bx - LV, 0.10f, ZA), V(bx + LV, 0.86f, ZO), 0.001f);
            y.Carpisma(V(bx, 0.48f, (ZA + ZO) * 0.5f), new Vector3(LV * 2f, 0.76f, ZO - ZA));
        }
        y.Kutu(govde, V(X0, 0.10f, ZA), V(X1, 0.118f, ZO), 0.001f);
        y.Kutu(govde, V(X0, 0.10f, ZA), V(X1, 0.86f, ZA + 0.008f));
        y.Kutu(govde, V(0.509f, 0.47f, ZA), V(1.091f, 0.486f, ZO - 0.03f), 0.001f);
        y.Carpisma(V(0.80f, 0.478f, (ZA + ZO) * 0.5f), new Vector3(0.58f, 0.016f, ZO - ZA - 0.04f));
        y.Carpisma(V((X0 + X1) * 0.5f, 0.06f, (ZA + ZO) * 0.5f), new Vector3(X1 - X0, 0.12f, ZO - ZA));
        y.Kutu(siyah, V(1.86f, 0.12f, ZA + 0.02f), V(2.44f, 0.85f, ZO - 0.001f));          // fırın gövdesi
        y.Carpisma(V(2.15f, 0.48f, (ZA + ZO) * 0.5f + 0.012f), new Vector3(0.60f, 0.76f, ZO - ZA + 0.024f));
        y.Carpisma(V(2.69f, 0.48f, ZO + 0.010f), new Vector3(0.48f, 0.76f, 0.02f));
        float[] ek = { X0, -0.40f, 0.05f, 0.50f, 1.10f };
        for (int i = 0; i < 4; i++)
        {
            if (i == 0)
                for (int c = 0; c < 3; c++) KapakYap(e, g, beyaz, ek[0], ek[1], 0.10f + c * 0.2533f, 0.10f + (c + 1) * 0.2533f, ZO, true, 0);
            else KapakYap(e, g, beyaz, ek[i], ek[i + 1], 0.10f, 0.86f, ZO, true, i == 1 ? -1 : 1);
        }
        KapakYap(e, g, beyaz, 1.10f, 1.85f, 0.10f, 0.48f, ZO, true, 0);
        KapakYap(e, g, beyaz, 1.10f, 1.85f, 0.48f, 0.86f, ZO, true, 0);
        Kapak(y, beyaz, 2.45f, X1, 0.10f, 0.86f, ZO, true);
        // Fırın
        y.Kutu(inox, V(1.852f, 0.745f, ZO), V(2.448f, 0.858f, ZO + 0.022f), 0.003f);
        y.Kutu(siyah, V(1.852f, 0.20f, ZO), V(2.448f, 0.742f, ZO + 0.024f), 0.003f);
        y.Kutu(beyaz, V(1.852f, 0.102f, ZO), V(2.448f, 0.198f, ZO + 0.019f), 0.002f);
        y.Boru(inox, 0.009f, 10, V(1.92f, 0.70f, ZO + 0.022f), V(1.92f, 0.70f, ZO + 0.062f));
        y.Boru(inox, 0.009f, 10, V(2.38f, 0.70f, ZO + 0.022f), V(2.38f, 0.70f, ZO + 0.062f));
        y.Boru(inox, 0.010f, 12, V(1.89f, 0.70f, ZO + 0.062f), V(2.41f, 0.70f, ZO + 0.062f));
        foreach (float kx in new[] { 1.93f, 2.02f, 2.11f }) y.Boru(dokum, 0.017f, 16, V(kx, 0.80f, ZO + 0.020f), V(kx, 0.80f, ZO + 0.044f));
        // Tezgâh: evye boşluğunun çevresi
        const float EX0 = 0.02f, EX1 = 0.58f, EZ0 = -4.90f, EZ1 = -4.50f;
        y.Kutu(tez, V(X0, 0.86f, ZA), V(EX0, 0.90f, ZO + 0.03f), 0.004f);
        y.Kutu(tez, V(EX1, 0.86f, ZA), V(X1, 0.90f, ZO + 0.03f), 0.004f);
        y.Kutu(tez, V(EX0, 0.86f, ZA), V(EX1, 0.90f, EZ0));
        y.Kutu(tez, V(EX0, 0.86f, EZ1), V(EX1, 0.90f, ZO + 0.03f), 0.004f);
        // Evye
        const float D = 0.71f;
        y.Dortgen(inox, V(EX0, D, EZ0), V(EX0, D, EZ1), V(EX1, D, EZ1), V(EX1, D, EZ0), Vector3.up);
        y.Dortgen(inox, V(EX0, D, EZ0), V(EX1, D, EZ0), V(EX1, 0.90f, EZ0), V(EX0, 0.90f, EZ0), Vector3.forward);
        y.Dortgen(inox, V(EX0, D, EZ1), V(EX1, D, EZ1), V(EX1, 0.90f, EZ1), V(EX0, 0.90f, EZ1), Vector3.back);
        y.Dortgen(inox, V(EX0, D, EZ0), V(EX0, D, EZ1), V(EX0, 0.90f, EZ1), V(EX0, 0.90f, EZ0), Vector3.right);
        y.Dortgen(inox, V(EX1, D, EZ0), V(EX1, D, EZ1), V(EX1, 0.90f, EZ1), V(EX1, 0.90f, EZ0), Vector3.left);
        // Evyenin alttan görünen dışı (dolap açılınca)
        y.Dortgen(inox, V(EX0 - 0.003f, D - 0.003f, EZ0), V(EX0 - 0.003f, D - 0.003f, EZ1), V(EX1 + 0.003f, D - 0.003f, EZ1), V(EX1 + 0.003f, D - 0.003f, EZ0), Vector3.down);
        y.Dortgen(inox, V(EX0, D - 0.003f, EZ1 + 0.003f), V(EX1, D - 0.003f, EZ1 + 0.003f), V(EX1, 0.86f, EZ1 + 0.003f), V(EX0, 0.86f, EZ1 + 0.003f), Vector3.forward);
        y.Dortgen(inox, V(EX0 - 0.003f, D - 0.003f, EZ0), V(EX0 - 0.003f, D - 0.003f, EZ1), V(EX0 - 0.003f, 0.86f, EZ1), V(EX0 - 0.003f, 0.86f, EZ0), Vector3.left);
        y.Boru(Duz("PlastikGider", new Color(0.80f, 0.80f, 0.78f), 0.4f), 0.02f, 12, ArtciYapi.Yuvarla(0.04f, V(0.30f, D, -4.70f), V(0.30f, 0.45f, -4.70f), V(0.30f, 0.45f, -4.98f)));
        y.Torna(dokum, V(0.30f, D + 0.001f, -4.70f), 20, 1f, new Vector2(0.038f, 0.002f), new Vector2(0f, 0.001f));
        foreach (float q in new[] { -1f, 1f }) y.Kutu(inox, V(q < 0 ? EX0 - 0.018f : EX1 - 0.002f, 0.898f, EZ0 - 0.018f), V(q < 0 ? EX0 + 0.002f : EX1 + 0.018f, 0.903f, EZ1 + 0.018f), 0.002f);
        y.Kutu(inox, V(EX0, 0.898f, EZ0 - 0.018f), V(EX1, 0.903f, EZ0 + 0.002f), 0.002f);
        y.Kutu(inox, V(EX0, 0.898f, EZ1 - 0.002f), V(EX1, 0.903f, EZ1 + 0.018f), 0.002f);
        y.Torna(kr, V(0.30f, 0.90f, -4.95f), 20, 1f, new Vector2(0.026f, 0f), new Vector2(0.026f, 0.012f), new Vector2(0.018f, 0.018f), new Vector2(0.018f, 0.10f), new Vector2(0f, 0.105f));
        y.Boru(kr, 0.011f, 12, ArtciYapi.Yuvarla(0.09f, V(0.30f, 1.0f, -4.95f), V(0.30f, 1.24f, -4.95f), V(0.30f, 1.24f, -4.74f), V(0.30f, 1.12f, -4.74f)));
        y.Boru(kr, 0.006f, 8, V(0.318f, 0.975f, -4.95f), V(0.375f, 1.0f, -4.94f));
        // Ocak: siyah cam, dört göz, döküm ızgara
        y.Kutu(siyah, V(FX - 0.29f, 0.899f, -4.95f), V(FX + 0.29f, 0.908f, -4.45f), 0.003f);
        Vector3[] goz = { V(FX - 0.14f, 0.908f, -4.57f), V(FX + 0.14f, 0.908f, -4.57f), V(FX - 0.14f, 0.908f, -4.82f), V(FX + 0.14f, 0.908f, -4.82f) };
        for (int i = 0; i < 4; i++)
        {
            float r = i == 1 ? 0.044f : 0.034f;
            y.Torna(inox, goz[i], 24, 1f, new Vector2(r + 0.012f, 0f), new Vector2(r + 0.010f, 0.006f), new Vector2(r, 0.008f), new Vector2(r, 0.014f));
            y.Torna(dokum, goz[i], 24, 1f, new Vector2(r, 0.013f), new Vector2(r, 0.018f), new Vector2(r - 0.005f, 0.021f), new Vector2(0f, 0.021f));
            for (int k = 0; k < 4; k++)
            {
                Vector3 d = Quaternion.Euler(0f, 45f + k * 90f, 0f) * Vector3.forward;
                y.Boru(dokum, 0.0045f, 6, goz[i] + d * 0.112f, goz[i] + d * 0.108f + Vector3.up * 0.028f, goz[i] + d * 0.030f + Vector3.up * 0.028f);
            }
        }
        // Üst dolaplar ve davlumbaz
        float uy0 = 1.46f, uy1 = 2.22f, uz = -4.67f;
        foreach (Vector2 u in new[] { new Vector2(1.10f, 1.84f), new Vector2(2.46f, X1), new Vector2(X0, -0.50f) })
        {
            float um = (u.x + u.y) * 0.5f, ud = (ZA + uz) * 0.5f, ug = u.y - u.x, uh = uz - ZA;
            foreach (float q in new[] { u.x + LV, u.y - LV })
            {
                y.Kutu(govde, V(q - LV, uy0, ZA), V(q + LV, uy1, uz), 0.001f);
                y.Carpisma(V(q, (uy0 + uy1) * 0.5f, ud), new Vector3(LV * 2f, uy1 - uy0, uh));
            }
            foreach (float q in new[] { uy0 + LV, 1.84f, uy1 - LV })
            {
                y.Kutu(govde, V(u.x + 0.002f, q - LV, ZA), V(u.y - 0.002f, q + LV, q == 1.84f ? uz - 0.02f : uz), 0.001f);
                y.Carpisma(V(um, q, ud), new Vector3(ug, LV * 2f, uh));
            }
            y.Kutu(govde, V(u.x, uy0, ZA), V(u.y, uy1, ZA + 0.008f));
        }
        KapakYap(e, g, mese, 1.10f, 1.47f, uy0, uy1, uz, false, -1);
        KapakYap(e, g, mese, 1.47f, 1.84f, uy0, uy1, uz, false, 1);
        KapakYap(e, g, mese, 2.46f, X1, uy0, uy1, uz, false, 1);
        KapakYap(e, g, mese, X0, -0.50f, uy0, uy1, uz, false, -1);
        // Dolapların içi: sarsıntıda kapaklar açılır, bunlar dökülür.
        for (int i = 0; i < 4; i++) Tabak(V(1.30f, uy0 + 0.0195f + i * 0.0215f, -4.84f), g);
        foreach (float q in new[] { 1.55f, 1.65f, 1.75f }) { Bardak(V(q, uy0 + 0.0195f, -4.78f), g); Bardak(V(q, uy0 + 0.0195f, -4.89f), g); }
        for (int i = 0; i < 2; i++) Kase(V(1.25f + i * 0.17f, 1.8505f, -4.84f), g);
        foreach (float q in new[] { 2.58f, 2.69f, 2.80f }) Bardak(V(q, uy0 + 0.0195f, -4.82f), g);
        for (int i = 0; i < 3; i++) Tabak(V(-0.72f, uy0 + 0.0195f + i * 0.0215f, -4.84f), g);
        Kase(V(-0.72f, 1.8505f, -4.84f), g);
        Esya("Model_Tencere", V(0.80f, 0.489f, -4.74f), 15f, 2.2f, g);
        Vector3[,] dv = new Vector3[2, 4];
        float[] kz = { -0.29f, 0.29f };
        dv[0, 0] = V(FX - 0.29f, 1.62f, ZA); dv[0, 1] = V(FX - 0.29f, 1.62f, -4.52f); dv[0, 2] = V(FX + 0.29f, 1.62f, -4.52f); dv[0, 3] = V(FX + 0.29f, 1.62f, ZA);
        dv[1, 0] = V(FX - 0.13f, 1.86f, ZA); dv[1, 1] = V(FX - 0.13f, 1.86f, -4.74f); dv[1, 2] = V(FX + 0.13f, 1.86f, -4.74f); dv[1, 3] = V(FX + 0.13f, 1.86f, ZA);
        y.Dortgen(inox, dv[0, 1], dv[0, 2], dv[1, 2], dv[1, 1], new Vector3(0f, 0.68f, 0.73f));
        y.Dortgen(inox, dv[0, 0], dv[0, 1], dv[1, 1], dv[1, 0], new Vector3(-0.83f, 0.55f, 0f));
        y.Dortgen(inox, dv[0, 3], dv[0, 2], dv[1, 2], dv[1, 3], new Vector3(0.83f, 0.55f, 0f));
        y.Kutu(inox, V(FX - 0.29f, 1.56f, ZA), V(FX + 0.29f, 1.62f, -4.52f), 0.003f);
        y.Kutu(dokum, V(FX - 0.25f, 1.555f, -4.94f), V(FX + 0.25f, 1.561f, -4.56f));
        y.Kutu(inox, V(FX - 0.13f, 1.86f, ZA), V(FX + 0.13f, 2.70f, -4.74f), 0.002f);

        y.Carpisma(V((X0 + X1) * 0.5f, 0.88f, (ZA + ZO + 0.03f) * 0.5f), new Vector3(X1 - X0, 0.04f, ZO + 0.03f - ZA));
        y.Carpisma(V(FX, 1.70f, -4.76f), new Vector3(0.58f, 0.28f, 0.48f));
        y.Bitir();

        // Doğal gaz borusu ve vana: doğu duvarı
        Material gs = GazSarisi();
        ArtciYapi b = new ArtciYapi("GazBorusu", g, false);
        const float GX = 2.885f, GZ = -2.45f;
        b.Boru(gs, 0.011f, 10, V(GX, 2.69f, GZ), V(GX, 1.345f, GZ));
        b.Boru(gs, 0.011f, 10, ArtciYapi.Yuvarla(0.04f, V(GX, 1.255f, GZ), V(GX, 0.30f, GZ), V(GX, 0.30f, ZO + 0.02f), V(GX, 0.30f, ZO - 0.1f)));
        foreach (Vector3 p in new[] { V(GX, 2.2f, GZ), V(GX, 1.6f, GZ), V(GX, 0.8f, GZ) }) b.KutuM(Celik(), p + Vector3.right * 0.018f, new Vector3(0.05f, 0.022f, 0.034f), 0.002f);
        foreach (float z in new[] { -2.9f, -3.5f, -4.1f }) b.KutuM(Celik(), V(GX + 0.018f, 0.30f, z), new Vector3(0.05f, 0.034f, 0.022f), 0.002f);
        b.Bitir();
        e.vana = GazVanasiKur(V(GX, 1.30f, GZ), -90f, g);

        // Ocak düğmesi
        Transform dk = Bos("OcakDugmesi", g, V(2.30f, 0.80f, ZO + 0.022f), Quaternion.identity);
        Transform dm = Bos("Dugme", dk, Vector3.zero, Quaternion.Euler(0f, 0f, 90f));
        ArtciYapi du = new ArtciYapi("DugmeAgi", dm, false);
        du.Boru(dokum, 0.019f, 20, Vector3.zero, new Vector3(0f, 0f, 0.016f));
        du.Kutu(dokum, new Vector3(-0.005f, -0.019f, 0.010f), new Vector3(0.005f, 0.019f, 0.030f), 0.002f);
        du.Kutu(Duz("BeyazIsaret", Color.white, 0.3f), new Vector3(-0.001f, 0.008f, 0.0295f), new Vector3(0.001f, 0.018f, 0.0305f));
        du.Bitir(true);
        e.ocak = KolYap(dm, dk, Vector3.forward, -90f, "Ocağı kapat", "Ocağı aç", new Vector3(0f, 0f, 0.015f), new Vector3(0.06f, 0.06f, 0.05f), new Vector3(0f, 0f, 0.01f), new Vector3(0.10f, 0.10f, 0.05f));

        // Mavi alev halkası
        Material alev = Saydam("OcakAlevi", new Color(0.10f, 0.30f, 1f, 0.55f), 0f, true);
        Parlat(alev, new Color(0.10f, 0.38f, 1.6f));
        ArtciYapi al = new ArtciYapi("OcakAlevi", g, false);
        Vector3 gm = goz[1] + Vector3.up * 0.012f;
        for (int i = 0; i < 22; i++)
        {
            Vector3 d = Quaternion.Euler(0f, i * 360f / 22f, 0f) * Vector3.forward, s = Vector3.Cross(Vector3.up, d) * 0.0045f;
            Vector3 p0 = gm + d * 0.045f, p1 = gm + d * (0.060f + (i % 3) * 0.002f) + Vector3.up * 0.016f;
            al.Dortgen(alev, p0 - s, p0 + s, p1 + s * 0.2f, p1 - s * 0.2f, d);
        }
        e.ocakAlevi = al.Bitir(true, false);

        // Tava, çaydanlık, mutfak eşyaları
        GameObject tava = SabitEsya("Model_Tava", V(FX + 0.14f, 0.937f, -4.57f), 35f, g, false);
        Bounds tb = AgSiniri(tava);
        Vector3 kap = new Vector3(tb.max.x - tb.size.z * 0.5f, 0f, tb.center.z);
        tava.transform.position += goz[1] - tava.transform.TransformPoint(kap) + Vector3.up * 0.029f;
        tava.isStatic = false;
        ParticleSystem bu = BulutSistemi("YagBuhari", g, V(FX + 0.14f, 0.98f, -4.57f), BulutMat("Buhar", new Color(0.82f, 0.83f, 0.85f, 1f)), 1.4f, 2.4f, 0.15f, 0.35f, 0.05f, 0.09f, 4f, 9f, 0.13f, 40);
        bu.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
        var bs = bu.shape; bs.shapeType = ParticleSystemShapeType.Cone; bs.angle = 8f; bs.radius = 0.06f;
        e.buhar = bu;
        Esya("Model_KesmeTahtasi", V(1.42f, 0.902f, -4.68f), 8f, 0.8f, g);
        AgiParcala(EkModel("CayTakimi", "Model_CayTakimi", V(-0.45f, 0.902f, -4.72f), 0f, g), "CayTakimi", 0.4f, g);
        Esya("Model_Sukulent", V(0.88f, 0.902f, -4.84f), 20f, 0.5f, g);
        Esya("Model_Temizlik_1", V(0.68f, 0.902f, -4.90f), 10f, 0.5f, g);
        BuzdolabiArkasi(DevrilenEsya("Model_Buzdolabi", V(-0.52f, 0f, -3.47f), 90f, 55f, g));

        // Küçük yemek masası
        ArtciYapi mt = new ArtciYapi("MutfakMasasi", g, false);
        Material ah = Yuzey("MasaMese", "Doku_Mese", 1.83f, new Color(0.95f, 0.90f, 0.84f), 0.7f, 0.75f);
        Vector3 mm = V(0.15f, 0f, -1.95f);
        mt.Kutu(ah, mm + new Vector3(-0.40f, 0.725f, -0.40f), mm + new Vector3(0.40f, 0.755f, 0.40f), 0.006f);
        foreach (Vector2 q in new[] { new Vector2(-1, -1), new Vector2(1, -1), new Vector2(-1, 1), new Vector2(1, 1) })
        {
            mt.Kutu(beyaz, mm + new Vector3(q.x * 0.35f - 0.025f, 0f, q.y * 0.35f - 0.025f), mm + new Vector3(q.x * 0.35f + 0.025f, 0.726f, q.y * 0.35f + 0.025f), 0.004f);
            mt.Carpisma(mm + new Vector3(q.x * 0.35f, 0.36f, q.y * 0.35f), new Vector3(0.05f, 0.72f, 0.05f));
        }
        mt.Carpisma(mm + new Vector3(0f, 0.735f, 0f), new Vector3(0.8f, 0.04f, 0.8f));
        mt.Bitir();
        Esya("Model_Sandalye", mm + new Vector3(0f, 0.005f, -0.62f), 0f, 5f, g);
        Esya("Model_Sandalye", mm + new Vector3(-0.66f, 0.005f, 0.05f), 90f, 5f, g);
        Esya("Model_Sepet", mm + new Vector3(0.15f, 0.758f, 0.12f), 25f, 0.8f, g);

        // Yangın: tavadaki yağ, tezgâh, dolaplar, davlumbaz, mutfak bezi ve priz
        AtesAlani a = GercekYanginKur("MutfakYangini", g, V(X0, 0f, ZA), V(X1, 2.7f, -1f),
            new Yakit(goz[1] + Vector3.up * 0.045f, YakitTuru.Yag, 0.55f),
            new Yakit(V(1.62f, 0.91f, -4.66f), YakitTuru.Ahsap, 0.50f),
            new Yakit(V(2.70f, 0.91f, -4.66f), YakitTuru.Ahsap, 0.45f),
            new Yakit(V(2.18f, 1.50f, -4.70f), YakitTuru.Ahsap, 0.40f),
            new Yakit(V(1.66f, 1.40f, -4.62f), YakitTuru.Ahsap, 0.50f),
            new Yakit(V(2.70f, 1.40f, -4.62f), YakitTuru.Ahsap, 0.50f),
            new Yakit(V(1.20f, 0.91f, -4.70f), YakitTuru.Ahsap, 0.40f));
        e.yangin = a;
    }

    /// Hazır modelin arkası ve altı açık: devrilince içi görünmesin diye sac arka, ızgara, kompresör ve taban eklenir.
    static void BuzdolabiArkasi(GameObject o)
    {
        Material sac = Duz("BuzdolabiSac", new Color(0.50f, 0.51f, 0.53f), 0.45f, 0.4f), siyah = Duz("BuzdolabiSiyah", new Color(0.045f, 0.045f, 0.05f), 0.35f), bakir = Duz("Bakir", new Color(0.62f, 0.33f, 0.20f), 0.6f, 0.9f);
        Material etiket = Duz("BeyazEsya", new Color(0.95f, 0.95f, 0.95f), 0.72f);
        const float X = 0.440f, UST = 1.775f, OYUK = 0.30f, Z = -0.372f;
        ArtciYapi y = new ArtciYapi("ArkaYuz", o.transform, false);
        y.Kutu(sac, new Vector3(-X, OYUK, Z), new Vector3(X, UST, Z + 0.012f), 0.002f);
        // Kompresör boşluğu
        y.Kutu(siyah, new Vector3(-X, 0.03f, -0.16f), new Vector3(X, OYUK, -0.15f));
        y.Kutu(siyah, new Vector3(-X, OYUK - 0.01f, Z), new Vector3(X, OYUK, -0.15f));
        y.Torna(siyah, new Vector3(-0.20f, 0.045f, -0.265f), 24, 1f, new Vector2(0.085f, 0f), new Vector2(0.092f, 0.03f), new Vector2(0.092f, 0.11f), new Vector2(0.07f, 0.16f), new Vector2(0.03f, 0.18f), new Vector2(0f, 0.182f));
        y.Boru(bakir, 0.004f, 8, ArtciYapi.Yuvarla(0.03f, new Vector3(-0.13f, 0.13f, -0.265f), new Vector3(0.05f, 0.13f, -0.265f), new Vector3(0.05f, 0.24f, -0.30f), new Vector3(0.30f, 0.24f, -0.30f), new Vector3(0.30f, OYUK + 0.10f, Z - 0.006f)));
        // Isı ızgarası
        for (int i = 0; i < 15; i++) y.Boru(siyah, 0.0032f, 6, new Vector3(-0.36f, 0.42f + i * 0.085f, Z - 0.006f), new Vector3(0.36f, 0.42f + i * 0.085f, Z - 0.006f));
        for (int i = 0; i < 25; i++) y.Boru(siyah, 0.0015f, 4, new Vector3(-0.36f + i * 0.03f, 0.40f, Z - 0.010f), new Vector3(-0.36f + i * 0.03f, 1.63f, Z - 0.010f));
        y.Kutu(etiket, new Vector3(0.18f, 1.66f, Z - 0.002f), new Vector3(0.36f, 1.745f, Z + 0.002f));
        // Taban ve ayaklar
        y.Kutu(siyah, new Vector3(-X, 0.022f, Z), new Vector3(X, 0.034f, 0.352f), 0.002f);
        foreach (float ax in new[] { -0.38f, 0.38f }) foreach (float az in new[] { -0.32f, 0.29f }) y.Boru(siyah, 0.020f, 12, new Vector3(ax, 0.001f, az), new Vector3(ax, 0.024f, az));
        y.Bitir(true);
    }

    /// Devrilebilen ama sabitleme noktası olmayan ağır eşya (buzdolabı gibi): sarsıntıda kayar.
    static GameObject DevrilenEsya(string model, Vector3 k, float yAci, float kutle, Transform g)
    {
        GameObject o = Esya(model, k, yAci, kutle, g);
        Rigidbody r = o.GetComponent<Rigidbody>();
        Bounds b = AgSiniri(o);
        r.centerOfMass = new Vector3(b.center.x, b.size.y * 0.30f, b.center.z);
        return o;
    }

    // =================================================================
    //  Banyo
    // =================================================================
    static void BanyoDose(EvEsyasi e, Transform g)
    {
        Material ser = Duz("Seramik", new Color(0.96f, 0.96f, 0.95f), 0.90f), kr = Duz("Krom", new Color(0.82f, 0.83f, 0.85f), 0.92f, 1f), mese = Yuzey("MutfakMese", "Doku_Mese", 1.83f, Color.white, 0.7f, 0.7f);
        Material cam = PencereCami(), gri = Duz("CamasirGri", new Color(0.25f, 0.26f, 0.28f), 0.7f), bey = Duz("BeyazEsya", new Color(0.95f, 0.95f, 0.95f), 0.72f);
        ArtciYapi y = new ArtciYapi("BanyoTakimi", g, false);
        // Klozet (doğu duvarı, -X'e bakar)
        Vector3 k = V(2.58f, 0f, 1.35f);
        y.Torna(ser, k, 36, 1.0f, new Vector2(0.115f, 0f), new Vector2(0.110f, 0.10f), new Vector2(0.125f, 0.22f), new Vector2(0.175f, 0.34f), new Vector2(0.190f, 0.385f), new Vector2(0.188f, 0.40f), new Vector2(0.150f, 0.402f), new Vector2(0.140f, 0.36f), new Vector2(0.08f, 0.26f), new Vector2(0f, 0.22f));
        y.Torna(bey, k + Vector3.up * 0.400f, 36, 1f, new Vector2(0.196f, 0f), new Vector2(0.198f, 0.012f), new Vector2(0.190f, 0.026f), new Vector2(0f, 0.030f));
        y.Kutu(ser, V(2.62f, 0f, 1.24f), V(2.90f, 0.40f, 1.46f), 0.02f);
        y.Kutu(ser, V(2.73f, 0.40f, 1.16f), V(2.895f, 0.80f, 1.54f), 0.018f);
        y.Torna(kr, V(2.81f, 0.80f, 1.35f), 20, 1f, new Vector2(0.022f, 0f), new Vector2(0.021f, 0.005f), new Vector2(0f, 0.006f));
        y.Carpisma(V(2.65f, 0.4f, 1.35f), new Vector3(0.5f, 0.8f, 0.38f));
        // Lavabo dolabı (batı duvarı)
        y.Kutu(mese, V(0.445f, 0.28f, 2.10f), V(0.90f, 0.80f, 2.90f), 0.004f);
        y.Kutu(ser, V(0.445f, 0.80f, 2.08f), V(0.92f, 0.83f, 2.92f), 0.006f);
        y.Kutu(gri, V(0.899f, 0.535f, 2.11f), V(0.902f, 0.541f, 2.89f));
        y.Torna(ser, V(0.69f, 0.83f, 2.50f), 36, 1.2f, new Vector2(0.10f, 0f), new Vector2(0.155f, 0.05f), new Vector2(0.180f, 0.125f), new Vector2(0.172f, 0.128f), new Vector2(0.145f, 0.055f), new Vector2(0.08f, 0.022f), new Vector2(0f, 0.018f));
        y.Boru(kr, 0.012f, 12, ArtciYapi.Yuvarla(0.04f, V(0.485f, 0.83f, 2.50f), V(0.485f, 1.08f, 2.50f), V(0.64f, 1.06f, 2.50f)));
        y.Boru(kr, 0.005f, 8, V(0.485f, 1.08f, 2.50f), V(0.50f, 1.13f, 2.50f));
        y.Carpisma(V(0.68f, 0.46f, 2.50f), new Vector3(0.48f, 0.92f, 0.84f));
        // Duş teknesi, cam, batarya
        y.Kutu(ser, V(2.02f, 0f, 2.36f), V(2.90f, 0.06f, 3.23f), 0.012f);
        y.Torna(kr, V(2.46f, 0.061f, 2.80f), 20, 1f, new Vector2(0.045f, 0.001f), new Vector2(0f, 0.002f));
        y.Kutu(cam, V(2.02f, 0.06f, 2.36f), V(2.028f, 1.98f, 2.86f));
        y.Kutu(cam, V(2.02f, 0.06f, 2.36f), V(2.90f, 1.98f, 2.368f));
        y.Boru(kr, 0.009f, 8, V(2.024f, 1.985f, 2.364f), V(2.90f, 1.985f, 2.364f));
        y.Boru(kr, 0.010f, 10, ArtciYapi.Yuvarla(0.06f, V(2.885f, 1.0f, 2.80f), V(2.885f, 2.12f, 2.80f), V(2.55f, 2.12f, 2.80f), V(2.55f, 2.06f, 2.80f)));
        y.Torna(kr, V(2.55f, 2.035f, 2.80f), 28, 1f, new Vector2(0f, 0f), new Vector2(0.10f, 0f), new Vector2(0.10f, 0.010f), new Vector2(0.015f, 0.026f));
        y.Boru(kr, 0.020f, 12, V(2.87f, 1.05f, 2.70f), V(2.87f, 1.05f, 2.90f));
        y.Carpisma(V(2.46f, 1.0f, 2.364f), new Vector3(0.88f, 2f, 0.03f));
        y.Carpisma(V(2.024f, 1.0f, 2.61f), new Vector3(0.03f, 2f, 0.5f));
        // Çamaşır makinesi (+X'e bakar)
        y.Kutu(bey, V(0.46f, 0.01f, 1.20f), V(1.02f, 0.85f, 1.80f), 0.010f);
        y.Kutu(gri, V(1.018f, 0.73f, 1.40f), V(1.024f, 0.81f, 1.78f), 0.002f);
        Vector3[] h = new Vector3[25];
        for (int i = 0; i < 25; i++) h[i] = V(1.03f, 0.40f + Mathf.Sin(i * Mathf.PI / 12f) * 0.17f, 1.50f + Mathf.Cos(i * Mathf.PI / 12f) * 0.17f);
        y.Boru(gri, 0.022f, 10, h);
        y.Boru(Duz("SiyahCam", new Color(0.018f, 0.018f, 0.020f), 0.95f), 0.16f, 28, V(1.015f, 0.40f, 1.50f), V(1.028f, 0.40f, 1.50f));
        y.Carpisma(V(0.74f, 0.43f, 1.50f), new Vector3(0.58f, 0.86f, 0.6f));
        // Havluluk
        y.Boru(kr, 0.008f, 8, V(1.15f, 1.30f, 3.17f), V(1.75f, 1.30f, 3.17f));
        foreach (float x in new[] { 1.17f, 1.73f }) y.Boru(kr, 0.008f, 8, V(x, 1.30f, 3.17f), V(x, 1.30f, 3.23f));
        y.Kutu(Yuzey("Havlu", "Doku_YunHali", 0.18f, new Color(0.42f, 0.60f, 0.66f), 1f, 0.1f), V(1.24f, 0.78f, 3.155f), V(1.62f, 1.315f, 3.185f), 0.009f);
        y.Bitir();
        DuvaraAs("Model_Ayna", V(0.44f, 1.55f, 2.50f), 90f, 5f, g);
        Esya("Model_Temizlik_2", V(0.62f, 0.855f, 1.36f), 60f, 0.6f, g);
        Esya("Model_Temizlik_3", V(0.64f, 0.855f, 1.62f), 110f, 0.6f, g);
        HaliYap("Paspas", V(1.35f, 0f, 2.45f), new Vector2(0.50f, 0.75f), new Color(0.55f, 0.66f, 0.70f), g);
    }

    // =================================================================
    //  Odalar
    // =================================================================
    static void SalonDose(EvEsyasi e, Transform g)
    {
        GameObject unite = SabitEsya("Model_TvUnitesi", V(-6.22f, 0f, -2.60f), 90f, g);
        float uy = AgSiniri(unite).max.y;
        Esya("Model_Televizyon", V(-6.22f, uy + 0.005f, -2.60f), 90f, 11f, g);
        Esya("Model_Vazo_1", V(-6.22f, uy + 0.005f, -1.68f), 0f, 1.2f, g);
        SabitEsya("Model_Koltuk", V(-2.92f, 0f, -2.60f), -90f, g);
        SabitEsya("Model_Berjer", V(-4.75f, 0f, -4.22f), 20f, g);
        HaliYap("Salon", V(-4.55f, 0f, -2.60f), new Vector2(2.3f, 3.0f), new Color(0.62f, 0.58f, 0.52f), g);
        GameObject sehpa = SabitEsya("Model_OrtaSehpa", V(-4.60f, 0.012f, -2.60f), 0f, g);
        float sy = AgSiniri(sehpa).max.y + 0.017f;
        Esya("Model_Vazo_2", V(-4.60f, sy, -2.30f), 30f, 1.0f, g);
        SabitEsya("Model_Saksi", V(-6.08f, 0f, -4.55f), 40f, g);

        e.kitaplik = DevrilirMobilya("Model_Kitaplik", "Kitaplık", V(-1.375f, 0f, -2.56f), -90f, 75f, 1.93f, 0.004f, g);

        Vector3[] ayak;
        Vector3 mk = V(-4.70f, 0f, 0.02f);
        ayak = YemekMasasiYap(mk, new Vector2(2.0f, 0.95f), g);
        MasaAltiGuvenli("MasaAlti_Salon", mk + Vector3.up * 0.40f, new Vector3(2.0f, 0.95f, 1.0f), ayak[1], g);
        Esya("Model_EvSandalyesi", V(-5.15f, 0.005f, -0.78f), 0f, 5f, g);
        Esya("Model_EvSandalyesi", V(-4.25f, 0.005f, -0.80f), 4f, 5f, g);
        Esya("Model_EvSandalyesi", V(-5.98f, 0.005f, 0.02f), 90f, 5f, g);
        Esya("Model_Sukulent", mk + new Vector3(0f, 0.758f, 0f), 0f, 0.6f, g);
        Avizele(e, g);

        DuvaraAs("Model_Cerceve_2", V(-5.25f, 1.62f, 0.60f), 180f, 1.4f, g);
        DuvaraAs("Model_Cerceve_3", V(-4.35f, 1.66f, 0.60f), 180f, 1.2f, g);
        DuvaraAs("Model_DuvarSaati", V(-3.45f, 1.85f, 0.60f), 180f, 0.9f, g);
        DuvaraAs("Model_Cerceve_1", V(-6.50f, 1.65f, -0.35f), 90f, 1.6f, g);
        RadyatorYap("Radyator_Salon", true, -5.35f, -3.95f, -5f, 1, g);
        PerdeTakimi("Perde_Salon", true, -5.6f, -3.6f, -5f, 1, new Color(0.63f, 0.60f, 0.54f), 11, g);
        PerdeTakimi("Perde_Balkon", true, -2.75f, -1.45f, -5f, 1, new Color(0.63f, 0.60f, 0.54f), 23, g);
        OdaLambasi("Lamba_Salon", -3.9f, -2.9f, 2.6f, 5.5f, e, g);
    }

    /// Yemek masasının üstünde asılı avize (sarsıntıda sallanır).
    static void Avizele(EvEsyasi e, Transform g)
    {
        GameObject a = EkModel("Avize", "Model_Avize", V(-4.70f, 2.15f, 0.02f), 0f, g);
        Bounds b = AgSiniri(a);
        a.transform.position = V(-4.70f, 2.70f - b.max.y, 0.02f);
        Rigidbody r = a.AddComponent<Rigidbody>();
        r.mass = 4f;
        r.angularDamping = 0.4f;
        HingeJoint h = a.AddComponent<HingeJoint>();
        h.anchor = new Vector3(b.center.x, b.max.y, b.center.z);
        h.axis = Vector3.right;
        sarsilacaklar.Add(r);
        Light l = IcIsik("Lamba_Yemek", V(-4.70f, 1.98f, 0.02f), g, new Color(1f, 0.87f, 0.70f), 4f, 1.0f, true);
        l.lightmapBakeType = LightmapBakeType.Mixed;
        e.odaLambalari["Lamba_Yemek"] = new KeyValuePair<Light, Renderer>(l, a.GetComponentInChildren<Renderer>());
    }

    /// Seramik gövdeli, kumaş şapkalı başucu lambası.
    static void BasucuLambasi(Vector3 k, Transform g)
    {
        GameObject o = KokNesne("BasucuLambasi", k, 0f, g);
        ArtciYapi y = new ArtciYapi("Lamba", o.transform, false);
        Material ser = Duz("SeramikKum", new Color(0.62f, 0.55f, 0.46f), 0.72f), pir = Duz("Pirinc", new Color(0.72f, 0.56f, 0.30f), 0.75f, 1f), kum = Yuzey("AbajurKumas", "Doku_Keten", 0.22f, new Color(0.95f, 0.90f, 0.80f), 0.7f, 0.15f);
        y.Torna(ser, Vector3.zero, 48, 1f, new Vector2(0f, 0f), new Vector2(0.044f, 0f), new Vector2(0.048f, 0.004f), new Vector2(0.052f, 0.020f), new Vector2(0.064f, 0.050f), new Vector2(0.068f, 0.078f), new Vector2(0.062f, 0.108f), new Vector2(0.044f, 0.134f), new Vector2(0.024f, 0.150f), new Vector2(0.017f, 0.160f), new Vector2(0.016f, 0.168f), new Vector2(0f, 0.168f));
        y.Torna(pir, Vector3.zero, 24, 1f, new Vector2(0.019f, 0.166f), new Vector2(0.019f, 0.172f), new Vector2(0.008f, 0.175f), new Vector2(0.008f, 0.225f), new Vector2(0f, 0.225f));
        y.Torna(kum, Vector3.zero, 56, 1f, new Vector2(0.098f, 0.192f), new Vector2(0.100f, 0.192f), new Vector2(0.074f, 0.345f), new Vector2(0.072f, 0.345f), new Vector2(0.098f, 0.192f));
        y.Boru(pir, 0.0016f, 8, new Vector3(-0.073f, 0.338f, 0f), new Vector3(0.073f, 0.338f, 0f));
        y.Boru(pir, 0.0022f, 8, new Vector3(0f, 0.22f, 0f), new Vector3(0f, 0.350f, 0f));
        y.Bitir(true);
        BoxCollider a = o.AddComponent<BoxCollider>(), b = o.AddComponent<BoxCollider>();
        a.center = new Vector3(0f, 0.09f, 0f); a.size = new Vector3(0.105f, 0.18f, 0.105f);
        b.center = new Vector3(0f, 0.27f, 0f); b.size = new Vector3(0.16f, 0.15f, 0.16f);
        Rigidbody r = o.AddComponent<Rigidbody>();
        r.mass = 1.2f;
        r.interpolation = RigidbodyInterpolation.Interpolate;
        sarsilacaklar.Add(r);
        o.AddComponent<CarpmaHasari>();
        ElleTasinir(o, "Başucu lambasını", "Başucu lambası", false, false);
    }

    static void YatakOdasiDose(EvEsyasi e, Transform g)
    {
        SabitEsya("Model_Yatak", V(-5.48f, 0f, 2.40f), 90f, g);
        foreach (float z in new[] { 1.03f, 3.77f }) SabitEsya("Model_Komodin", V(-6.26f, 0f, z), 90f, g);
        BasucuLambasi(V(-6.34f, 0.552f, 0.94f), g);
        Esya("Model_CalarSaat", V(-6.25f, 0.555f, 3.77f), 80f, 0.3f, g);
        HaliYap("Yatak", V(-4.15f, 0f, 2.40f), new Vector2(1.1f, 2.2f), new Color(0.70f, 0.68f, 0.66f), g);
        e.gardirop = DevrilirMobilya("Model_Gardirop", "Gardırop", V(-3.94f, 0f, 4.67f), 180f, 95f, 2.02f, 0.004f, g);
        float ust = AgSiniri(e.gardirop.gameObject).max.y;
        for (int i = 0; i < 2; i++)
        {
            ElNesnesi k = TasinirEsya("Model_Koli", "Ağır koliyi", V(-4.34f + i * 0.78f, ust + 0.006f, 4.66f), 90f + i * 6f, 6f, g);
            e.koliler.Add(k.transform);
        }
        DuvaraAs("Model_Cerceve_2", V(-6.50f, 1.75f, 2.40f), 90f, 1.4f, g);
        RadyatorYap("Radyator_Yatak", true, -6.15f, -5.05f, 5f, -1, g);
        PerdeTakimi("Perde_Yatak", true, -6.12f, -5.05f, 5f, -1, new Color(0.42f, 0.50f, 0.56f), 37, g, false);
        OdaLambasi("Lamba_Yatak", -4.2f, 2.7f, 2.2f, 5f, e, g);
    }

    const float CMX = 5.42f, CMZ = -1.40f;      // çalışma masası: pencereden uzak iç duvarda

    static void CalismaOdasiDose(EvEsyasi e, Transform g)
    {
        Vector3[] ayak;
        Vector3 mk = V(CMX, 0f, CMZ);
        GameObject m = MasaKoy("Model_CalismaMasasi", mk, 180f, g, out ayak);
        float uy = AgSiniri(m).max.y;
        MasaAltiGuvenli("MasaAlti_Calisma", mk + Vector3.up * 0.42f, new Vector3(1.15f, 0.95f, 0.85f), ayak[2], g);
        Esya("Model_Sandalye", V(CMX, 0.005f, CMZ - 0.74f), 0f, 5f, g);
        // Klipsli lamba masanın yan kenarına sıkıştırılır, masayla birlikte sallanır.
        EkModel("MasaLambasi", "Model_MasaLambasi", V(CMX + 0.549f, uy + 0.002f, CMZ + 0.10f), 90f, g).transform.SetParent(m.transform, true);
        Esya("Model_CalarSaat", V(CMX - 0.38f, uy + 0.004f, CMZ + 0.14f), 190f, 0.3f, g);
        SabitEsya("Model_AlcakKitaplik", V(6.20f, 0f, -3.35f), -90f, g);
        Esya("Model_Vazo_2", V(6.20f, AgSiniri(GameObject.Find("AlcakKitaplik")).max.y + 0.005f, -3.0f), 0f, 1f, g);
        SabitEsya("Model_Berjer", V(3.62f, 0f, -3.75f), 60f, g);
        HaliYap("Calisma", V(4.75f, 0f, -2.75f), new Vector2(1.9f, 1.4f), new Color(0.40f, 0.48f, 0.46f), g);
        DuvaraAs("Model_Cerceve_1", V(6.50f, 1.70f, -3.35f), -90f, 1.6f, g);
        DuvaraAs("Model_Cerceve_3", V(4.62f, 1.65f, -1.0f), 180f, 1.2f, g);
        RadyatorYap("Radyator_Calisma", true, 5.45f, 6.2f, -5f, 1, g);
        PerdeTakimi("Perde_Calisma", true, 3.9f, 5.7f, -5f, 1, new Color(0.52f, 0.57f, 0.50f), 51, g);
        OdaLambasi("Lamba_Calisma", 4.75f, -2.9f, 2.2f, 5f, e, g);
    }

    static void OturmaOdasiDose(EvEsyasi e, Transform g)
    {
        SabitEsya("Model_Koltuk", V(5.30f, 0f, 1.22f), 0f, g);
        SabitEsya("Model_Berjer", V(3.72f, 0f, 4.20f), 130f, g);
        HaliYap("Oturma", V(5.0f, 0f, 2.75f), new Vector2(2.4f, 1.7f), new Color(0.58f, 0.40f, 0.33f), g);
        GameObject s = SabitEsya("Model_OrtaSehpa", V(5.15f, 0.012f, 2.65f), 90f, g);
        Esya("Model_Sukulent", V(5.15f, AgSiniri(s).max.y + 0.018f, 2.65f), 0f, 0.6f, g);
        SabitEsya("Model_Saksi", V(6.08f, 0f, 4.50f), 10f, g);
        GameObject a = SabitEsya("Model_AlcakKitaplik", V(3.34f, 0f, 2.75f), 90f, g);
        Esya("Model_Vazo_1", V(3.34f, AgSiniri(a).max.y + 0.005f, 2.45f), 0f, 1.2f, g);
        DuvaraAs("Model_Cerceve_2", V(6.50f, 1.65f, 2.6f), -90f, 1.4f, g);
        DuvaraAs("Model_Cerceve_1", V(5.30f, 1.70f, 0.74f), 0f, 1.6f, g);
        RadyatorYap("Radyator_Oturma", true, 4.3f, 5.5f, 5f, -1, g);
        PerdeTakimi("Perde_Oturma", true, 4.1f, 5.9f, 5f, -1, new Color(0.60f, 0.45f, 0.37f), 67, g);
        OdaLambasi("Lamba_Oturma", 4.8f, 2.8f, 2.2f, 5f, e, g);
    }

    static void KoridorVeAntreDose(EvEsyasi e, Transform g)
    {
        HaliYap("Koridor", V(1.9f, 0f, -0.13f), new Vector2(4.6f, 0.80f), new Color(0.47f, 0.28f, 0.24f), g);
        DuvaraAs("Model_Cerceve_3", V(2.55f, 1.62f, 0.60f), 180f, 1.2f, g);
        DuvaraAs("Model_Cerceve_2", V(5.45f, 1.62f, -0.86f), 0f, 1.4f, g);
        OdaLambasi("Lamba_Koridor", 1.9f, -0.13f, 1.7f, 4.5f, e, g);
        OdaLambasi("Lamba_Koridor2", 5.3f, -0.13f, 1.4f, 3.5f, e, g);
        OdaLambasi("Lamba_Antre", -1.1f, 2.3f, 1.8f, 4.5f, e, g);
        OdaLambasi("Lamba_Mutfak", 1.0f, -2.8f, 2.6f, 5f, e, g);
        OdaLambasi("Lamba_Banyo", 1.65f, 1.95f, 1.8f, 3.5f, e, g);

        // Yangın söndürücü: askısında, mutfağın hemen dışında
        ArtciYapi y = new ArtciYapi("SondurucuAskisi", g, false);
        Material kz = Duz("LevhaKirmizi", new Color(0.74f, 0.04f, 0.03f), 0.45f), by = Duz("LevhaBeyaz", new Color(0.96f, 0.96f, 0.96f), 0.4f);
        y.Kutu(Celik(), V(1.17f, 1.28f, -0.86f), V(1.23f, 1.42f, -0.856f), 0.001f);
        y.Boru(Celik(), 0.004f, 6, V(1.19f, 1.36f, -0.857f), V(1.19f, 1.355f, -0.80f), V(1.19f, 1.375f, -0.795f));
        y.Boru(Celik(), 0.004f, 6, V(1.21f, 1.36f, -0.857f), V(1.21f, 1.355f, -0.80f), V(1.21f, 1.375f, -0.795f));
        y.Kutu(kz, V(1.09f, 1.72f, -0.86f), V(1.31f, 1.94f, -0.857f), 0.001f);
        // Söndürücü piktogramı
        y.Kutu(by, V(1.16f, 1.755f, -0.857f), V(1.215f, 1.865f, -0.8565f));
        y.Kutu(by, V(1.175f, 1.865f, -0.857f), V(1.20f, 1.885f, -0.8565f));
        y.Kutu(by, V(1.165f, 1.885f, -0.857f), V(1.235f, 1.895f, -0.8565f));
        y.Kutu(by, V(1.230f, 1.80f, -0.857f), V(1.240f, 1.890f, -0.8565f));
        y.Bitir();
        e.sondurucu = GercekSondurucuKur(V(1.20f, 0.76f, -0.75f), 0f, true, g);

        // Antre: ayakkabılık, üstünde matkap ve L demirler
        Material mese = Yuzey("MutfakMese", "Doku_Mese", 1.83f, Color.white, 0.7f, 0.7f), lake = Duz("MutfakLake", new Color(0.93f, 0.93f, 0.91f), 0.62f), kr = Duz("Krom", new Color(0.82f, 0.83f, 0.85f), 0.92f, 1f);
        ArtciYapi d = new ArtciYapi("Ayakkabilik", g, false);
        d.Kutu(mese, V(-0.10f, 0.10f, 1.35f), V(0.295f, 0.84f, 2.75f), 0.004f);
        d.Kutu(mese, V(-0.12f, 0.84f, 1.33f), V(0.298f, 0.87f, 2.77f), 0.005f);
        for (int i = 0; i < 3; i++)
        {
            float z0 = 1.365f + i * 0.4567f;
            d.Kutu(lake, V(-0.118f, 0.12f, z0), V(-0.099f, 0.825f, z0 + 0.452f), 0.003f);
            d.Boru(kr, 0.005f, 8, V(-0.14f, 0.72f, z0 + 0.15f), V(-0.14f, 0.72f, z0 + 0.30f));
            d.Boru(kr, 0.004f, 6, V(-0.14f, 0.72f, z0 + 0.16f), V(-0.118f, 0.72f, z0 + 0.16f));
            d.Boru(kr, 0.004f, 6, V(-0.14f, 0.72f, z0 + 0.29f), V(-0.118f, 0.72f, z0 + 0.29f));
        }
        foreach (float z in new[] { 1.42f, 2.68f }) foreach (float x in new[] { -0.05f, 0.25f }) d.Kutu(lake, V(x - 0.02f, 0f, z - 0.02f), V(x + 0.02f, 0.10f, z + 0.02f));
        d.Carpisma(V(0.09f, 0.435f, 2.05f), new Vector3(0.42f, 0.87f, 1.44f));
        // Askılık
        d.Kutu(mese, V(-2.43f, 1.62f, 1.15f), V(-2.41f, 1.74f, 2.15f), 0.004f);
        for (int i = 0; i < 5; i++) d.Boru(kr, 0.006f, 8, V(-2.41f, 1.66f, 1.25f + i * 0.2f), V(-2.35f, 1.65f, 1.25f + i * 0.2f), V(-2.34f, 1.69f, 1.25f + i * 0.2f));
        d.Bitir();
        e.matkap = MatkapKur(V(0.06f, 0.872f, 1.62f), 70f, g);
        for (int i = 0; i < 4; i++) e.demirler.Add(LDemirKur(V(0.02f + (i % 2) * 0.10f, 0.892f, 1.93f + (i / 2) * 0.12f), 20f + i * 31f, g).gameObject);
        Esya("Model_AletCantasi", V(0.10f, 0.872f, 2.47f), -90f, 4f, g);
        DuvaraAs("Model_Ayna", V(0.30f, 1.60f, 2.05f), -90f, 5f, g);
        HaliYap("KapiOnu", V(-1.1f, 0f, 4.50f), new Vector2(0.80f, 0.50f), new Color(0.24f, 0.23f, 0.22f), g);

        SigortaKutusu(e, g);

        // Işık anahtarları: gündüz pencereli odaların lambası kapalı, koridor ve banyo açık
        AnahtarYap(e, true, 1.55f, 1.10f, -0.86f, 1, false, g, "Lamba_Mutfak");
        AnahtarYap(e, true, 4.55f, 1.10f, -0.86f, 1, false, g, "Lamba_Calisma");
        AnahtarYap(e, true, 0.68f, 1.10f, 0.60f, -1, true, g, "Lamba_Banyo");
        AnahtarYap(e, true, 0.58f, 1.10f, 0.60f, -1, true, g, "Lamba_Antre", "Lamba_Koridor", "Lamba_Koridor2");
        AnahtarYap(e, true, 4.55f, 1.10f, 0.60f, -1, false, g, "Lamba_Oturma");
        AnahtarYap(e, false, 3.65f, 1.10f, -2.43f, 1, false, g, "Lamba_Yatak");
        AnahtarYap(e, true, -2.15f, 1.10f, -0.86f, 1, false, g, "Lamba_Salon", "Lamba_Yemek");
        Priz(false, -2.30f, 0.35f, -6.50f, 1, g);
        Priz(false, -1.10f, 0.35f, -6.50f, 1, g);
        Priz(true, 1.22f, 1.18f, -5f, 1, g);
        Priz(true, 1.36f, 1.18f, -5f, 1, g);
        Priz(true, 6.05f, 0.35f, -1.0f, -1, g);
        Priz(false, 1.5f, 0.35f, 6.50f, -1, g);
    }

    /// Sigorta kutusu: kapaksız, otomatik sigortalar ve kırmızı kollu ana şalter.
    static void SigortaKutusu(EvEsyasi e, Transform g)
    {
        Transform k = Bos("SigortaKutusu", g, V(-2.43f, 1.55f, 4.15f), Quaternion.Euler(0f, 90f, 0f));
        ArtciYapi y = new ArtciYapi("KutuAgi", k, false);
        Material pl = Duz("SigortaPlastik", new Color(0.92f, 0.92f, 0.90f), 0.5f), gr = Duz("SigortaGri", new Color(0.78f, 0.79f, 0.80f), 0.45f), si = Duz("SigortaSiyah", new Color(0.05f, 0.05f, 0.05f), 0.5f), mv = Duz("SigortaMavi", new Color(0.08f, 0.20f, 0.55f), 0.5f);
        const float W = 0.20f, H = 0.19f;
        y.Kutu(pl, new Vector3(-W, -H, 0f), new Vector3(W, H, 0.012f), 0.003f);
        foreach (float s in new[] { -1f, 1f })
        {
            y.Kutu(pl, new Vector3(s > 0 ? W - 0.014f : -W, -H, 0f), new Vector3(s > 0 ? W : -W + 0.014f, H, 0.075f), 0.004f);
            y.Kutu(pl, new Vector3(-W, s > 0 ? H - 0.014f : -H, 0f), new Vector3(W, s > 0 ? H : -H + 0.014f, 0.075f), 0.004f);
        }
        for (int sira = 0; sira < 2; sira++)
        {
            float yc = sira == 0 ? 0.085f : -0.085f;
            y.Kutu(gr, new Vector3(-0.18f, yc - 0.055f, 0.012f), new Vector3(0.18f, yc + 0.055f, 0.040f), 0.002f);
            for (int i = 0; i < 9; i++)
            {
                if (sira == 0 && i < 4) continue;
                float x = -0.160f + i * 0.0375f;
                y.Kutu(pl, new Vector3(x - 0.0172f, yc - 0.040f, 0.040f), new Vector3(x + 0.0172f, yc + 0.040f, 0.056f), 0.002f);
                y.Kutu(i % 4 == 3 ? mv : si, new Vector3(x - 0.006f, yc + 0.002f, 0.056f), new Vector3(x + 0.006f, yc + 0.018f, 0.068f), 0.002f);
            }
        }
        y.Kutu(pl, new Vector3(-0.178f, 0.040f, 0.040f), new Vector3(-0.035f, 0.130f, 0.058f), 0.003f);
        y.Bitir();
        Yazi("AnaSalter_Yazi", "ANA ŞALTER", k.TransformPoint(new Vector3(-0.106f, 0.152f, 0.044f)), 270f, 0.0045f, new Color(0.65f, 0.05f, 0.04f), k);
        Transform kol = Bos("AnaSalterKolu", k, new Vector3(-0.106f, 0.078f, 0.058f), Quaternion.identity);
        ArtciYapi z = new ArtciYapi("KolAgi", kol, false);
        Material kz = Duz("SalterKirmizi", new Color(0.75f, 0.05f, 0.04f), 0.55f);
        z.Boru(si, 0.012f, 14, new Vector3(-0.045f, 0f, 0.002f), new Vector3(0.045f, 0f, 0.002f));
        z.Kutu(kz, new Vector3(-0.042f, 0.004f, 0.004f), new Vector3(0.042f, 0.046f, 0.018f), 0.004f);
        z.Bitir(true);
        kol.localRotation = Quaternion.Euler(10f, 0f, 0f);
        e.salter = KolYap(kol, k, Vector3.right, 100f, "Ana şalteri indir", "Ana şalteri kaldır", new Vector3(0f, 0.03f, 0.015f), new Vector3(0.11f, 0.09f, 0.07f), new Vector3(0f, 0f, 0.045f), new Vector3(0.42f, 0.40f, 0.09f));
    }

    // =================================================================
    //  Depremin izleri
    // =================================================================
    /// Duvarda çapraz (X biçimli kesme) çatlak. a,yk: başlangıç; egim: ±1.
    static GameObject CatlakYap(bool x, float a, float yk, float n, int yon, float boy, float egim, int tohum, Transform g)
    {
        ArtciYapi y = new ArtciYapi("Catlak_" + tohum, g, false);
        Material m = Duz("Catlak", new Color(0.10f, 0.09f, 0.08f), 0.05f);
        System.Random r = new System.Random(tohum);
        Vector3 nn = Pn(x, 0f, 0f, yon);
        float pa = a, py = yk, gp = 0f;
        int adim = Mathf.CeilToInt(boy / 0.06f);
        for (int i = 0; i < adim; i++)
        {
            float t = (i + 1f) / adim, gn = Mathf.Sin(t * Mathf.PI) * 0.0035f * (0.5f + (float)r.NextDouble());
            float na = pa + egim * (0.02f + (float)r.NextDouble() * 0.06f), ny = py - (0.01f + (float)r.NextDouble() * 0.07f);
            y.Dortgen(m, Pn(x, pa - gp, EY + py, n + yon * 0.0012f), Pn(x, pa + gp, EY + py, n + yon * 0.0012f), Pn(x, na + gn, EY + ny, n + yon * 0.0012f), Pn(x, na - gn, EY + ny, n + yon * 0.0012f), nn);
            if (r.NextDouble() < 0.28)
            {
                float da = -egim * (0.05f + (float)r.NextDouble() * 0.10f), dy = -(float)r.NextDouble() * 0.10f;
                y.Dortgen(m, Pn(x, na - gn, EY + ny, n + yon * 0.0012f), Pn(x, na + gn, EY + ny, n + yon * 0.0012f), Pn(x, na + da, EY + ny + dy, n + yon * 0.0012f), Pn(x, na + da, EY + ny + dy, n + yon * 0.0012f), nn);
            }
            pa = na; py = ny; gp = gn;
        }
        return y.Bitir(true, false);
    }

    /// Tavandan kopan sıva parçası; yerinde kalan izi de döndürür.
    static Rigidbody SivaYap(float x, float z, float r0, int tohum, Transform g, List<GameObject> izler)
    {
        System.Random r = new System.Random(tohum);
        const int N = 9;
        Vector3[] p = new Vector3[N];
        for (int i = 0; i < N; i++)
        {
            float a = i * Mathf.PI * 2f / N, c = r0 * (0.6f + (float)r.NextDouble() * 0.6f);
            p[i] = new Vector3(Mathf.Cos(a) * c, 0f, Mathf.Sin(a) * c);
        }
        Material bo = TavanBoyasi(), kaba = Yuzey("KabaSiva", "Doku_Siva", 1f, new Color(0.60f, 0.57f, 0.53f), 1f, 0.2f);
        ArtciYapi iz = new ArtciYapi("SivaIzi_" + tohum, g, false);
        for (int i = 0; i < N; i++) iz.Dortgen(kaba, V(x, ETavan - EY - 0.0015f, z), V(x, ETavan - EY - 0.0015f, z) + p[i], V(x, ETavan - EY - 0.0015f, z) + p[(i + 1) % N], V(x, ETavan - EY - 0.0015f, z) + p[(i + 1) % N], Vector3.down);
        izler.Add(iz.Bitir(true, false));

        ArtciYapi y = new ArtciYapi("Siva_" + tohum, g, false);
        Vector3 h = Vector3.up * 0.016f;
        for (int i = 0; i < N; i++)
        {
            Vector3 q = p[(i + 1) % N];
            y.Dortgen(bo, Vector3.zero, p[i], q, q, Vector3.down);
            y.Dortgen(kaba, h, p[i] * 0.9f + h, q * 0.9f + h, q * 0.9f + h, Vector3.up);
            y.Dortgen(kaba, p[i], q, q * 0.9f + h, p[i] * 0.9f + h, (p[i] + q).normalized);
        }
        GameObject o = y.Bitir(true);
        o.transform.position = V(x, ETavan - EY - 0.025f, z);
        Bounds b = AgSiniri(o);
        BoxCollider bc = o.AddComponent<BoxCollider>();
        bc.center = b.center; bc.size = new Vector3(b.size.x * 0.75f, b.size.y, b.size.z * 0.75f);
        Rigidbody rb = o.AddComponent<Rigidbody>();
        rb.mass = 0.5f + r0 * 8f;
        o.AddComponent<CarpmaHasari>().carpan = 1.5f;
        return rb;
    }

    static ParticleSystem TavanTozu(string ad, float x0, float x1, float z0, float z1, Transform g)
    {
        float alan = (x1 - x0) * (z1 - z0);
        ParticleSystem p = BulutSistemi(ad, g, V((x0 + x1) * 0.5f, ETavan - EY - 0.06f, (z0 + z1) * 0.5f), BulutMat("TavanTozu", new Color(0.80f, 0.77f, 0.72f, 1f)), 2.6f, 4.5f, 0f, 0.1f, 0.12f, 0.30f, 3.2f, Mathf.Clamp(alan * 1.6f, 8f, 26f), 0.20f, 110);
        var s = p.shape; s.shapeType = ParticleSystemShapeType.Box; s.scale = new Vector3(x1 - x0 - 0.3f, 0.02f, z1 - z0 - 0.3f);
        var a = p.main; a.gravityModifier = 0.045f;
        var n = p.noise; n.enabled = true; n.strength = 0.12f; n.frequency = 0.5f;
        return p;
    }

    static void DepremIzleri(Kurulum k, EvYapisi yapi, Transform g)
    {
        DepremEfektleri d = k.sistem.gameObject.AddComponent<DepremEfektleri>();
        d.deprem = k.deprem;
        d.kapilar = yapi.kapilar.ToArray();
        d.tozlar = new[]
        {
            TavanTozu("Toz_Salon", -6.4f, -1.1f, -4.9f, -1f, g), TavanTozu("Toz_Yemek", -6.4f, -2.6f, -1f, 0.6f, g), TavanTozu("Toz_Mutfak", -0.9f, 2.9f, -4.9f, -1f, g),
            TavanTozu("Toz_Koridor", -2.4f, 6.4f, -0.85f, 0.6f, g), TavanTozu("Toz_Antre", -2.4f, 0.3f, 0.7f, 4.9f, g), TavanTozu("Toz_Yatak", -6.4f, -2.6f, 0.8f, 4.9f, g),
            TavanTozu("Toz_Calisma", 3.1f, 6.4f, -4.9f, -1f, g), TavanTozu("Toz_Oturma", 3.1f, 6.4f, 0.8f, 4.9f, g)
        };
        List<GameObject> c = new List<GameObject>();
        c.Add(CatlakYap(true, -3.25f, 2.55f, 0.60f, -1, 1.5f, 0.8f, 3, g));
        c.Add(CatlakYap(false, -1.00f, 2.45f, -1.07f, -1, 1.2f, -0.9f, 5, g));
        c.Add(CatlakYap(false, -0.5f, 2.6f, -6.50f, 1, 1.7f, 1f, 8, g));
        c.Add(CatlakYap(true, 0.2f, 2.5f, -0.86f, 1, 1.4f, 0.9f, 13, g));
        c.Add(CatlakYap(true, 3.1f, 2.6f, 0.60f, -1, 1.3f, -0.9f, 21, g));
        c.Add(CatlakYap(false, 2.3f, 2.55f, -2.43f, 1, 1.3f, -1f, 34, g));
        c.Add(CatlakYap(false, 1.1f, 2.5f, 0.30f, -1, 1.1f, 1f, 55, g));
        c.Add(CatlakYap(false, -3.1f, 2.5f, 2.93f, -1, 1.5f, 1f, 89, g));
        c.Add(CatlakYap(true, -5.8f, 2.6f, 0.74f, 1, 1.4f, 1f, 144, g));
        Vector2[] s = { new Vector2(-4.1f, -1.6f), new Vector2(-2.2f, -0.1f), new Vector2(0.4f, -0.2f), new Vector2(1.2f, -3.1f), new Vector2(-5.5f, -3.4f), new Vector2(3.0f, -0.1f), new Vector2(-1.3f, 2.9f), new Vector2(-3.6f, 2.0f), new Vector2(5.0f, -2.2f), new Vector2(4.9f, 3.0f), new Vector2(-3.0f, -3.9f), new Vector2(-0.8f, 1.2f) };
        List<Rigidbody> r = new List<Rigidbody>();
        for (int i = 0; i < s.Length; i++) r.Add(SivaYap(s[i].x, s[i].y, 0.07f + (i * 5 % 4) * 0.022f, 400 + i * 17, g, c));
        foreach (GameObject o in c) o.SetActive(false);
        foreach (Rigidbody o in r) o.gameObject.SetActive(false);
        d.catlaklar = c.ToArray();
        d.sivalar = r.ToArray();
    }
}
