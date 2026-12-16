// =====================================================================
//  ARTÇI — Tutulup taşınan eşyalar, açılan dolaplar ve ışık anahtarları
// =====================================================================

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using Object = UnityEngine.Object;

public static partial class ArtciSahneKurucu
{
    /// Eşyanın ekranda görünen adı ("... al") ve kısa adı.
    static readonly Dictionary<string, string[]> esyaAdlari = new Dictionary<string, string[]>
    {
        { "Model_Sandalye", new[] { "Sandalyeyi", "Sandalye" } }, { "Model_EvSandalyesi", new[] { "Sandalyeyi", "Sandalye" } },
        { "Model_Vazo_1", new[] { "Vazoyu", "Vazo" } }, { "Model_Vazo_2", new[] { "Vazoyu", "Vazo" } }, { "Model_Sukulent", new[] { "Saksıyı", "Saksı" } },
        { "Model_Televizyon", new[] { "Televizyonu", "Televizyon" } }, { "Model_MasaLambasi", new[] { "Masa lambasını", "Masa lambası" } },
        { "Model_CalarSaat", new[] { "Çalar saati", "Çalar saat" } }, { "Model_KesmeTahtasi", new[] { "Kesme tahtasını", "Kesme tahtası" } },
        { "Model_Sepet", new[] { "Sepeti", "Sepet" } }, { "Model_Temizlik_1", new[] { "Şişeyi", "Şişe" } }, { "Model_Temizlik_2", new[] { "Şişeyi", "Şişe" } },
        { "Model_Temizlik_3", new[] { "Şişeyi", "Şişe" } }, { "Model_AletCantasi", new[] { "Alet çantasını", "Alet çantası" } },
        { "Model_Cerceve_1", new[] { "Tabloyu", "Tablo" } }, { "Model_Cerceve_2", new[] { "Tabloyu", "Tablo" } }, { "Model_Cerceve_3", new[] { "Tabloyu", "Tablo" } },
        { "Model_DuvarSaati", new[] { "Duvar saatini", "Duvar saati" } }, { "Model_Ayna", new[] { "Aynayı", "Ayna" } }, { "Model_Koli", new[] { "Ağır koliyi", "Koli" } },
        { "Model_Tencere", new[] { "Tencereyi", "Tencere" } }
    };

    /// Eşyayı elle alınıp taşınabilir yapar: masaüstünde fizikle süzülür, VR'da elle kavranır.
    static ElNesnesi ElleTasinir(GameObject g, string ad, string kisa, bool ikiElli = false, bool yerdeSurukle = false)
    {
        ElNesnesi e = g.AddComponent<ElNesnesi>();
        e.ad = ad;
        e.kisaAd = kisa;
        e.fiziksel = true;
        e.ikiElli = ikiElli;
        e.yerdeSurukle = yerdeSurukle;
        Tutulur(g, null, g.GetComponents<Collider>());
        return e;
    }

    // =================================================================
    //  Biçime oturan çarpışma
    // =================================================================
    static readonly Dictionary<string, Mesh> disbukeyler = new Dictionary<string, Mesh>();

    /// Ağın dışbükey kabuğu: 80 yöndeki uç noktalar yeter. y0..y1 arasındaki noktalar kullanılır.
    static Mesh DisbukeyAg(Mesh m, float y0 = -99f, float y1 = 99f)
    {
        string an = m.name + m.vertexCount + "_" + y0.ToString("0.00") + "_" + y1.ToString("0.00");
        Mesh h;
        if (disbukeyler.TryGetValue(an, out h) && h != null) return h;
        Vector3[] v = m.vertices;
        const int N = 80;
        List<Vector3> uc = new List<Vector3>();
        for (int i = 0; i < N; i++)
        {
            float y = 1f - 2f * (i + 0.5f) / N, r = Mathf.Sqrt(1f - y * y), a = i * 2.39996f;
            Vector3 d = new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r);
            float en = float.NegativeInfinity; int k = -1;
            for (int n = 0; n < v.Length; n++)
            {
                if (v[n].y < y0 || v[n].y > y1) continue;
                float s = Vector3.Dot(v[n], d);
                if (s > en) { en = s; k = n; }
            }
            if (k >= 0 && !uc.Contains(v[k])) uc.Add(v[k]);
        }
        if (uc.Count < 4) return null;
        h = new Mesh();
        h.name = "Kabuk_" + an;
        h.SetVertices(uc);
        int[] t = new int[(uc.Count - 2) * 3];
        for (int i = 0; i < uc.Count - 2; i++) { t[i * 3] = 0; t[i * 3 + 1] = i + 1; t[i * 3 + 2] = i + 2; }
        h.SetTriangles(t, 0);
        h.RecalculateBounds();
        ArtciYapi.AgKaydet(h);
        disbukeyler[an] = h;
        return h;
    }

    static void KabukEkle(GameObject g, Mesh kabuk)
    {
        if (kabuk == null) { g.AddComponent<BoxCollider>(); return; }
        MeshCollider c = g.AddComponent<MeshCollider>();
        c.sharedMesh = null;
        c.sharedMesh = kabuk;
        c.convex = true;
    }

    /// Eşyanın gerçek biçimine oturan çarpışma. Sandalyede ayak, oturak ve arkalık ayrıdır: yana devrilince havada durmaz.
    static void BicimeOturt(GameObject g, string model)
    {
        Mesh m = g.GetComponent<MeshFilter>().sharedMesh;
        if (!model.Contains("Sandalye")) { KabukEkle(g, DisbukeyAg(m)); return; }
        Bounds b = m.bounds;
        const float OTUR = 0.40f;
        KabukEkle(g, DisbukeyAg(m, OTUR, 0.53f));
        KabukEkle(g, DisbukeyAg(m, 0.53f, 99f));
        Vector3[] v = m.vertices;
        for (int i = 0; i < 4; i++)
        {
            float sx = (i & 1) == 0 ? -1f : 1f, sz = (i & 2) == 0 ? -1f : 1f;
            Vector3 mn = Vector3.one * 99f, mx = Vector3.one * -99f;
            for (int n = 0; n < v.Length; n++)
            {
                if (v[n].y > 0.10f || (v[n].x - b.center.x) * sx < 0f || (v[n].z - b.center.z) * sz < 0f) continue;
                mn = Vector3.Min(mn, v[n]); mx = Vector3.Max(mx, v[n]);
            }
            if (mn.x > 90f) continue;
            BoxCollider c = g.AddComponent<BoxCollider>();
            c.center = new Vector3((mn.x + mx.x) * 0.5f, OTUR * 0.5f, (mn.z + mx.z) * 0.5f);
            c.size = new Vector3(Mathf.Clamp(mx.x - mn.x, 0.03f, 0.07f), OTUR, Mathf.Clamp(mx.z - mn.z, 0.03f, 0.07f));
        }
    }

    static Rigidbody Fizikli(GameObject g, float kutle)
    {
        Rigidbody r = g.AddComponent<Rigidbody>();
        r.mass = kutle;
        r.interpolation = RigidbodyInterpolation.Interpolate;
        r.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
        sarsilacaklar.Add(r);
        g.AddComponent<CarpmaHasari>();
        return r;
    }

    /// Tek ağdaki ayrı parçaları (çay takımının fincanları gibi) bağımsız nesnelere böler.
    static void AgiParcala(GameObject kaynak, string ad, float kutle, Transform grup)
    {
        Material mal = kaynak.GetComponent<MeshRenderer>().sharedMaterial;
        Mesh m = kaynak.GetComponent<MeshFilter>().sharedMesh;
        Vector3[] v = m.vertices, n = m.normals;
        Vector2[] uv = m.uv;
        Vector4[] tg = m.tangents;
        int[] t = m.triangles;
        // Aynı yerdeki köşeler birleşik sayılır.
        Dictionary<Vector3Int, int> yer = new Dictionary<Vector3Int, int>();
        int[] ata = new int[v.Length];
        for (int i = 0; i < v.Length; i++)
        {
            ata[i] = i;
            Vector3Int k = Vector3Int.RoundToInt(v[i] * 20000f);
            int o;
            if (yer.TryGetValue(k, out o)) ata[i] = Ata(ata, o); else yer[k] = i;
        }
        for (int i = 0; i < t.Length; i += 3) { ata[Ata(ata, t[i])] = Ata(ata, t[i + 1]); ata[Ata(ata, t[i + 1])] = Ata(ata, t[i + 2]); }
        Dictionary<int, Bounds> sinir = new Dictionary<int, Bounds>();
        for (int i = 0; i < v.Length; i++)
        {
            int k = Ata(ata, i);
            Bounds b;
            if (sinir.TryGetValue(k, out b)) { b.Encapsulate(v[i]); sinir[k] = b; } else sinir[k] = new Bounds(v[i], Vector3.zero);
        }
        // Üstten bakınca üst üste binenler (kapak, kulp) aynı eşyadır.
        List<int> kok = new List<int>(sinir.Keys);
        int[] kume = new int[kok.Count];
        for (int i = 0; i < kume.Length; i++) kume[i] = i;
        bool degisti = true;
        while (degisti)
        {
            degisti = false;
            for (int i = 0; i < kok.Count; i++)
                for (int j = 0; j < kok.Count; j++)
                {
                    if (kume[i] >= kume[j]) continue;
                    Bounds a = sinir[kok[i]], b = sinir[kok[j]];
                    float ox = Mathf.Min(a.max.x, b.max.x) - Mathf.Max(a.min.x, b.min.x), oz = Mathf.Min(a.max.z, b.max.z) - Mathf.Max(a.min.z, b.min.z);
                    if (ox <= 0f || oz <= 0f) continue;
                    if (ox * oz < Mathf.Min(a.size.x * a.size.z, b.size.x * b.size.z) * 0.45f) continue;
                    kume[j] = kume[i];
                    degisti = true;
                }
        }
        Dictionary<int, int> kokKume = new Dictionary<int, int>();
        for (int i = 0; i < kok.Count; i++) kokKume[kok[i]] = kume[i];
        int sira = 0;
        foreach (int k in new HashSet<int>(kume))
        {
            Dictionary<int, int> es = new Dictionary<int, int>();
            List<Vector3> pv = new List<Vector3>(), pn = new List<Vector3>();
            List<Vector2> pu = new List<Vector2>();
            List<Vector4> pt = new List<Vector4>();
            List<int> pi = new List<int>();
            for (int i = 0; i < t.Length; i++)
            {
                if (kokKume[Ata(ata, t[i])] != k) continue;
                int y;
                if (!es.TryGetValue(t[i], out y))
                {
                    y = pv.Count; es[t[i]] = y;
                    pv.Add(v[t[i]]); pn.Add(n[t[i]]); pu.Add(uv[t[i]]);
                    if (tg.Length > 0) pt.Add(tg[t[i]]);
                }
                pi.Add(y);
            }
            if (pv.Count < 12) continue;
            Bounds b = new Bounds(pv[0], Vector3.zero);
            foreach (Vector3 p in pv) b.Encapsulate(p);
            Vector3 o = new Vector3(b.center.x, b.min.y, b.center.z);
            for (int i = 0; i < pv.Count; i++) pv[i] -= o;
            Mesh pm = new Mesh();
            pm.name = ad + "_" + sira++;
            if (pv.Count > 65000) pm.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            pm.SetVertices(pv); pm.SetNormals(pn); pm.SetUVs(0, pu);
            if (pt.Count > 0) pm.SetTangents(pt);
            pm.SetTriangles(pi, 0);
            pm.RecalculateBounds();
            ArtciYapi.AgKaydet(pm);
            GameObject g = new GameObject(pm.name);
            g.transform.SetParent(grup, false);
            // Her parça kendi tabanıyla tezgâha oturur.
            Vector3 w = kaynak.transform.TransformPoint(o);
            g.transform.position = new Vector3(w.x, kaynak.transform.position.y + 0.001f, w.z);
            g.transform.rotation = kaynak.transform.rotation;
            g.AddComponent<MeshFilter>().sharedMesh = pm;
            g.AddComponent<MeshRenderer>().sharedMaterial = mal;
            KabukEkle(g, DisbukeyAg(pm));
            Fizikli(g, kutle);
            bool tabak = b.size.y < 0.03f, demlik = b.size.x > 0.15f && b.size.y > 0.09f;
            ElleTasinir(g, demlik ? "Çaydanlığı" : tabak ? "Tabağı" : "Fincanı", demlik ? "Çaydanlık" : tabak ? "Tabak" : "Fincan");
        }
        Object.DestroyImmediate(kaynak);
    }

    static int Ata(int[] ata, int i)
    {
        while (ata[i] != i) { ata[i] = ata[ata[i]]; i = ata[i]; }
        return i;
    }

    // =================================================================
    //  Bardak, tabak, kase
    // =================================================================
    static void TornaEsya(string kisa, string ad, Material m, Vector3 k, float kutle, int kenar, Transform g, params Vector2[] profil)
    {
        ArtciYapi y = new ArtciYapi(kisa, g, false);
        y.Torna(m, Vector3.zero, kenar, 1f, profil);
        GameObject o = y.Bitir(true);
        o.transform.position = k;
        KabukEkle(o, DisbukeyAg(o.GetComponent<MeshFilter>().sharedMesh));
        Fizikli(o, kutle);
        ElleTasinir(o, ad, kisa);
    }

    static Material Porselen() { return Duz("Porselen", new Color(0.86f, 0.85f, 0.82f), 0.82f); }

    static void Bardak(Vector3 k, Transform g)
    {
        Material cam = Saydam("BardakCam", new Color(0.80f, 0.88f, 0.88f, 0.20f), 0.96f, false);
        TornaEsya("Bardak", "Bardağı", cam, k, 0.25f, 28, g, new Vector2(0f, 0f), new Vector2(0.027f, 0f), new Vector2(0.029f, 0.003f), new Vector2(0.034f, 0.112f),
            new Vector2(0.033f, 0.114f), new Vector2(0.032f, 0.112f), new Vector2(0.0265f, 0.010f), new Vector2(0f, 0.009f));
    }

    static void Tabak(Vector3 k, Transform g)
    {
        TornaEsya("Tabak", "Tabağı", Porselen(), k, 0.5f, 44, g, new Vector2(0f, 0.002f), new Vector2(0.060f, 0.002f), new Vector2(0.062f, 0f), new Vector2(0.066f, 0f), new Vector2(0.072f, 0.004f),
            new Vector2(0.122f, 0.017f), new Vector2(0.126f, 0.0195f), new Vector2(0.124f, 0.021f), new Vector2(0.078f, 0.0095f), new Vector2(0.066f, 0.0065f), new Vector2(0f, 0.006f));
    }

    static void Kase(Vector3 k, Transform g)
    {
        TornaEsya("Kase", "Kaseyi", Porselen(), k, 0.35f, 40, g, new Vector2(0f, 0.002f), new Vector2(0.030f, 0.002f), new Vector2(0.033f, 0f), new Vector2(0.036f, 0.002f), new Vector2(0.038f, 0.008f),
            new Vector2(0.056f, 0.024f), new Vector2(0.068f, 0.046f), new Vector2(0.073f, 0.064f), new Vector2(0.0715f, 0.0655f), new Vector2(0.069f, 0.064f),
            new Vector2(0.064f, 0.047f), new Vector2(0.052f, 0.027f), new Vector2(0.034f, 0.013f), new Vector2(0f, 0.010f));
    }

    // =================================================================
    //  Dolap kapağı ve çekmece
    // =================================================================
    /// tur: -1 sol menteşe, +1 sağ menteşe, 0 çekmece. Ön yüz +Z'ye bakar.
    static DonerKol KapakYap(EvEsyasi e, Transform g, Material m, float x0, float x1, float y0, float y1, float z, bool kulpUstte, int tur, float aci = 82f)
    {
        const float DER = 0.44f;
        Material kr = Duz("Krom", new Color(0.82f, 0.83f, 0.85f), 0.92f, 1f), ic = Duz("MutfakGovde", new Color(0.82f, 0.81f, 0.79f), 0.35f);
        // Gizli menteşe gibi: kapak ön kenarından, kendi boşluğunun içinde döner. Açılınca yandaki kapağa ya da çekmeceye girmez.
        const float PAY = 0.020f;
        float hx = tur < 0 ? x0 + PAY : tur > 0 ? x1 - PAY : (x0 + x1) * 0.5f, hy = (y0 + y1) * 0.5f, oz = tur == 0 ? 0f : -0.019f;
        Transform k = Bos(tur == 0 ? "Cekmece" : "DolapKapagi", g, Vector3.zero, Quaternion.identity);
        k.position = V(hx, hy, z - oz);
        float a = x0 + 0.002f - hx, b = x1 - 0.002f - hx, u = (y1 - y0) * 0.5f - 0.002f;
        ArtciYapi y = new ArtciYapi("Agi", k, false);
        y.Kutu(m, new Vector3(a, -u, oz + 0.001f), new Vector3(b, u, oz + 0.019f), 0.002f);
        float ky = kulpUstte ? u - 0.043f : -u + 0.043f, kx = (a + b) * 0.5f, h = Mathf.Min(0.09f, (b - a) * 0.3f);
        foreach (float s in new[] { -1f, 1f }) y.Boru(kr, 0.005f, 8, new Vector3(kx + s * h, ky, oz + 0.018f), new Vector3(kx + s * h, ky, oz + 0.040f));
        y.Boru(kr, 0.0055f, 10, new Vector3(kx - h - 0.02f, ky, oz + 0.040f), new Vector3(kx + h + 0.02f, ky, oz + 0.040f));
        BoxCollider c = k.gameObject.AddComponent<BoxCollider>();
        c.center = new Vector3((a + b) * 0.5f, 0f, oz + 0.010f); c.size = new Vector3(b - a, u * 2f, 0.018f);
        if (tur == 0)
        {
            float da = a + 0.022f, db = b - 0.022f, alt = -u + 0.026f, ust = alt + Mathf.Min(0.16f, u * 1.2f);
            y.Kutu(ic, new Vector3(da, alt, -DER), new Vector3(db, alt + 0.010f, 0.001f));
            y.Kutu(ic, new Vector3(da, alt, -DER), new Vector3(da + 0.013f, ust, 0.001f), 0.001f);
            y.Kutu(ic, new Vector3(db - 0.013f, alt, -DER), new Vector3(db, ust, 0.001f), 0.001f);
            y.Kutu(ic, new Vector3(da, alt, -DER), new Vector3(db, ust, -DER + 0.013f), 0.001f);
            BoxCollider t = k.gameObject.AddComponent<BoxCollider>();
            t.center = new Vector3((da + db) * 0.5f, alt + 0.005f, -DER * 0.5f); t.size = new Vector3(db - da, 0.012f, DER);
        }
        y.Bitir(true);
        k.gameObject.AddComponent<Rigidbody>().isKinematic = true;
        DonerKol d = k.gameObject.AddComponent<DonerKol>();
        d.uclaraOtur = false;
        d.otomatikHiz = 2.4f;
        if (tur == 0) { d.kayma = Vector3.forward * (DER - 0.06f); d.ipucuBasta = "Çekmeceyi aç"; d.ipucuSonda = "Çekmeceyi kapat"; }
        else { d.eksen = Vector3.up; d.sonAci = tur < 0 ? -aci : aci; d.ipucuBasta = "Dolabı aç"; d.ipucuSonda = "Dolabı kapat"; }
        Transform tk = Bos("Kulp", k, new Vector3(kx, ky, oz + 0.040f), Quaternion.identity);
        d.tutamak = TutamakYap(tk.gameObject, Vector3.zero, new Vector3(h * 2f + 0.06f, 0.05f, 0.06f));
        d.tutamak.enFazlaMesafe = 0.08f;
        e.dolaplar.Add(d);
        return d;
    }

    // =================================================================
    //  Işık anahtarı ve priz
    // =================================================================
    /// Duvardaki anahtar. lambalar: OdaLambasi adları.
    static void AnahtarYap(EvEsyasi e, bool x, float a, float yk, float n, int yon, bool acik, Transform g, params string[] lambalar)
    {
        GameObject o = new GameObject("IsikAnahtari_" + lambalar[0]);
        o.transform.SetParent(g, false);
        o.transform.position = Pn(x, a, EY + yk, n);
        o.transform.rotation = Quaternion.LookRotation(Pn(x, 0f, 0f, yon));
        Material m = Duz("PrizBeyazi", new Color(0.90f, 0.90f, 0.88f), 0.55f);
        ArtciYapi p = new ArtciYapi("Cerceve", o.transform, false);
        p.Kutu(m, new Vector3(-0.041f, -0.041f, 0f), new Vector3(0.041f, 0.041f, 0.009f), 0.003f);
        p.Bitir(true, false);
        Transform tus = Bos("Tus", o.transform, new Vector3(0f, 0f, 0.008f), Quaternion.identity);
        ArtciYapi t = new ArtciYapi("TusAgi", tus, false);
        t.Kutu(m, new Vector3(-0.028f, -0.028f, -0.002f), new Vector3(0.028f, 0.028f, 0.006f), 0.002f);
        t.Bitir(true, false);
        BoxCollider b = o.AddComponent<BoxCollider>();
        b.center = new Vector3(0f, 0f, 0.015f); b.size = new Vector3(0.09f, 0.11f, 0.03f);
        IsikAnahtari s = o.AddComponent<IsikAnahtari>();
        s.tus = tus;
        s.acik = acik;
        List<Light> l = new List<Light>();
        List<Renderer> c = new List<Renderer>();
        foreach (string ad in lambalar)
        {
            KeyValuePair<Light, Renderer> q;
            if (!e.odaLambalari.TryGetValue(ad, out q)) { Debug.LogError("ARTCI: lamba yok: " + ad); continue; }
            l.Add(q.Key);
            if (q.Value != null) c.Add(q.Value);
            q.Key.enabled = acik;
            q.Key.lightmapBakeType = acik ? LightmapBakeType.Mixed : LightmapBakeType.Realtime;   // kapalı başlayan lamba haritaya pişmez
        }
        s.lambalar = l.ToArray();
        s.camlar = c.ToArray();
        EtkilesimNesnesi et = Etkilesim(o, acik ? "Işığı kapat" : "Işığı aç", false, false);
        et.sesCal = false;
        Bagla(et, s.Bas);
    }

    static void Priz(bool x, float a, float yk, float n, int yon, Transform g)
    {
        ArtciYapi p = new ArtciYapi("Priz", g, false);
        PrizYap(p, x, a, yk, n, yon, false);
        SondaNoktasi(p.Bitir(false, false), Pn(x, a, EY + yk, n + yon * 0.25f));
    }
}
