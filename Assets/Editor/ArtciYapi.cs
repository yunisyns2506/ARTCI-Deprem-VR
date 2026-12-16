using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Mimari ağ kurucu: duvar, döşeme, süpürgelik, doğrama gibi parçaları tek bir ağda toplar.
/// Dokular dünya ölçüsünde (metre) döşenir; aynı malzeme her boyutta duvarda kullanılır.
/// </summary>
public class ArtciYapi
{
    public struct Bosluk { public float a0, a1, y0, y1; public Bosluk(float a0, float a1, float y0, float y1) { this.a0 = a0; this.a1 = a1; this.y0 = y0; this.y1 = y1; } }

    class Alt
    {
        public readonly List<Vector3> v = new List<Vector3>();
        public readonly List<Vector3> n = new List<Vector3>();
        public readonly List<Vector2> u = new List<Vector2>();
        public readonly List<int> t = new List<int>();
    }

    public readonly GameObject kok;
    readonly bool isikHaritasi;
    readonly Dictionary<Material, Alt> altlar = new Dictionary<Material, Alt>();
    readonly List<Material> sira = new List<Material>();
    GameObject carpisma;

    /// isikHaritasi: büyük yüzeyler için true; ince ayrıntılar ışık problarından aydınlanır.
    public ArtciYapi(string ad, Transform grup, bool isikHaritasi)
    {
        kok = new GameObject(ad);
        kok.transform.SetParent(grup, false);
        this.isikHaritasi = isikHaritasi;
    }

    Alt A(Material m)
    {
        Alt a;
        if (!altlar.TryGetValue(m, out a)) { a = new Alt(); altlar[m] = a; sira.Add(m); }
        return a;
    }

    static Vector2 Uv(Vector3 p, Vector3 n)
    {
        float x = Mathf.Abs(n.x), y = Mathf.Abs(n.y), z = Mathf.Abs(n.z);
        if (y >= x && y >= z) return new Vector2(p.x, p.z);
        return x > z ? new Vector2(p.z, p.y) : new Vector2(p.x, p.y);
    }

    public void Dortgen(Material m, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 n)
    {
        Alt s = A(m);
        int i = s.v.Count;
        s.v.Add(a); s.v.Add(b); s.v.Add(c); s.v.Add(d);
        for (int k = 0; k < 4; k++) s.n.Add(n);
        s.u.Add(Uv(a, n)); s.u.Add(Uv(b, n)); s.u.Add(Uv(c, n)); s.u.Add(Uv(d, n));
        bool duz = Vector3.Dot(Vector3.Cross(b - a, c - a), n) > 0f;
        if (duz) { s.t.Add(i); s.t.Add(i + 1); s.t.Add(i + 2); s.t.Add(i); s.t.Add(i + 2); s.t.Add(i + 3); }
        else { s.t.Add(i); s.t.Add(i + 2); s.t.Add(i + 1); s.t.Add(i); s.t.Add(i + 3); s.t.Add(i + 2); }
    }

    /// Yumuşak normalli üçgen şeridi ızgarası. p[i,k]; kapali: k ekseni halka olarak kapanır.
    public void Izgara(Material m, Vector3[,] p, bool kapali, Vector2 uvOlcek, bool ters = false)
    {
        Alt s = A(m);
        int n0 = p.GetLength(0), n1 = p.GetLength(1), bas = s.v.Count, w = kapali ? n1 + 1 : n1;
        float[] uz = new float[n0];
        for (int i = 1; i < n0; i++) uz[i] = uz[i - 1] + Vector3.Distance(p[i, 0], p[i - 1, 0]);
        for (int i = 0; i < n0; i++)
        {
            float cev = 0f;
            for (int k = 0; k < w; k++)
            {
                int kk = k % n1;
                Vector3 di = p[Mathf.Min(n0 - 1, i + 1), kk] - p[Mathf.Max(0, i - 1), kk];
                int kn = kapali ? (kk + 1) % n1 : Mathf.Min(n1 - 1, kk + 1), ko = kapali ? (kk + n1 - 1) % n1 : Mathf.Max(0, kk - 1);
                Vector3 dk = p[i, kn] - p[i, ko];
                Vector3 nn = Vector3.Cross(di, dk).normalized * (ters ? -1f : 1f);
                if (nn == Vector3.zero) nn = i == 0 ? -di.normalized : di.normalized;
                if (nn == Vector3.zero) nn = Vector3.up;
                if (k > 0) cev += Vector3.Distance(p[i, kk], p[i, (k - 1) % n1]);
                s.v.Add(p[i, kk]); s.n.Add(nn); s.u.Add(new Vector2(cev * uvOlcek.x, uz[i] * uvOlcek.y));
            }
        }
        for (int i = 0; i < n0 - 1; i++)
            for (int k = 0; k < w - 1; k++)
            {
                int a = bas + i * w + k, b = a + w;
                if (!ters) { s.t.Add(a); s.t.Add(b); s.t.Add(a + 1); s.t.Add(a + 1); s.t.Add(b); s.t.Add(b + 1); }
                else { s.t.Add(a); s.t.Add(a + 1); s.t.Add(b); s.t.Add(a + 1); s.t.Add(b + 1); s.t.Add(b); }
            }
    }

    /// Kenarları pahlı kutu. pah &gt; 0 ise kenarlar ışığı yakalar (keskin, oyuncak gibi durmaz).
    public void Kutu(Material m, Vector3 min, Vector3 max, float pah = 0f)
    {
        Vector3 c = (min + max) * 0.5f, e = (max - min) * 0.5f;
        if (e.x < 0f || e.y < 0f || e.z < 0f) { e = new Vector3(Mathf.Abs(e.x), Mathf.Abs(e.y), Mathf.Abs(e.z)); }
        pah = Mathf.Min(pah, Mathf.Min(e.x, Mathf.Min(e.y, e.z)) * 0.8f);
        for (int eks = 0; eks < 3; eks++)
            for (int y = -1; y <= 1; y += 2)
            {
                int e1 = (eks + 1) % 3, e2 = (eks + 2) % 3;
                Vector3 n = Vector3.zero; n[eks] = y;
                Vector3 o = c; o[eks] += y * e[eks];
                Vector3 u = Vector3.zero, w = Vector3.zero;
                u[e1] = e[e1] - pah; w[e2] = e[e2] - pah;
                Dortgen(m, o - u - w, o + u - w, o + u + w, o - u + w, n);
            }
        if (pah <= 0f) return;
        // 12 kenar pahı: normaller komşu yüzlerle aynı, böylece yuvarlak görünür.
        for (int eks = 0; eks < 3; eks++)
        {
            int e1 = (eks + 1) % 3, e2 = (eks + 2) % 3;
            for (int s1 = -1; s1 <= 1; s1 += 2)
                for (int s2 = -1; s2 <= 1; s2 += 2)
                {
                    Vector3 n1 = Vector3.zero, n2 = Vector3.zero, boy = Vector3.zero;
                    n1[e1] = s1; n2[e2] = s2; boy[eks] = e[eks] - pah;
                    Vector3 p1 = c, p2 = c;
                    p1[e1] += s1 * e[e1]; p1[e2] += s2 * (e[e2] - pah);
                    p2[e2] += s2 * e[e2]; p2[e1] += s1 * (e[e1] - pah);
                    Alt a = A(m);
                    int i = a.v.Count;
                    a.v.Add(p1 - boy); a.v.Add(p1 + boy); a.v.Add(p2 + boy); a.v.Add(p2 - boy);
                    a.n.Add(n1); a.n.Add(n1); a.n.Add(n2); a.n.Add(n2);
                    for (int k = 0; k < 4; k++) a.u.Add(Uv(a.v[i + k], n1));
                    bool duz = Vector3.Dot(Vector3.Cross(a.v[i + 1] - a.v[i], a.v[i + 2] - a.v[i]), n1 + n2) > 0f;
                    int[] t = duz ? new[] { 0, 1, 2, 0, 2, 3 } : new[] { 0, 2, 1, 0, 3, 2 };
                    for (int k = 0; k < 6; k++) a.t.Add(i + t[k]);
                }
        }
        for (int k = 0; k < 8; k++)
        {
            Vector3 s = new Vector3((k & 1) * 2 - 1, (k & 2) - 1, (k & 4) / 2 - 1);
            Vector3 q = c + Vector3.Scale(s, e);
            Alt a = A(m);
            int i = a.v.Count;
            for (int x = 0; x < 3; x++)
            {
                Vector3 p = q, n = Vector3.zero;
                for (int y = 0; y < 3; y++) if (y != x) p[y] -= s[y] * pah;
                n[x] = s[x];
                a.v.Add(p); a.n.Add(n); a.u.Add(Uv(p, n));
            }
            bool duz = Vector3.Dot(Vector3.Cross(a.v[i + 1] - a.v[i], a.v[i + 2] - a.v[i]), s) > 0f;
            a.t.Add(i); a.t.Add(duz ? i + 1 : i + 2); a.t.Add(duz ? i + 2 : i + 1);
        }
    }

    public void KutuM(Material m, Vector3 merkez, Vector3 boyut, float pah = 0f) { Kutu(m, merkez - boyut * 0.5f, merkez + boyut * 0.5f, pah); }

    /// Noktalardan geçen boru (musluk, korkuluk, gaz borusu).
    public void Boru(Material m, float r, int kenar, params Vector3[] yol)
    {
        int n = yol.Length;
        Vector3[,] p = new Vector3[n + 2, kenar];
        Vector3 yan = Vector3.Cross((yol[1] - yol[0]).normalized, Mathf.Abs((yol[1] - yol[0]).normalized.y) > 0.9f ? Vector3.right : Vector3.up).normalized;
        for (int i = 0; i < n; i++)
        {
            Vector3 yon = ((i < n - 1 ? (yol[i + 1] - yol[i]).normalized : Vector3.zero) + (i > 0 ? (yol[i] - yol[i - 1]).normalized : Vector3.zero)).normalized;
            yan = Vector3.ProjectOnPlane(yan, yon).normalized;
            Vector3 ust = Vector3.Cross(yon, yan);
            float ac = 1f;
            if (i > 0 && i < n - 1) ac = 1f / Mathf.Max(0.5f, Vector3.Dot(yon, (yol[i + 1] - yol[i]).normalized));
            for (int k = 0; k < kenar; k++)
            {
                float a = k * Mathf.PI * 2f / kenar;
                p[i + 1, k] = yol[i] + (yan * Mathf.Cos(a) + ust * Mathf.Sin(a)) * r * (i > 0 && i < n - 1 ? Mathf.Sqrt(ac) : 1f);
            }
        }
        for (int k = 0; k < kenar; k++) { p[0, k] = yol[0]; p[n + 1, k] = yol[n - 1]; }
        Izgara(m, p, true, Vector2.one, true);
    }

    /// Dirsekleri yuvarlatılmış yol üretir.
    public static Vector3[] Yuvarla(float r, params Vector3[] yol)
    {
        List<Vector3> s = new List<Vector3>();
        s.Add(yol[0]);
        for (int i = 1; i < yol.Length - 1; i++)
        {
            Vector3 a = yol[i] + (yol[i - 1] - yol[i]).normalized * r, b = yol[i] + (yol[i + 1] - yol[i]).normalized * r;
            for (int k = 0; k <= 5; k++)
            {
                float t = k / 5f;
                s.Add(Vector3.Lerp(Vector3.Lerp(a, yol[i], t), Vector3.Lerp(yol[i], b, t), t));
            }
        }
        s.Add(yol[yol.Length - 1]);
        return s.ToArray();
    }

    /// Y ekseni çevresinde döndürülmüş profil (x = yarıçap, y = yükseklik). olcekZ ile elips olur.
    public void Torna(Material m, Vector3 merkez, int kenar, float olcekZ, params Vector2[] profil)
    {
        Vector3[,] p = new Vector3[profil.Length, kenar];
        for (int i = 0; i < profil.Length; i++)
            for (int k = 0; k < kenar; k++)
            {
                float a = k * Mathf.PI * 2f / kenar;
                p[i, k] = merkez + new Vector3(Mathf.Cos(a) * profil[i].x, profil[i].y, Mathf.Sin(a) * profil[i].x * olcekZ);
            }
        Izgara(m, p, true, Vector2.one);
    }

    // ------------------------------------------------------------------ Duvar
    static Vector3 P(bool x, float a, float y, float n) { return x ? new Vector3(a, y, n) : new Vector3(n, y, a); }

    /// xBoyunca: duvar X boyunca uzanır (c = z), değilse Z boyunca (c = x).
    /// mEksi: -normal tarafın malzemesi, mArti: +normal tarafın malzemesi. null: yüz yok.
    public void Duvar(bool xBoyunca, float a0, float a1, float c, float kalinlik, float y0, float y1, Material mEksi, Material mArti, Material mKenar, params Bosluk[] bosluklar)
    {
        System.Array.Sort(bosluklar, (p, q) => p.a0.CompareTo(q.a0));
        float h = kalinlik * 0.5f;
        float a = a0;
        for (int i = 0; i <= bosluklar.Length; i++)
        {
            float b = i < bosluklar.Length ? bosluklar[i].a0 : a1;
            if (b - a > 0.001f) DuvarParcasi(xBoyunca, a, b, y0, y1, c, h, mEksi, mArti);
            if (i == bosluklar.Length) break;
            Bosluk o = bosluklar[i];
            if (o.y0 - y0 > 0.001f) DuvarParcasi(xBoyunca, o.a0, o.a1, y0, o.y0, c, h, mEksi, mArti);
            if (y1 - o.y1 > 0.001f) DuvarParcasi(xBoyunca, o.a0, o.a1, o.y1, y1, c, h, mEksi, mArti);
            Vector3 en = xBoyunca ? Vector3.right : Vector3.forward;
            Dortgen(mKenar, P(xBoyunca, o.a0, o.y0, c - h), P(xBoyunca, o.a0, o.y1, c - h), P(xBoyunca, o.a0, o.y1, c + h), P(xBoyunca, o.a0, o.y0, c + h), en);
            Dortgen(mKenar, P(xBoyunca, o.a1, o.y0, c - h), P(xBoyunca, o.a1, o.y1, c - h), P(xBoyunca, o.a1, o.y1, c + h), P(xBoyunca, o.a1, o.y0, c + h), -en);
            Dortgen(mKenar, P(xBoyunca, o.a0, o.y1, c - h), P(xBoyunca, o.a1, o.y1, c - h), P(xBoyunca, o.a1, o.y1, c + h), P(xBoyunca, o.a0, o.y1, c + h), Vector3.down);
            if (o.y0 - y0 > 0.001f)
                Dortgen(mKenar, P(xBoyunca, o.a0, o.y0, c - h), P(xBoyunca, o.a1, o.y0, c - h), P(xBoyunca, o.a1, o.y0, c + h), P(xBoyunca, o.a0, o.y0, c + h), Vector3.up);
            a = o.a1;
        }
    }

    void DuvarParcasi(bool x, float a, float b, float y0, float y1, float c, float h, Material mEksi, Material mArti)
    {
        Vector3 n = x ? Vector3.forward : Vector3.right;
        if (mEksi != null) Dortgen(mEksi, P(x, a, y0, c - h), P(x, b, y0, c - h), P(x, b, y1, c - h), P(x, a, y1, c - h), -n);
        if (mArti != null) Dortgen(mArti, P(x, a, y0, c + h), P(x, b, y0, c + h), P(x, b, y1, c + h), P(x, a, y1, c + h), n);
        Carpisma(P(x, (a + b) * 0.5f, (y0 + y1) * 0.5f, c), x ? new Vector3(b - a, y1 - y0, h * 2f) : new Vector3(h * 2f, y1 - y0, b - a));
    }

    /// Duvar dibine süpürgelik ve tavan birleşimine kartonpiyer. yon: duvarın hangi yüzü (+1 / -1).
    public void Supurgelik(Material m, Material tavanM, bool x, float a0, float a1, float yuz, int yon, float y0, float tavanY, bool disKose0, params Bosluk[] bosluklar)
    {
        System.Array.Sort(bosluklar, (p, q) => p.a0.CompareTo(q.a0));
        float a = a0 - (disKose0 ? 0.014f : 0f);     // dışa dönük köşede süpürgelikler buluşur
        for (int i = 0; i <= bosluklar.Length; i++)
        {
            if (i < bosluklar.Length && bosluklar[i].y0 > y0 + 0.1f) continue;
            float b = i < bosluklar.Length ? bosluklar[i].a0 - 0.045f : a1;
            if (b - a > 0.02f)
            {
                Vector3 p = P(x, a, y0, yuz), q = P(x, b, y0 + 0.085f, yuz + yon * 0.014f);
                Kutu(m, Vector3.Min(p, q), Vector3.Max(p, q), 0.004f);
            }
            if (i < bosluklar.Length) a = bosluklar[i].a1 + 0.045f;
        }
        if (tavanM == null) return;
        float r = 0.055f;
        Vector3 nn = x ? new Vector3(0f, 0f, yon) : new Vector3(yon, 0f, 0f);
        Vector3[,] g = new Vector3[2, 6];
        for (int k = 0; k < 6; k++)
        {
            float t = k / 5f * Mathf.PI * 0.5f;           // içbükey kartonpiyer
            float dn = r * (1f - Mathf.Cos(t)), dy = r * (1f - Mathf.Sin(t));
            g[0, k] = P(x, a0 - (disKose0 ? dn : 0f), tavanY - dy, yuz) + nn * dn;
            g[1, k] = P(x, a1, tavanY - dy, yuz) + nn * dn;
        }
        Vector3 nt = Vector3.Cross(g[1, 2] - g[0, 2], g[0, 3] - g[0, 1]);
        Izgara(tavanM, g, false, Vector2.one, Vector3.Dot(nt, nn + Vector3.down) < 0f);
    }

    public void Carpisma(Vector3 merkez, Vector3 boyut)
    {
        if (carpisma == null)
        {
            carpisma = new GameObject("Carpisma");
            carpisma.transform.SetParent(kok.transform, false);
        }
        BoxCollider b = carpisma.AddComponent<BoxCollider>();
        b.center = merkez;
        b.size = boyut;
    }

    // ------------------------------------------------------------------ Bitir
    static string varlikYolu;
    static bool varlikVar;

    /// Sahnenin bütün ağları tek bir dosyada saklanır.
    public static void DosyaBaslat(string yol)
    {
        varlikYolu = yol;
        AssetDatabase.DeleteAsset(yol);
        varlikVar = false;
    }

    public static void AgKaydet(Mesh m)
    {
        if (varlikYolu == null) return;
        if (!varlikVar) { AssetDatabase.CreateAsset(m, varlikYolu); varlikVar = true; }
        else AssetDatabase.AddObjectToAsset(m, varlikYolu);
    }

    public Mesh AgYap(string ad)
    {
        Mesh m = new Mesh();
        m.name = ad;
        List<Vector3> v = new List<Vector3>(), n = new List<Vector3>();
        List<Vector2> u = new List<Vector2>();
        for (int i = 0; i < sira.Count; i++) { Alt a = altlar[sira[i]]; v.AddRange(a.v); n.AddRange(a.n); u.AddRange(a.u); }
        if (v.Count > 65000) m.indexFormat = IndexFormat.UInt32;
        m.SetVertices(v);
        m.SetNormals(n);
        m.SetUVs(0, u);
        m.subMeshCount = sira.Count;
        int bas = 0;
        for (int i = 0; i < sira.Count; i++)
        {
            Alt a = altlar[sira[i]];
            // İndeksler doğrudan kaydırılır: taban indeksi (baseVertex) ışık haritası UV'si üretilirken kayboluyor.
            int[] t = new int[a.t.Count];
            for (int k = 0; k < t.Length; k++) t[k] = a.t[k] + bas;
            m.SetTriangles(t, i, true);
            bas += a.v.Count;
        }
        m.RecalculateBounds();
        m.RecalculateTangents();
        return m;
    }

    /// Ağı oluşturur. hareketli: kapı kanadı gibi durağan olmayan parçalar için.
    public GameObject Bitir(bool hareketli = false, bool golge = true)
    {
        if (sira.Count == 0) return kok;
        Mesh m = AgYap(kok.name);
        if (isikHaritasi)
        {
            UnwrapParam up;
            UnwrapParam.SetDefaults(out up);
            up.packMargin = 0.006f;
            Unwrapping.GenerateSecondaryUVSet(m, up);
        }
        AgKaydet(m);
        kok.AddComponent<MeshFilter>().sharedMesh = m;
        MeshRenderer r = kok.AddComponent<MeshRenderer>();
        r.sharedMaterials = sira.ToArray();
        r.shadowCastingMode = golge ? ShadowCastingMode.On : ShadowCastingMode.Off;
        if (!hareketli)
        {
            Duragan(kok);
            r.receiveGI = isikHaritasi ? ReceiveGI.Lightmaps : ReceiveGI.LightProbes;
        }
        return kok;
    }

    public static void Duragan(GameObject g)
    {
        GameObjectUtility.SetStaticEditorFlags(g, StaticEditorFlags.ContributeGI | StaticEditorFlags.BatchingStatic
            | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.ReflectionProbeStatic);
        MeshRenderer r = g.GetComponent<MeshRenderer>();
        if (r != null) r.receiveGI = ReceiveGI.LightProbes;
    }
}
