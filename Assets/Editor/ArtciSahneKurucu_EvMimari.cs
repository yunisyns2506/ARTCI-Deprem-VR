// =====================================================================
//  ARTÇI — Level 2 EV: mimari
//  5 katlı apartmanın 2. katındaki 3+1 daire, merdiven boşluğu, dış cephe,
//  sokak ve toplanma parkı. Bütün ölçüler gerçektir (metre).
//
//        z=5  ┌──────────┬───────┬───────┬────────┐   kuzey (merdiven boşluğu z>5)
//             │ Yatak    │ Antre │ Banyo │ Oturma │
//        0.67 ├──────────┤       └───────┴────────┤
//             │  Salon   │       Koridor          │
//       -0.93 │          ├───────┬───────┬────────┤
//             │          │       │ Mutfak│Çalışma │
//        z=-5 └──────────┴───────┴───────┴────────┘   güney (sokak, güneş)
// =====================================================================

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Bosluk = ArtciYapi.Bosluk;

public static partial class ArtciSahneKurucu
{
    static float EY = 6f;             // oynanan katın zemini (Ev: 2. kat). Her sahne kurulurken ayarlanır.
    static float ETavan = EY + 2.7f;
    const float EvKatH = 3f;
    const float KapiG = 0.49f;        // kapı boşluğunun yarısı
    const float KapiH = 2.12f;

    static Material Boya(string ad, Color c) { return Yuzey("Boya_" + ad, "Doku_DuvarBoya", 3f, c * 0.92f, 0.6f, 0.75f); }
    static Material TavanBoyasi() { return Yuzey("Tavan", "Doku_DuvarBoya", 3f, new Color(0.90f, 0.90f, 0.89f), 0.35f, 0.5f); }
    static Material Cephe(string ad, Color c) { return Yuzey("Cephe_" + ad, "Doku_Stucco", 2f, c * 0.74f, 0.9f, 0.8f); }
    static Material Granit() { return Yuzey("Granit", "Doku_Granit", 2.3f, new Color(0.60f, 0.61f, 0.62f), 0.3f, 0.95f); }
    static Material BetonY() { return Yuzey("Beton", "Doku_FircaBeton", 2f, new Color(0.60f, 0.59f, 0.57f), 1f, 0.8f); }

    static Bosluk Kb(float merkez, float y) { return new Bosluk(merkez - KapiG, merkez + KapiG, y, y + KapiH); }

    /// Işık ve yansıma sondasının örnekleneceği yer (duvara gömülü ağların merkezi karanlıkta kalmasın).
    static GameObject SondaNoktasi(GameObject o, Vector3 p)
    {
        Transform t = Bos("SondaNoktasi", o.transform, Vector3.zero, Quaternion.identity);
        t.position = p;
        o.GetComponent<Renderer>().probeAnchor = t;
        return o;
    }

    static GameObject ZeminYap(string ad, Material m, float x0, float x1, float z0, float z1, float y, Transform g, bool isik = true)
    {
        ArtciYapi a = new ArtciYapi(ad, g, isik);
        a.Dortgen(m, new Vector3(x0, y, z0), new Vector3(x0, y, z1), new Vector3(x1, y, z1), new Vector3(x1, y, z0), Vector3.up);
        GameObject o = a.Bitir(false, false);
        BoxCollider b = o.AddComponent<BoxCollider>();
        b.center = new Vector3((x0 + x1) * 0.5f, y - 0.05f, (z0 + z1) * 0.5f);
        b.size = new Vector3(x1 - x0, 0.1f, z1 - z0);
        zeminler.Add(o);
        return o;
    }

    class EvYapisi
    {
        public Transform yapi, dis;
        public DonerKol mutfakKapi, daireKapi;
        public readonly List<DonerKol> kapilar = new List<DonerKol>();
        public readonly List<KirilanCam> camlar = new List<KirilanCam>();
        public GameObject asansorDugmesi;
    }

    static EvYapisi DaireKur()
    {
        EvYapisi e = new EvYapisi();
        e.yapi = Grup("--- DAIRE ---");
        e.dis = Grup("--- DIS CEVRE ---");
        Transform g = e.yapi;

        Material bSalon = Boya("Salon", new Color(0.90f, 0.87f, 0.81f)), bKor = Boya("Koridor", new Color(0.93f, 0.92f, 0.89f));
        Material bYatak = Boya("Yatak", new Color(0.76f, 0.81f, 0.84f)), bCal = Boya("Calisma", new Color(0.83f, 0.87f, 0.80f));
        Material bMut = Boya("Mutfak", new Color(0.95f, 0.94f, 0.90f)), fay = Yuzey("MutfakFayansi", "Doku_UzunFayans", 1.27f, new Color(1.12f, 1.15f, 1.22f), 0.8f, 1f);
        Material bBan = Yuzey("BanyoFayansi", "Doku_DuvarFayansi", 0.75f, new Color(1.08f, 1.14f, 1.2f), 0.6f, 1f);
        Material cep = Cephe("Krem", new Color(0.93f, 0.86f, 0.74f)), beyaz = Duz("BoyaliAhsap", new Color(0.86f, 0.86f, 0.85f), 0.30f);

        ArtciYapi d = new ArtciYapi("Duvarlar", g, true);

        bool disKose = false;    // bir sonraki duvarın a0 ucu, -normal yüzde dışa dönük köşe
        // Boyalı yüzlere süpürgelik ve kartonpiyer ekleyerek duvar örer.
        System.Action<bool, float, float, float, float, Material, Material, Bosluk[]> W = (x, a0, a1, c, t, eksi, arti, bos) =>
        {
            d.Duvar(x, a0, a1, c, t, EY, ETavan, eksi, arti, bKor, bos);
            for (int yn = -1; yn <= 1; yn += 2)
            {
                Material ym = yn < 0 ? eksi : arti;
                if (ym == null || ym == cep || ym == fay || ym == bBan) continue;
                ArtciYapi s = new ArtciYapi("Supurgelik", g, false);
                s.Supurgelik(beyaz, beyaz, x, a0, a1, c + yn * t * 0.5f, yn, EY, ETavan, disKose && yn < 0, bos);
                SondaNoktasi(s.Bitir(false, false), Pn(x, (a0 + a1) * 0.5f, EY + 1.2f, c + yn * (t * 0.5f + 0.45f)));
            }
        };
        Bosluk[] yok = new Bosluk[0];
        Bosluk wSalon = new Bosluk(-5.6f, -3.6f, EY + 0.9f, EY + 2.35f), wBalkon = new Bosluk(-2.75f, -1.45f, EY + 0.02f, EY + 2.35f);
        Bosluk wMutfak = new Bosluk(-0.4f, 1.0f, EY + 1.15f, EY + 2.35f), wCal = new Bosluk(3.9f, 5.7f, EY + 0.9f, EY + 2.35f);
        Bosluk wYatak = new Bosluk(-6.2f, -5.0f, EY + 0.9f, EY + 2.35f), wOturma = new Bosluk(4.1f, 5.9f, EY + 0.9f, EY + 2.35f), wKor = new Bosluk(-0.5f, 0.2f, EY + 0.9f, EY + 2.35f);

        // Dış duvarlar (iç yüz odanın rengi, dış yüz cephe)
        W(true, -6.76f, -1f, -5.13f, 0.26f, cep, bSalon, new[] { wSalon, wBalkon });
        W(true, -1f, 3f, -5.13f, 0.26f, cep, fay, new[] { wMutfak });
        W(true, 3f, 6.76f, -5.13f, 0.26f, cep, bCal, new[] { wCal });
        W(true, -6.76f, -2.5f, 5.13f, 0.26f, bYatak, cep, new[] { wYatak });
        W(true, -2.5f, 0.37f, 5.13f, 0.26f, bKor, bKor, new[] { Kb(-1.1f, EY) });
        W(true, 0.37f, 6.76f, 5.13f, 0.26f, bCal, cep, new[] { wOturma });
        W(false, -5.26f, 0.67f, -6.63f, 0.26f, cep, bSalon, yok);
        W(false, 0.67f, 5.26f, -6.63f, 0.26f, cep, bYatak, yok);
        W(false, -5.26f, -0.93f, 6.63f, 0.26f, bCal, cep, yok);
        W(false, -0.93f, 0.67f, 6.63f, 0.26f, bKor, cep, new[] { wKor });
        W(false, 0.67f, 5.26f, 6.63f, 0.26f, bCal, cep, yok);

        // İç duvarlar
        // Dışa dönük köşelerde duvar, öbür duvarın yarı kalınlığı kadar uzar; yoksa köşede aralık kalır.
        const float YK = 0.07f;
        disKose = true;
        W(true, -2.5f - YK, -1f, -0.93f, 0.14f, bSalon, bKor, yok);
        disKose = false;
        W(true, -1f, 3f, -0.93f, 0.14f, bMut, bKor, new[] { Kb(2.2f, EY) });
        W(true, 3f, 6.5f, -0.93f, 0.14f, bCal, bKor, new[] { Kb(3.9f, EY) });
        W(false, -5f, -0.93f, -1f, 0.14f, bSalon, bMut, yok);
        W(false, -5f, -0.93f, 3f, 0.14f, bMut, bCal, yok);
        W(true, -6.5f, -2.5f, 0.67f, 0.14f, bSalon, bYatak, yok);
        disKose = true;
        W(true, 0.37f - YK, 2.97f, 0.67f, 0.14f, bKor, bBan, new[] { Kb(1.3f, EY) });
        disKose = false;
        W(true, 2.97f, 6.5f, 0.67f, 0.14f, bKor, bCal, new[] { Kb(3.9f, EY) });
        disKose = true;
        W(false, -0.93f - YK, 0.67f, -2.5f, 0.14f, bSalon, bKor, new[] { new Bosluk(-0.75f, 0.49f, EY, EY + 2.35f) });
        disKose = false;
        W(false, 0.67f, 5f, -2.5f, 0.14f, bYatak, bKor, new[] { Kb(3.0f, EY) });
        disKose = true;
        W(false, 0.67f - YK, 5f, 0.37f, 0.14f, bKor, bBan, yok);
        disKose = false;
        W(false, 0.67f, 5f, 2.97f, 0.14f, bBan, bCal, yok);
        W(true, 0.37f, 2.97f, 3.3f, 0.14f, bBan, null, yok);
        d.Bitir();

        // Zeminler ve tavan
        Material lam = Yuzey("Laminat", "Doku_Laminat", 1.7f, Color.white, 0.8f, 0.9f), fz = Yuzey("ZeminFayans", "Doku_Fayans", 1.9f, new Color(0.96f, 0.95f, 0.93f), 0.5f, 1f);
        ZeminYap("Zemin_Salon", lam, -6.5f, -2.5f, -5f, 0.67f, EY, g);
        ZeminYap("Zemin_Salon2", lam, -2.5f, -1f, -5f, -0.93f, EY, g);
        ZeminYap("Zemin_Koridor", lam, -2.5f, 6.5f, -0.93f, 0.67f, EY, g);
        ZeminYap("Zemin_Antre", lam, -2.5f, 0.37f, 0.67f, 5.13f, EY, g);
        ZeminYap("Zemin_Yatak", lam, -6.5f, -2.5f, 0.67f, 5f, EY, g);
        ZeminYap("Zemin_Calisma", lam, 3f, 6.5f, -5f, -0.93f, EY, g);
        ZeminYap("Zemin_Oturma", lam, 2.97f, 6.5f, 0.67f, 5f, EY, g);
        ZeminYap("Zemin_Mutfak", fz, -1f, 3f, -5f, -0.93f, EY, g);
        ZeminYap("Zemin_Banyo", fz, 0.37f, 2.97f, 0.67f, 3.3f, EY, g);
        ArtciYapi tv = new ArtciYapi("Tavan", g, true);
        tv.Dortgen(TavanBoyasi(), new Vector3(-6.5f, ETavan, -5f), new Vector3(6.5f, ETavan, -5f), new Vector3(6.5f, ETavan, 5f), new Vector3(-6.5f, ETavan, 5f), Vector3.down);
        tv.Carpisma(new Vector3(0f, ETavan + 0.1f, 0f), new Vector3(13f, 0.2f, 10f));
        tv.Bitir();

        // Pencereler
        System.Action<string, bool, Bosluk, float, int, int, bool> P = (ad, x, b, c, dis, kanat, kir) =>
        {
            ArtciYapi p = new ArtciYapi("Dograma_" + ad, g, false);
            KirilanCam k = PencereYap(ad, p, x, b.a0, b.a1, b.y0, b.y1, c, 0.26f, dis, kanat, b.y0 > EY + 0.3f, kir, g);
            if (k != null) e.camlar.Add(k);
            SondaNoktasi(p.Bitir(), Pn(x, (b.a0 + b.a1) * 0.5f, (b.y0 + b.y1) * 0.5f, c - dis * 0.75f));
        };
        P("Pencere_Salon", true, wSalon, -5.13f, -1, 2, true);
        P("Kapi_Balkon", true, wBalkon, -5.13f, -1, 2, false);
        P("Pencere_Mutfak", true, wMutfak, -5.13f, -1, 2, true);
        P("Pencere_Calisma", true, wCal, -5.13f, -1, 2, true);
        P("Pencere_Yatak", true, wYatak, 5.13f, 1, 2, false);
        P("Pencere_Oturma", true, wOturma, 5.13f, 1, 2, false);
        P("Pencere_Koridor", false, wKor, 6.63f, 1, 1, false);

        // Kapılar
        e.mutfakKapi = GercekKapi("Kapi_Mutfak", new Vector3(2.2f, EY, -0.93f), 0f, -1f, -1f, 0.95f, g);
        e.kapilar.Add(e.mutfakKapi);
        e.kapilar.Add(GercekKapi("Kapi_Calisma", new Vector3(3.9f, EY, -0.93f), 0f, -1f, -1f, 0.55f, g));
        e.kapilar.Add(GercekKapi("Kapi_Banyo", new Vector3(1.3f, EY, 0.67f), 0f, 1f, 1f, 0.25f, g));
        e.kapilar.Add(GercekKapi("Kapi_Oturma", new Vector3(3.9f, EY, 0.67f), 0f, -1f, 1f, 0.8f, g));
        e.kapilar.Add(GercekKapi("Kapi_Yatak", new Vector3(-2.5f, EY, 3.0f), 90f, 1f, -1f, 0.9f, g));
        e.daireKapi = GercekKapi("Kapi_Daire", new Vector3(-1.1f, EY, 5.13f), 0f, 1f, -1f, 0f, g);
        e.daireKapi.ipucuBasta = "Daire kapısını aç";

        // Balkon
        ArtciYapi bal = new ArtciYapi("Balkon", g, false);
        BalkonYap(bal, -5.9f, -1.2f, EY, -5.26f, -1.15f, cep);
        bal.Carpisma(new Vector3(-3.55f, EY - 0.1f, -5.83f), new Vector3(4.7f, 0.2f, 1.15f));
        bal.Bitir();

        MerdivenBoslugu(e, bKor, cep);
        BinaDisi(e, cep);
        return e;
    }

    /// Balkon: döşeme, çelik korkuluk ve buzlu cam paneller. z0: cephe yüzü, der: dışarı uzunluk (işaretli).
    static void BalkonYap(ArtciYapi y, float x0, float x1, float kot, float z0, float der, Material cep)
    {
        float z1 = z0 + der, ic = -Mathf.Sign(der) * 0.05f;
        Material cel = Duz("KorkulukCelik", new Color(0.55f, 0.56f, 0.58f), 0.65f, 0.9f), cam = Saydam("BuzluCam", new Color(0.34f, 0.42f, 0.42f, 0.42f), 0.80f, false);
        // Tek yüzlü: arka yüzler tam ayna gibi yansıtıp balkonu ışık saçıyor gibi gösteriyordu.
        cam.SetFloat("_EnvironmentReflections", 0f);
        cam.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
        y.Kutu(BetonY(), new Vector3(x0, kot - 0.16f, Mathf.Min(z0, z1)), new Vector3(x1, kot - 0.01f, Mathf.Max(z0, z1)), 0.01f);
        y.Boru(cel, 0.022f, 10, new Vector3(x0 + 0.05f, kot + 1.05f, z0), new Vector3(x0 + 0.05f, kot + 1.05f, z1 + ic), new Vector3(x1 - 0.05f, kot + 1.05f, z1 + ic), new Vector3(x1 - 0.05f, kot + 1.05f, z0));
        int n = Mathf.Max(2, Mathf.RoundToInt((x1 - x0) / 1.1f));
        for (int i = 0; i <= n; i++)
        {
            float x = Mathf.Lerp(x0 + 0.05f, x1 - 0.05f, i / (float)n);
            y.Boru(cel, 0.016f, 8, new Vector3(x, kot - 0.02f, z1 + ic), new Vector3(x, kot + 1.04f, z1 + ic));
            if (i == n) break;
            float xb = Mathf.Lerp(x0 + 0.05f, x1 - 0.05f, (i + 1) / (float)n);
            y.Kutu(cam, new Vector3(x + 0.04f, kot + 0.09f, z1 + ic - 0.004f), new Vector3(xb - 0.04f, kot + 0.96f, z1 + ic + 0.004f));
        }
    }

    // =================================================================
    //  Merdiven boşluğu (x -2.7..0.3, z 5.26..10.8)
    // =================================================================
    static void MerdivenBoslugu(EvYapisi e, Material ic, Material cep)
    {
        Transform g = new GameObject("MerdivenBoslugu").transform;
        g.SetParent(e.yapi, false);
        const float X0 = -2.7f, X1 = 0.3f, Z0 = 5.26f, ZS = 7.2f, ZA = 9.44f, Z1 = 10.8f, XA = -1.28f, XB = -1.12f;
        Material gr = Granit(), al = Yuzey("MerdivenAlti", "Doku_DuvarBoya", 3f, new Color(0.92f, 0.91f, 0.88f), 0.5f, 0.6f), cel = Duz("KorkulukCelik", new Color(0.55f, 0.56f, 0.58f), 0.65f, 0.9f);
        ArtciYapi d = new ArtciYapi("MerdivenDuvar", g, true), b = new ArtciYapi("Basamaklar", g, true), k = new ArtciYapi("Korkuluk", g, false), p = new ArtciYapi("MerdivenDograma", g, false);

        for (int f = 0; f < 5; f++)
        {
            float y = f * EvKatH, yu = y + EvKatH;
            d.Duvar(false, Z0, Z1 + 0.26f, X0 - 0.13f, 0.26f, y, yu, cep, ic, ic, f == 0 ? new[] { new Bosluk(5.75f, 6.95f, 0f, 2.3f) } : new Bosluk[0]);
            Bosluk w = new Bosluk(-1.9f, -0.5f, y + 2.3f, y + 2.95f);
            d.Duvar(true, X0, X1 + 0.26f, Z1 + 0.13f, 0.26f, y, yu, ic, cep, ic, w);
            PencereYap("Pencere_Merdiven_" + f, p, true, w.a0, w.a1, w.y0, w.y1, Z1 + 0.13f, 0.26f, 1, 2, true, false, g);
            d.Duvar(false, Z0, Z1 + 0.26f, X1 + 0.13f, 0.26f, y, yu, ic, cep, ic);
            if (f != 2) d.Duvar(true, X0, X1, 5.13f, 0.26f, y, yu, null, ic, ic, Kb(-1.1f, y));
            else d.Duvar(true, X0, X1, 5.13f, 0.262f, ETavan, yu, null, ic, ic);

            if (f <= 3)
            {
                // Kat sahanlığı
                GameObject s = ZeminYap("Sahanlik_" + f, gr, X0, X1, Z0 - 0.13f, ZS, y, g);
                if (f > 0)
                {
                    b.Dortgen(al, new Vector3(X0, y - 0.2f, Z0), new Vector3(X1, y - 0.2f, Z0), new Vector3(X1, y - 0.2f, ZS), new Vector3(X0, y - 0.2f, ZS), Vector3.down);
                    b.Dortgen(gr, new Vector3(X0, y - 0.2f, ZS), new Vector3(X1, y - 0.2f, ZS), new Vector3(X1, y, ZS), new Vector3(X0, y, ZS), Vector3.forward);
                }
                // Daire kapısı (2. kat hariç: o açılan gerçek kapı)
                if (f != 2)
                {
                    GameObject ks = EkModel("Kasa_" + f, "Model_Kapi_Kasa", new Vector3(-1.1f, y, 5.13f), 0f, g);
                    ArtciYapi.Duragan(ks);
                    AcikCeviz(ks);
                    GameObject kn = EkModel("Kanat_" + f, "Model_Kapi_Kanat", new Vector3(-0.675f, y, 5.13f), 0f, g);
                    kn.AddComponent<BoxCollider>();
                    ArtciYapi.Duragan(kn);
                    AcikCeviz(kn);
                }
                // Asansör (doğu duvarı) ve kat numarası
                ArtciYapi.Duragan(EkModel("Asansor_" + f, "Model_Asansor", new Vector3(X1, y, 6.3f), -90f, g));
                GameObject dg = new GameObject("AsansorDugmesi_" + f);
                dg.transform.SetParent(g, false);
                dg.transform.position = new Vector3(X1 - 0.08f, y + 1.1f, 5.42f);
                dg.AddComponent<BoxCollider>().size = new Vector3(0.08f, 0.32f, 0.20f);
                if (f == 2) e.asansorDugmesi = dg;
                Yazi("KatNo_" + f, f == 0 ? "ZEMİN" : f + ". KAT", new Vector3(X0 + 0.004f, y + 1.75f, 7.6f), -90f, 0.016f, new Color(0.15f, 0.17f, 0.20f), g);
                Light l = IcIsik("MerdivenLambasi_" + f, new Vector3(-1.2f, y + 2.55f, 6.2f), g, new Color(1f, 0.93f, 0.82f), 5f, 2.1f, true);
                l.lightmapBakeType = LightmapBakeType.Baked;
                LambaYap("Armatur_" + f, new Vector3(-1.2f, y + 2.79f, 6.2f), g);
            }
            if (f > 2) continue;

            // Ara sahanlık
            float ya = y + 1.5f;
            ZeminYap("AraSahanlik_" + f, gr, X0, X1, ZA, Z1, ya, g);
            b.Dortgen(al, new Vector3(X0, ya - 0.2f, ZA), new Vector3(X1, ya - 0.2f, ZA), new Vector3(X1, ya - 0.2f, Z1), new Vector3(X0, ya - 0.2f, Z1), Vector3.down);
            b.Dortgen(gr, new Vector3(X0, ya - 0.2f, ZA), new Vector3(X1, ya - 0.2f, ZA), new Vector3(X1, ya, ZA), new Vector3(X0, ya, ZA), Vector3.back);
            MerdivenKolu(b, k, gr, al, cel, X0, XA, ZS, ZA, y, 1, g, "Kol_" + f + "A");
            MerdivenKolu(b, k, gr, al, cel, XB, X1, ZA, ZS, ya, -1, g, "Kol_" + f + "B");
            // Korkuluğun döndüğü baş ve güvenlik engeli
            k.Boru(cel, 0.02f, 10, ArtciYapi.Yuvarla(0.07f, new Vector3(XA - 0.03f, ya + 0.95f, ZA - 0.02f), new Vector3(XA - 0.03f, ya + 0.95f, ZA + 0.10f), new Vector3(XB + 0.03f, ya + 0.95f, ZA + 0.10f), new Vector3(XB + 0.03f, ya + 0.95f, ZA - 0.02f)));
            if (f > 0) k.Boru(cel, 0.02f, 10, ArtciYapi.Yuvarla(0.07f, new Vector3(XA - 0.03f, y + 0.95f, ZS + 0.02f), new Vector3(XA - 0.03f, y + 0.95f, ZS - 0.10f), new Vector3(XB + 0.03f, y + 0.95f, ZS - 0.10f), new Vector3(XB + 0.03f, y + 0.95f, ZS + 0.02f)));
            d.Carpisma(new Vector3(-1.2f, y + 1.9f, (ZS + ZA) * 0.5f), new Vector3(0.14f, 3.8f, ZA - ZS - 0.1f));
        }
        // Üst sahanlıkta yukarı devam eden boşluğu kapatan korkuluk ve tavan
        d.Dortgen(al, new Vector3(X0, 11.8f, Z0), new Vector3(X1, 11.8f, Z0), new Vector3(X1, 11.8f, Z1), new Vector3(X0, 11.8f, Z1), Vector3.down);
        k.Boru(cel, 0.02f, 10, new Vector3(X0, 9.95f, ZS - 0.04f), new Vector3(XB, 9.95f, ZS - 0.04f));
        for (int i = 0; i < 12; i++) k.Boru(cel, 0.007f, 6, new Vector3(X0 + 0.06f + i * 0.13f, 9f, ZS - 0.04f), new Vector3(X0 + 0.06f + i * 0.13f, 9.95f, ZS - 0.04f));
        d.Carpisma(new Vector3(-1.95f, 9.6f, ZS - 0.04f), new Vector3(1.5f, 1.2f, 0.08f));
        d.Bitir(); b.Bitir(); k.Bitir(); p.Bitir();

        // Bina çıkış kapısı: açık duran camlı alüminyum kanat
        Material alu = Duz("AluminyumKoyu", new Color(0.13f, 0.14f, 0.15f), 0.55f, 0.6f);
        ArtciYapi c = new ArtciYapi("BinaKapisi", g, false);
        foreach (float z in new[] { 5.75f, 6.89f }) c.Kutu(alu, new Vector3(X0 - 0.20f, 0f, z), new Vector3(X0 - 0.06f, 2.3f, z + 0.06f), 0.004f);
        c.Kutu(alu, new Vector3(X0 - 0.20f, 2.24f, 5.75f), new Vector3(X0 - 0.06f, 2.3f, 6.95f), 0.004f);
        float zk = 5.79f;
        c.Kutu(alu, new Vector3(X0 - 1.30f, 0.02f, zk), new Vector3(X0 - 1.22f, 2.22f, zk + 0.05f), 0.004f);
        c.Kutu(alu, new Vector3(X0 - 0.22f, 0.02f, zk), new Vector3(X0 - 0.14f, 2.22f, zk + 0.05f), 0.004f);
        c.Kutu(alu, new Vector3(X0 - 1.22f, 2.14f, zk), new Vector3(X0 - 0.22f, 2.22f, zk + 0.05f), 0.004f);
        c.Kutu(alu, new Vector3(X0 - 1.22f, 0.02f, zk), new Vector3(X0 - 0.22f, 0.30f, zk + 0.05f), 0.004f);
        c.Kutu(PencereCami(), new Vector3(X0 - 1.22f, 0.30f, zk + 0.02f), new Vector3(X0 - 0.22f, 2.14f, zk + 0.03f));
        c.Boru(Celik(), 0.013f, 10, new Vector3(X0 - 1.15f, 0.85f, zk + 0.09f), new Vector3(X0 - 1.15f, 1.35f, zk + 0.09f));
        c.Carpisma(new Vector3(X0 - 0.72f, 1.1f, zk + 0.025f), new Vector3(1.1f, 2.2f, 0.06f));
        c.Bitir();
    }

    static void MerdivenKolu(ArtciYapi b, ArtciYapi k, Material gr, Material al, Material cel, float x0, float x1, float z0, float z1, float y, int yon, Transform g, string ad, float yuk = 1.5f, int N = 9)
    {
        float r = yuk / N, t = Mathf.Abs(z1 - z0) / (N - 1);
        float xi = yon > 0 ? x1 : x0;                 // boşluk tarafı
        float xk = yon > 0 ? x1 - 0.03f : x0 + 0.03f;
        Vector3 nx = yon > 0 ? Vector3.right : Vector3.left;
        for (int i = 0; i < N - 1; i++)
        {
            float a = z0 + yon * t * i, c = z0 + yon * t * (i + 1), u = y + r * (i + 1);
            Vector3 nz = Vector3.back * yon;
            b.Dortgen(al, new Vector3(x0, u - r, a), new Vector3(x1, u - r, a), new Vector3(x1, u - 0.03f, a), new Vector3(x0, u - 0.03f, a), nz);
            float on = a - yon * 0.02f;
            b.Kutu(gr, new Vector3(x0, u - 0.03f, Mathf.Min(on, c)), new Vector3(x1, u, Mathf.Max(on, c)), 0.004f);
            b.Dortgen(al, new Vector3(xi, u - r, a), new Vector3(xi, u - 0.03f, a), new Vector3(xi, u - 0.03f, c), new Vector3(xi, u - r, c), nx);
            float zo = (a + c) * 0.5f;
            k.Boru(cel, 0.007f, 6, new Vector3(xk, u, zo), new Vector3(xk, u + 0.95f - r * 0.5f, zo));
        }
        // Alt eğik yüz ve yan kiriş
        Vector3 A = new Vector3(x0, y, z0), B = new Vector3(x1, y, z0), C = new Vector3(x1, y + yuk - r, z1), D = new Vector3(x0, y + yuk - r, z1), h = Vector3.down * 0.16f;
        b.Dortgen(al, A + h, B + h, C + h, D + h, Vector3.Cross(B - A, C - A).y < 0f ? Vector3.Cross(B - A, C - A).normalized : -Vector3.Cross(B - A, C - A).normalized);
        Vector3 ia = yon > 0 ? B : A, ic = yon > 0 ? C : D;
        b.Dortgen(al, ia + h, ic + h, ic, ia, nx);
        k.Boru(cel, 0.02f, 10, new Vector3(xk, y + 0.95f, z0 - yon * 0.02f), new Vector3(xk, y + yuk + 0.95f, z1 + yon * 0.02f));

        // Yürüme rampası (basamaklar düzgün iner/çıkar)
        GameObject o = new GameObject(ad + "_Rampa");
        o.transform.SetParent(g, false);
        Vector3 p0 = new Vector3((x0 + x1) * 0.5f, y, z0 - yon * t * 0.5f), p1 = new Vector3((x0 + x1) * 0.5f, y + yuk, z1);
        o.transform.position = (p0 + p1) * 0.5f;
        o.transform.rotation = Quaternion.LookRotation(p1 - p0);
        BoxCollider bc = o.AddComponent<BoxCollider>();
        bc.size = new Vector3(x1 - x0, 0.08f, (p1 - p0).magnitude);
        bc.center = Vector3.down * 0.04f;
        zeminler.Add(o);
    }

    /// Tavana yapışık yuvarlak opal lamba.
    static Renderer LambaYap(string ad, Vector3 tavan, Transform g, float cap = 0.30f)
    {
        Material opal = Duz("OpalCam", new Color(0.96f, 0.95f, 0.92f), 0.5f);
        Parlat(opal, new Color(1f, 0.90f, 0.74f) * 1.6f);
        ArtciYapi y = new ArtciYapi(ad, g, false);
        float r = cap * 0.5f;
        y.Torna(opal, tavan, 28, 1f, new Vector2(0f, -0.075f), new Vector2(r * 0.45f, -0.070f), new Vector2(r * 0.80f, -0.052f), new Vector2(r * 0.96f, -0.028f), new Vector2(r * 0.96f, -0.012f));
        y.Torna(Celik(), tavan, 28, 1f, new Vector2(r * 0.96f, -0.014f), new Vector2(r * 1.04f, -0.014f), new Vector2(r * 1.04f, 0f));
        GameObject o = y.Bitir(false, false);
        return o.GetComponent<Renderer>();
    }

    // =================================================================
    //  Dış cephe ve sokak
    // =================================================================
    /// Uzaktan görülen pencere: kasa, orta kayıt, arkasında tül. dis: dışa bakan yön.
    static void UzakPencere(ArtciYapi y, bool x, Bosluk b, float c, int dis, float kalinlik)
    {
        Material pvc = Pvc(), tul = Duz("UzakTul", new Color(0.50f, 0.49f, 0.46f), 0.1f), cam = Duz("UzakCam", new Color(0.31f, 0.33f, 0.33f), 0.94f, 0.65f);
        float n = c + dis * kalinlik * 0.18f, m = (b.a0 + b.a1) * 0.5f;
        Cita(y, pvc, x, b.a0, b.a0 + 0.07f, b.y0, b.y1, n - 0.03f, n + 0.03f, 0f);
        Cita(y, pvc, x, b.a1 - 0.07f, b.a1, b.y0, b.y1, n - 0.03f, n + 0.03f, 0f);
        Cita(y, pvc, x, b.a0, b.a1, b.y1 - 0.07f, b.y1, n - 0.03f, n + 0.03f, 0f);
        Cita(y, pvc, x, b.a0, b.a1, b.y0, b.y0 + 0.07f, n - 0.03f, n + 0.03f, 0f);
        Cita(y, pvc, x, m - 0.05f, m + 0.05f, b.y0, b.y1, n - 0.03f, n + 0.03f, 0f);
        Cita(y, (Mathf.RoundToInt(b.a0 * 7f + b.y0 * 3f) & 3) == 0 ? tul : cam, x, b.a0, b.a1, b.y0, b.y1, n - dis * 0.012f, n - dis * 0.022f, 0f);
        Cita(y, Mermer(), x, b.a0 - 0.04f, b.a1 + 0.04f, b.y0 - 0.03f, b.y0, n, c + dis * (kalinlik * 0.5f + 0.05f), 0f);
    }

    static void BinaDisi(EvYapisi e, Material cep)
    {
        Transform g = e.dis;
        ArtciYapi d = new ArtciYapi("OteKatlar", g, false), dv = new ArtciYapi("OteKatDuvarlari", g, true);   // duvarlar ışık haritalı
        Material taban = Yuzey("CepheTas", "Doku_FircaBeton", 2f, new Color(0.60f, 0.57f, 0.53f), 1f, 0.8f), silme = Duz("Silme", new Color(0.70f, 0.69f, 0.66f), 0.25f);
        for (int f = 0; f < 5; f++)
        {
            float y = f * EvKatH;
            if (f != 2)
            {
                Material m = f == 0 ? taban : cep;
                Bosluk[] gu = { new Bosluk(-5.6f, -3.6f, y + 0.9f, y + 2.35f), new Bosluk(-2.75f, -1.45f, f == 0 ? y + 0.9f : y + 0.05f, y + 2.35f), new Bosluk(-0.4f, 1f, y + 1.15f, y + 2.35f), new Bosluk(3.9f, 5.7f, y + 0.9f, y + 2.35f) };
                Bosluk[] ku1 = { new Bosluk(-6.2f, -5f, y + 0.9f, y + 2.35f) }, ku2 = { new Bosluk(4.1f, 5.9f, y + 0.9f, y + 2.35f) }, dg = { new Bosluk(-0.5f, 0.2f, y + 0.9f, y + 2.35f) };
                dv.Duvar(true, -6.76f, 6.76f, -5.13f, 0.26f, y, y + EvKatH, m, null, silme, gu);
                dv.Duvar(true, -6.76f, -2.96f, 5.13f, 0.26f, y, y + EvKatH, null, m, silme, ku1);
                dv.Duvar(true, 0.56f, 6.76f, 5.13f, 0.26f, y, y + EvKatH, null, m, silme, ku2);
                dv.Duvar(false, -5.26f, 5.26f, -6.63f, 0.26f, y, y + EvKatH, m, null, silme);
                dv.Duvar(false, -5.26f, 5.26f, 6.63f, 0.26f, y, y + EvKatH, null, m, silme, dg);
                foreach (Bosluk b in gu) UzakPencere(d, true, b, -5.13f, -1, 0.26f);
                foreach (Bosluk b in ku1) UzakPencere(d, true, b, 5.13f, 1, 0.26f);
                foreach (Bosluk b in ku2) UzakPencere(d, true, b, 5.13f, 1, 0.26f);
                foreach (Bosluk b in dg) UzakPencere(d, false, b, 6.63f, 1, 0.26f);
                if (f > 0) BalkonYap(d, -5.9f, -1.2f, y, -5.26f, -1.15f, cep);
            }
            else dv.Duvar(true, -6.76f, 6.76f, -5.13f, 0.262f, ETavan, y + EvKatH, cep, null, silme);
            if (f == 2)
            {
                dv.Duvar(true, -6.76f, -2.96f, 5.13f, 0.262f, ETavan, y + EvKatH, null, cep, silme);
                dv.Duvar(true, 0.56f, 6.76f, 5.13f, 0.262f, ETavan, y + EvKatH, null, cep, silme);
                dv.Duvar(false, -5.26f, 5.26f, -6.63f, 0.262f, ETavan, y + EvKatH, cep, null, silme);
                dv.Duvar(false, -5.26f, 5.26f, 6.63f, 0.262f, ETavan, y + EvKatH, null, cep, silme);
            }
            // Kat silmesi
            if (f > 0)
            {
                d.Kutu(silme, new Vector3(-6.80f, y - 0.12f, -5.30f), new Vector3(6.80f, y, -5.26f), 0.008f);
                d.Kutu(silme, new Vector3(-6.80f, y - 0.12f, -5.30f), new Vector3(-6.76f, y, 5.30f), 0.008f);
                d.Kutu(silme, new Vector3(6.76f, y - 0.12f, -5.30f), new Vector3(6.80f, y, 5.30f), 0.008f);
            }
        }
        // Çatı parapeti
        d.Kutu(cep, new Vector3(-6.76f, 15f, -5.26f), new Vector3(6.76f, 15.9f, -5.02f), 0.01f);
        d.Kutu(cep, new Vector3(-6.76f, 15f, 5.02f), new Vector3(6.76f, 15.9f, 5.26f), 0.01f);
        d.Kutu(cep, new Vector3(-6.76f, 15f, -5.02f), new Vector3(-6.52f, 15.9f, 5.02f), 0.01f);
        d.Kutu(cep, new Vector3(6.52f, 15f, -5.02f), new Vector3(6.76f, 15.9f, 5.02f), 0.01f);
        d.Kutu(BetonY(), new Vector3(-6.6f, 14.9f, -5.1f), new Vector3(6.6f, 15.05f, 5.1f));
        d.Kutu(cep, new Vector3(-2.96f, 15f, 5.26f), new Vector3(0.56f, 15.6f, 11.06f), 0.01f);
        d.Bitir();
        dv.Bitir().GetComponent<MeshRenderer>().scaleInLightmap = 0.35f;
        // Klima dış ünitesi
        EkModel("Klima", "Model_KlimaDis", new Vector3(5f, 3.35f, -5.50f), 180f, g);

        // ---------------- Zemin: bahçe, kaldırım, yol, park ----------------
        Material cim = Yuzey("Cim", "Doku_Cim", 2f, new Color(0.62f, 0.64f, 0.62f), 1f, 0.4f), tas = Yuzey("Parke_Tas", "Doku_Kaldirim", 1.8f, new Color(0.72f, 0.80f, 0.90f), 1f, 0.8f);
        Material asf = Yuzey("Asfalt", "Doku_Asfalt", 3f, new Color(0.82f, 0.82f, 0.84f), 1f, 0.8f), bor = BetonY();
        ZeminYap("Kaldirim_Bina", tas, -10f, 9f, -8.5f, 13f, -0.02f, g, false);
        ZeminYap("Cim_Dogu", cim, 9f, 60f, -8.5f, 60f, -0.03f, g, false);
        ZeminYap("Cim_Kuzey", cim, -60f, 9f, 13f, 60f, -0.03f, g, false);
        ZeminYap("Park_Cim", cim, -60f, -10f, 2f, 13f, -0.03f, g, false);
        ZeminYap("Park_Yol", tas, -60f, -10f, -8.5f, 2f, -0.02f, g, false);
        ZeminYap("Yol", asf, -60f, 60f, -16.5f, -8.7f, -0.14f, g, false);
        ZeminYap("Kaldirim_Karsi", tas, -60f, 60f, -20f, -16.7f, -0.02f, g, false);
        ZeminYap("Arka_Bahce", cim, -60f, 60f, -60f, -20f, -0.03f, g, false);
        ArtciYapi y2 = new ArtciYapi("YolAyrinti", g, false);
        y2.Kutu(bor, new Vector3(-60f, -0.16f, -8.7f), new Vector3(60f, 0f, -8.5f), 0.015f);
        y2.Kutu(bor, new Vector3(-60f, -0.16f, -16.7f), new Vector3(60f, 0f, -16.5f), 0.015f);
        Material cizgi = Duz("YolCizgisi", new Color(0.86f, 0.86f, 0.83f), 0.2f);
        for (int i = -14; i < 14; i++) y2.Dortgen(cizgi, new Vector3(i * 4f, -0.134f, -12.68f), new Vector3(i * 4f, -0.134f, -12.54f), new Vector3(i * 4f + 2f, -0.134f, -12.54f), new Vector3(i * 4f + 2f, -0.134f, -12.68f), Vector3.up);
        y2.Bitir();

        // ---------------- Komşu binalar ----------------
        Color[] r = { new Color(0.86f, 0.76f, 0.66f), new Color(0.80f, 0.83f, 0.80f), new Color(0.93f, 0.90f, 0.82f), new Color(0.78f, 0.70f, 0.66f), new Color(0.72f, 0.78f, 0.84f) };
        float bx = -38f;
        int[] kat = { 5, 4, 6, 5, 4, 6 };
        float[] gen = { 14f, 12f, 15f, 12f, 13f, 14f };
        for (int i = 0; i < 6; i++)
        {
            KomsuBina("Karsi_" + i, new Vector3(bx + gen[i] * 0.5f, 0f, -26f), 0f, gen[i], 11f, kat[i], Cephe("K" + i % 5, r[i % 5]), i, g);
            bx += gen[i] + (i % 2 == 0 ? 0.4f : 3.2f);
        }
        KomsuBina("Kuzey_0", new Vector3(-12f, 0f, 30f), 180f, 14f, 11f, 5, Cephe("K2", r[2]), 11, g);
        KomsuBina("Kuzey_1", new Vector3(6f, 0f, 29f), 180f, 13f, 11f, 4, Cephe("K0", r[0]), 12, g);
        KomsuBina("Kuzey_2", new Vector3(22f, 0f, 28f), 180f, 14f, 11f, 6, Cephe("K4", r[4]), 13, g);
        KomsuBina("Dogu_0", new Vector3(19f, 0f, 1f), 90f, 12f, 11f, 5, Cephe("K3", r[3]), 14, g);

        // ---------------- Ağaçlar, araçlar, lambalar ----------------
        Vector3[] agac = { new Vector3(-12.5f, 0f, 10.8f), new Vector3(-19f, 0f, 11.5f), new Vector3(-30.2f, 0f, 11.6f), new Vector3(-24f, 0f, -6.8f), new Vector3(-33f, 0f, -6.5f), new Vector3(11.5f, 0f, -7.2f),
            new Vector3(-12f, 0f, -18.4f), new Vector3(3f, 0f, -18.4f), new Vector3(16f, 0f, -18.4f), new Vector3(-5f, 0f, 17f), new Vector3(9f, 0f, 18f), new Vector3(12f, 0f, 11f) };
        for (int i = 0; i < agac.Length; i++)
        {
            GameObject a = EkModel("Agac_" + i, AgacModeli(i), agac[i], i * 67f, g);
            a.transform.localScale = Vector3.one * (0.85f + (i * 37 % 10) * 0.035f);
            CapsuleCollider c = a.AddComponent<CapsuleCollider>();
            c.radius = 0.18f; c.height = 3f; c.center = new Vector3(0f, 1.5f, 0f);
        }
        string[] ar = { "Model_Araba", "Model_OrtuluAraba", "Model_Araba2", "Model_Araba", "Model_Araba2" };
        float[] ax = { -9f, 1.5f, 8f, 14.5f, -20f };
        for (int i = 0; i < 5; i++) EkModel("Arac_" + i, ar[i], new Vector3(ax[i], -0.14f, -15.4f), 90f, g).AddComponent<BoxCollider>();
        EkModel("Arac_On", "Model_Araba2", new Vector3(6f, -0.14f, -9.8f), -90f, g).AddComponent<BoxCollider>();
        for (int i = -2; i <= 2; i++) EkModel("SokakLambasi_" + i, "Model_SokakLambasi", new Vector3(i * 14f + 3f, 0f, -8.9f), 0f, g);

        // Uzak sıra: ufuk boş kalmasın
        KomsuBina("Bati_0", new Vector3(-58f, 0f, -2f), 90f, 15f, 11f, 5, Cephe("K1", r[1]), 21, g);
        KomsuBina("Bati_1", new Vector3(-60f, 0f, 16f), 90f, 14f, 11f, 6, Cephe("K3", r[3]), 22, g);
        KomsuBina("Bati_2", new Vector3(-56f, 0f, 34f), 125f, 15f, 11f, 4, Cephe("K2", r[2]), 23, g);
        KomsuBina("Kuzey_3", new Vector3(-31f, 0f, 36f), 180f, 15f, 11f, 6, Cephe("K0", r[0]), 24, g);
        KomsuBina("Karsi_6", new Vector3(-52f, 0f, -27f), 0f, 16f, 11f, 5, Cephe("K4", r[4]), 25, g);
        KomsuBina("Karsi_7", new Vector3(50f, 0f, -26f), 0f, 15f, 11f, 5, Cephe("K2", r[2]), 26, g);
        KomsuBina("Dogu_1", new Vector3(42f, 0f, 14f), -90f, 15f, 11f, 5, Cephe("K1", r[1]), 27, g);

        // Park: çit, banklar yerine alçak çitle çevrili yeşil alan
        Material demir = Duz("CitDemiri", new Color(0.075f, 0.095f, 0.085f), 0.45f, 0.3f);
        ArtciYapi ct = new ArtciYapi("Cit", g, false);
        CitYap(ct, demir, new Vector3(-32f, 0f, -8.3f), new Vector3(-32f, 0f, 14f));
        CitYap(ct, demir, new Vector3(-32f, 0f, 14f), new Vector3(9f, 0f, 14f));
        CitYap(ct, demir, new Vector3(9f, 0f, 14f), new Vector3(9f, 0f, -8.3f));
        CitYap(ct, demir, new Vector3(-32f, 0f, -8.3f), new Vector3(9f, 0f, -8.3f));
        ct.Bitir();

        // Oynanabilir alanın sınırları
        ArtciYapi sn = new ArtciYapi("Sinirlar", g, false);
        sn.Carpisma(new Vector3(-10f, 2f, -8.3f), new Vector3(50f, 4f, 0.3f));
        sn.Carpisma(new Vector3(-32f, 2f, 2f), new Vector3(0.3f, 4f, 24f));
        sn.Carpisma(new Vector3(-12f, 2f, 14f), new Vector3(44f, 4f, 0.3f));
        sn.Carpisma(new Vector3(9f, 2f, 2f), new Vector3(0.3f, 4f, 24f));
    }

    /// Karşıdaki apartman: girintili pencereler, balkonlar, dükkân katı. Ön yüz +Z.
    /// Alçak demir park çiti.
    static void CitYap(ArtciYapi y, Material m, Vector3 a, Vector3 b)
    {
        int n = Mathf.Max(1, Mathf.RoundToInt(Vector3.Distance(a, b) / 2f));
        y.Boru(m, 0.024f, 6, a + Vector3.up * 0.86f, b + Vector3.up * 0.86f);
        y.Boru(m, 0.014f, 5, a + Vector3.up * 0.18f, b + Vector3.up * 0.18f);
        for (int i = 0; i <= n; i++)
        {
            Vector3 p = Vector3.Lerp(a, b, i / (float)n);
            y.KutuM(m, p + Vector3.up * 0.45f, new Vector3(0.05f, 0.94f, 0.05f));
            if (i == n) break;
            for (int k = 1; k < 12; k++)
            {
                Vector3 c = Vector3.Lerp(a, b, (i + k / 12f) / n);
                y.KutuM(m, c + Vector3.up * 0.52f, new Vector3(0.012f, 0.68f, 0.012f));
            }
        }
    }

    /// Toplanma alanı: taş döşeli meydan, boyalı halka ve gerçek levhaya benzeyen tabela. yon: levhanın baktığı yön.
    static void ToplanmaAlaniYap(Vector3 o, float r, Vector3 yon, Transform g)
    {
        ArtciYapi y = new ArtciYapi("ToplanmaMeydani", g, false);
        Material tas = Yuzey("Parke_Tas", "Doku_Kaldirim", 1.8f, new Color(0.72f, 0.80f, 0.90f), 1f, 0.8f), boya = Duz("YolCizgisi", new Color(0.86f, 0.86f, 0.83f), 0.2f);
        Material yesil = Duz("LevhaYesil", new Color(0.015f, 0.27f, 0.12f), 0.45f), beyaz = Duz("LevhaBeyaz", new Color(0.88f, 0.88f, 0.86f), 0.4f), cel = Duz("KorkulukCelik", new Color(0.55f, 0.56f, 0.58f), 0.65f, 0.9f);
        const int N = 48;
        for (int i = 0; i < N; i++)
        {
            Vector3 a = Quaternion.Euler(0f, i * 360f / N, 0f) * Vector3.forward, b = Quaternion.Euler(0f, (i + 1) * 360f / N, 0f) * Vector3.forward, u = Vector3.up;
            y.Dortgen(tas, o + u * -0.012f, o + a * (r + 0.45f) + u * -0.012f, o + b * (r + 0.45f) + u * -0.012f, o + u * -0.012f, Vector3.up);
            y.Dortgen(boya, o + a * (r - 0.07f) + u * -0.004f, o + a * (r + 0.07f) + u * -0.004f, o + b * (r + 0.07f) + u * -0.004f, o + b * (r - 0.07f) + u * -0.004f, Vector3.up);
        }
        y.Bitir();

        GameObject lv = new GameObject("ToplanmaLevhasi");
        lv.transform.SetParent(g, false);
        ArtciYapi l = new ArtciYapi("Levha", lv.transform, false);
        l.Boru(cel, 0.035f, 10, new Vector3(-0.62f, 0f, 0.05f), new Vector3(-0.62f, 2.75f, 0.05f));
        l.Boru(cel, 0.035f, 10, new Vector3(0.62f, 0f, 0.05f), new Vector3(0.62f, 2.75f, 0.05f));
        l.Kutu(beyaz, new Vector3(-0.80f, 1.35f, -0.012f), new Vector3(0.80f, 2.70f, 0.012f), 0.004f);
        l.Kutu(yesil, new Vector3(-0.765f, 1.385f, -0.016f), new Vector3(0.765f, 2.665f, 0.010f), 0.004f);
        // Simge: ortada toplanan insanlar, dört köşeden gelen oklar
        float zz = -0.018f;
        Vector2 c = new Vector2(0f, 2.22f);
        for (int i = 0; i < 4; i++)
        {
            Vector2 d = Quaternion.Euler(0f, 0f, 45f + 90f * i) * Vector2.right, s = new Vector2(-d.y, d.x);
            Vector2 uc = c + d * 0.25f, bas = c + d * 0.35f, son = c + d * 0.47f;
            Ucgen(l, beyaz, uc, bas + s * 0.075f, bas - s * 0.075f, zz);
            Dort(l, beyaz, bas + s * 0.03f, son + s * 0.03f, son - s * 0.03f, bas - s * 0.03f, zz);
        }
        Vector2[] kisi = { new Vector2(-0.115f, -0.03f), new Vector2(0.115f, -0.03f), new Vector2(0f, 0.015f) };
        foreach (Vector2 k in kisi)
        {
            Vector2 p = c + k;
            for (int i = 0; i < 14; i++)
            {
                float a0 = i * Mathf.PI / 7f, a1 = (i + 1) * Mathf.PI / 7f;
                Ucgen(l, beyaz, p + Vector2.up * 0.105f, p + new Vector2(Mathf.Cos(a0), Mathf.Sin(a0)) * 0.034f + Vector2.up * 0.105f, p + new Vector2(Mathf.Cos(a1), Mathf.Sin(a1)) * 0.034f + Vector2.up * 0.105f, zz);
            }
            Dort(l, beyaz, p + new Vector2(-0.045f, 0.062f), p + new Vector2(0.045f, 0.062f), p + new Vector2(0.045f, -0.045f), p + new Vector2(-0.045f, -0.045f), zz);
            Dort(l, beyaz, p + new Vector2(-0.032f, -0.045f), p + new Vector2(0.032f, -0.045f), p + new Vector2(0.032f, -0.155f), p + new Vector2(-0.032f, -0.155f), zz);
        }
        l.Bitir();
        TMPro.TextMeshPro t = YerelYazi("Yazi", "ACİL DURUM\nTOPLANMA ALANI", lv.transform, new Vector3(0f, 1.56f, -0.02f), 0.027f, new Color(0.93f, 0.93f, 0.91f), TextAnchor.MiddleCenter);
        t.lineSpacing = -12f;
        lv.transform.position = o - yon * (r + 0.9f);
        lv.transform.rotation = Quaternion.LookRotation(-yon);
    }

    static void Dort(ArtciYapi y, Material m, Vector2 a, Vector2 b, Vector2 c, Vector2 d, float z)
    {
        y.Dortgen(m, new Vector3(a.x, a.y, z), new Vector3(b.x, b.y, z), new Vector3(c.x, c.y, z), new Vector3(d.x, d.y, z), Vector3.back);
    }

    static void Ucgen(ArtciYapi y, Material m, Vector2 a, Vector2 b, Vector2 c, float z) { Dort(y, m, a, b, c, c, z); }

    static void KomsuBina(string ad, Vector3 k, float yAci, float gen, float der, int kat, Material cep, int tohum, Transform g)
    {
        ArtciYapi y = new ArtciYapi(ad, g, false), dv = new ArtciYapi(ad + "_Duvar", g, true);
        Material silme = Duz("Silme", new Color(0.70f, 0.69f, 0.66f), 0.25f), taban = Yuzey("CepheTas", "Doku_FircaBeton", 2f, new Color(0.60f, 0.57f, 0.53f), 1f, 0.8f);
        float hx = gen * 0.5f, hz = der * 0.5f, H = kat * EvKatH;
        int n = Mathf.FloorToInt(gen / 2.6f);
        for (int f = 0; f < kat; f++)
        {
            float t = f * EvKatH;
            List<Bosluk> b = new List<Bosluk>(), b2 = new List<Bosluk>();
            for (int i = 0; i < n; i++)
            {
                float x = (i - (n - 1) * 0.5f) * (gen / n);
                bool kapi = f > 0 && (i == 1 || i == n - 2);
                b.Add(f == 0 ? new Bosluk(x - 0.95f, x + 0.95f, t + 0.25f, t + 2.45f) : new Bosluk(x - (kapi ? 0.8f : 0.65f), x + (kapi ? 0.8f : 0.65f), t + (kapi ? 0.05f : 0.95f), t + 2.35f));
            }
            for (int i = 0; i < 3; i++) { float z = (i - 1) * der / 3.4f; b2.Add(new Bosluk(z - 0.55f, z + 0.55f, t + 0.95f, t + 2.35f)); }
            Material m = f == 0 ? taban : cep;
            dv.Duvar(true, -hx, hx, hz - 0.12f, 0.24f, t, t + EvKatH, null, m, silme, b.ToArray());
            dv.Duvar(false, -hz, hz, -hx + 0.12f, 0.24f, t, t + EvKatH, m, null, silme, b2.ToArray());
            dv.Duvar(false, -hz, hz, hx - 0.12f, 0.24f, t, t + EvKatH, null, m, silme, b2.ToArray());
            foreach (Bosluk q in b) UzakPencere(y, true, q, hz - 0.12f, 1, 0.24f);
            foreach (Bosluk q in b2) { UzakPencere(y, false, q, -hx + 0.12f, -1, 0.24f); UzakPencere(y, false, q, hx - 0.12f, 1, 0.24f); }
            if (f == 0) continue;
            y.Kutu(silme, new Vector3(-hx - 0.04f, t - 0.10f, hz), new Vector3(hx + 0.04f, t, hz + 0.05f), 0.008f);
            float w = gen / n;
            BalkonYap(y, -((n - 1) * 0.5f - 1f) * w - 1.4f, -((n - 1) * 0.5f - 1f) * w + 1.4f, t, hz, 1.1f, cep);
            if ((tohum + f) % 3 != 0) BalkonYap(y, ((n - 1) * 0.5f - 1f) * w - 1.4f, ((n - 1) * 0.5f - 1f) * w + 1.4f, t, hz, 1.1f, cep);
        }
        y.Kutu(cep, new Vector3(-hx, H, -hz), new Vector3(hx, H + 0.7f, hz), 0.02f);
        y.Kutu(Yuzey("Kiremit", "Doku_Siva", 1.2f, new Color(0.55f, 0.27f, 0.19f), 1f, 0.4f), new Vector3(-hx - 0.3f, H + 0.7f, -hz - 0.3f), new Vector3(hx + 0.3f, H + 0.85f, hz + 0.3f), 0.02f);
        dv.Dortgen(cep, new Vector3(-hx, 0f, -hz), new Vector3(hx, 0f, -hz), new Vector3(hx, H, -hz), new Vector3(-hx, H, -hz), Vector3.back);
        GameObject dvo = dv.Bitir();
        dvo.GetComponent<MeshRenderer>().scaleInLightmap = 0.28f;
        foreach (GameObject o in new[] { y.Bitir(), dvo })
        {
            o.transform.position = k;
            o.transform.rotation = Quaternion.Euler(0f, yAci, 0f);
            foreach (BoxCollider c in o.GetComponentsInChildren<BoxCollider>()) Object.DestroyImmediate(c);
        }
    }
}
