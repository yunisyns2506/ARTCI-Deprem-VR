// =====================================================================
//  ARTÇI — 3B el ve kol: projedeki Rocketbox insan modelinden ayrıştırılır.
//  Kol ağı ayrılır, bir kez yumuşatılarak sıklaştırılır (Loop), parmaklar düzeltilip eklem eksenleri hesaplanır.
//  Çıktı: Assets/Models/ARTCI/El/El_Sag.prefab, El_Sol.prefab
// =====================================================================

using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

public static class ArtciElUretici
{
    const string Klasor = "Assets/Models/ARTCI/El/";
    const string Kaynak = "Male_Adult_17";

    public static ElModeli Prefab(bool sag)
    {
        string yol = Klasor + (sag ? "El_Sag" : "El_Sol") + ".prefab";
        GameObject g = AssetDatabase.LoadAssetAtPath<GameObject>(yol);
        if (g == null) { Uret(); g = AssetDatabase.LoadAssetAtPath<GameObject>(yol); }
        return g.GetComponent<ElModeli>();
    }

    public static void Uret()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Models/ARTCI/El")) AssetDatabase.CreateFolder("Assets/Models/ARTCI", "El");
        Yap(true);
        Yap(false);
        AssetDatabase.SaveAssets();
    }

    class Ag
    {
        public List<Vector3> v = new List<Vector3>();        // birleştirilmiş köşe yerleri
        public List<float[]> w = new List<float[]>();        // kemik ağırlıkları
        public List<int> t = new List<int>();                // üçgen köşeleri (birleşik)
        public List<Vector2> uv = new List<Vector2>();       // üçgen köşesi başına
    }

    static void Yap(bool sag)
    {
        GameObject k = (GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/ARTCI/Insan/Prefab/" + Kaynak + ".prefab"));
        k.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        SkinnedMeshRenderer s = k.GetComponentsInChildren<SkinnedMeshRenderer>().OrderByDescending(q => q.sharedMesh.vertexCount).First();
        string L = sag ? "Bip01 R " : "Bip01 L ";
        Transform[] hep = k.GetComponentsInChildren<Transform>();
        System.Func<string, Transform> B = ad => hep.First(q => q.name == L + ad);
        Transform[] kemik = new Transform[18];
        kemik[0] = B("UpperArm"); kemik[1] = B("Forearm"); kemik[2] = B("Hand");
        for (int f = 0; f < 5; f++) for (int j = 0; j < 3; j++) kemik[3 + f * 3 + j] = B("Finger" + f + (j == 0 ? "" : j.ToString()));

        // 1) Kolun üçgenlerini ayır
        Mesh pis = new Mesh();
        s.BakeMesh(pis, true);
        Vector3[] v = pis.vertices;
        for (int i = 0; i < v.Length; i++) v[i] = s.transform.TransformPoint(v[i]);
        BoneWeight[] bw = s.sharedMesh.boneWeights;
        int[] esle = s.bones.Select(b => System.Array.IndexOf(kemik, b)).ToArray();
        float[][] w = new float[v.Length][];
        float[] kolda = new float[v.Length];
        for (int i = 0; i < v.Length; i++)
        {
            float[] a = new float[18];
            System.Action<int, float> ekle = (b, g) => { if (g <= 0f) return; int e = esle[b]; if (e >= 0) { a[e] += g; kolda[i] += g; } else a[0] += g; };
            ekle(bw[i].boneIndex0, bw[i].weight0); ekle(bw[i].boneIndex1, bw[i].weight1); ekle(bw[i].boneIndex2, bw[i].weight2); ekle(bw[i].boneIndex3, bw[i].weight3);
            w[i] = a;
        }
        Ag ag = new Ag();
        Dictionary<Vector3Int, int> yer = new Dictionary<Vector3Int, int>();
        Vector2[] uv = s.sharedMesh.uv;
        int[] t = s.sharedMesh.GetTriangles(0);
        for (int i = 0; i < t.Length; i += 3)
        {
            if (Mathf.Min(kolda[t[i]], Mathf.Min(kolda[t[i + 1]], kolda[t[i + 2]])) < 0.5f) continue;
            for (int c = 0; c < 3; c++)
            {
                int n = t[i + c], o;
                Vector3Int a = Vector3Int.RoundToInt(v[n] * 20000f);
                if (!yer.TryGetValue(a, out o)) { o = ag.v.Count; yer[a] = o; ag.v.Add(v[n]); ag.w.Add(w[n]); }
                ag.t.Add(o); ag.uv.Add(uv[n]);
            }
        }
        ag = Siklastir(ag);

        // 2) Elin ekseni: Z parmaklar, Y elin sırtı
        Vector3 bilek = kemik[2].position, orta = kemik[3 + 6].position;
        Vector3 Z = (orta - bilek).normalized;
        Vector3 yana = kemik[3 + 12].position - kemik[3 + 3].position;      // işaretten serçeye
        Vector3 X = Vector3.ProjectOnPlane(sag ? yana : -yana, Z).normalized, Y = Vector3.Cross(Z, X).normalized;
        Quaternion el = Quaternion.LookRotation(Z, Y);

        GameObject kok = new GameObject(sag ? "El_Sag" : "El_Sol");
        kok.transform.SetPositionAndRotation(Vector3.Lerp(bilek, orta, 0.62f) - Y * 0.034f, el);
        Transform[] y = new Transform[18];
        string[] ad = { "UstKol", "OnKol", "El" };
        for (int i = 0; i < 18; i++)
        {
            y[i] = new GameObject(i < 3 ? ad[i] : "Parmak" + (i - 3) / 3 + "_" + (i - 3) % 3).transform;
            y[i].SetPositionAndRotation(kemik[i].position, kemik[i].rotation);
            y[i].SetParent(i < 3 ? kok.transform : (i - 3) % 3 == 0 ? y[2] : y[i - 1], true);
        }

        // 3) Ağ (bağlanma duruşu = modelin duruşu)
        Mesh m = AgiYaz(ag, kok.transform, y, kok.name);
        string yol = Klasor + kok.name + "_Ag.asset";
        AssetDatabase.DeleteAsset(yol);
        AssetDatabase.CreateAsset(m, yol);
        GameObject go = new GameObject("Ag");
        go.transform.SetParent(kok.transform, false);
        SkinnedMeshRenderer r = go.AddComponent<SkinnedMeshRenderer>();
        r.sharedMesh = m;
        r.bones = y;
        r.rootBone = kok.transform;
        r.localBounds = new Bounds(new Vector3(0f, 0f, -0.2f), Vector3.one * 1.3f);
        r.quality = SkinQuality.Bone4;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.sharedMaterial = ElMalzemesi(s.sharedMaterials[0]);

        // 4) Eklem eksenleri ve düz parmak duruşu
        ElModeli e = kok.AddComponent<ElModeli>();
        e.sag = sag; e.ag = r;
        e.ustKol = y[0]; e.onKol = y[1]; e.el = y[2];
        e.ustBoy = Vector3.Distance(y[0].position, y[1].position);
        e.onBoy = Vector3.Distance(y[1].position, y[2].position);
        e.ustCerceve = Quaternion.Inverse(Quaternion.LookRotation(y[1].position - y[0].position, Y)) * y[0].rotation;
        e.onCerceve = Quaternion.Inverse(Quaternion.LookRotation(y[2].position - y[1].position, Y)) * y[1].rotation;
        float yon = sag ? 1f : -1f;
        for (int f = 0; f < 5; f++)
        {
            Transform[] p = { y[3 + f * 3], y[4 + f * 3], y[5 + f * 3] };
            Vector3 uc = ParmakUcu(ag, 5 + f * 3, p[2].position);
            Vector3 d0 = (p[1].position - p[0].position).normalized, d;
            if (f == 0) d = d0;
            else d = (Z + X * (Vector3.Dot(d0, X) * 0.45f) - Y * 0.02f).normalized;
            for (int j = 0; j < 3; j++)
            {
                Vector3 son = j < 2 ? p[j + 1].position : uc;
                if (j == 2) uc = son;
                Quaternion cev = Quaternion.FromToRotation((son - p[j].position).normalized, f == 0 ? Vector3.Slerp((son - p[j].position).normalized, d, 0.7f) : d);
                Vector3 eski = p[j].position;
                p[j].rotation = cev * p[j].rotation;
                uc = eski + cev * (uc - eski);
            }
            Vector3 ic = f == 0 ? (X * (yon * 0.62f) - Y * 0.75f) : -Y;       // parmağın kapandığı yön
            for (int j = 0; j < 3; j++)
            {
                Vector3 yn = ((j < 2 ? p[j + 1].position : uc) - p[j].position).normalized;
                Vector3 eks = Vector3.Cross(yn, Vector3.ProjectOnPlane(ic, yn).normalized).normalized;
                int i = f * 3 + j;
                e.parmak[i] = p[j];
                e.duz[i] = p[j].localRotation;
                e.kapanma[i] = Quaternion.Inverse(p[j].rotation) * eks;
            }
            e.acilma[f] = Quaternion.Inverse(p[0].rotation) * (Y * -yon);
        }
        Object.DestroyImmediate(k);
        Object.DestroyImmediate(pis);
        kok.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        PrefabUtility.SaveAsPrefabAsset(kok, Klasor + kok.name + ".prefab");
        Object.DestroyImmediate(kok);
    }

    static Material ElMalzemesi(Material kaynak)
    {
        const string yol = Klasor + "M_El.mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(yol);
        if (m == null) { m = new Material(kaynak); AssetDatabase.CreateAsset(m, yol); }
        else { m.shader = kaynak.shader; m.CopyPropertiesFromMaterial(kaynak); }
        EditorUtility.SetDirty(m);
        return m;
    }

    static Vector3 ParmakUcu(Ag a, int kemik, Vector3 eklem)
    {
        List<Vector3> l = new List<Vector3>();
        for (int i = 0; i < a.v.Count; i++) if (a.w[i][kemik] > 0.6f) l.Add(a.v[i]);
        l = l.OrderByDescending(q => (q - eklem).sqrMagnitude).Take(Mathf.Max(3, l.Count / 8)).ToList();
        Vector3 t = Vector3.zero;
        foreach (Vector3 q in l) t += q;
        return t / Mathf.Max(1, l.Count);
    }

    /// Loop alt bölmesi: yerler ve ağırlıklar aynı katsayılarla yumuşatılır, doku yerleri doğrusal bölünür.
    static Ag Siklastir(Ag a)
    {
        int n = a.v.Count;
        Dictionary<long, int[]> kenar = new Dictionary<long, int[]>();      // yeni köşe, karşı köşe 1, karşı köşe 2, sayı
        HashSet<int>[] komsu = new HashSet<int>[n];
        List<int>[] sinir = new List<int>[n];
        for (int i = 0; i < n; i++) { komsu[i] = new HashSet<int>(); sinir[i] = new List<int>(); }
        System.Func<int, int, long> K = (p, q) => p < q ? (long)p << 32 | (uint)q : (long)q << 32 | (uint)p;
        for (int i = 0; i < a.t.Count; i += 3)
            for (int c = 0; c < 3; c++)
            {
                int p = a.t[i + c], q = a.t[i + (c + 1) % 3], o = a.t[i + (c + 2) % 3];
                komsu[p].Add(q); komsu[q].Add(p);
                int[] e;
                if (!kenar.TryGetValue(K(p, q), out e)) { e = new[] { -1, o, -1, 0 }; kenar[K(p, q)] = e; }
                if (e[3] == 1) e[2] = o;
                e[3]++;
            }
        foreach (KeyValuePair<long, int[]> e in kenar)
            if (e.Value[3] == 1) { int p = (int)(e.Key >> 32), q = (int)(e.Key & 0xffffffff); sinir[p].Add(q); sinir[q].Add(p); }

        Ag r = new Ag();
        for (int i = 0; i < n; i++)
        {
            if (sinir[i].Count > 0 || komsu[i].Count < 3)
            {
                if (sinir[i].Count == 2) { r.v.Add(a.v[i] * 0.75f + (a.v[sinir[i][0]] + a.v[sinir[i][1]]) * 0.125f); r.w.Add(a.w[i]); }
                else { r.v.Add(a.v[i]); r.w.Add(a.w[i]); }
                continue;
            }
            int k = komsu[i].Count;
            float c = 0.375f + 0.25f * Mathf.Cos(2f * Mathf.PI / k), b = (0.625f - c * c) / k;
            Vector3 v = a.v[i] * (1f - k * b);
            float[] w = new float[18];
            for (int q = 0; q < 18; q++) w[q] = a.w[i][q] * (1f - k * b);
            foreach (int j in komsu[i]) { v += a.v[j] * b; for (int q = 0; q < 18; q++) w[q] += a.w[j][q] * b; }
            r.v.Add(v); r.w.Add(w);
        }
        foreach (KeyValuePair<long, int[]> e in kenar)
        {
            int p = (int)(e.Key >> 32), q = (int)(e.Key & 0xffffffff);
            float[] w = new float[18];
            Vector3 v;
            if (e.Value[3] == 2)
            {
                v = (a.v[p] + a.v[q]) * 0.375f + (a.v[e.Value[1]] + a.v[e.Value[2]]) * 0.125f;
                for (int i = 0; i < 18; i++) w[i] = (a.w[p][i] + a.w[q][i]) * 0.375f + (a.w[e.Value[1]][i] + a.w[e.Value[2]][i]) * 0.125f;
            }
            else { v = (a.v[p] + a.v[q]) * 0.5f; for (int i = 0; i < 18; i++) w[i] = (a.w[p][i] + a.w[q][i]) * 0.5f; }
            e.Value[0] = r.v.Count;
            r.v.Add(v); r.w.Add(w);
        }
        for (int i = 0; i < a.t.Count; i += 3)
        {
            int p = a.t[i], q = a.t[i + 1], o = a.t[i + 2];
            int pq = kenar[K(p, q)][0], qo = kenar[K(q, o)][0], op = kenar[K(o, p)][0];
            Vector2 up = a.uv[i], uq = a.uv[i + 1], uo = a.uv[i + 2], upq = (up + uq) * 0.5f, uqo = (uq + uo) * 0.5f, uop = (uo + up) * 0.5f;
            r.t.AddRange(new[] { p, pq, op, pq, q, qo, op, qo, o, pq, qo, op });
            r.uv.AddRange(new[] { up, upq, uop, upq, uq, uqo, uop, uqo, uo, upq, uqo, uop });
        }
        return r;
    }

    static Mesh AgiYaz(Ag a, Transform kok, Transform[] kemik, string ad)
    {
        Vector3[] n = new Vector3[a.v.Count];
        for (int i = 0; i < a.t.Count; i += 3)
        {
            Vector3 c = Vector3.Cross(a.v[a.t[i + 1]] - a.v[a.t[i]], a.v[a.t[i + 2]] - a.v[a.t[i]]);
            for (int q = 0; q < 3; q++) n[a.t[i + q]] += c;
        }
        Dictionary<(int, Vector2Int), int> es = new Dictionary<(int, Vector2Int), int>();
        List<Vector3> v = new List<Vector3>(), nr = new List<Vector3>();
        List<Vector2> uv = new List<Vector2>();
        List<BoneWeight> bw = new List<BoneWeight>();
        int[] t = new int[a.t.Count];
        for (int i = 0; i < a.t.Count; i++)
        {
            (int, Vector2Int) an = (a.t[i], Vector2Int.RoundToInt(a.uv[i] * 16384f));
            int o;
            if (!es.TryGetValue(an, out o))
            {
                o = v.Count; es[an] = o;
                v.Add(kok.InverseTransformPoint(a.v[a.t[i]])); nr.Add(kok.InverseTransformDirection(n[a.t[i]].normalized)); uv.Add(a.uv[i]);
                int[] s = Enumerable.Range(0, 18).OrderByDescending(q => a.w[a.t[i]][q]).Take(4).ToArray();
                float tp = s.Sum(q => a.w[a.t[i]][q]);
                System.Func<int, float> W = q => a.w[a.t[i]][s[q]] / tp;
                bw.Add(new BoneWeight { boneIndex0 = s[0], boneIndex1 = s[1], boneIndex2 = s[2], boneIndex3 = s[3], weight0 = W(0), weight1 = W(1), weight2 = W(2), weight3 = W(3) });
            }
            t[i] = o;
        }
        Mesh m = new Mesh { name = ad };
        m.SetVertices(v); m.SetNormals(nr); m.SetUVs(0, uv);
        m.SetTriangles(t, 0);
        m.boneWeights = bw.ToArray();
        m.bindposes = kemik.Select(q => q.worldToLocalMatrix * kok.localToWorldMatrix).ToArray();
        m.RecalculateTangents();
        m.RecalculateBounds();
        return m;
    }
}
