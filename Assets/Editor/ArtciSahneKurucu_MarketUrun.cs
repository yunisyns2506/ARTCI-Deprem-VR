// =====================================================================
//  ARTÇI — Market ürünleri: ambalajlı kutu, şişe, konserve ve raflar
// =====================================================================

using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

public static partial class ArtciSahneKurucu
{
    /// Raflardaki ürünler; hepsi tek ambalaj dokusunu paylaşır (8x8 hücre).
    class UrunAgi
    {
        readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>();
        readonly List<Vector2> u = new List<Vector2>();
        readonly List<int> t = new List<int>();

        static Vector2 Uv(int h, float x, float y) { return new Vector2((h % 8 + x) / 8f, 1f - (h / 8 + 1f - y) / 8f); }
        static Vector2 Renk(int h, int k) { return Uv(h, 0.125f + k * 0.25f, 0.028f); }

        void Yuz(Matrix4x4 m, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 nn, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud)
        {
            int s = v.Count;
            v.Add(m.MultiplyPoint3x4(a)); v.Add(m.MultiplyPoint3x4(b)); v.Add(m.MultiplyPoint3x4(c)); v.Add(m.MultiplyPoint3x4(d));
            Vector3 w = m.MultiplyVector(nn).normalized;
            for (int i = 0; i < 4; i++) n.Add(w);
            u.Add(ua); u.Add(ub); u.Add(uc); u.Add(ud);
            bool ters = Vector3.Dot(Vector3.Cross(b - a, c - a), nn) < 0f;
            t.Add(s); t.Add(ters ? s + 2 : s + 1); t.Add(ters ? s + 1 : s + 2);
            t.Add(s); t.Add(ters ? s + 3 : s + 2); t.Add(ters ? s + 2 : s + 3);
        }

        /// Taban ortası orijinde, önü -Z. b: en, boy, derinlik.
        public void Kutu(Matrix4x4 m, Vector3 b, int h, bool arka)
        {
            float x = b.x * 0.5f, y = b.y, z = b.z * 0.5f;
            Vector2 f0 = Uv(h, 0f, 0.055f), f1 = Uv(h, 0.62f, 0.055f), f2 = Uv(h, 0.62f, 1f), f3 = Uv(h, 0f, 1f);
            Vector2 s0 = Uv(h, 0.645f, 0.055f), s1 = Uv(h, 1f, 0.055f), s2 = Uv(h, 1f, 1f), s3 = Uv(h, 0.645f, 1f), r = Renk(h, 0);
            Yuz(m, new Vector3(-x, 0f, -z), new Vector3(x, 0f, -z), new Vector3(x, y, -z), new Vector3(-x, y, -z), Vector3.back, f0, f1, f2, f3);
            Yuz(m, new Vector3(x, 0f, -z), new Vector3(x, 0f, z), new Vector3(x, y, z), new Vector3(x, y, -z), Vector3.right, s0, s1, s2, s3);
            Yuz(m, new Vector3(-x, 0f, z), new Vector3(-x, 0f, -z), new Vector3(-x, y, -z), new Vector3(-x, y, z), Vector3.left, s0, s1, s2, s3);
            Yuz(m, new Vector3(-x, y, -z), new Vector3(x, y, -z), new Vector3(x, y, z), new Vector3(-x, y, z), Vector3.up, r, r, r, r);
            if (!arka) return;
            Yuz(m, new Vector3(x, 0f, z), new Vector3(-x, 0f, z), new Vector3(-x, y, z), new Vector3(x, y, z), Vector3.forward, f0, f1, f2, f3);
            Yuz(m, new Vector3(-x, 0f, -z), new Vector3(x, 0f, -z), new Vector3(x, 0f, z), new Vector3(-x, 0f, z), Vector3.down, r, r, r, r);
        }

        /// Dönel biçim: profil (yarıçap, yükseklik). bolge[i]: halkanın renk örneği, -1 ise etiket. Önü -Z.
        public void Donel(Matrix4x4 m, int h, int kenar, Vector2[] p, int[] bolge)
        {
            for (int i = 0; i < p.Length - 1; i++)
            {
                Vector2 e = p[i + 1] - p[i], nn = new Vector2(e.y, -e.x).normalized;
                for (int k = 0; k < kenar; k++)
                {
                    int s = v.Count;
                    for (int q = 0; q < 4; q++)
                    {
                        int kk = k + q % 2, yy = i + q / 2;
                        float a = (kk / (float)kenar - 0.5f) * Mathf.PI * 2f, c = Mathf.Sin(a), z = -Mathf.Cos(a);
                        v.Add(m.MultiplyPoint3x4(new Vector3(c * p[yy].x, p[yy].y, z * p[yy].x)));
                        n.Add(m.MultiplyVector(new Vector3(c * nn.x, nn.y, z * nn.x)).normalized);
                        if (bolge[i] >= 0) { u.Add(Renk(h, bolge[i])); continue; }
                        // Etiket iki kez sarılır; yazı tam önde ve arkada ortalanır.
                        float w = kk / (float)kenar * 2f + 0.5f, b = Mathf.Floor(k / (float)kenar * 2f + 0.5f + 0.001f);
                        u.Add(Uv(h, Mathf.Lerp(0.01f, 0.61f, Mathf.Clamp01(w - b)), q / 2 == 0 ? 0.07f : 0.99f));
                    }
                    t.Add(s); t.Add(s + 2); t.Add(s + 1); t.Add(s + 1); t.Add(s + 2); t.Add(s + 3);
                }
            }
        }

        public void Sise(Matrix4x4 m, float r, float y, int h)
        {
            Donel(m, h, 12, new[] { new Vector2(r * 0.92f, 0f), new Vector2(r, y * 0.05f), new Vector2(r, y * 0.14f), new Vector2(r, y * 0.60f), new Vector2(r * 0.86f, y * 0.72f), new Vector2(r * 0.36f, y * 0.88f), new Vector2(r * 0.40f, y * 0.90f), new Vector2(r * 0.40f, y), new Vector2(0f, y) },
                new[] { 0, 0, -1, 0, 0, 0, 1, 1 });
        }

        public void Konserve(Matrix4x4 m, float r, float y, int h)
        {
            Donel(m, h, 12, new[] { new Vector2(r, 0f), new Vector2(r, y * 0.05f), new Vector2(r * 0.98f, y * 0.06f), new Vector2(r * 0.98f, y * 0.94f), new Vector2(r, y * 0.95f), new Vector2(r, y), new Vector2(r * 0.92f, y * 0.97f), new Vector2(0f, y * 0.97f) }, new[] { 2, 2, -1, 2, 2, 2, 2 });
        }

        // Oyuncunun alabileceği ürünler
        public bool alinabilir = true;
        readonly List<Vector4> yerler = new List<Vector4>();
        readonly List<byte> turler = new List<byte>();
        readonly List<int> koseBas = new List<int>(), ustundeki = new List<int>();

        /// Ürünü hem çizer hem de alınabilir olarak kaydeder. altta: altındaki ürünün sırası (-1: yok).
        public int AlinabilirEkle(UrunTuru ur, Vector3 p, Quaternion q, bool arka, int altta)
        {
            int no = yerler.Count;
            if (alinabilir)
            {
                yerler.Add(new Vector4(p.x, p.y, p.z, q.eulerAngles.y));
                turler.Add((byte)ur.h);
                koseBas.Add(v.Count);
                ustundeki.Add(-1);
                if (altta >= 0) ustundeki[altta] = no;
            }
            UrunEkle(this, ur, Matrix4x4.TRS(p, q, Vector3.one), arka);
            return no;
        }

        public Mesh TekAg(string ad)
        {
            Mesh m = new Mesh { name = ad };
            m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, u); m.SetTriangles(t, 0);
            m.RecalculateBounds();
            ArtciYapi.AgKaydet(m);
            return m;
        }

        public GameObject Bitir(string ad, Transform g, bool hareketli)
        {
            Mesh m = new Mesh { name = ad };
            if (v.Count > 65000) m.indexFormat = IndexFormat.UInt32;
            m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, u); m.SetTriangles(t, 0);
            m.RecalculateBounds();
            ArtciYapi.AgKaydet(m);
            GameObject o = new GameObject(ad);
            o.transform.SetParent(g, false);
            o.AddComponent<MeshFilter>().sharedMesh = m;
            o.AddComponent<MeshRenderer>().sharedMaterial = UrunMalzemesi();
            if (yerler.Count > 0)
            {
                // Alınan ürün ağdan silinebilsin diye birleştirilmez.
                koseBas.Add(v.Count);
                UrunRafi r = o.AddComponent<UrunRafi>();
                r.yerler = yerler.ToArray(); r.turler = turler.ToArray(); r.koseBas = koseBas.ToArray(); r.ustundeki = ustundeki.ToArray();
            }
            if (!hareketli) GameObjectUtility.SetStaticEditorFlags(o, yerler.Count > 0 ? StaticEditorFlags.OccludeeStatic : StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic);
            return o;
        }
    }

    static Material UrunMalzemesi()
    {
        Material m;
        if (yuzeyler.TryGetValue("Urunler", out m) && m != null) return m;
        const string yol = "Assets/Materials/M_Urunler.mat";
        m = AssetDatabase.LoadAssetAtPath<Material>(yol);
        if (m == null)
        {
            m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(m, yol);
        }
        m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Models/ARTCI/Dokular/Doku_Urunler.jpg"));
        m.SetColor("_BaseColor", new Color(0.86f, 0.86f, 0.86f));
        m.SetFloat("_Smoothness", 0.42f);
        m.SetFloat("_Metallic", 0f);
        EditorUtility.SetDirty(m);
        yuzeyler["Urunler"] = m;
        return m;
    }

    // b: 0 kutu, 1 şişe, 2 konserve. Şişe ve konservede x yarıçaptır.
    struct UrunTuru
    {
        public int h, b; public float x, y, z;
        public float En { get { return b == 0 ? x : x * 2f; } }
        public float Derin { get { return b == 0 ? z : x * 2f; } }
    }

    static readonly float[,] UrunOlcu =
    {
        { 0, .14f, .22f, .09f }, { 0, .11f, .24f, .06f }, { 0, .14f, .22f, .08f }, { 0, .14f, .21f, .08f }, { 0, .16f, .25f, .10f }, { 0, .13f, .20f, .08f }, { 0, .10f, .18f, .07f }, { 0, .16f, .19f, .06f },
        { 0, .16f, .22f, .05f }, { 0, .09f, .17f, .04f }, { 0, .11f, .21f, .07f }, { 0, .20f, .29f, .07f }, { 0, .075f, .21f, .075f }, { 1, .042f, .25f, 0 }, { 2, .065f, .13f, 0 }, { 2, .055f, .11f, 0 },
        { 0, .12f, .08f, .08f }, { 0, .075f, .21f, .075f }, { 1, .045f, .31f, 0 }, { 1, .043f, .29f, 0 }, { 2, .045f, .115f, 0 }, { 2, .042f, .055f, 0 }, { 2, .037f, .10f, 0 }, { 2, .042f, .115f, 0 },
        { 1, .040f, .29f, 0 }, { 1, .058f, .30f, 0 }, { 1, .038f, .27f, 0 }, { 1, .060f, .30f, 0 }, { 1, .043f, .26f, 0 }, { 0, .24f, .30f, .12f }, { 1, .040f, .25f, 0 }, { 0, .16f, .09f, .07f },
        { 1, .035f, .21f, 0 }, { 0, .30f, .24f, .22f }, { 0, .22f, .10f, .12f }, { 0, .09f, .12f, .03f }, { 2, .055f, .17f, 0 }, { 2, .042f, .13f, 0 }, { 2, .038f, .11f, 0 }, { 0, .14f, .21f, .08f }
    };

    static UrunTuru Urun(int h) { return new UrunTuru { h = h, b = (int)UrunOlcu[h, 0], x = UrunOlcu[h, 1], y = UrunOlcu[h, 2], z = UrunOlcu[h, 3] }; }

    static void UrunEkle(UrunAgi a, UrunTuru u, Matrix4x4 m, bool arka)
    {
        if (u.b == 0) a.Kutu(m, new Vector3(u.x, u.y, u.z), u.h, arka);
        else if (u.b == 1) a.Sise(m, u.x, u.y, u.h);
        else a.Konserve(m, u.x, u.y, u.h);
    }

    /// Bir rafı ürünle doldurur. p0: rafın ön sol ucu, boy: raf boyunca yön, ic: rafın içine doğru yön.
    static void RafDoldur(UrunAgi a, Vector3 p0, Vector3 boy, Vector3 ic, float uzunluk, float tavan, System.Random r, int[] cesit)
    {
        float s = 0.02f;
        int son = -1, dene = 0;
        Quaternion yon = Quaternion.LookRotation(ic);
        while (s < uzunluk - 0.1f && dene++ < 200)
        {
            UrunTuru u = Urun(cesit[r.Next(cesit.Length)]);
            if (u.h == son || u.y > tavan) continue;
            son = u.h;
            int yuz = Mathf.Max(1, Mathf.RoundToInt(0.42f / u.En)), kat = u.y * 2f < tavan && u.b != 1 ? 2 : 1;
            for (int i = 0; i < yuz && s + u.En < uzunluk; i++)
            {
                bool bos = r.NextDouble() < 0.1;
                int kt = r.NextDouble() < 0.25 ? 1 : kat;
                for (int d = bos ? 1 : 0; d < 2; d++)
                {
                    int alt = -1;
                    for (int q = 0; q < kt; q++)
                    {
                        Vector3 p = p0 + boy * (s + u.En * 0.5f) + ic * (0.022f + u.Derin * 0.5f + d * (u.Derin + 0.012f) + (float)r.NextDouble() * 0.012f) + Vector3.up * (0.001f + q * u.y);
                        alt = a.AlinabilirEkle(u, p, yon * Quaternion.Euler(0f, (float)(r.NextDouble() - 0.5) * 6f, 0f), false, alt);
                    }
                }
                s += u.En + 0.006f;
            }
            s += 0.012f;
        }
    }

    /// Raftan alınan ürünlerin tek tek ağları.
    static void UrunDeposuKur(GameObject o)
    {
        UrunDeposu d = o.AddComponent<UrunDeposu>();
        int n = UrunOlcu.GetLength(0);
        d.aglar = new Mesh[n]; d.olculer = new Vector3[n]; d.kutuMu = new bool[n];
        for (int i = 0; i < n; i++)
        {
            UrunTuru u = Urun(i);
            UrunAgi a = new UrunAgi();
            UrunEkle(a, u, Matrix4x4.identity, true);
            d.aglar[i] = a.TekAg("TekUrun_" + i);
            d.olculer[i] = new Vector3(u.En, u.y, u.Derin);
            d.kutuMu[i] = u.b == 0;
        }
        d.malzeme = UrunMalzemesi();
    }

    static readonly float[] GRaf = { 0.16f, 0.56f, 0.92f, 1.26f, 1.58f };
    static readonly int[][] GCesit =
    {
        new[] { 27, 28, 29, 30, 31, 32, 33, 34 }, new[] { 27, 28, 29, 30, 33, 34, 32 }, new[] { 0, 10, 5, 7, 9, 11 }, new[] { 1, 2, 3, 39, 4, 6 }, new[] { 20, 21, 22, 23, 24, 25, 26 }, new[] { 7, 8, 9, 11, 37, 38 }
    };

    /// Market rafı (2.3 m'lik parça). Merkezi o, uzunluğu z boyunca.
    static void GondolCiz(ArtciYapi y, UrunAgi a, Vector3 o, int solCesit, int sagCesit, System.Random r)
    {
        Material m = Duz("RafSaci", new Color(0.80f, 0.80f, 0.78f), 0.42f, 0.1f), koyu = Duz("RafAyak", new Color(0.20f, 0.21f, 0.23f), 0.4f, 0.2f), ray = Duz("FiyatRayi", new Color(0.74f, 0.10f, 0.09f), 0.5f), etiket = Duz("FiyatEtiketi", new Color(0.93f, 0.92f, 0.86f), 0.3f);
        const float L = 1.15f, D = 0.46f;
        System.Action<Material, float, float, float, float, float, float, float> k = (mm, x0, x1, y0, y1, z0, z1, p) => y.Kutu(mm, o + new Vector3(Mathf.Min(x0, x1), y0, z0), o + new Vector3(Mathf.Max(x0, x1), y1, z1), p);
        k(m, -0.02f, 0.02f, 0.10f, 1.92f, -L, L, 0f);
        foreach (float z in new[] { -L, L }) k(koyu, -0.035f, 0.035f, 0f, 1.95f, z - 0.02f, z + 0.02f, 0.004f);
        for (int t = 0; t < 2; t++)
        {
            int s = t == 0 ? -1 : 1, c = t == 0 ? solCesit : sagCesit;
            if (c < 0) continue;
            k(koyu, 0f, s * (D - 0.03f), 0f, 0.13f, -L, L, 0f);
            for (int i = 0; i < GRaf.Length; i++)
            {
                float d = i == 0 ? D : D - 0.06f, yy = GRaf[i], tavan = i + 1 < GRaf.Length ? GRaf[i + 1] - yy - 0.04f : 0.32f;
                k(m, s * 0.02f, s * d, yy - 0.026f, yy, -L + 0.02f, L - 0.02f, 0.003f);
                k(ray, s * d, s * (d + 0.006f), yy - 0.038f, yy + 0.004f, -L + 0.02f, L - 0.02f, 0f);
                for (float z = -L + 0.12f; z < L - 0.12f; z += 0.23f + (float)r.NextDouble() * 0.16f) k(etiket, s * (d + 0.005f), s * (d + 0.008f), yy - 0.034f, yy, z, z + 0.065f, 0f);
                RafDoldur(a, o + new Vector3(s * d, yy, -L + 0.03f), Vector3.forward, Vector3.left * s, L * 2f - 0.06f, tavan, r, GCesit[c]);
            }
        }
    }

    /// Yere saçılmış ürünler.
    static GameObject Sacilan(string ad, float x0, float x1, float z0, float z1, int adet, int[] cesit, int tohum, Transform g)
    {
        System.Random r = new System.Random(tohum);
        UrunAgi a = new UrunAgi();
        for (int i = 0; i < adet; i++)
        {
            UrunTuru u = Urun(cesit[r.Next(cesit.Length)]);
            Vector3 p = new Vector3(Mathf.Lerp(x0, x1, (float)r.NextDouble()), 0f, Mathf.Lerp(z0, z1, (float)r.NextDouble()));
            Quaternion don = Quaternion.Euler(0f, (float)r.NextDouble() * 360f, 0f);
            bool dik = r.NextDouble() < 0.15;
            // Yan yatmış: kutunun ön yüzü yukarı bakar, şişe yere yatar (merkezi eksene alınır).
            Quaternion q = dik ? don : don * Quaternion.Euler(90f, 0f, 0f);
            Vector3 yer = p + Vector3.up * (dik ? 0.002f : u.Derin * 0.5f + 0.002f) - (dik ? Vector3.zero : q * Vector3.up * u.y * 0.5f);
            UrunEkle(a, u, Matrix4x4.TRS(yer, q, Vector3.one), true);
        }
        return a.Bitir(ad, g, true);
    }

    /// Plastik el sepeti. Tabanı orijinde, ağzı yukarıda.
    static GameObject SepetAgi(string ad, Vector3 k, float yAci, Transform g, bool kulp)
    {
        ArtciYapi y = new ArtciYapi(ad, g, false);
        Material m = Duz("SepetKirmizi", new Color(0.70f, 0.07f, 0.06f), 0.5f), sy = Duz("SepetSiyah", new Color(0.05f, 0.05f, 0.055f), 0.4f);
        const float X = 0.215f, Z = 0.145f, H = 0.22f;
        y.Kutu(m, new Vector3(-X, 0f, -Z), new Vector3(X, 0.006f, Z));
        for (int i = 0; i <= 4; i++)
        {
            float h = 0.03f + i * 0.045f, b = 1f + h * 0.35f, kal = i == 4 ? 0.028f : 0.014f;
            foreach (float s in new[] { -1f, 1f })
            {
                y.KutuM(m, new Vector3(0f, h, s * Z * b), new Vector3(X * b * 2f, kal, 0.005f));
                y.KutuM(m, new Vector3(s * X * b, h, 0f), new Vector3(0.005f, kal, Z * b * 2f));
            }
        }
        foreach (float s in new[] { -1f, 1f })
        {
            for (int i = 0; i <= 12; i++) { float x = Mathf.Lerp(-X, X, i / 12f); y.Boru(m, 0.003f, 4, new Vector3(x, 0f, s * Z), new Vector3(x * 1.075f, H, s * Z * 1.075f)); }
            for (int i = 0; i <= 8; i++) { float z = Mathf.Lerp(-Z, Z, i / 8f); y.Boru(m, 0.003f, 4, new Vector3(s * X, 0f, z), new Vector3(s * X * 1.075f, H, z * 1.075f)); }
        }
        if (kulp) foreach (float s in new[] { -0.02f, 0.02f }) y.Boru(sy, 0.006f, 8, ArtciYapi.Yuvarla(0.04f, new Vector3(-X * 1.07f, H, s), new Vector3(-X * 0.8f, H + 0.17f, s), new Vector3(X * 0.8f, H + 0.17f, s), new Vector3(X * 1.07f, H, s)));
        GameObject o = y.Bitir(true);
        o.transform.position = k;
        o.transform.rotation = Quaternion.Euler(0f, yAci, 0f);
        return o;
    }

    static void AlisverisArabasi(Vector3 k, float yAci, Transform g)
    {
        ArtciYapi y = new ArtciYapi("AlisverisArabasi", g, false);
        Material c = Duz("ArabaTeli", new Color(0.66f, 0.67f, 0.69f), 0.7f, 0.95f), kr = Duz("SepetKirmizi", new Color(0.70f, 0.07f, 0.06f), 0.5f), tk = Duz("Teker", new Color(0.06f, 0.06f, 0.065f), 0.4f);
        Vector3[] a = { new Vector3(-0.20f, 0.50f, 0.42f), new Vector3(0.20f, 0.50f, 0.42f), new Vector3(0.25f, 0.58f, -0.38f), new Vector3(-0.25f, 0.58f, -0.38f) };
        Vector3[] u = { new Vector3(-0.23f, 0.86f, 0.47f), new Vector3(0.23f, 0.86f, 0.47f), new Vector3(0.28f, 1.00f, -0.42f), new Vector3(-0.28f, 1.00f, -0.42f) };
        for (int i = 0; i < 4; i++)
        {
            int j = (i + 1) % 4, n = i % 2 == 0 ? 9 : 17;
            y.Boru(c, 0.006f, 8, a[i], a[j]);
            y.Boru(c, 0.007f, 8, u[i], u[j]);
            y.Boru(c, 0.006f, 8, a[i], u[i]);
            for (int q = 1; q < 5; q++) y.Boru(c, 0.0022f, 5, Vector3.Lerp(a[i], u[i], q / 5f), Vector3.Lerp(a[j], u[j], q / 5f));
            for (int q = 1; q < n; q++) y.Boru(c, 0.0022f, 5, Vector3.Lerp(a[i], a[j], q / (float)n), Vector3.Lerp(u[i], u[j], q / (float)n));
        }
        for (int q = 1; q < 12; q++) y.Boru(c, 0.0022f, 5, Vector3.Lerp(a[0], a[3], q / 12f), Vector3.Lerp(a[1], a[2], q / 12f));
        for (int q = 1; q < 8; q++) y.Boru(c, 0.0022f, 5, Vector3.Lerp(a[0], a[1], q / 8f), Vector3.Lerp(a[3], a[2], q / 8f));
        foreach (float s in new[] { -1f, 1f })
        {
            y.Boru(c, 0.012f, 10, ArtciYapi.Yuvarla(0.06f, new Vector3(s * 0.22f, 0.13f, 0.40f), new Vector3(s * 0.25f, 0.16f, -0.34f), new Vector3(s * 0.26f, 0.60f, -0.40f), new Vector3(s * 0.27f, 1.04f, -0.50f)));
            foreach (float z in new[] { 0.36f, -0.32f })
            {
                y.Boru(tk, 0.055f, 14, new Vector3(s * 0.235f - 0.014f, 0.055f, z), new Vector3(s * 0.235f + 0.014f, 0.055f, z));
                y.Boru(c, 0.010f, 8, new Vector3(s * 0.235f, 0.055f, z), new Vector3(s * 0.235f, 0.14f, z));
            }
        }
        y.Boru(kr, 0.015f, 10, new Vector3(-0.27f, 1.04f, -0.50f), new Vector3(0.27f, 1.04f, -0.50f));
        y.Boru(c, 0.010f, 8, new Vector3(-0.22f, 0.14f, 0.40f), new Vector3(0.22f, 0.14f, 0.40f));
        y.Carpisma(new Vector3(0f, 0.55f, 0f), new Vector3(0.52f, 1.0f, 0.92f));
        GameObject o = y.Bitir(true);
        o.transform.position = k;
        o.transform.rotation = Quaternion.Euler(0f, yAci, 0f);
        Rigidbody r = o.AddComponent<Rigidbody>();
        r.mass = 14f;
        r.centerOfMass = new Vector3(0f, 0.35f, 0f);
        sarsilacaklar.Add(r);
    }
}
