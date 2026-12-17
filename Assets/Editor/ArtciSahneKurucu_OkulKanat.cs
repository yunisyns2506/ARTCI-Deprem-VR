// =====================================================================
//  ARTÇI — Okul: batı ve arka koridor, acil çıkış kapısı, çelik yangın merdiveni,
//  yön levhaları, tahliye planı ve depremde çöken ana merdiven
// =====================================================================

using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Bosluk = ArtciYapi.Bosluk;

public static partial class ArtciSahneKurucu
{
    /// Düz resim yüzeyi (levha, plan). yAci: bakan kişinin baktığı yön (0: +Z'ye bakan görür).
    static GameObject DokuLevha(string ad, string doku, Vector3 k, float yAci, float en, float boy, float isik, Transform g)
    {
        string dy = "Assets/Models/ARTCI/Dokular/" + doku + ".png";
        TextureImporter ti = AssetImporter.GetAtPath(dy) as TextureImporter;
        if (ti != null && ti.npotScale != TextureImporterNPOTScale.None)
        {
            ti.npotScale = TextureImporterNPOTScale.None;
            ti.maxTextureSize = 2048;
            ti.anisoLevel = 8;
            ti.mipmapEnabled = true;
            ti.textureCompression = TextureImporterCompression.CompressedHQ;
            ti.SaveAndReimport();
        }
        Material m = Yuzey(doku, null, 1f, new Color(0.86f, 0.86f, 0.86f), 1f, 0.35f);
        Texture2D t = AssetDatabase.LoadAssetAtPath<Texture2D>(dy);
        m.SetTexture("_BaseMap", t);
        if (isik > 0f)
        {
            m.SetTexture("_EmissionMap", t);
            m.SetColor("_EmissionColor", Color.white * isik);
            m.EnableKeyword("_EMISSION");
        }
        Mesh a = new Mesh { name = ad };
        float x = en * 0.5f, y = boy * 0.5f;
        a.vertices = new[] { new Vector3(-x, -y, 0f), new Vector3(-x, y, 0f), new Vector3(x, y, 0f), new Vector3(x, -y, 0f) };
        a.normals = new[] { Vector3.back, Vector3.back, Vector3.back, Vector3.back };
        a.uv = new[] { new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f) };
        a.triangles = new[] { 0, 1, 2, 0, 2, 3 };
        a.RecalculateBounds();
        ArtciYapi.AgKaydet(a);
        GameObject o = new GameObject(ad);
        o.transform.SetParent(g, false);
        o.transform.position = k;
        o.transform.rotation = Quaternion.Euler(0f, yAci, 0f);
        o.AddComponent<MeshFilter>().sharedMesh = a;
        MeshRenderer r = o.AddComponent<MeshRenderer>();
        r.sharedMaterial = m;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return o;
    }

    /// Tavandan zincirle sarkan acil çıkış levhası. Arkası düz yeşildir.
    static void AsiliLevha(string doku, Vector3 k, float yAci, Transform g)
    {
        Transform t = Bos("YonLevhasi", g, k, Quaternion.Euler(0f, yAci, 0f));
        ArtciYapi y = new ArtciYapi("Govde", t, false);
        y.KutuM(Duz("LevhaYesil", new Color(0.015f, 0.27f, 0.12f), 0.45f), Vector3.zero, new Vector3(0.90f, 0.34f, 0.03f), 0.004f);
        foreach (float x in new[] { -0.36f, 0.36f }) y.Boru(Celik(), 0.003f, 6, new Vector3(x, 0.17f, 0f), new Vector3(x, ETavan - k.y, 0f));
        y.Bitir(false, false);
        DokuLevha("Resim", doku, t.TransformPoint(new Vector3(0f, 0f, -0.0165f)), yAci, 0.88f, 0.33f, 0.45f, t);
    }

    /// Çerçeveli tahliye planı.
    static GameObject TahliyePlani(string doku, Vector3 k, float yAci, Transform g)
    {
        Transform t = Bos("TahliyePlani", g, k, Quaternion.Euler(0f, yAci, 0f));
        ArtciYapi y = new ArtciYapi("Cerceve", t, false);
        y.Kutu(Duz("AluminyumKoyu", new Color(0.13f, 0.14f, 0.15f), 0.55f, 0.6f), new Vector3(-0.64f, -0.463f, -0.016f), new Vector3(0.64f, 0.463f, 0f), 0.004f);
        y.Bitir(false, false);
        DokuLevha("Resim", doku, t.TransformPoint(new Vector3(0f, 0f, -0.0168f)), yAci, 1.24f, 0.882f, 0f, t);
        BoxCollider b = t.gameObject.AddComponent<BoxCollider>();
        b.size = new Vector3(1.28f, 0.93f, 0.05f);
        return t.gameObject;
    }

    // =================================================================
    //  Batı ve arka (kuzey) koridor: dışarı açılan acil çıkışa giden uzun yol
    // =================================================================
    static void OkulKanat(OkulEsyasi e, Transform g, Transform gEsya)
    {
        Material ust = Boya("OkulUst", new Color(0.93f, 0.92f, 0.87f)), kAlt = Boya("OkulKoridorBant", new Color(0.74f, 0.66f, 0.50f)), cep = Cephe("Okul", new Color(0.93f, 0.80f, 0.60f));
        Material silme = Duz("Silme", new Color(0.70f, 0.69f, 0.66f), 0.25f), sup = Yuzey("OkulSupurgelik", "Doku_Granit", 2.3f, new Color(0.34f, 0.33f, 0.32f), 0.2f, 0.9f), taban = Yuzey("CepheTas", "Doku_FircaBeton", 2f, new Color(0.60f, 0.57f, 0.53f), 1f, 0.8f);
        Material mozaik = Yuzey("OkulMozaik", "Doku_Granit", 1.9f, new Color(0.62f, 0.60f, 0.56f), 0.25f, 1f);
        float y = EY, yu = EY + OKat;
        ArtciYapi d = new ArtciYapi("KanatDuvarlari", g, true), dis = new ArtciYapi("KanatOteKatlar", g, true), uz = new ArtciYapi("KanatUzakPencereler", g, false);

        Bosluk[] bati = { new Bosluk(7.4f, 9.2f, y + 0.95f, y + 2.6f), new Bosluk(11.0f, 12.8f, y + 0.95f, y + 2.6f) };
        Bosluk[] guney = { new Bosluk(-9.2f, -7.4f, y + 0.95f, y + 2.6f), new Bosluk(-5.4f, -3.6f, y + 0.95f, y + 2.6f), new Bosluk(-1.6f, 0.2f, y + 0.95f, y + 2.6f), new Bosluk(2.2f, 4.0f, y + 0.95f, y + 2.6f) };
        float[] kx = { -9.8f, -2.0f, 5.4f };
        Bosluk[] kapi = { Kb(kx[0], y), Kb(kx[1], y), Kb(kx[2], y) };
        Bosluk acil = new Bosluk(15.12f, 16.18f, y, y + 2.16f);

        IkiRenkDuvar(d, g, false, 6.24f, 17.0f, -13.77f, 0.26f, y, yu, cep, cep, kAlt, ust, ust);
        IkiRenkDuvar(d, g, false, 6.24f, 14.4f, -10.87f, 0.26f, y, yu, kAlt, ust, cep, cep, ust, bati);
        IkiRenkDuvar(d, g, true, -11.0f, 8.9f, 14.27f, 0.26f, y, yu, cep, cep, kAlt, ust, ust, guney);
        IkiRenkDuvar(d, g, true, -13.64f, 8.9f, 17.07f, 0.14f, y, ETavan, kAlt, ust, null, null, ust, kapi);
        IkiRenkDuvar(d, g, false, 14.14f, 17.14f, 9.03f, 0.26f, y, yu, kAlt, ust, cep, cep, silme, acil);
        d.Bitir();

        ArtciYapi s = new ArtciYapi("KanatSupurgelik", g, false);
        s.Supurgelik(sup, null, false, 3.64f, 17.0f, -13.64f, 1, y, ETavan, false);
        s.Supurgelik(sup, null, false, 6.24f, 14.4f, -11.0f, -1, y, ETavan, true);
        s.Supurgelik(sup, null, true, -11.0f, 8.9f, 14.4f, 1, y, ETavan, false);
        s.Supurgelik(sup, null, true, -13.64f, 8.9f, 17.0f, -1, y, ETavan, false, kapi);
        s.Bitir(false, false);

        ZeminYap("Zemin_BatiKoridor", mozaik, -13.64f, -11.0f, 6.24f, 17.0f, y, g);
        ZeminYap("Zemin_ArkaKoridor", mozaik, -11.0f, 8.9f, 14.4f, 17.0f, y, g);
        ArtciYapi tv = new ArtciYapi("KanatTavan", g, true);
        tv.Dortgen(TavanBoyasi(), new Vector3(-13.64f, ETavan, 6.24f), new Vector3(-11.0f, ETavan, 6.24f), new Vector3(-11.0f, ETavan, 17.0f), new Vector3(-13.64f, ETavan, 17.0f), Vector3.down);
        tv.Dortgen(TavanBoyasi(), new Vector3(-11.0f, ETavan, 14.4f), new Vector3(8.9f, ETavan, 14.4f), new Vector3(8.9f, ETavan, 17.0f), new Vector3(-11.0f, ETavan, 17.0f), Vector3.down);
        foreach (float bz in new[] { 6.37f, 10.1f, 14.27f }) tv.Kutu(TavanBoyasi(), new Vector3(-13.64f, ETavan - 0.28f, bz - 0.14f), new Vector3(-11.0f, ETavan + 0.02f, bz + 0.14f), 0.006f);
        foreach (float bx in new[] { -10.87f, -6.4f, -2.6f, 1.2f, 5.0f }) tv.Kutu(TavanBoyasi(), new Vector3(bx - 0.14f, ETavan - 0.28f, 14.4f), new Vector3(bx + 0.14f, ETavan + 0.02f, 17.0f), 0.006f);
        tv.Bitir();

        ArtciYapi pk = new ArtciYapi("Dograma_BatiKoridor", g, false), pa = new ArtciYapi("Dograma_ArkaKoridor", g, false);
        for (int i = 0; i < bati.Length; i++) PencereYap("Pencere_Bati_" + i, pk, false, bati[i].a0, bati[i].a1, bati[i].y0, bati[i].y1, -10.87f, 0.26f, 1, 2, true, false, g);
        for (int i = 0; i < guney.Length; i++) PencereYap("Pencere_Arka_" + i, pa, true, guney[i].a0, guney[i].a1, guney[i].y0, guney[i].y1, 14.27f, 0.26f, -1, 2, true, false, g);
        SondaNoktasi(pk.Bitir(), V(-11.8f, 1.7f, 10.1f));
        SondaNoktasi(pa.Bitir(), V(-2f, 1.7f, 15.2f));
        foreach (float x in kx)
        {
            GameObject ks = EkModel("Kasa", "Model_Kapi_Kasa", V(x, 0f, 17.07f), 0f, g);
            ArtciYapi.Duragan(ks); AcikCeviz(ks);
            GameObject kn = EkModel("Kanat", "Model_Kapi_Kanat", V(x + 0.425f, 0f, 17.07f), 0f, g);
            kn.AddComponent<BoxCollider>();
            ArtciYapi.Duragan(kn); AcikCeviz(kn);
        }
        string[] oda = { "10-C", "KÜTÜPHANE", "FEN LABORATUVARI" };
        for (int i = 0; i < 3; i++) Yazi("Tabela_Arka_" + i, oda[i], V(kx[i] + 1.15f, 1.75f, 16.995f), 0f, i == 0 ? 0.018f : 0.012f, new Color(0.14f, 0.16f, 0.18f), g);

        // --- Öteki katlar, iç avlu cepheleri ve kuzey kanadı ---
        for (int f = 0; f < 3; f++)
        {
            float b = f * OKat, t = b + OKat;
            Material m = f == 0 ? taban : cep;
            List<Bosluk> bw = new List<Bosluk>(), gw = new List<Bosluk>();
            if (f != 1)
            {
                for (int i = 0; i < 2; i++) bw.Add(new Bosluk(bati[i].a0, bati[i].a1, b + 0.95f, b + 2.6f));
                for (int i = 0; i < 4; i++) gw.Add(new Bosluk(guney[i].a0, guney[i].a1, b + 0.95f, b + 2.6f));
                dis.Duvar(false, 6.5f, 14.14f, -10.87f, 0.26f, b, t, null, m, silme, bw.ToArray());
                dis.Duvar(true, -10.74f, 9.16f, 14.27f, 0.26f, b, t, m, null, silme, gw.ToArray());
                dis.Duvar(false, 6.5f, 20.93f, -13.77f, 0.26f, b, t, m, null, silme);
                dis.Duvar(false, 12.26f, 20.93f, 9.03f, 0.26f, b, t, null, m, silme);
                foreach (Bosluk q in bw) UzakPencere(uz, false, q, -10.87f, 1, 0.26f);
                foreach (Bosluk q in gw) UzakPencere(uz, true, q, 14.27f, -1, 0.26f);
            }
            else
            {
                dis.Duvar(false, 17.0f, 20.93f, -13.77f, 0.26f, b, t, m, null, silme);
                dis.Duvar(false, 12.26f, 14.14f, 9.03f, 0.26f, b, t, m, m, silme);
                dis.Duvar(false, 17.14f, 20.93f, 9.03f, 0.26f, b, t, null, m, silme);
            }
            dis.Duvar(true, -13.9f, 9.16f, 20.80f, 0.26f, b, t, null, m, silme);
            if (f > 0) uz.Kutu(silme, new Vector3(9.16f, b - 0.12f, 12.3f), new Vector3(9.22f, b, 20.95f), 0.008f);
        }
        uz.Kutu(silme, new Vector3(-14.1f, 10.2f, 6.7f), new Vector3(-10.55f, 10.45f, 21.0f), 0.02f);
        uz.Kutu(silme, new Vector3(-10.55f, 10.2f, 13.95f), new Vector3(9.36f, 10.45f, 21.0f), 0.02f);
        uz.Kutu(silme, new Vector3(8.75f, 10.2f, 12.3f), new Vector3(9.36f, 10.45f, 13.95f), 0.02f);
        uz.Kutu(cep, new Vector3(8.0f, 10.45f, 14.1f), new Vector3(9.16f, 10.9f, 20.9f), 0.01f);
        dis.Bitir();
        uz.Bitir();

        // --- Koridor eşyaları ---
        for (int i = 0; i < 4; i++) SabitEsya("Model_OkulDolabi", V(-13.44f, 0f, 7.2f + i * 1.5f), 90f, gEsya);
        SabitEsya("Model_OkulDolabi", V(-6.4f, 0f, 16.80f), 180f, gEsya);
        SabitEsya("Model_OkulDolabi", V(1.4f, 0f, 16.80f), 180f, gEsya);
        SabitEsya("Model_Saksi", V(-13.2f, 0f, 16.5f), 0f, gEsya);
        SabitEsya("Model_CopKutusu", V(8.45f, 0f, 14.75f), 0f, gEsya);
        ArtciYapi.Duragan(EkModel("YanginSondurucu", "Model_YanginSondurucu", V(-11.18f, 0.75f, 13.4f), -90f, gEsya));
        ArtciYapi.Duragan(EkModel("YanginSondurucu", "Model_YanginSondurucu", V(4.6f, 0.75f, 14.57f), 0f, gEsya));
        ArtciYapi.Duragan(EkModel("YanginAlarmi", "Model_YanginAlarmi", V(5.0f, 1.45f, 14.405f), 0f, gEsya));
        TahliyePlani("Plan_Koridor", V(-9.5f, 1.55f, 6.235f), 0f, gEsya);
        AsiliLevha("Levha_Duz", V(-5.2f, 2.45f, 4.94f), -90f, gEsya);
        AsiliLevha("Levha_Sag", V(-10.2f, 2.45f, 4.94f), -90f, gEsya);
        AsiliLevha("Levha_Sag", V(-12.32f, 2.45f, 13.6f), 0f, gEsya);
        AsiliLevha("Levha_Duz", V(-1.0f, 2.45f, 15.7f), 90f, gEsya);
        DokuLevha("KapiUstuLevha", "Levha_Kapi", V(8.893f, 2.42f, 15.65f), 90f, 0.92f, 0.345f, 0.6f, gEsya);

        AcilKapiKur(e, g);
        YanginMerdiveni(e, g);
    }

    static void AcilKapiKur(OkulEsyasi e, Transform g)
    {
        Material alu = Duz("AluminyumKoyu", new Color(0.13f, 0.14f, 0.15f), 0.55f, 0.6f), kir = Duz("AcilKapiKirmizi", new Color(0.60f, 0.10f, 0.08f), 0.4f, 0.1f);
        ArtciYapi k = new ArtciYapi("AcilKapiKasasi", g, false);
        foreach (float z in new[] { 15.12f, 16.12f }) k.Kutu(alu, V(8.96f, 0f, z), V(9.10f, 2.16f, z + 0.06f), 0.004f);
        k.Kutu(alu, V(8.96f, 2.10f, 15.12f), V(9.10f, 2.16f, 16.18f), 0.004f);
        k.Kutu(Granit(), V(8.88f, -0.05f, 15.12f), V(9.2f, 0.004f, 16.18f));
        k.Bitir();
        Transform m = Bos("AcilKapi", g, V(9.06f, 0f, 16.12f), Quaternion.identity);
        ArtciYapi a = new ArtciYapi("AcilKapiAgi", m, false);
        a.Kutu(kir, new Vector3(-0.025f, 0.01f, -0.93f), new Vector3(0.025f, 2.09f, -0.01f), 0.004f);
        a.Boru(Celik(), 0.016f, 10, ArtciYapi.Yuvarla(0.03f, new Vector3(-0.025f, 1.02f, -0.85f), new Vector3(-0.09f, 1.02f, -0.85f), new Vector3(-0.09f, 1.02f, -0.10f), new Vector3(-0.025f, 1.02f, -0.10f)));
        a.Kutu(Duz("LevhaYesil", new Color(0.015f, 0.27f, 0.12f), 0.45f), new Vector3(-0.0275f, 1.16f, -0.70f), new Vector3(-0.024f, 1.30f, -0.24f));
        a.Carpisma(new Vector3(0f, 1.05f, -0.47f), new Vector3(0.06f, 2.1f, 0.92f));
        a.Bitir(true);
        YerelYazi("Yazi", "İTEREK AÇ", m, new Vector3(-0.029f, 1.23f, -0.47f), 0.009f, new Color(0.95f, 0.95f, 0.92f), TextAnchor.MiddleCenter).transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
        m.gameObject.AddComponent<Rigidbody>().isKinematic = true;
        e.acilKapi = m;
    }

    /// Binanın doğu cephesine asılı çelik yangın merdiveni: 1. kat sahanlığı → ara sahanlık → bahçe.
    static void YanginMerdiveni(OkulEsyasi e, Transform bina)
    {
        Transform g = new GameObject("YanginMerdiveni").transform;
        g.SetParent(bina, false);
        const float H = OKat, Y = OKat * 0.5f;
        Material bas = Duz("CelikBasamak", new Color(0.34f, 0.36f, 0.37f), 0.42f, 0.55f), kir = Duz("CelikKiris", new Color(0.20f, 0.22f, 0.23f), 0.45f, 0.45f), kor = Duz("KorkulukSari", new Color(0.78f, 0.56f, 0.07f), 0.5f, 0.1f);
        ArtciYapi b = new ArtciYapi("CelikBasamaklar", g, false), k = new ArtciYapi("CelikKorkuluk", g, false);
        // Sahanlıklar: ızgaralı tabla + kenar kirişi
        System.Action<float, float, float, float, float> sahan = (x0, x1, z0, z1, y) =>
        {
            b.Kutu(bas, new Vector3(x0, y - 0.035f, z0), new Vector3(x1, y, z1), 0.003f);
            for (float x = x0 + 0.08f; x < x1; x += 0.16f) b.Kutu(kir, new Vector3(x - 0.004f, y - 0.001f, z0 + 0.04f), new Vector3(x + 0.004f, y + 0.003f, z1 - 0.04f));
            b.Kutu(kir, new Vector3(x0, y - 0.17f, z0), new Vector3(x1, y - 0.035f, z0 + 0.07f)); b.Kutu(kir, new Vector3(x0, y - 0.17f, z1 - 0.07f), new Vector3(x1, y - 0.035f, z1));
            b.Kutu(kir, new Vector3(x0, y - 0.17f, z0), new Vector3(x0 + 0.07f, y - 0.035f, z1)); b.Kutu(kir, new Vector3(x1 - 0.07f, y - 0.17f, z0), new Vector3(x1, y - 0.035f, z1));
            GameObject o = new GameObject("Sahanlik");
            o.transform.SetParent(g, false);
            BoxCollider c = o.AddComponent<BoxCollider>();
            c.center = new Vector3((x0 + x1) * 0.5f, y - 0.05f, (z0 + z1) * 0.5f); c.size = new Vector3(x1 - x0, 0.1f, z1 - z0);
            zeminler.Add(o);
        };
        sahan(9.16f, 10.8f, 14.9f, 16.45f, H);
        sahan(9.20f, 12.1f, 10.95f, 12.5f, Y);
        MerdivenKolu(b, k, bas, kir, kor, 9.25f, 10.6f, 12.5f, 14.9f, Y, 1, g, "Acil_A", Y, 10);
        MerdivenKolu(b, k, bas, kir, kor, 10.8f, 12.1f, 14.9f, 12.5f, 0f, -1, g, "Acil_B", Y, 10);
        // Dış korkuluklar
        System.Action<Vector3, Vector3> kork = (p, q) =>
        {
            Vector3 u = Vector3.up;
            k.Boru(kor, 0.021f, 10, p + u * 1.0f, q + u * 1.0f);
            foreach (float h in new[] { 0.35f, 0.68f }) k.Boru(kir, 0.012f, 8, p + u * h, q + u * h);
            int n = Mathf.Max(1, Mathf.RoundToInt(Vector3.Distance(p, q) / 0.8f));
            for (int i = 0; i <= n; i++) { Vector3 c = Vector3.Lerp(p, q, i / (float)n); k.Boru(kir, 0.017f, 8, c + Vector3.down * 0.10f, c + u * 1.0f); }
        };
        kork(new Vector3(9.18f, H, 16.42f), new Vector3(10.77f, H, 16.42f)); kork(new Vector3(10.77f, H, 16.42f), new Vector3(10.77f, H, 14.93f));
        kork(new Vector3(9.22f, Y, 10.98f), new Vector3(12.07f, Y, 10.98f)); kork(new Vector3(12.07f, Y, 10.98f), new Vector3(12.07f, Y, 12.5f));
        kork(new Vector3(12.07f, Y, 12.5f), new Vector3(12.07f, 0.12f, 14.9f));
        kork(new Vector3(9.29f, H, 14.9f), new Vector3(9.29f, Y, 12.5f));
        k.Carpisma(new Vector3(9.98f, H + 0.9f, 16.48f), new Vector3(1.7f, 2.2f, 0.08f)); k.Carpisma(new Vector3(10.83f, H + 0.9f, 15.68f), new Vector3(0.08f, 2.2f, 1.6f));
        k.Carpisma(new Vector3(10.65f, Y + 0.9f, 10.92f), new Vector3(3f, 2.2f, 0.08f)); k.Carpisma(new Vector3(12.14f, 1.6f, 12.9f), new Vector3(0.08f, 3.6f, 4.0f));
        k.Carpisma(new Vector3(10.7f, 2.2f, 13.75f), new Vector3(0.10f, 4.4f, 2.3f));
        // Taşıyıcı ayaklar
        foreach (Vector3 a in new[] { new Vector3(9.28f, Y, 11.0f), new Vector3(12.04f, Y, 11.0f), new Vector3(12.04f, Y, 12.44f), new Vector3(9.28f, H, 16.38f), new Vector3(10.74f, H, 16.38f), new Vector3(10.70f, H, 14.96f) })
        {
            k.KutuM(kir, new Vector3(a.x, (a.y - 0.17f) * 0.5f, a.z), new Vector3(0.09f, a.y - 0.17f, 0.09f), 0.004f);
            k.KutuM(kir, new Vector3(a.x, 0.008f, a.z), new Vector3(0.20f, 0.016f, 0.20f), 0.002f);
        }
        b.Bitir(); k.Bitir();
        // Kapı saçağı ve dış levha
        ArtciYapi c2 = new ArtciYapi("AcilSacak", g, false);
        c2.Kutu(Duz("Silme", new Color(0.70f, 0.69f, 0.66f), 0.25f), new Vector3(9.16f, H + 2.72f, 14.8f), new Vector3(10.7f, H + 2.82f, 16.5f), 0.01f);
        c2.Bitir();
        DokuLevha("DisLevha", "Levha_Kapi", new Vector3(9.168f, H + 2.42f, 15.65f), -90f, 0.92f, 0.345f, 0.3f, g);
        // VR'da tutulan tırabzan
        for (int i = 0; i < 6; i++)
        {
            float t = (i + 0.5f) / 6f;
            Transform tr = Bos("Tirabzan_" + i, g, new Vector3(10.57f, Mathf.Lerp(H, Y, t) + 0.95f, Mathf.Lerp(14.9f, 12.5f, t)), Quaternion.identity);
            tr.gameObject.AddComponent<Tutunma>().tutamak = TutamakYap(tr.gameObject, Vector3.zero, new Vector3(0.16f, 0.35f, 0.42f));
        }
    }

    // =================================================================
    //  Sarsıntıda çökenler (başta kapalı, sarsıntı sırasında görünür)
    // =================================================================
    static void OkulEnkazi(OkulEsyasi e, Transform g)
    {
        Material tozlu = Yuzey("EnkazTozluBeton", "Doku_KirikBeton", 0.6f, new Color(0.50f, 0.485f, 0.46f), 1.2f, 0.35f), siva = Yuzey("KabaSiva", "Doku_Siva", 1f, new Color(0.60f, 0.57f, 0.53f), 1f, 0.2f), doseme = Yuzey("EnkazDosemeAlti", "Doku_DosemeAlti", 1.3f, new Color(0.50f, 0.487f, 0.46f), 0.75f, 0.5f);
        Material tugla = Yuzey("EnkazTugla", "Doku_KirikBeton", 0.45f, new Color(0.36f, 0.215f, 0.16f), 1.2f, 0.3f);
        Material kirli = Yuzey("TozluMozaik", "Doku_Granit", 1.9f, new Color(0.46f, 0.44f, 0.41f), 0.5f, 0.35f);     // üst katın tozlanmış zemini
        System.Random r = new System.Random(5);
        // --- Ana merdiven: üst sahanlığın döşemesi basamakların ağzına inmiş ---
        Transform m = Bos("MerdivenEnkazi", g, Vector3.zero, Quaternion.identity);
        ArtciYapi y = new ArtciYapi("CokenDoseme", m, false);
        inceKirik = true;
        Vector3[] c = { V(6.75f, 1.02f, 7.35f), V(8.15f, 0.78f, 7.15f), V(7.35f, 1.72f, 7.75f) }, bo = { new Vector3(1.85f, 0.20f, 2.1f), new Vector3(1.45f, 0.20f, 1.7f), new Vector3(2.5f, 0.18f, 1.2f) };
        Quaternion[] q = { Quaternion.Euler(-52f, 6f, 5f), Quaternion.Euler(-34f, -14f, -11f), Quaternion.Euler(-64f, -4f, 3f) };
        for (int i = 0; i < 3; i++) { KirikBeton(y, i == 1 ? tozlu : doseme, i == 2 ? tozlu : kirli, c[i], bo[i], q[i], 210 + i * 3, 0.10f); Filizler(y, c[i], q[i], bo[i], 6, 220 + i); }
        for (int i = 0; i < 70; i++)
        {
            float u = (float)r.NextDouble(), s = 0.05f + 0.30f * Mathf.Pow((float)r.NextDouble(), 2.2f), z = 6.35f + 1.9f * Mathf.Pow((float)r.NextDouble(), 0.8f);
            float yuk = Mathf.Clamp01((z - 6.3f) / 1.1f) * 0.55f * (float)r.NextDouble();
            KirikBeton(y, i % 5 == 0 ? tugla : i % 7 == 0 ? siva : tozlu, null, V(6.0f + u * 2.8f, yuk + s * 0.3f, z), new Vector3(s * 1.4f, s * 0.8f, s * 1.1f), Quaternion.Euler((float)r.NextDouble() * 60f, (float)r.NextDouble() * 360f, (float)r.NextDouble() * 60f), 240 + i, s * 0.3f);
        }
        y.Carpisma(V(7.4f, 1.5f, 7.3f), new Vector3(3.0f, 3.0f, 1.3f));
        y.Bitir(true);
        e.merdivenEnkazi = m.gameObject;

        // --- Batı ve arka koridor: devrilen dolap, düşen sıva, sarkan lamba ---
        Transform k = Bos("KoridorEnkazi", g, Vector3.zero, Quaternion.identity);
        GameObject dl = EkModel("DevrikDolap", "Model_OkulDolabi", Vector3.zero, 0f, k);
        Bounds b = AgSiniri(dl);
        // Arkası güney duvarındaymış gibi öne (kuzeye) yüzüstü kapaklanmış
        dl.transform.rotation = Quaternion.Euler(0f, 9f, 0f) * Quaternion.Euler(87f, 0f, 0f);
        dl.transform.position = V(-1.1f, 0f, 14.55f) - dl.transform.rotation * new Vector3(b.center.x, b.min.y, b.max.z);
        BoxCollider dc = dl.AddComponent<BoxCollider>();
        dc.center = b.center; dc.size = b.size;
        ArtciYapi h = new ArtciYapi("KoridorMolozu", k, false);
        System.Action<float, float, float, int, int> yigin = (x, z, rr, adet, t) =>
        {
            for (int i = 0; i < adet; i++)
            {
                float a = (float)r.NextDouble() * 6.283f, uz = Mathf.Sqrt((float)r.NextDouble()) * rr, s = (0.04f + 0.26f * Mathf.Pow((float)r.NextDouble(), 2.4f)) * (1.25f - 0.6f * uz / rr);
                float yy = Mathf.Max(0f, 1f - uz / (rr * 0.7f)) * 0.30f * (float)r.NextDouble();
                KirikBeton(h, i % 4 == 0 ? siva : i % 9 == 0 ? tugla : tozlu, null, V(x + Mathf.Cos(a) * uz, yy + s * 0.3f, z + Mathf.Sin(a) * uz), new Vector3(s * 1.4f, s * 0.7f, s * 1.1f), Quaternion.Euler((float)r.NextDouble() * 50f, (float)r.NextDouble() * 360f, (float)r.NextDouble() * 50f), t + i, s * 0.3f);
            }
        };
        yigin(-12.75f, 11.9f, 0.75f, 34, 400);
        yigin(4.0f, 16.25f, 0.80f, 40, 500);
        yigin(-6.6f, 15.1f, 0.55f, 18, 600);
        KirikBeton(h, siva, siva, V(3.9f, 0.38f, 16.35f), new Vector3(1.5f, 0.07f, 1.05f), Quaternion.Euler(-18f, 24f, 14f), 611, 0.10f);
        inceKirik = false;
        h.Carpisma(V(-12.85f, 0.4f, 11.9f), new Vector3(1.2f, 0.8f, 1.2f));
        h.Carpisma(V(4.0f, 0.45f, 16.35f), new Vector3(1.4f, 0.9f, 1.2f));
        h.Bitir(true);
        e.koridorEnkazi = k.gameObject;
        m.gameObject.SetActive(false);
        k.gameObject.SetActive(false);
    }
}
