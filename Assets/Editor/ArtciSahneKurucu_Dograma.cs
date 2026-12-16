// =====================================================================
//  ARTÇI — Pencere doğraması, kırılan cam ve kıvrımlı perde
// =====================================================================

using UnityEngine;
using UnityEngine.Rendering;

public static partial class ArtciSahneKurucu
{
    static Vector3 Pn(bool x, float a, float y, float n) { return x ? new Vector3(a, y, n) : new Vector3(n, y, a); }

    static void Cita(ArtciYapi y, Material m, bool x, float a0, float a1, float y0, float y1, float n0, float n1, float pah = 0.005f)
    {
        Vector3 p = Pn(x, a0, y0, n0), q = Pn(x, a1, y1, n1);
        y.Kutu(m, Vector3.Min(p, q), Vector3.Max(p, q), pah);
    }

    static Material Pvc() { return Duz("PVC", new Color(0.84f, 0.84f, 0.83f), 0.28f); }
    static Material Mermer() { return Yuzey("Mermer", "Doku_Granit", 2.3f, new Color(0.80f, 0.79f, 0.77f), 0.3f, 0.9f); }

    /// PVC doğrama: kasa, kanatlar, kol, iç ve dış denizlik. dis: dışarının yönü (+1 / -1). Cam ayrı nesnedir.
    static KirilanCam PencereYap(string ad, ArtciYapi y, bool x, float a0, float a1, float y0, float y1, float c, float kalinlik, int dis, int kanat,
        bool denizlik, bool kirilir, Transform grup)
    {
        Material pvc = Pvc(), fitil = Duz("Fitil", new Color(0.06f, 0.06f, 0.06f), 0.3f), mermer = Mermer();
        float n = c + dis * kalinlik * 0.18f, d = 0.035f, k = 0.055f;
        Cita(y, pvc, x, a0, a0 + k, y0, y1, n - d, n + d);
        Cita(y, pvc, x, a1 - k, a1, y0, y1, n - d, n + d);
        Cita(y, pvc, x, a0 + k, a1 - k, y1 - k, y1, n - d, n + d);
        Cita(y, pvc, x, a0 + k, a1 - k, y0, y0 + k, n - d, n + d);
        float g = (a1 - a0 - k * 2f) / kanat, ic = n - dis * 0.016f;
        const float s = 0.062f, h = 0.030f;
        for (int i = 0; i < kanat; i++)
        {
            float b0 = a0 + k + g * i, b1 = b0 + g;
            Cita(y, pvc, x, b0, b0 + s, y0 + k - 0.01f, y1 - k + 0.01f, ic - h, ic + h);
            Cita(y, pvc, x, b1 - s, b1, y0 + k - 0.01f, y1 - k + 0.01f, ic - h, ic + h);
            Cita(y, pvc, x, b0 + s, b1 - s, y0 + k - 0.01f, y0 + k + s, ic - h, ic + h);
            Cita(y, pvc, x, b0 + s, b1 - s, y1 - k - s, y1 - k + 0.01f, ic - h, ic + h);
            Cita(y, fitil, x, b0 + s, b1 - s, y0 + k + s, y0 + k + s + 0.004f, ic - 0.018f, ic + 0.018f, 0f);
            Cita(y, fitil, x, b0 + s, b1 - s, y1 - k - s - 0.004f, y1 - k - s, ic - 0.018f, ic + 0.018f, 0f);
            Cita(y, fitil, x, b0 + s, b0 + s + 0.004f, y0 + k + s, y1 - k - s, ic - 0.018f, ic + 0.018f, 0f);
            Cita(y, fitil, x, b1 - s - 0.004f, b1 - s, y0 + k + s, y1 - k - s, ic - 0.018f, ic + 0.018f, 0f);
            // Kol: rozet, boyun, tutamak
            float ko = i % 2 == 0 ? b1 - s * 0.5f : b0 + s * 0.5f, ky = denizlik ? (y0 + y1) * 0.5f : y0 + 1.02f;
            Cita(y, pvc, x, ko - 0.014f, ko + 0.014f, ky - 0.035f, ky + 0.035f, ic - dis * h, ic - dis * (h + 0.010f), 0.003f);
            Cita(y, pvc, x, ko - 0.010f, ko + 0.010f, ky - 0.115f, ky + 0.010f, ic - dis * (h + 0.028f), ic - dis * (h + 0.042f), 0.004f);
            Cita(y, pvc, x, ko - 0.009f, ko + 0.009f, ky - 0.009f, ky + 0.009f, ic - dis * (h + 0.008f), ic - dis * (h + 0.034f), 0.002f);
        }
        if (denizlik)
        {
            float icYuz = c - dis * kalinlik * 0.5f, disYuz = c + dis * kalinlik * 0.5f;
            Cita(y, mermer, x, a0 - 0.05f, a1 + 0.05f, y0 - 0.028f, y0 + 0.002f, n - dis * d, icYuz - dis * 0.05f, 0.006f);
            Cita(y, mermer, x, a0 - 0.04f, a1 + 0.04f, y0 - 0.028f, y0 + 0.002f, n + dis * d, disYuz + dis * 0.05f, 0.006f);
            // Üstüne konan saksı düşmesin.
            BoxCollider dc = new GameObject(ad + "_Denizlik").AddComponent<BoxCollider>();
            dc.transform.SetParent(grup, false);
            float o0 = n - dis * d, o1 = icYuz - dis * 0.05f;
            dc.center = Pn(x, (a0 + a1) * 0.5f, y0 - 0.013f, (o0 + o1) * 0.5f);
            float der = Mathf.Abs(o1 - o0);
            dc.size = x ? new Vector3(a1 - a0 + 0.1f, 0.030f, der) : new Vector3(der, 0.030f, a1 - a0 + 0.1f);
        }

        GameObject cam = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cam.name = ad + "_Cam";
        cam.transform.SetParent(grup, false);
        cam.transform.position = Pn(x, (a0 + a1) * 0.5f, (y0 + y1) * 0.5f, ic);
        Vector2 cb = new Vector2(a1 - a0 - k * 2f, y1 - y0 - k * 2f);
        cam.transform.localScale = x ? new Vector3(cb.x, cb.y, 0.012f) : new Vector3(0.012f, cb.y, cb.x);
        MeshRenderer cr = cam.GetComponent<MeshRenderer>();
        cr.sharedMaterial = PencereCami();
        cr.shadowCastingMode = ShadowCastingMode.Off;
        if (!kirilir) return null;

        // Görünmez engel: cam kırılsa da oyuncu pencereden düşmez.
        GameObject engel = new GameObject(ad + "_Engel");
        engel.transform.SetParent(grup, false);
        engel.layer = LayerMask.NameToLayer("Ignore Raycast");
        BoxCollider eb = engel.AddComponent<BoxCollider>();
        eb.center = Pn(x, (a0 + a1) * 0.5f, (y0 + y1) * 0.5f, n + dis * 0.03f);
        eb.size = x ? new Vector3(a1 - a0, y1 - y0, 0.02f) : new Vector3(0.02f, y1 - y0, a1 - a0);

        KirilanCam kc = cam.AddComponent<KirilanCam>();
        kc.cam = cr;
        kc.icYon = x ? new Vector3(0f, 0f, -dis) : new Vector3(-dis, 0f, 0f);
        GameObject par = new GameObject(ad + "_Kiriklar");
        par.transform.SetParent(grup, false);
        kc.parcalar = par;
        System.Random rs = new System.Random(Mathf.RoundToInt(a0 * 131f + c * 977f));
        Material kirik = Saydam("CamKirigi", new Color(0.78f, 0.90f, 0.88f, 0.32f), 0.97f, false);
        const int N = 3, M = 4;
        for (int i = 0; i < kanat; i++)
        {
            float b0 = a0 + k + g * i + 0.066f, b1 = a0 + k + g * (i + 1) - 0.066f, v0 = y0 + k + 0.066f, v1 = y1 - k - 0.066f;
            Vector2[,] q = new Vector2[N + 1, M + 1];
            for (int e = 0; e <= N; e++)
                for (int t = 0; t <= M; t++)
                    q[e, t] = new Vector2(Mathf.Lerp(b0, b1, (e + (e > 0 && e < N ? (float)rs.NextDouble() * 0.7f - 0.35f : 0f)) / N),
                        Mathf.Lerp(v0, v1, (t + (t > 0 && t < M ? (float)rs.NextDouble() * 0.7f - 0.35f : 0f)) / M));
            for (int e = 0; e < N; e++)
                for (int t = 0; t < M; t++)
                {
                    KirikYap(par.transform, q[e, t], q[e + 1, t], q[e + 1, t + 1], x, ic, kirik);
                    KirikYap(par.transform, q[e, t], q[e + 1, t + 1], q[e, t + 1], x, ic, kirik);
                }
        }
        par.SetActive(false);
        return kc;
    }

    static void KirikYap(Transform ebeveyn, Vector2 a, Vector2 b, Vector2 c, bool x, float n, Material m)
    {
        Vector2 o = (a + b + c) / 3f;
        Vector3 nn = x ? Vector3.forward : Vector3.right;
        Vector3[] p = { Pn(x, a.x - o.x, a.y - o.y, 0f), Pn(x, b.x - o.x, b.y - o.y, 0f), Pn(x, c.x - o.x, c.y - o.y, 0f) };
        ArtciYapi y = new ArtciYapi("Kirik", ebeveyn, false);
        Vector3 h = nn * 0.002f;
        y.Dortgen(m, p[0] + h, p[1] + h, p[2] + h, p[2] + h, nn);
        y.Dortgen(m, p[0] - h, p[1] - h, p[2] - h, p[2] - h, -nn);
        for (int i = 0; i < 3; i++)
        {
            Vector3 e = p[(i + 1) % 3] - p[i];
            Vector3 dy = Vector3.Cross(e, nn).normalized;
            if (Vector3.Dot(dy, p[i]) < 0f) dy = -dy;
            y.Dortgen(m, p[i] - h, p[(i + 1) % 3] - h, p[(i + 1) % 3] + h, p[i] + h, dy);
        }
        GameObject g = y.Bitir(true, false);
        g.transform.position = Pn(x, o.x, o.y, n);
        Bounds bb = g.GetComponent<MeshFilter>().sharedMesh.bounds;
        BoxCollider bc = g.AddComponent<BoxCollider>();
        bc.center = bb.center;
        bc.size = bb.size * 0.55f + nn * 0.003f;
        g.AddComponent<Rigidbody>().mass = 0.08f;
    }

    /// Kıvrımlı perde. n: düzlemin duvara dik konumu. genlik: kıvrım derinliği.
    static void PerdeYap(string ad, Material m, bool x, float a0, float a1, float yUst, float yAlt, float n, float genlik, float kivrim, int tohum, Transform grup, int odaYonu = 0)
    {
        ArtciYapi y = new ArtciYapi(ad, grup, false);
        int nk = Mathf.Max(8, Mathf.CeilToInt((a1 - a0) / kivrim * 8f));
        const int ny = 12;
        Vector3[,] p = new Vector3[ny + 1, nk + 1];
        for (int i = 0; i <= ny; i++)
            for (int k = 0; k <= nk; k++)
            {
                float t = i / (float)ny, s = k / (float)nk;
                float f = s * (a1 - a0) / kivrim * Mathf.PI * 2f;
                float g = genlik * Mathf.Lerp(0.55f, 1f, t) * (0.75f + 0.5f * Mathf.PerlinNoise(s * 6f + tohum, t * 0.8f));
                float kay = (Mathf.PerlinNoise(s * 4f + tohum * 3.1f, t * 1.4f) - 0.5f) * 0.05f * t;
                p[i, k] = Pn(x, Mathf.Lerp(a0, a1, s) + kay, Mathf.Lerp(yUst, yAlt, t), n + Mathf.Sin(f + kay * 12f) * g);
            }
        y.Izgara(m, p, false, new Vector2(1.35f, 1f));
        GameObject o = y.Bitir(false, m.renderQueue < 2900);
        if (odaYonu != 0) SondaNoktasi(o, Pn(x, (a0 + a1) * 0.5f, (yUst + yAlt) * 0.5f, n + odaYonu * 0.6f));
    }
}
