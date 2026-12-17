// =====================================================================
//  ARTÇI — Ev: açık kırmızı deprem çantası, çantaya konacak 8 eşya ve camgöbeği vurgu
// =====================================================================

using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

public static partial class ArtciSahneKurucu
{
    const string CantaKlasoru = "Assets/Models/ARTCI/DepremCantasi/";

    static Material GolgeMat(string ad, string golgelendirici, Color renk)
    {
        string yol = "Assets/Materials/M_" + ad + ".mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(yol);
        if (m == null) { m = new Material(Shader.Find(golgelendirici)); AssetDatabase.CreateAsset(m, yol); }
        m.SetColor("_Renk", renk);
        EditorUtility.SetDirty(m);
        return m;
    }

    static Material EtiketMat(string doku, float parlaklik)
    {
        Material m = Yuzey("Etiket_" + doku, null, 1f, Color.white, 1f, parlaklik);
        m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(CantaKlasoru + "Etiket_" + doku + ".png"));
        return m;
    }

    static AudioClip Efekt(string ad) { return AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Efekt/" + ad + ".ogg"); }

    /// Bütün alt ağların, kökün yerelindeki sınırı.
    static Bounds YerelSinir(GameObject g)
    {
        Bounds s = new Bounds();
        bool ilk = true;
        foreach (MeshFilter f in g.GetComponentsInChildren<MeshFilter>())
        {
            Bounds m = f.sharedMesh.bounds;
            for (int k = 0; k < 8; k++)
            {
                Vector3 w = g.transform.InverseTransformPoint(f.transform.TransformPoint(m.center + Vector3.Scale(m.extents, new Vector3((k & 1) * 2 - 1, (k & 2) - 1, (k & 4) / 2 - 1))));
                if (ilk) { s = new Bounds(w, Vector3.zero); ilk = false; } else s.Encapsulate(w);
            }
        }
        return s;
    }

    // =================================================================
    //  Camgöbeği vurgu
    // =================================================================
    /// Eşyanın bütün ağlarını yumuşak normalli tek kabukta birleştirir; kabuk yalnızca görev sürerken görünür.
    static EsyaVurgusu VurguKur(GameObject g, Gorev once, params Gorev[] gorevler)
    {
        List<Vector3> v = new List<Vector3>(), n = new List<Vector3>();
        List<int> t = new List<int>();
        foreach (MeshFilter f in g.GetComponentsInChildren<MeshFilter>())
        {
            if (f.GetComponent<MeshRenderer>() == null || f.name.StartsWith("Etiket") || f.sharedMesh == null) continue;
            Matrix4x4 d = g.transform.worldToLocalMatrix * f.transform.localToWorldMatrix;
            Vector3[] fv = f.sharedMesh.vertices, fn = f.sharedMesh.normals;
            int bas = v.Count;
            for (int i = 0; i < fv.Length; i++) { v.Add(d.MultiplyPoint3x4(fv[i])); n.Add(d.MultiplyVector(fn[i]).normalized); }
            foreach (int i in f.sharedMesh.triangles) t.Add(bas + i);
        }
        // Aynı yerdeki köşelerin normali ortak olsun; yoksa çizgi köşelerde kopar.
        Dictionary<Vector3Int, int> yer = new Dictionary<Vector3Int, int>();
        List<Vector3> kv = new List<Vector3>(), kn = new List<Vector3>();
        int[] es = new int[v.Count];
        for (int i = 0; i < v.Count; i++)
        {
            Vector3Int k = Vector3Int.RoundToInt(v[i] * 8000f);
            int o;
            if (!yer.TryGetValue(k, out o)) { o = kv.Count; yer[k] = o; kv.Add(v[i]); kn.Add(Vector3.zero); }
            kn[o] += n[i];
            es[i] = o;
        }
        List<int> kt = new List<int>();
        for (int i = 0; i < t.Count; i += 3)
        {
            int a = es[t[i]], b = es[t[i + 1]], c = es[t[i + 2]];
            if (a != b && b != c && a != c) { kt.Add(a); kt.Add(b); kt.Add(c); }
        }
        Mesh m = new Mesh { name = g.name + "_Vurgu" };
        if (kv.Count > 65000) m.indexFormat = IndexFormat.UInt32;
        m.SetVertices(kv);
        m.SetNormals(kn.Select(q => q.sqrMagnitude > 1e-6f ? q.normalized : Vector3.up).ToList());
        m.SetTriangles(kt, 0);
        m.RecalculateBounds();
        ArtciYapi.AgKaydet(m);
        Transform tr = Bos("Vurgu", g.transform, Vector3.zero, Quaternion.identity);
        tr.gameObject.AddComponent<MeshFilter>().sharedMesh = m;
        MeshRenderer mr = tr.gameObject.AddComponent<MeshRenderer>();
        mr.sharedMaterial = GolgeMat("Vurgu", "ARTCI/Vurgu", new Color(0.157f, 0.843f, 1f));
        mr.shadowCastingMode = ShadowCastingMode.Off;
        mr.receiveShadows = false;
        mr.enabled = false;
        EsyaVurgusu e = tr.gameObject.AddComponent<EsyaVurgusu>();
        e.kabuk = mr;
        e.once = once;
        e.gorevler = gorevler;
        return e;
    }

    /// Görünürlüğünü sahibi olan scriptin yönettiği vurgu kabuğu.
    static Renderer VurguKabugu(GameObject g)
    {
        EsyaVurgusu e = VurguKur(g, null);
        Renderer r = e.kabuk;
        Object.DestroyImmediate(e);
        return r;
    }

    // =================================================================
    //  Çantaya konacak 8 eşya
    // =================================================================
    static void EtiketLevha(Transform ebeveyn, string doku, Vector3 yer, Vector2 boyut, Vector3 aci, float parlaklik = 0.45f)
    {
        GameObject q = GameObject.CreatePrimitive(PrimitiveType.Quad);
        Object.DestroyImmediate(q.GetComponent<Collider>());
        q.name = "Etiket_" + doku;
        q.transform.SetParent(ebeveyn, false);
        q.transform.localPosition = yer;
        q.transform.localRotation = Quaternion.Euler(aci);
        q.transform.localScale = new Vector3(boyut.x, boyut.y, 1f);
        MeshRenderer r = q.GetComponent<MeshRenderer>();
        r.sharedMaterial = EtiketMat(doku, parlaklik);
        r.shadowCastingMode = ShadowCastingMode.Off;
    }

    /// Silindire sarılan etiket: doku bir tur döner.
    static void EtiketSar(ArtciYapi y, string doku, float r, float y0, float y1)
    {
        const int N = 48;
        Vector3[,] p = new Vector3[2, N];
        for (int i = 0; i < 2; i++)
            for (int k = 0; k < N; k++)
            {
                float a = k * Mathf.PI * 2f / N;
                p[i, k] = new Vector3(Mathf.Cos(a) * r, i == 0 ? y0 : y1, Mathf.Sin(a) * r);
            }
        float cevre = 2f * N * r * Mathf.Sin(Mathf.PI / N);
        y.Izgara(EtiketMat(doku, 0.6f), p, true, new Vector2(1f / cevre, 1f / (y1 - y0)));
    }

    static CantaEsyasi CantaEsyasiYap(GameObject g, string esyaAdi, string belirtme, string yeri, float kutle, Vector3 elAcisi, Gorev gorev)
    {
        Bounds s = YerelSinir(g);
        BoxCollider b = g.AddComponent<BoxCollider>();
        b.center = s.center; b.size = s.size;
        Rigidbody r = g.AddComponent<Rigidbody>();
        r.mass = kutle;
        r.interpolation = RigidbodyInterpolation.Interpolate;
        r.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
        sarsilacaklar.Add(r);
        CantaEsyasi e = g.AddComponent<CantaEsyasi>();
        e.esyaAdi = e.kisaAd = esyaAdi;
        e.ad = belirtme;
        e.yeri = yeri;
        e.elAcisi = elAcisi;
        // Eşyanın ortası avucun hizasına gelsin.
        e.elKonumu = new Vector3(0.20f, -0.20f, 0.50f) - Quaternion.Euler(elAcisi) * s.center;
        Tutulur(g, null, b);
        VurguKur(g, null, gorev);
        return e;
    }

    static GameObject KokNesne(string ad, Vector3 k, float yAci, Transform g)
    {
        GameObject o = new GameObject(ad);
        o.transform.SetParent(g, false);
        o.transform.SetPositionAndRotation(k, Quaternion.Euler(0f, yAci, 0f));
        return o;
    }

    /// 1,5 litrelik su şişesi: ince çeperli şeffaf gövde, sarılı etiket, vidalı kapak.
    static CantaEsyasi SuSisesi(Vector3 k, float yAci, Gorev gorev, Transform g)
    {
        GameObject o = KokNesne("Canta_Su", k, yAci, g);
        Material pet = Saydam("PetSise", new Color(0.72f, 0.88f, 0.96f, 0.30f), 0.95f, false), kapak = Duz("SuKapagi", new Color(0.05f, 0.22f, 0.62f), 0.55f);
        ArtciYapi y = new ArtciYapi("Sise", o.transform, false);
        List<Vector2> p = new List<Vector2> { new Vector2(0f, 0.006f), new Vector2(0.026f, 0.003f), new Vector2(0.034f, 0f), new Vector2(0.042f, 0.006f), new Vector2(0.0445f, 0.016f) };
        for (int i = 0; i < 5; i++) { float q = 0.028f + i * 0.015f; p.Add(new Vector2(0.0445f, q)); p.Add(new Vector2(0.0418f, q + 0.005f)); p.Add(new Vector2(0.0445f, q + 0.010f)); }
        p.AddRange(new[] { new Vector2(0.0440f, 0.112f), new Vector2(0.0440f, 0.200f), new Vector2(0.0448f, 0.206f), new Vector2(0.0440f, 0.222f), new Vector2(0.0385f, 0.246f), new Vector2(0.0285f, 0.268f), new Vector2(0.0185f, 0.284f), new Vector2(0.0140f, 0.292f), new Vector2(0.0135f, 0.302f) });
        y.Torna(pet, Vector3.zero, 48, 1f, p.ToArray());
        EtiketSar(y, "Su", 0.0447f, 0.114f, 0.198f);
        y.Torna(kapak, Vector3.zero, 36, 1f, new Vector2(0.0178f, 0.294f), new Vector2(0.0178f, 0.297f), new Vector2(0.0158f, 0.2985f), new Vector2(0.0158f, 0.312f), new Vector2(0.0148f, 0.3145f), new Vector2(0f, 0.3150f));
        y.Bitir(true);
        return CantaEsyasiYap(o, "Su", "Suyu", "mutfak masası", 1.5f, new Vector3(0f, 150f, 0f), gorev);
    }

    static CantaEsyasi Konserve(Vector3 k, float yAci, Gorev gorev, Transform g)
    {
        GameObject o = KokNesne("Canta_Konserve", k, yAci, g);
        ArtciYapi y = new ArtciYapi("Kutu", o.transform, false);
        Material tn = Duz("Teneke", new Color(0.76f, 0.76f, 0.77f), 0.78f, 1f);
        y.Torna(tn, Vector3.zero, 48, 1f, new Vector2(0f, 0.003f), new Vector2(0.033f, 0.003f), new Vector2(0.0345f, 0f), new Vector2(0.0378f, 0f), new Vector2(0.0382f, 0.003f), new Vector2(0.0365f, 0.0055f), new Vector2(0.0365f, 0.1045f),
            new Vector2(0.0382f, 0.107f), new Vector2(0.0378f, 0.110f), new Vector2(0.0350f, 0.110f), new Vector2(0.0343f, 0.1065f), new Vector2(0.0300f, 0.1062f), new Vector2(0.0290f, 0.1072f), new Vector2(0.0280f, 0.1062f), new Vector2(0f, 0.1062f));
        EtiketSar(y, "Konserve", 0.03685f, 0.0065f, 0.1035f);
        y.Torna(tn, new Vector3(0f, 0.1066f, 0.016f), 16, 1f, new Vector2(0.004f, 0f), new Vector2(0.004f, 0.0014f), new Vector2(0f, 0.0016f));
        y.Kutu(tn, new Vector3(-0.0075f, 0.1068f, -0.012f), new Vector3(0.0075f, 0.1080f, 0.018f), 0.0004f);
        y.Bitir(true);
        return CantaEsyasiYap(o, "Konserve", "Konserveyi", "mutfak tezgâhı", 0.45f, new Vector3(0f, 125f, 0f), gorev);
    }

    static CantaEsyasi IlkYardim(Vector3 k, float yAci, Gorev gorev, Transform g)
    {
        GameObject o = KokNesne("Canta_IlkYardim", k, yAci, g);
        Material yesil = Yuzey("IlkYardimKumas", "Doku_Keten", 0.10f, new Color(0.02f, 0.40f, 0.20f), 0.8f, 0.3f), fer = Duz("FermuarSiyah", new Color(0.03f, 0.03f, 0.03f), 0.45f), kr = Duz("Krom", new Color(0.82f, 0.83f, 0.85f), 0.92f, 1f);
        ArtciYapi y = new ArtciYapi("Canta", o.transform, false);
        y.Kutu(yesil, new Vector3(-0.115f, 0f, -0.040f), new Vector3(0.115f, 0.160f, -0.0015f), 0.014f);
        y.Kutu(yesil, new Vector3(-0.115f, 0f, 0.0015f), new Vector3(0.115f, 0.160f, 0.040f), 0.014f);
        y.Kutu(fer, new Vector3(-0.1125f, 0.0025f, -0.005f), new Vector3(0.1125f, 0.1575f, 0.005f), 0.003f);
        y.Kutu(kr, new Vector3(0.060f, 0.1570f, -0.004f), new Vector3(0.078f, 0.1625f, 0.004f), 0.0015f);
        y.Boru(fer, 0.005f, 12, ArtciYapi.Yuvarla(0.018f, new Vector3(-0.045f, 0.156f, 0f), new Vector3(-0.045f, 0.186f, 0f), new Vector3(0.045f, 0.186f, 0f), new Vector3(0.045f, 0.156f, 0f)));
        y.Bitir(true);
        EtiketLevha(o.transform, "Hac", new Vector3(0f, 0.094f, 0.0404f), new Vector2(0.085f, 0.085f), new Vector3(0f, 180f, 0f));
        EtiketLevha(o.transform, "IlkYardim", new Vector3(0f, 0.032f, 0.0404f), new Vector2(0.12f, 0.0234f), new Vector3(0f, 180f, 0f));
        EtiketLevha(o.transform, "Hac", new Vector3(0f, 0.085f, -0.0404f), new Vector2(0.085f, 0.085f), Vector3.zero);
        return CantaEsyasiYap(o, "İlk yardım çantası", "İlk yardım çantasını", "banyo", 0.7f, new Vector3(0f, 190f, 0f), gorev);
    }

    static CantaEsyasi Ilac(Vector3 k, float yAci, Gorev gorev, Transform g)
    {
        GameObject o = KokNesne("Canta_Ilac", k, yAci, g);
        Material kart = Duz("IlacKarton", new Color(0.93f, 0.94f, 0.95f), 0.45f);
        ArtciYapi y = new ArtciYapi("Kutu", o.transform, false);
        y.Kutu(kart, new Vector3(-0.055f, 0f, -0.014f), new Vector3(0.055f, 0.055f, 0.014f), 0.0006f);
        y.Bitir(true);
        EtiketLevha(o.transform, "Ilac", new Vector3(0f, 0.0275f, 0.0142f), new Vector2(0.1088f, 0.0538f), new Vector3(0f, 180f, 0f));
        EtiketLevha(o.transform, "Ilac", new Vector3(0f, 0.0275f, -0.0142f), new Vector2(0.1088f, 0.0538f), Vector3.zero);
        EtiketLevha(o.transform, "IlacYan", new Vector3(0f, 0.0552f, 0f), new Vector2(0.1088f, 0.0268f), new Vector3(90f, 180f, 0f));
        return CantaEsyasiYap(o, "İlaç", "İlacı", "yatak odası", 0.05f, new Vector3(0f, 195f, 0f), gorev);
    }

    static CantaEsyasi Pil(Vector3 k, float yAci, Gorev gorev, Transform g)
    {
        GameObject o = KokNesne("Canta_Pil", k, yAci, g);
        Material kart = Duz("PilKarton", new Color(0.90f, 0.62f, 0.08f), 0.4f), metal = Duz("Krom", new Color(0.82f, 0.83f, 0.85f), 0.92f, 1f);
        // Yatık kartonet: üstünde dört pil
        ArtciYapi y = new ArtciYapi("Kartonet", o.transform, false);
        y.Kutu(kart, new Vector3(-0.05f, 0f, -0.0625f), new Vector3(0.05f, 0.0012f, 0.0625f), 0.0003f);
        y.Bitir(true);
        EtiketLevha(o.transform, "Pil", new Vector3(0f, 0.0015f, 0f), new Vector2(0.0996f, 0.1246f), new Vector3(90f, 0f, 0f));
        for (int i = 0; i < 4; i++)
        {
            Transform p = Bos("Pil" + i, o.transform, new Vector3(-0.0285f + i * 0.019f, 0.0088f, -0.044f), Quaternion.Euler(90f, 0f, 0f));
            ArtciYapi q = new ArtciYapi("PilAgi", p, false);
            q.Torna(metal, Vector3.zero, 24, 1f, new Vector2(0f, 0f), new Vector2(0.0066f, 0f), new Vector2(0.0070f, 0.0006f));
            EtiketSar(q, "PilGovde", 0.0072f, 0.0006f, 0.0478f);
            q.Torna(metal, Vector3.zero, 24, 1f, new Vector2(0.0070f, 0.0478f), new Vector2(0.0064f, 0.0486f), new Vector2(0.0028f, 0.0486f), new Vector2(0.0026f, 0.0502f), new Vector2(0f, 0.0504f));
            q.Bitir(true);
        }
        Material blister = Saydam("Blister", new Color(0.90f, 0.95f, 1f, 0.16f), 0.96f, false);
        ArtciYapi bl = new ArtciYapi("Etiket_Blister", o.transform, false);
        bl.Kutu(blister, new Vector3(-0.041f, 0.0012f, -0.048f), new Vector3(0.041f, 0.0172f, 0.010f), 0.004f);
        bl.Bitir(true, false);
        return CantaEsyasiYap(o, "Yedek pil", "Pilleri", "salon, TV ünitesi", 0.12f, new Vector3(-55f, 0f, 0f), gorev);
    }

    static CantaEsyasi ModelEsya(string ad, string model, string esyaAdi, string belirtme, string yeri, Vector3 k, float yAci, float kutle, Vector3 elAcisi, Gorev gorev, Transform g)
    {
        GameObject o = KokNesne(ad, k, yAci, g);
        GameObject m = ModelParcasi(model, o.transform, Vector3.zero);
        m.transform.localPosition = new Vector3(0f, -m.GetComponentInChildren<MeshFilter>().sharedMesh.bounds.min.y, 0f);
        return CantaEsyasiYap(o, esyaAdi, belirtme, yeri, kutle, elAcisi, gorev);
    }

    // =================================================================
    //  Açık kırmızı deprem çantası
    // =================================================================
    static Material CantaKirmizi(Material kaynak)
    {
        string yol = CantaKlasoru + "M_DepremCantasi.mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(yol);
        if (m == null) { m = new Material(kaynak); AssetDatabase.CreateAsset(m, yol); }
        m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(CantaKlasoru + "DepremCantasi_Renk.png"));
        m.SetColor("_BaseColor", Color.white);
        m.SetFloat("_Cull", 0f);
        EditorUtility.SetDirty(m);
        return m;
    }

    static AfetCantasi DepremCantasiKur(Vector3 konum, float yAci, Gorev gorev, Gorev alma, CantaEsyasi[] esyalar, Transform g)
    {
        GameObject kok = KokNesne("DepremCantasi", konum, yAci, g);
        GameObject kaynak = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/ARTCI/Prefablar/Model_SirtCantasi.prefab");
        Mesh kay = kaynak.GetComponentInChildren<MeshFilter>().sharedMesh;
        Material kirmizi = CantaKirmizi(kaynak.GetComponentInChildren<MeshRenderer>().sharedMaterial), astar = Yuzey("CantaAstari", "Doku_Keten", 0.14f, new Color(0.16f, 0.17f, 0.19f), 0.8f, 0.15f), fer = Duz("Krom", new Color(0.82f, 0.83f, 0.85f), 0.92f, 1f);
        astar.SetFloat("_Cull", 0f);

        // Kapalı hâli
        Transform kap = Bos("Kapali", kok.transform, Vector3.zero, Quaternion.identity);
        kap.gameObject.AddComponent<MeshFilter>().sharedMesh = kay;
        kap.gameObject.AddComponent<MeshRenderer>().sharedMaterial = kirmizi;

        // Açık hâli: fermuar ağzı elips boyunca kesilir, içine astar yapılır.
        Transform ac = Bos("Acik", kok.transform, Vector3.zero, Quaternion.identity);
        Vector2 mr = new Vector2(-0.008f, 0.060f), rr = new Vector2(0.112f, 0.050f);
        List<Vector3> kenar = new List<Vector3>();
        GovdeYap("Govde", ac, AgizKes(kay, mr, rr, 0.27f, kenar), kirmizi);

        const int N = 56;
        Vector3[] agiz = new Vector3[N];
        for (int i = 0; i < N; i++)
        {
            float a = i * Mathf.PI * 2f / N;
            Vector2 yon = new Vector2(Mathf.Cos(a) * rr.x, Mathf.Sin(a) * rr.y) + mr;
            Vector3 en = kenar.OrderBy(q => (new Vector2(q.x, q.z) - yon).sqrMagnitude).Take(3).OrderByDescending(q => q.y).First();
            agiz[i] = new Vector3(yon.x, en.y, yon.y);
        }
        for (int t = 0; t < 2; t++)
        {
            float[] h = agiz.Select(q => q.y).ToArray();
            for (int i = 0; i < N; i++) agiz[i].y = (h[(i + N - 1) % N] + h[i] * 2f + h[(i + 1) % N]) * 0.25f;
        }
        ArtciYapi y = new ArtciYapi("Ic", ac, false);
        float[] asagi = { 0f, 0.02f, 0.07f, 0.15f, 0.26f, 0.262f }, genis = { 1f, 0.99f, 1.04f, 1.10f, 1.08f, 0f };
        Vector3[,] p = new Vector3[asagi.Length, N];
        for (int r = 0; r < asagi.Length; r++)
            for (int i = 0; i < N; i++)
            {
                Vector3 q = agiz[i];
                float yy = r < 2 ? q.y - asagi[r] : Mathf.Lerp(q.y, 0.40f, Mathf.Min(1f, r * 0.4f)) - asagi[r];
                p[r, i] = new Vector3(mr.x + (q.x - mr.x) * genis[r], yy, mr.y + (q.z - mr.y) * genis[r]);
            }
        y.Izgara(astar, p, true, Vector2.one);
        Vector3[] hal = new Vector3[N + 1];
        for (int i = 0; i <= N; i++) hal[i] = agiz[i % N] + Vector3.up * 0.0005f;
        y.Boru(Duz("FermuarSiyah", new Color(0.03f, 0.03f, 0.03f), 0.45f), 0.0052f, 10, hal);
        // Fermuar dişleri ve sürgüsü
        for (int i = 0; i < N * 2; i++)
        {
            Vector3 a = agiz[i / 2], b = agiz[(i / 2 + 1) % N], c = (i & 1) == 0 ? a : (a + b) * 0.5f;
            y.KutuM(fer, c + Vector3.up * 0.0052f, new Vector3(0.0032f, 0.0022f, 0.0032f), 0.0004f);
        }
        y.KutuM(fer, agiz[0] + new Vector3(0f, 0.008f, 0f), new Vector3(0.011f, 0.006f, 0.014f), 0.002f);
        y.Bitir(true);

        BoxCollider bc = kok.AddComponent<BoxCollider>();
        bc.center = new Vector3(0f, 0.21f, 0.01f); bc.size = new Vector3(0.34f, 0.42f, 0.32f);
        Rigidbody rb = kok.AddComponent<Rigidbody>();
        rb.mass = 3f;
        rb.isKinematic = true;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;      // dik asılır, dik durur
        AfetCantasi c0 = kok.AddComponent<AfetCantasi>();
        c0.ad = "Deprem çantanı";
        c0.kisaAd = "Deprem çantası";
        c0.gorev = gorev;
        c0.almaGorevi = alma;
        c0.esyalar = esyalar;
        c0.agiz = Bos("Agiz", kok.transform, new Vector3(mr.x, 0.43f, mr.y), Quaternion.identity);
        c0.acikGorsel = ac.gameObject;
        c0.kapaliGorsel = kap.gameObject;
        Transform ht = Bos("HedefHalka", kok.transform, new Vector3(mr.x, 0.455f, mr.y), Quaternion.identity);
        ht.localScale = new Vector3(1f, 1f, 0.62f);
        c0.hedefHalka = HalkaYap(ht.gameObject, 0.175f, 0.030f, 0f, 0.10f, GolgeMat("Halka_Camgobegi", "ARTCI/Halka", new Color(0.16f, 0.84f, 1f, 1f)));
        c0.fermuarSesi = Efekt("fermuar");
        c0.koymaSesi = Efekt("esyakoy_1");
        c0.kumasSesi = Efekt("cantatak");
        c0.kulp = Bos("Kulp", kok.transform, new Vector3(0.003f, 0.462f, 0.004f), Quaternion.identity);
        c0.solda = true;
        Tutulur(kok, c0.kulp, bc).trackRotation = false;
        VurguKur(kap.gameObject, null, alma).tahliyede = true;
        return c0;
    }

    static void GovdeYap(string ad, Transform ebeveyn, Mesh m, Material mal)
    {
        m.name = "DepremCantasi_" + ad;
        ArtciYapi.AgKaydet(m);
        Transform t = Bos(ad, ebeveyn, Vector3.zero, Quaternion.identity);
        t.gameObject.AddComponent<MeshFilter>().sharedMesh = m;
        t.gameObject.AddComponent<MeshRenderer>().sharedMaterial = mal;
    }

    /// Ağın, y0'ın üstünde kalan dik elips silindirinin içindeki parçasını keser atar; kesim çizgisini kenar'a yazar.
    static Mesh AgizKes(Mesh m, Vector2 mr, Vector2 rr, float y0, List<Vector3> kenar)
    {
        Vector3[] v = m.vertices, n = m.normals;
        Vector4[] tg = m.tangents;
        Vector2[] u = m.uv;
        int[] t = m.triangles;
        List<Vector3> A = new List<Vector3>(), B = new List<Vector3>();
        List<Vector4> C = new List<Vector4>();
        List<Vector2> D = new List<Vector2>();
        System.Func<Vector3, float> f = q => q.y < y0 ? 1f : Mathf.Sqrt((q.x - mr.x) * (q.x - mr.x) / (rr.x * rr.x) + (q.z - mr.y) * (q.z - mr.y) / (rr.y * rr.y)) - 1f;
        var cp = new List<(Vector3 v, Vector3 n, Vector4 t, Vector2 u)>();
        for (int i = 0; i < t.Length; i += 3)
        {
            cp.Clear();
            for (int k = 0; k < 3; k++)
            {
                int a = t[i + k], b = t[i + (k + 1) % 3];
                float da = f(v[a]), db = f(v[b]);
                if (da >= 0f) cp.Add((v[a], n[a], tg[a], u[a]));
                if (da >= 0f == db >= 0f) continue;
                float s = da / (da - db);
                Vector3 w = Vector3.Lerp(v[a], v[b], s);
                kenar.Add(w);
                Vector4 q4 = Vector4.Lerp(tg[a], tg[b], s); q4.w = tg[a].w;
                cp.Add((w, Vector3.Slerp(n[a], n[b], s).normalized, q4, Vector2.Lerp(u[a], u[b], s)));
            }
            for (int k = 2; k < cp.Count; k++)
                foreach (int j in new[] { 0, k - 1, k }) { A.Add(cp[j].v); B.Add(cp[j].n); C.Add(cp[j].t); D.Add(cp[j].u); }
        }
        Mesh r = new Mesh();
        if (A.Count > 65000) r.indexFormat = IndexFormat.UInt32;
        r.SetVertices(A); r.SetNormals(B); r.SetTangents(C); r.SetUVs(0, D);
        r.SetTriangles(Enumerable.Range(0, A.Count).ToArray(), 0);
        r.RecalculateBounds();
        return r;
    }

    /// Dış kapının yanındaki alçak sıra ve üstündeki 0/8 panosu.
    static AfetCantasi CantaIstasyonu(Gorev gorev, Gorev alma, CantaEsyasi[] esyalar, Transform g)
    {
        Material mese = Yuzey("MutfakMese", "Doku_Mese", 1.83f, Color.white, 0.7f, 0.7f), lake = Duz("MutfakLake", new Color(0.93f, 0.93f, 0.91f), 0.62f);
        ArtciYapi d = new ArtciYapi("CantaSirasi", g, false);
        const float Z0 = 2.92f, Z1 = 3.92f, ZM = (Z0 + Z1) * 0.5f;
        d.Kutu(mese, V(-0.12f, 0.43f, Z0), V(0.298f, 0.465f, Z1), 0.005f);
        d.Kutu(lake, V(-0.095f, 0f, Z0 + 0.03f), V(0.285f, 0.43f, Z0 + 0.055f), 0.003f);
        d.Kutu(lake, V(-0.095f, 0f, Z1 - 0.055f), V(0.285f, 0.43f, Z1 - 0.03f), 0.003f);
        d.Kutu(lake, V(-0.095f, 0.14f, Z0 + 0.05f), V(0.285f, 0.162f, Z1 - 0.05f), 0.003f);
        d.Kutu(lake, V(0.270f, 0.16f, Z0 + 0.05f), V(0.285f, 0.43f, Z1 - 0.05f));
        d.Carpisma(V(0.09f, 0.232f, ZM), new Vector3(0.42f, 0.465f, Z1 - Z0));
        d.Bitir();
        AfetCantasi c = DepremCantasiKur(V(0.075f, 0.466f, ZM), -90f, gorev, alma, esyalar, g);

        // Duvar panosu: büyük sayaç ve liste
        Transform p = Bos("CantaPanosu", g, V(0.294f, 1.58f, ZM), Quaternion.Euler(0f, 90f, 0f));
        Levha("Cerceve", p, new Vector3(0f, 0f, 0.004f), new Vector2(0.98f, 0.94f), 0.03f, Duz("PanoCerceve", new Color(0.10f, 0.11f, 0.12f), 0.5f), 0.012f);
        Levha("Arka", p, new Vector3(0f, 0f, -0.003f), new Vector2(0.95f, 0.91f), 0.022f, ArayuzMat("CantaPano", new Color(0.045f, 0.065f, 0.095f)), 0.004f);
        Levha("Serit", p, new Vector3(0f, 0.375f, -0.006f), new Vector2(0.91f, 0.12f), 0.016f, ArayuzMat("CantaSerit", new Color(0.70f, 0.075f, 0.065f)), 0.004f);
        YerelYazi("Baslik", "DEPREM ÇANTASI", p, new Vector3(0f, 0.375f, -0.010f), 0.0118f, Color.white, TextAnchor.MiddleCenter);
        c.sayacYazisi = YerelYazi("Sayac", "0 / " + esyalar.Length, p, new Vector3(0f, 0.195f, -0.010f), 0.034f, Color.white, TextAnchor.MiddleCenter);
        c.liste = new TMPro.TextMeshPro[esyalar.Length];
        for (int i = 0; i < esyalar.Length; i++)
            c.liste[i] = YerelYazi("Esya_" + i, esyalar[i].esyaAdi, p, new Vector3(-0.42f, 0.035f - i * 0.0605f, -0.010f), 0.0070f, Color.white, TextAnchor.MiddleLeft);
        return c;
    }
}
