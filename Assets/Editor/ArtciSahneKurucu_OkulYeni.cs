// =====================================================================
//  ARTÇI — Level 1: OKUL (3 katlı lise, 1. kattaki 10-A sınıfı)
//  "Kalabalığa uyma, doğru olanı yap": sınıf, koridor, merdiven, yan bahçe
// =====================================================================

using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Bosluk = ArtciYapi.Bosluk;
using Object = UnityEngine.Object;

public static partial class ArtciSahneKurucu
{
    const float OyuncuZ = -0.28f;  // oyuncunun sıradaki yeri
    const float OKat = 3.4f;      // kat yüksekliği
    const float OBant = 1.25f;    // duvar alt bandı

    class OkulEsyasi
    {
        public readonly List<KirilanCam> camlar = new List<KirilanCam>();
        public DonerKol sinifKapisi;
        public GameObject asansorDugmesi, canta, plan;
        public Rigidbody lamba;
        public Transform oyuncuSirasi;
        public Oturak sandalye;
        public Transform acilKapi;
        public GameObject merdivenEnkazi, koridorEnkazi;
    }

    static readonly float[] OSatir = { -1.7f, 0.05f, 1.8f };
    static readonly float[] OSutun = { -2.15f, 0f, 2.15f };

    // =================================================================
    static void OkulSahnesiniKur()
    {
        KatAyarla(OKat, 3.1f);
        yuzeyler.Clear();
        if (!AssetDatabase.IsValidFolder("Assets/Scenes/Veri")) AssetDatabase.CreateFolder("Assets/Scenes", "Veri");
        disbukeyler.Clear();
        ArtciYapi.DosyaBaslat("Assets/Scenes/Veri/Okul_Aglar.asset");

        Transform gBina = Grup("--- BINA ---"), gDis = Grup("--- DIS CEVRE ---"), gEsya = Grup("--- ESYALAR ---"), gKisi = Grup("--- KISILER ---");
        Transform gEfekt = Grup("--- EFEKTLER ---"), gIsik = Grup("--- ISIKLAR ---"), gBolge = Grup("--- BOLGELER ---");
        OkulEsyasi e = new OkulEsyasi();
        OkulMimari(e, gBina);
        OkulMerdiven(gBina);
        OkulKanat(e, gBina, gEsya);
        OkulCevre(gDis);
        SinifDose(e, gEsya, gBolge);
        OkulKoridorDose(e, gEsya);

        Kurulum k = SistemleriKur(1, V(OSatir[2] + 0.62f, 0.02f, OyuncuZ), -90f);
        OyunYoneticisi oyun = k.oyun;
        oyun.hazirlikSuresi = 85f;
        oyun.hazirlikOynama = 6f;
        oyun.sureGizli = true;
        oyun.tahliyeSuresi = 300f;
        oyun.disariKacmakYasak = false;
        oyun.hazirlikMesaji = "Ders başladı. Öğretmeni dinle, kapının yanındaki tahliye planını incele, sonra yerine otur.";
        oyun.depremMesaji = "DEPREM! Kimseye uyup koşma. Sırasının altına gir, ayağına tutun!";
        oyun.tahliyeMesaji = "Sarsıntı durdu. Çantanla başını koru, kalabalığa karışma, güvenli çıkışı bul ve yan bahçeye geç.";
        k.deprem.enAzSure = 16f;
        k.deprem.enCokSure = 19f;
        k.deprem.oncuSure = 3f;

        Gorev gYer = GorevEkle(k.sistem, "Sırana dön ve otur", 1, false, "Yerine oturdun", "");
        Gorev gPlan = GorevEkle(k.sistem, "Kapının yanındaki tahliye planına bak", 1, false, "Deprem olmadan iki çıkış yolunu da öğrendin",
            "Girdiğin her binada ana çıkışı ve acil çıkışı önceden öğren. Panik anında aramaya vakit kalmaz.");
        gYer.hazirlikta = gPlan.hazirlikta = true;
        Gorev gCanta = GorevEkle(k.sistem, "Başını çantanla koru", 1, false, "Başını çantanla korumaya aldın",
            "Çıkarken çanta, kitap ya da kollarınla başını koru; tavandan sıva ve lamba düşebilir.");
        Gorev gAcil = GorevEkle(k.sistem, "Binadan çıkan güvenli yolu bul", 1, false, "Merdiven kapanınca acil çıkışı buldun",
            "Merdiven hasarlı ya da tıkalıysa zorlama. Yeşil levhaları izle, acil çıkış kapısından yangın merdivenine geç.");
        Gorev gYoklama = GorevEkle(k.sistem, "Yan bahçede yoklamaya katıl", 1, true, "Yoklamaya katıldın",
            "Toplanma alanından ayrılma ve yoklamada ses ver; yoksa içeride kaldığın sanılır, ekipler seni arar.");
        oyun.gorevler = new[] { gPlan, gYer, gCanta, gAcil, gYoklama };

        // ---------------- Kişiler ----------------
        GameObject so = new GameObject("OkulSenaryosu");
        so.transform.SetParent(k.sistem, false);
        OkulSenaryosu s = so.AddComponent<OkulSenaryosu>();
        s.seslenme = so.AddComponent<Seslenme>();
        s.oyun = oyun;
        s.gYer = gYer; s.gPlan = gPlan; s.gCanta = gCanta; s.gYoklama = gYoklama; s.gAcil = gAcil;

        string[] pf = { "Female_Adult_01", "Female_Adult_08", "Male_Adult_16", "Male_Adult_09", "Male_Adult_06", "Female_Adult_12", "Female_Adult_17", "Male_Adult_10", "Male_Adult_17" };
        string[] ad = { "Elif", "Zeynep", "Burak", "Mert", "Can", "Deniz", "Ece", "Emre", "Arda" };
        int[] sat = { 0, 2, 1, 1, 1, 1, 1, 2, 0 };
        float[] z = { -2.45f, 1.85f, 2.45f, 1.85f, 0.3f, -0.3f, -2.45f, -2.45f, 0.3f };
        s.sinif = new Insan[pf.Length];
        s.siraAlti = new Vector3[pf.Length];
        s.koridorYolu = new Vector3[pf.Length];
        for (int i = 0; i < pf.Length; i++)
        {
            float x = OSatir[sat[i]];
            s.sinif[i] = InsanKoy(pf[i], ad[i], V(x + 0.56f, 0f, z[i]), -90f, gKisi);
            s.siraAlti[i] = V(x + 0.14f, 0f, z[i]);
            s.koridorYolu[i] = V(x + 0.62f, 0f, Mathf.Abs(z[i]) > 2.2f ? Mathf.Sign(z[i]) * 3.08f : Mathf.Sign(z[i]) * 1.08f);
        }
        s.camci = s.sinif[0]; s.donan = s.sinif[1]; s.telefoncu = s.sinif[2]; s.iten = s.sinif[3];
        s.dostlar = new[] { s.sinif[4], s.sinif[5] };
        s.asansorcu = new[] { s.sinif[6], s.sinif[7], s.sinif[8] };
        s.ogretmen = InsanKoy("Female_Adult_14", "Selin Öğretmen", V(-3.25f, 0f, -0.35f), 90f, gKisi);
        Bos("Bakis", s.ogretmen.transform, new Vector3(0f, 1.55f, 0f), Quaternion.identity);

        s.oyuncuSirasi = e.oyuncuSirasi;
        s.oyuncuSandalyesi = e.sandalye;
        s.canta = e.canta.GetComponent<BasCantasi>();
        s.pencere = e.camlar[0];
        s.dusecekLamba = e.lamba;
        Bagla(Etkilesim(e.plan, "Tahliye planına bak", false, false), s.PlanaBak);
        Bagla(Etkilesim(e.asansorDugmesi, "Asansörü çağır", false, false), s.AsansoreBasti);
        // VR: düğmeye ve plana parmakla dokunulur; plana yakından bakmak da yeter.
        e.asansorDugmesi.AddComponent<DokunmaYeri>().boyut = new Vector3(0.20f, 0.32f, 0.14f);
        DokunmaYeri dp = e.plan.AddComponent<DokunmaYeri>();
        dp.boyut = new Vector3(1.28f, 0.93f, 0.12f); dp.bakisUzakligi = 1.5f;
        EllerKur(k.sistem);

        ToplanmaAlaniYap(new Vector3(22f, 0f, 3f), 3.4f, Vector3.left, gBolge);
        s.toplanma = BolgeYap("ToplanmaAlani", BolgeTuru.ToplanmaAlani, new Vector3(22f, 1.2f, 3f), new Vector3(16f, 3f, 16f), gBolge);
        s.acilKapi = e.acilKapi;
        OkulEnkazi(e, gEfekt);
        s.merdivenEnkazi = e.merdivenEnkazi;
        s.koridorEnkazi = e.koridorEnkazi;

        OkulDepremIzleri(k, e, gEfekt);
        DepremiBagla(k);
        OkulIsigi(gIsik);
    }

    /// Kişi: hazır insan prefabı + gövde kapsülü + davranış.
    static Insan InsanKoy(string prefab, string ad, Vector3 k, float yAci, Transform g)
    {
        GameObject o = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(ArtciInsanIceAktar.Kok + "Prefab/" + prefab + ".prefab"));
        o.name = "Kisi_" + ad.Replace(' ', '_');
        o.transform.SetParent(g, false);
        o.transform.position = k;
        o.transform.rotation = Quaternion.Euler(0f, yAci, 0f);
        o.layer = LayerMask.NameToLayer("Ignore Raycast");
        CapsuleCollider c = o.AddComponent<CapsuleCollider>();
        c.radius = 0.19f; c.height = 1.7f; c.center = new Vector3(0f, 0.87f, 0f);
        Rigidbody r = o.AddComponent<Rigidbody>();
        r.isKinematic = true;
        Insan i = o.AddComponent<Insan>();
        i.ad = ad;
        i.kadin = prefab.StartsWith("Female") || prefab.Contains("_Female");
        return i;
    }

    // =================================================================
    //  Mimari
    // =================================================================
    static Bosluk[] Kirp(Bosluk[] b, float y0, float y1)
    {
        List<Bosluk> s = new List<Bosluk>();
        foreach (Bosluk q in b) if (q.y1 > y0 + 0.001f && q.y0 < y1 - 0.001f) s.Add(new Bosluk(q.a0, q.a1, Mathf.Max(q.y0, y0), Mathf.Min(q.y1, y1)));
        return s.ToArray();
    }

    /// İki renkli okul duvarı: altta yıkanabilir koyu bant, üstte açık renk.
    static void IkiRenkDuvar(ArtciYapi d, Transform g, bool x, float a0, float a1, float c, float t, float y0, float y1, Material eksiAlt, Material eksiUst, Material artiAlt, Material artiUst, Material kenar, params Bosluk[] b)
    {
        d.Duvar(x, a0, a1, c, t, y0, y0 + OBant, eksiAlt, artiAlt, kenar, Kirp(b, y0, y0 + OBant));
        d.Duvar(x, a0, a1, c, t, y0 + OBant, y1, eksiUst, artiUst, kenar, Kirp(b, y0 + OBant, y1));
    }

    static void OkulMimari(OkulEsyasi e, Transform g)
    {
        Material alt = Boya("OkulBant", new Color(0.50f, 0.62f, 0.64f)), ust = Boya("OkulUst", new Color(0.93f, 0.92f, 0.87f)), kAlt = Boya("OkulKoridorBant", new Color(0.74f, 0.66f, 0.50f));
        Material cep = Cephe("Okul", new Color(0.93f, 0.80f, 0.60f)), taban = Yuzey("CepheTas", "Doku_FircaBeton", 2f, new Color(0.60f, 0.57f, 0.53f), 1f, 0.8f);
        Material silme = Duz("Silme", new Color(0.70f, 0.69f, 0.66f), 0.25f), sup = Yuzey("OkulSupurgelik", "Doku_Granit", 2.3f, new Color(0.34f, 0.33f, 0.32f), 0.2f, 0.9f);
        float y = EY, yu = EY + OKat;
        ArtciYapi d = new ArtciYapi("Duvarlar", g, true), dis = new ArtciYapi("OteKatlar", g, true), uz = new ArtciYapi("UzakPencereler", g, false);

        // Sınıfın ve koridorun pencereleri
        Bosluk[] guney = { new Bosluk(-3.75f, -1.65f, y + 0.95f, y + 2.6f), new Bosluk(-0.95f, 1.15f, y + 0.95f, y + 2.6f), new Bosluk(1.85f, 3.95f, y + 0.95f, y + 2.6f) };
        Bosluk[] kuzey = { new Bosluk(-8.0f, -6.2f, y + 0.95f, y + 2.6f), new Bosluk(-3.8f, -2.0f, y + 0.95f, y + 2.6f), new Bosluk(-0.6f, 1.2f, y + 0.95f, y + 2.6f) };
        Bosluk kapi = Kb(-3.3f, y), kapiB = Kb(-6.4f, y), kapiC = Kb(6.4f, y);

        // --- Sınıf ---
        IkiRenkDuvar(d, g, true, -4.5f, 4.5f, -3.63f, 0.26f, y, yu, cep, cep, alt, ust, ust, guney);
        IkiRenkDuvar(d, g, false, -3.5f, 3.5f, -4.57f, 0.14f, y, ETavan, null, null, alt, ust, ust);
        IkiRenkDuvar(d, g, false, -3.5f, 3.5f, 4.57f, 0.14f, y, ETavan, alt, ust, null, null, ust);
        IkiRenkDuvar(d, g, true, -4.5f, 4.5f, 3.57f, 0.14f, y, ETavan, alt, ust, kAlt, ust, ust, kapi);
        // --- Koridor ---
        IkiRenkDuvar(d, g, true, -13.64f, -4.5f, 3.57f, 0.14f, y, ETavan, null, null, kAlt, ust, ust, kapiB);
        IkiRenkDuvar(d, g, true, 4.5f, 8.9f, 3.57f, 0.14f, y, ETavan, null, null, kAlt, ust, ust, kapiC);
        IkiRenkDuvar(d, g, true, -11.0f, 5.9f, 6.37f, 0.26f, y, yu, kAlt, ust, cep, cep, ust, kuzey);
        IkiRenkDuvar(d, g, false, 3.64f, 6.24f, -13.77f, 0.26f, y, yu, cep, cep, kAlt, ust, ust);
        Bosluk dogu = new Bosluk(4.2f, 5.6f, y + 0.95f, y + 2.6f);
        IkiRenkDuvar(d, g, false, 3.5f, 6.24f, 9.03f, 0.26f, y, yu, kAlt, ust, cep, cep, ust, dogu);
        foreach (float yn in new[] { 0f })
        {
            ArtciYapi s = new ArtciYapi("Supurgelik", g, false);
            s.Supurgelik(sup, null, true, -4.5f, 4.5f, -3.5f, 1, y, ETavan, false);
            s.Supurgelik(sup, null, true, -4.5f, 4.5f, 3.5f, -1, y, ETavan, false, kapi);
            s.Supurgelik(sup, null, false, -3.5f, 3.5f, -4.5f, 1, y, ETavan, false);
            s.Supurgelik(sup, null, false, -3.5f, 3.5f, 4.5f, -1, y, ETavan, false);
            s.Supurgelik(sup, null, true, -13.64f, 8.9f, 3.64f, 1, y, ETavan, false, kapiB, kapi, kapiC);
            s.Supurgelik(sup, null, true, -11.0f, 2.2f, 6.24f, -1, y, ETavan, false);
            s.Bitir(false, false);
        }
        d.Bitir();

        Material mozaik = Yuzey("OkulMozaik", "Doku_Granit", 1.9f, new Color(0.62f, 0.60f, 0.56f), 0.25f, 1f), lam = Yuzey("OkulLaminat", "Doku_Laminat", 1.7f, new Color(0.95f, 0.93f, 0.90f), 0.7f, 0.85f);
        ZeminYap("Zemin_Sinif", lam, -4.5f, 4.5f, -3.5f, 3.5f, y, g);
        ZeminYap("Zemin_Koridor", mozaik, -13.64f, 8.9f, 3.5f, 6.24f, y, g);
        ArtciYapi tv = new ArtciYapi("Tavan", g, true);
        tv.Dortgen(TavanBoyasi(), new Vector3(-4.5f, ETavan, -3.5f), new Vector3(4.5f, ETavan, -3.5f), new Vector3(4.5f, ETavan, 3.5f), new Vector3(-4.5f, ETavan, 3.5f), Vector3.down);
        tv.Dortgen(TavanBoyasi(), new Vector3(-13.64f, ETavan, 3.64f), new Vector3(8.9f, ETavan, 3.64f), new Vector3(8.9f, ETavan, 6.24f), new Vector3(-13.64f, ETavan, 6.24f), Vector3.down);
        tv.Carpisma(new Vector3(-2.4f, ETavan + 0.1f, 1.4f), new Vector3(23f, 0.2f, 10f));
        foreach (float bx in new[] { -1.5f, 1.5f }) tv.Kutu(TavanBoyasi(), new Vector3(bx - 0.14f, ETavan - 0.30f, -3.5f), new Vector3(bx + 0.14f, ETavan + 0.02f, 3.5f), 0.006f);
        foreach (float bx in new[] { -9f, -4.57f, 1.6f, 5.9f }) tv.Kutu(TavanBoyasi(), new Vector3(bx - 0.14f, ETavan - 0.28f, 3.64f), new Vector3(bx + 0.14f, ETavan + 0.02f, 6.24f), 0.006f);
        tv.Bitir();

        for (int i = 0; i < guney.Length; i++)
        {
            ArtciYapi p = new ArtciYapi("Dograma_Sinif_" + i, g, false);
            e.camlar.Add(PencereYap("Pencere_Sinif_" + i, p, true, guney[i].a0, guney[i].a1, guney[i].y0, guney[i].y1, -3.63f, 0.26f, -1, 3, true, true, g));
            SondaNoktasi(p.Bitir(), V((guney[i].a0 + guney[i].a1) * 0.5f, 1.7f, -2.9f));
        }
        ArtciYapi pk = new ArtciYapi("Dograma_Koridor", g, false);
        for (int i = 0; i < kuzey.Length; i++) PencereYap("Pencere_Koridor_" + i, pk, true, kuzey[i].a0, kuzey[i].a1, kuzey[i].y0, kuzey[i].y1, 6.37f, 0.26f, 1, 2, true, false, g);
        PencereYap("Pencere_KoridorUcu", pk, false, dogu.a0, dogu.a1, dogu.y0, dogu.y1, 9.03f, 0.26f, 1, 2, true, false, g);
        SondaNoktasi(pk.Bitir(), V(-1f, 1.7f, 5.4f));

        e.sinifKapisi = GercekKapi("Kapi_Sinif", V(-3.3f, 0f, 3.57f), 0f, -1f, 1f, 0.95f, g);
        foreach (float kx in new[] { -6.4f, 6.4f })
        {
            GameObject ks = EkModel("Kasa", "Model_Kapi_Kasa", V(kx, 0f, 3.57f), 0f, g);
            ArtciYapi.Duragan(ks); AcikCeviz(ks);
            GameObject kn = EkModel("Kanat", "Model_Kapi_Kanat", V(kx + 0.425f, 0f, 3.57f), 0f, g);
            kn.AddComponent<BoxCollider>();
            ArtciYapi.Duragan(kn); AcikCeviz(kn);
        }

        // --- Öteki katlar ve cephe ---
        for (int f = 0; f < 3; f++)
        {
            float b = f * OKat, t = b + OKat;
            Material m = f == 0 ? taban : cep;
            List<Bosluk> gu = new List<Bosluk>(), ku = new List<Bosluk>();
            for (int i = 0; i < 9; i++)
            {
                float a = -12.6f + i * 2.8f;
                if (f == 1 && a > -4.6f && a < 4.6f) continue;
                if (a + 0.95f < 8.9f) gu.Add(new Bosluk(a - 0.95f, a + 0.95f, b + 0.95f, b + 2.6f));
                if (a + 0.95f < 5f && a - 0.95f > -10.6f) ku.Add(new Bosluk(a - 0.95f, a + 0.95f, b + 0.95f, b + 2.6f));
            }
            if (f == 1)
            {
                dis.Duvar(true, -13.9f, -4.5f, -3.63f, 0.26f, b, t, m, null, silme, gu.FindAll(q => q.a1 < 0f).ToArray());
                dis.Duvar(true, 4.5f, 9.16f, -3.63f, 0.26f, b, t, m, null, silme, gu.FindAll(q => q.a0 > 0f).ToArray());
                dis.Duvar(false, -3.76f, 3.5f, -13.77f, 0.26f, b, t, m, null, silme);
                dis.Duvar(false, -3.76f, 3.5f, 9.03f, 0.26f, b, t, null, m, silme);
            }
            else
            {
                dis.Duvar(true, -13.9f, 9.16f, -3.63f, 0.26f, b, t, m, null, silme, gu.ToArray());
                dis.Duvar(true, -10.74f, 5.64f, 6.37f, 0.26f, b, t, null, m, silme, ku.ToArray());
                dis.Duvar(false, -3.76f, 6.5f, -13.77f, 0.26f, b, t, m, null, silme);
                dis.Duvar(false, -3.76f, 6.24f, 9.03f, 0.26f, b, t, null, m, silme);
                foreach (Bosluk q in ku) UzakPencere(uz, true, q, 6.37f, 1, 0.26f);
            }
            foreach (Bosluk q in gu) UzakPencere(uz, true, q, -3.63f, -1, 0.26f);
            if (f > 0) { uz.Kutu(silme, new Vector3(-13.95f, b - 0.12f, -3.82f), new Vector3(9.21f, b, -3.76f), 0.008f); uz.Kutu(silme, new Vector3(9.16f, b - 0.12f, -3.82f), new Vector3(9.22f, b, 12.3f), 0.008f); }
        }
        uz.Kutu(silme, new Vector3(-14.1f, 10.2f, -4.0f), new Vector3(9.36f, 10.45f, 6.7f), 0.02f);
        uz.Kutu(cep, new Vector3(-13.9f, 10.45f, -3.76f), new Vector3(9.16f, 10.9f, 6.5f), 0.01f);
        dis.Bitir();
        uz.Bitir();
    }

    static void OkulMerdiven(Transform e)
    {
        Transform g = new GameObject("Merdiven").transform;
        g.SetParent(e, false);
        const float X0 = 5.9f, X1 = 8.9f, ZS = 8.2f, ZA = 10.6f, Z1 = 12f, XA = 7.32f, XB = 7.48f, H = OKat * 0.5f;
        Material gr = Granit(), al = Yuzey("MerdivenAlti", "Doku_DuvarBoya", 3f, new Color(0.92f, 0.91f, 0.88f), 0.5f, 0.6f), cel = Duz("KorkulukCelik", new Color(0.55f, 0.56f, 0.58f), 0.65f, 0.9f);
        Material kAlt = Boya("OkulKoridorBant", new Color(0.74f, 0.66f, 0.50f)), ust = Boya("OkulUst", new Color(0.93f, 0.92f, 0.87f)), cep = Cephe("Okul", new Color(0.93f, 0.80f, 0.60f));
        Material mozaik = Yuzey("OkulMozaik", "Doku_Granit", 1.9f, new Color(0.62f, 0.60f, 0.56f), 0.25f, 1f);
        ArtciYapi d = new ArtciYapi("MerdivenDuvar", g, true), b = new ArtciYapi("Basamaklar", g, true), k = new ArtciYapi("Korkuluk", g, false), p = new ArtciYapi("MerdivenDograma", g, false);
        for (int f = 0; f < 3; f++)
        {
            float y = f * OKat, yu = y + OKat;
            IkiRenkDuvar(d, g, false, 6.24f, Z1 + 0.26f, X0 - 0.13f, 0.26f, y, yu, cep, cep, kAlt, ust, ust);
            Bosluk[] cik = f == 0 ? new[] { new Bosluk(6.55f, 7.95f, 0f, 2.35f) } : new[] { new Bosluk(6.6f, 7.9f, y + 0.95f, y + 2.6f) };
            IkiRenkDuvar(d, g, false, 6.24f, Z1 + 0.26f, X1 + 0.13f, 0.26f, y, yu, kAlt, ust, cep, cep, ust, cik);
            if (f > 0) PencereYap("Pencere_MerdivenYan_" + f, p, false, 6.6f, 7.9f, y + 0.95f, y + 2.6f, X1 + 0.13f, 0.26f, 1, 2, true, false, g);
            Bosluk w = new Bosluk(6.5f, 8.3f, y + 2.55f, y + 3.3f);
            d.Duvar(true, X0, X1, Z1 + 0.13f, 0.26f, y, yu, ust, cep, ust, f < 2 ? new[] { w } : new Bosluk[0]);
            if (f < 2) PencereYap("Pencere_Merdiven_" + f, p, true, w.a0, w.a1, w.y0, w.y1, Z1 + 0.13f, 0.26f, 1, 2, true, false, g);
            if (f != 1) IkiRenkDuvar(d, g, true, X0, X1, 6.30f, 0.12f, y, yu, null, null, kAlt, ust, ust);

            if (f == 0) ZeminYap("Sahanlik_0", mozaik, X0, X1, 6.24f, Z1, 0f, g);
            else
            {
                ZeminYap("Sahanlik_" + f, mozaik, X0, X1, 6.24f, ZS, y, g);
                b.Dortgen(al, new Vector3(X0, y - 0.2f, 6.24f), new Vector3(X1, y - 0.2f, 6.24f), new Vector3(X1, y - 0.2f, ZS), new Vector3(X0, y - 0.2f, ZS), Vector3.down);
                b.Dortgen(gr, new Vector3(X0, y - 0.2f, ZS), new Vector3(X1, y - 0.2f, ZS), new Vector3(X1, y, ZS), new Vector3(X0, y, ZS), Vector3.forward);
            }
            if (f == 2) continue;
            float ya = y + H;
            ZeminYap("AraSahanlik_" + f, gr, X0, X1, ZA, Z1, ya, g);
            b.Dortgen(al, new Vector3(X0, ya - 0.2f, ZA), new Vector3(X1, ya - 0.2f, ZA), new Vector3(X1, ya - 0.2f, Z1), new Vector3(X0, ya - 0.2f, Z1), Vector3.down);
            b.Dortgen(gr, new Vector3(X0, ya - 0.2f, ZA), new Vector3(X1, ya - 0.2f, ZA), new Vector3(X1, ya, ZA), new Vector3(X0, ya, ZA), Vector3.back);
            MerdivenKolu(b, k, gr, al, cel, X0, XA, ZS, ZA, y, 1, g, "Kol_" + f + "A", H, 10);
            MerdivenKolu(b, k, gr, al, cel, XB, X1, ZA, ZS, ya, -1, g, "Kol_" + f + "B", H, 10);
            k.Boru(cel, 0.02f, 10, ArtciYapi.Yuvarla(0.07f, new Vector3(XA - 0.03f, ya + 0.95f, ZA - 0.02f), new Vector3(XA - 0.03f, ya + 0.95f, ZA + 0.10f), new Vector3(XB + 0.03f, ya + 0.95f, ZA + 0.10f), new Vector3(XB + 0.03f, ya + 0.95f, ZA - 0.02f)));
            if (f > 0) k.Boru(cel, 0.02f, 10, ArtciYapi.Yuvarla(0.07f, new Vector3(XA - 0.03f, y + 0.95f, ZS + 0.02f), new Vector3(XA - 0.03f, y + 0.95f, ZS - 0.10f), new Vector3(XB + 0.03f, y + 0.95f, ZS - 0.10f), new Vector3(XB + 0.03f, y + 0.95f, ZS + 0.02f)));
            d.Carpisma(new Vector3(7.4f, y + 2.1f, (ZS + ZA) * 0.5f), new Vector3(0.14f, 4.2f, ZA - ZS - 0.1f));
        }
        d.Dortgen(al, new Vector3(X0, 10.0f, 6.24f), new Vector3(X1, 10.0f, 6.24f), new Vector3(X1, 10.0f, Z1), new Vector3(X0, 10.0f, Z1), Vector3.down);
        Material silme = Duz("Silme", new Color(0.70f, 0.69f, 0.66f), 0.25f);
        p.Kutu(silme, new Vector3(X0 - 0.45f, 10.2f, 6.5f), new Vector3(X1 + 0.46f, 10.45f, Z1 + 0.46f), 0.02f);
        // Üst kata giden kol zincirle kapalı
        Material kir = Duz("ZincirKirmizi", new Color(0.72f, 0.08f, 0.06f), 0.4f), bey = Duz("LevhaBeyaz", new Color(0.88f, 0.88f, 0.86f), 0.4f);
        for (int i = 0; i < 14; i++)
        {
            float u0 = i / 14f, u1 = (i + 1) / 14f;
            System.Func<float, Vector3> z = u => new Vector3(Mathf.Lerp(X0, XA - 0.03f, u), OKat + 0.92f - 0.16f * Mathf.Sin(u * Mathf.PI), ZS - 0.03f);
            k.Boru(i % 2 == 0 ? kir : bey, 0.014f, 8, z(u0), z(u1));
        }
        k.Carpisma(new Vector3(6.6f, OKat + 0.9f, ZS + 0.02f), new Vector3(1.42f, 1.8f, 0.06f));
        d.Bitir(); b.Bitir(); k.Bitir(); p.Bitir();

        foreach (float y in new[] { 2.55f + 0.5f, OKat + 2.95f })
        {
            Light l = IcIsik("MerdivenLambasi", new Vector3(7.4f, y, 7.2f), g, new Color(1f, 0.95f, 0.88f), 6f, 2.0f, false);
            l.lightmapBakeType = LightmapBakeType.Baked;
            LambaYap("Armatur", new Vector3(7.4f, y > 4f ? 2f * OKat - 0.2f : OKat - 0.2f, 7.2f), g);
        }
        GameObject cl = EkModel("CikisLevhasi", "Model_AcilLamba", new Vector3(X1 - 0.02f, 2.45f, 7.25f), -90f, g);
        ArtciYapi.Duragan(cl);

        // Bahçe kapısı: dışa açık iki camlı kanat
        Material alu = Duz("AluminyumKoyu", new Color(0.13f, 0.14f, 0.15f), 0.55f, 0.6f);
        ArtciYapi c = new ArtciYapi("BahceKapisi", g, false);
        float xo = X1 + 0.26f;
        foreach (float z in new[] { 6.55f, 7.89f }) c.Kutu(alu, new Vector3(xo - 0.14f, 0f, z), new Vector3(xo, 2.35f, z + 0.06f), 0.004f);
        c.Kutu(alu, new Vector3(xo - 0.14f, 2.29f, 6.55f), new Vector3(xo, 2.35f, 7.95f), 0.004f);
        foreach (float zk in new[] { 6.50f, 7.95f })
        {
            c.Kutu(alu, new Vector3(xo, 0.02f, zk), new Vector3(xo + 0.07f, 2.26f, zk + 0.05f), 0.004f);
            c.Kutu(alu, new Vector3(xo + 0.62f, 0.02f, zk), new Vector3(xo + 0.69f, 2.26f, zk + 0.05f), 0.004f);
            c.Kutu(alu, new Vector3(xo + 0.07f, 2.18f, zk), new Vector3(xo + 0.62f, 2.26f, zk + 0.05f), 0.004f);
            c.Kutu(alu, new Vector3(xo + 0.07f, 0.02f, zk), new Vector3(xo + 0.62f, 0.30f, zk + 0.05f), 0.004f);
            c.Kutu(PencereCami(), new Vector3(xo + 0.07f, 0.30f, zk + 0.02f), new Vector3(xo + 0.62f, 2.18f, zk + 0.03f));
            c.Carpisma(new Vector3(xo + 0.35f, 1.1f, zk + 0.025f), new Vector3(0.7f, 2.2f, 0.06f));
        }
        c.Kutu(silme, new Vector3(X1 + 0.26f, 2.65f, 6.0f), new Vector3(X1 + 1.75f, 2.80f, 8.5f), 0.01f);
        c.Bitir();
        Yazi("OkulAdi", "CUMHURİYET ANADOLU LİSESİ", new Vector3(X1 + 0.275f, 3.05f, 7.25f), -90f, 0.030f, new Color(0.16f, 0.10f, 0.08f), g);
    }

    // =================================================================
    //  Bahçe ve çevre
    // =================================================================
    static void OkulCevre(Transform g)
    {
        Material cim = Yuzey("Cimen", "Doku_Cim", 2.2f, new Color(0.62f, 0.66f, 0.55f), 1f, 0.5f), asf = Yuzey("OkulAsfalt", "Doku_Asfalt", 3f, new Color(0.78f, 0.78f, 0.78f), 1f, 0.6f);
        Material tas = Yuzey("OkulTas", "Doku_Kaldirim", 1.8f, new Color(0.80f, 0.80f, 0.80f), 1f, 0.7f), cizgi = Duz("YolCizgisi", new Color(0.86f, 0.86f, 0.83f), 0.2f), demir = Duz("CitDemiri", new Color(0.075f, 0.095f, 0.085f), 0.45f, 0.3f);
        ZeminYap("Cimen", cim, -75f, 80f, -20f, 75f, -0.06f, g, false);
        ZeminYap("Yol", asf, -75f, 80f, -30f, -22f, -0.16f, g, false);
        ZeminYap("Kaldirim_1", tas, -75f, 80f, -22f, -20f, -0.02f, g, false);
        ZeminYap("Kaldirim_2", tas, -75f, 80f, -33f, -30f, -0.02f, g, false);
        ZeminYap("UzakCimen", cim, -75f, 80f, -75f, -33f, -0.06f, g, false);
        ZeminYap("Bahce", asf, 9.2f, 36f, -10f, 19f, -0.02f, g, false);
        ZeminYap("BinaDibi", tas, -15.4f, 9.2f, -5.3f, -3.7f, -0.015f, g, false);
        ArtciYapi y = new ArtciYapi("BahceCizgileri", g, false);
        for (int i = -12; i < 13; i++) y.Dortgen(cizgi, new Vector3(i * 5f, -0.15f, -26.07f), new Vector3(i * 5f + 2.4f, -0.15f, -26.07f), new Vector3(i * 5f + 2.4f, -0.15f, -25.93f), new Vector3(i * 5f, -0.15f, -25.93f), Vector3.up);
        // Basketbol sahası
        System.Action<float, float, float, float> c = (a0, b0, a1, b1) => y.Dortgen(cizgi, new Vector3(a0, -0.012f, b0), new Vector3(a1, -0.012f, b0), new Vector3(a1, -0.012f, b1), new Vector3(a0, -0.012f, b1), Vector3.up);
        c(29f, -9f, 29.06f, 18f); c(34.9f, -9f, 34.96f, 18f); c(29f, -9f, 35f, -8.94f); c(29f, 17.94f, 35f, 18f); c(29f, 4.47f, 35f, 4.53f);
        y.Bitir(false, false);

        // Bahçe duvarı ve demir çit
        ArtciYapi ct = new ArtciYapi("Cit", g, false);
        Material dv = Yuzey("CepheTas", "Doku_FircaBeton", 2f, new Color(0.60f, 0.57f, 0.53f), 1f, 0.8f);
        Vector3[] kose = { new Vector3(-17f, 0f, -18.5f), new Vector3(36.5f, 0f, -18.5f), new Vector3(36.5f, 0f, 21f), new Vector3(-17f, 0f, 21f) };
        for (int i = 0; i < 4; i++)
        {
            Vector3 a = kose[i], b = kose[(i + 1) % 4], m = (a + b) * 0.5f;
            bool x = Mathf.Abs(b.x - a.x) > 1f;
            ct.KutuM(dv, m + Vector3.up * 0.22f, x ? new Vector3(Mathf.Abs(b.x - a.x) + 0.24f, 0.56f, 0.24f) : new Vector3(0.24f, 0.56f, Mathf.Abs(b.z - a.z) + 0.24f), 0.01f);
            CitYap(ct, demir, a + Vector3.up * 0.48f, b + Vector3.up * 0.48f);
            ct.Carpisma(m + Vector3.up * 2f, x ? new Vector3(Mathf.Abs(b.x - a.x), 4f, 0.3f) : new Vector3(0.3f, 4f, Mathf.Abs(b.z - a.z)));
        }
        ct.Bitir();
        // Binanın arkasına ve önüne geçilmesin
        ArtciYapi sn = new ArtciYapi("Sinirlar", g, false);
        sn.Carpisma(new Vector3(9.3f, 2f, -11f), new Vector3(0.3f, 4f, 15f));

        BasketPotasi(new Vector3(32f, 0f, -8.4f), 0f, g);
        BasketPotasi(new Vector3(32f, 0f, 17.4f), 180f, g);
        Bayrak(new Vector3(12.6f, 0f, -1.5f), g);

        Vector3[] agac = { new Vector3(-9f, 0f, -11f), new Vector3(0.5f, 0f, -12.5f), new Vector3(7.5f, 0f, -14f), new Vector3(-14f, 0f, -14.5f), new Vector3(16f, 0f, -14f), new Vector3(27f, 0f, -14.5f), new Vector3(20f, 0f, 20f), new Vector3(30f, 0f, 20f),
            new Vector3(12.5f, 0f, 20.2f), new Vector3(-3.2f, 0f, 10.3f), new Vector3(-22f, 0f, 14f), new Vector3(-21f, 0f, -4f), new Vector3(-30f, 0f, 6f), new Vector3(44f, 0f, 10f) };
        for (int i = 0; i < agac.Length; i++)
        {
            GameObject a = EkModel("Agac_" + i, AgacModeli(i), agac[i], i * 67f, g);
            a.transform.localScale = Vector3.one * (i == 9 ? 0.62f : 0.80f + (i * 37 % 10) * 0.035f);   // 9: iç avludaki ağaç
            CapsuleCollider cc = a.AddComponent<CapsuleCollider>();
            cc.radius = 0.18f; cc.height = 3f; cc.center = new Vector3(0f, 1.5f, 0f);
        }
        string[] ar = { "Model_Araba", "Model_Araba2", "Model_OrtuluAraba", "Model_Araba2", "Model_Araba" };
        for (int i = 0; i < 5; i++) EkModel("Arac_" + i, ar[i], new Vector3(-18f + i * 9.5f, -0.16f, -28.9f), 90f, g);
        for (int i = -2; i <= 3; i++) EkModel("SokakLambasi_" + i, "Model_SokakLambasi", new Vector3(i * 14f, 0f, -20.6f), 180f, g);

        Color[] r = { new Color(0.94f, 0.87f, 0.74f), new Color(0.93f, 0.93f, 0.91f), new Color(0.84f, 0.62f, 0.42f), new Color(0.62f, 0.70f, 0.78f), new Color(0.88f, 0.78f, 0.60f) };
        KomsuBina("Guney_0", new Vector3(-24f, 0f, -41f), 0f, 15f, 11f, 5, Cephe("K0", r[0]), 1, g);
        KomsuBina("Guney_1", new Vector3(-7f, 0f, -42f), 0f, 14f, 11f, 6, Cephe("K1", r[1]), 2, g);
        KomsuBina("Guney_2", new Vector3(10f, 0f, -41f), 0f, 14f, 11f, 4, Cephe("K2", r[2]), 3, g);
        KomsuBina("Guney_3", new Vector3(27f, 0f, -42f), 0f, 15f, 11f, 5, Cephe("K4", r[4]), 4, g);
        KomsuBina("Dogu_0", new Vector3(50f, 0f, -4f), -90f, 15f, 11f, 5, Cephe("K3", r[3]), 5, g);
        KomsuBina("Dogu_1", new Vector3(51f, 0f, 15f), -90f, 14f, 11f, 6, Cephe("K0", r[0]), 6, g);
        KomsuBina("Kuzey_0", new Vector3(22f, 0f, 38f), 180f, 15f, 11f, 5, Cephe("K1", r[1]), 7, g);
        KomsuBina("Kuzey_1", new Vector3(3f, 0f, 37f), 180f, 14f, 11f, 4, Cephe("K2", r[2]), 8, g);
        KomsuBina("Kuzey_2", new Vector3(-15f, 0f, 38f), 180f, 15f, 11f, 5, Cephe("K4", r[4]), 9, g);
        KomsuBina("Bati_0", new Vector3(-40f, 0f, -6f), 90f, 15f, 11f, 5, Cephe("K2", r[2]), 10, g);
        KomsuBina("Bati_1", new Vector3(-41f, 0f, 14f), 90f, 14f, 11f, 6, Cephe("K0", r[0]), 11, g);
    }

    static void BasketPotasi(Vector3 k, float yAci, Transform g)
    {
        Transform t = Bos("Pota", g, k, Quaternion.Euler(0f, yAci, 0f));
        ArtciYapi y = new ArtciYapi("PotaAgi", t, false);
        Material dir = Duz("PotaDiregi", new Color(0.10f, 0.16f, 0.30f), 0.45f, 0.2f), pano = Duz("LevhaBeyaz", new Color(0.88f, 0.88f, 0.86f), 0.4f), cem = Duz("PotaCember", new Color(0.80f, 0.25f, 0.05f), 0.4f, 0.3f);
        y.Boru(dir, 0.07f, 12, new Vector3(0f, 0f, 0f), new Vector3(0f, 2.9f, 0f), new Vector3(0f, 3.25f, 1.0f));
        y.Kutu(pano, new Vector3(-0.9f, 2.85f, 1.0f), new Vector3(0.9f, 3.9f, 1.04f), 0.006f);
        foreach (float s in new[] { -0.3f, 0.3f }) y.KutuM(cem, new Vector3(s, 3.28f, 1.045f), new Vector3(0.05f, 0.45f, 0.006f));
        foreach (float s in new[] { 3.08f, 3.48f }) y.KutuM(cem, new Vector3(0f, s, 1.045f), new Vector3(0.6f, 0.05f, 0.006f));
        Vector3[] h = new Vector3[25];
        for (int i = 0; i < 25; i++) { float a = i * Mathf.PI * 2f / 24f; h[i] = new Vector3(Mathf.Sin(a) * 0.225f, 3.05f, 1.32f + Mathf.Cos(a) * 0.225f); }
        y.Boru(cem, 0.012f, 6, h);
        y.Boru(cem, 0.014f, 6, new Vector3(0f, 3.05f, 1.04f), new Vector3(0f, 3.05f, 1.10f));
        y.Carpisma(new Vector3(0f, 1.5f, 0f), new Vector3(0.2f, 3f, 0.2f));
        y.Bitir();
    }

    /// Direkte Türk bayrağı.
    static void Bayrak(Vector3 k, Transform g)
    {
        Transform t = Bos("BayrakDiregi", g, k, Quaternion.identity);
        ArtciYapi y = new ArtciYapi("Direk", t, false);
        y.Boru(Duz("KorkulukCelik", new Color(0.55f, 0.56f, 0.58f), 0.65f, 0.9f), 0.045f, 12, Vector3.zero, new Vector3(0f, 8f, 0f));
        y.Bitir();
        Material kir = Yuzey("BayrakKirmizi", "Doku_Keten", 0.27f, new Color(0.78f, 0.03f, 0.05f), 0.3f, 0.2f), bey = Duz("BayrakBeyaz", new Color(0.92f, 0.92f, 0.92f), 0.15f);
        ArtciYapi b = new ArtciYapi("Bayrak", t, false);
        const float G = 1.2f, L = 1.8f, U = 7.85f;
        System.Func<float, float, float, Vector3> p = (u, v, o) => new Vector3(u * G + 0.05f, U - G * 0.5f + v * G - 0.04f * u * u, Mathf.Sin(u * 4.2f) * 0.07f * Mathf.Min(1f, u * 2f) + o);
        const int N = 18;
        foreach (int yuz in new[] { -1, 1 })
        {
            Vector3 n = new Vector3(0f, 0f, yuz);
            float o = yuz * 0.004f;
            for (int i = 0; i < N; i++)
            {
                float u0 = i * (L / G) / N, u1 = (i + 1) * (L / G) / N;
                b.Dortgen(kir, p(u0, -0.5f, 0f), p(u1, -0.5f, 0f), p(u1, 0.5f, 0f), p(u0, 0.5f, 0f), n);
            }
            // Ay: dış daire 0.5G çaplı, merkezi uçtan 0.5G; iç daire 0.4G, 0.0625G kaymış
            for (int i = 0; i < 40; i++)
            {
                float a0 = i * Mathf.PI * 2f / 40f, a1 = (i + 1) * Mathf.PI * 2f / 40f;
                System.Func<float, Vector2> ic = a =>
                {
                    // dış daire noktasından merkeze giderken iç daireye girilen yer
                    Vector2 q = new Vector2(Mathf.Cos(a), Mathf.Sin(a)), m = new Vector2(0.0625f, 0f);
                    float bb = Vector2.Dot(q, m), dd = bb * bb - m.sqrMagnitude + 0.04f;
                    return q * Mathf.Min(0.25f, bb + Mathf.Sqrt(dd));
                };
                Vector2 d0 = new Vector2(Mathf.Cos(a0), Mathf.Sin(a0)) * 0.25f, d1 = new Vector2(Mathf.Cos(a1), Mathf.Sin(a1)) * 0.25f, i0 = ic(a0), i1 = ic(a1);
                b.Dortgen(bey, p(0.5f + d0.x, d0.y, o), p(0.5f + d1.x, d1.y, o), p(0.5f + i1.x, i1.y, o), p(0.5f + i0.x, i0.y, o), n);
            }
            Vector2 ym = new Vector2(0.5f + 0.0625f - 0.2f + 0.3333f + 0.125f, 0f);
            for (int i = 0; i < 5; i++)
            {
                float a = Mathf.PI + i * Mathf.PI * 2f / 5f, hb = Mathf.PI / 5f;
                Vector2 uc = ym + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 0.125f, s0 = ym + new Vector2(Mathf.Cos(a - hb), Mathf.Sin(a - hb)) * 0.0477f, s1 = ym + new Vector2(Mathf.Cos(a + hb), Mathf.Sin(a + hb)) * 0.0477f;
                b.Dortgen(bey, p(ym.x, ym.y, o), p(s0.x, s0.y, o), p(uc.x, uc.y, o), p(s1.x, s1.y, o), n);
            }
        }
        b.Bitir();
    }

    // =================================================================
    //  Sınıf ve koridor eşyaları
    // =================================================================
    static GameObject OkulSirasi(Vector3 k, Transform g)
    {
        ArtciYapi y = new ArtciYapi("Sira", g, false);
        Material tabla = Yuzey("SiraTabla", "Doku_BeyazMese", 1.1f, new Color(0.86f, 0.78f, 0.66f), 0.5f, 0.9f), ayak = Duz("SiraAyak", new Color(0.16f, 0.20f, 0.25f), 0.45f, 0.4f), pvc = Duz("SiraKenar", new Color(0.12f, 0.15f, 0.19f), 0.4f);
        y.Kutu(tabla, new Vector3(-0.245f, 0.725f, -0.595f), new Vector3(0.245f, 0.748f, 0.595f), 0.003f);
        foreach (float s in new[] { -1f, 1f })
        {
            y.Kutu(pvc, new Vector3(s > 0f ? 0.243f : -0.251f, 0.724f, -0.60f), new Vector3(s > 0f ? 0.251f : -0.243f, 0.749f, 0.60f), 0.002f);
            y.Kutu(pvc, new Vector3(-0.25f, 0.724f, s > 0f ? 0.593f : -0.601f), new Vector3(0.25f, 0.749f, s > 0f ? 0.601f : -0.593f), 0.002f);
            float z = s * 0.54f;
            y.Boru(ayak, 0.014f, 10, ArtciYapi.Yuvarla(0.06f, new Vector3(-0.21f, 0f, z), new Vector3(-0.21f, 0.71f, z), new Vector3(0.21f, 0.71f, z), new Vector3(0.21f, 0f, z)));
            y.Boru(ayak, 0.011f, 8, new Vector3(-0.21f, 0.12f, z), new Vector3(0.21f, 0.12f, z));
        }
        y.Boru(ayak, 0.011f, 8, new Vector3(-0.19f, 0.69f, -0.54f), new Vector3(-0.19f, 0.69f, 0.54f));
        y.Boru(ayak, 0.011f, 8, new Vector3(-0.20f, 0.12f, -0.54f), new Vector3(-0.20f, 0.12f, 0.54f));
        y.Carpisma(new Vector3(0f, 0.735f, 0f), new Vector3(0.50f, 0.03f, 1.2f));
        foreach (float s in new[] { -0.54f, 0.54f }) foreach (float x in new[] { -0.21f, 0.21f }) y.Carpisma(new Vector3(x, 0.36f, s), new Vector3(0.035f, 0.72f, 0.035f));
        GameObject o = y.Bitir();
        o.transform.position = k;
        return o;
    }

    static void Defter(Vector3 k, float yAci, Color c, int no, Transform g)
    {
        ArtciYapi y = new ArtciYapi("Defter", g, false);
        y.Kutu(Duz("Defter_" + no, c, 0.35f), new Vector3(-0.10f, 0f, -0.14f), new Vector3(0.10f, 0.012f, 0.14f), 0.002f);
        y.Kutu(Duz("DefterKagit", new Color(0.90f, 0.89f, 0.84f), 0.1f), new Vector3(-0.096f, 0.002f, -0.1405f), new Vector3(0.101f, 0.010f, 0.1405f), 0f);
        GameObject o = y.Bitir(true);
        o.transform.position = k;
        o.transform.rotation = Quaternion.Euler(0f, yAci, 0f);
        o.AddComponent<BoxCollider>();
        Rigidbody r = o.AddComponent<Rigidbody>();
        r.mass = 0.3f;
        sarsilacaklar.Add(r);
        ElleTasinir(o, "Defteri", "Defter");
    }

    static void SinifDose(OkulEsyasi e, Transform g, Transform gb)
    {
        Color[] ren = { new Color(0.70f, 0.12f, 0.10f), new Color(0.10f, 0.28f, 0.55f), new Color(0.12f, 0.42f, 0.22f), new Color(0.85f, 0.62f, 0.10f), new Color(0.20f, 0.20f, 0.24f) };
        int no = 0;
        for (int i = 0; i < 3; i++)
            for (int j = 0; j < 3; j++)
            {
                Vector3 p = V(OSatir[i], 0f, OSutun[j]);
                GameObject s = OkulSirasi(p, g);
                bool oyuncu = i == 2 && j == 1;
                BolgeYap("Guvenli_Sira_" + i + j, BolgeTuru.GuvenliBolge, p + Vector3.up * 0.36f, new Vector3(0.62f, 0.72f, 1.10f), gb);
                Transform tt = Bos("SiraAyagi_" + i + j, s.transform, new Vector3(-0.21f, 0.36f, 0.54f), Quaternion.identity);
                tt.gameObject.AddComponent<Tutunma>().tutamak = TutamakYap(tt.gameObject, Vector3.zero, new Vector3(0.14f, 0.62f, 0.14f));
                foreach (float z in new[] { -0.3f, 0.3f })
                {
                    if (oyuncu && z > 0f) continue;       // oyuncu sırada tek başına oturur: yan taraftan altına girilir
                    // Sandalyenin arkalığı sıranın tersinde, oturan tahtaya bakar.
                    GameObject sn = Esya("Model_Sandalye", p + new Vector3(0.62f, 0f, oyuncu ? OyuncuZ : z), -90f, oyuncu ? 13f : 5f, g, false);
                    if (oyuncu) { sn.name = "OyuncuSandalyesi"; sn.GetComponent<Rigidbody>().mass = 5f; e.sandalye = sn.AddComponent<Oturak>(); }
                    if ((i + j + (z > 0f ? 1 : 0)) % 2 == 0) { Defter(p + new Vector3(0.05f, 0.750f, z), (no * 37) % 25 - 12f, ren[no % 5], no % 5, g); no++; }
                }
                if ((i * 3 + j) % 2 == 1 && !oyuncu) SabitEsya("Model_SirtCantasi", p + new Vector3(0.1f, 0f, j == 2 ? -0.82f : 0.82f), 60f + i * 40f, g, false);
            }
        e.oyuncuSirasi = Bos("OyuncuYeri", g, V(OSatir[2] + 0.75f, 0f, OyuncuZ), Quaternion.identity);
        GameObject ct = EkModel("OyuncuCantasi", "Model_SirtCantasi", V(OSatir[2] + 0.02f, 0.75f, 0.28f), 100f, g);
        BoxCollider ck = ct.AddComponent<BoxCollider>();
        Bounds cb = AgSiniri(ct); ck.center = cb.center; ck.size = cb.size * 0.92f;
        Rigidbody cr = ct.AddComponent<Rigidbody>();
        cr.mass = 2f; cr.interpolation = RigidbodyInterpolation.Interpolate;
        BasCantasi bc2 = ct.AddComponent<BasCantasi>();
        bc2.ad = "Çantanı başının üstüne"; bc2.kisaAd = "Çanta"; bc2.kullanimIpucu = "Çanta başını koruyor   Q: bırak";
        Tutulur(ct, null, ck);
        e.canta = ct;

        // Öğretmen masası (üstü ve arkası boş: ders ayakta anlatılıyor)
        SabitEsya("Model_OgretmenMasasi", V(-3.45f, 0f, -2.25f), 90f, g);

        // Yazı tahtası ve tebeşir yazısı
        ArtciYapi.Duragan(EkModel("YaziTahtasi", "Model_YaziTahtasi", V(-4.42f, 1.0f, 0.1f), -90f, g));
        Yazi("TahtaYazi", "DEPREM HAFTASI\n<size=66%>Her katta iki çıkış vardır:\n1. Ana merdiven    2. Acil çıkış\nMerdiven hasarlıysa  →  ACİL ÇIKIŞ</size>", V(-4.40f, 1.55f, -0.35f), -90f, 0.026f, new Color(0.93f, 0.94f, 0.90f), g);
        DuvaraAs("Model_DuvarSaati", V(-4.5f, 2.55f, 0.1f), 90f, 1.2f, g);
        Yazi("SinifAdi", "10-A", V(-4.49f, 2.5f, 2.3f), -90f, 0.045f, new Color(0.20f, 0.24f, 0.28f), g);

        // Arka duvar: devrilebilen kitaplık ve dolap
        DevrilenEsya("Model_Kitaplik", V(4.18f, 0f, -2.4f), -90f, 55f, g);
        DevrilenEsya("Model_AlcakKitaplik", V(4.18f, 0f, 2.3f), -90f, 30f, g);
        Esya("Model_CopKutusu", V(-4.2f, 0f, 2.9f), 20f, 2.5f, g, false);
        Esya("Model_Saksi", V(4.1f, 0f, 3.1f), 0f, 9f, g, false);
        for (int i = 0; i < 3; i++) RadyatorYap("Petek_" + i, true, -3.5f + i * 2.8f, -1.9f + i * 2.8f, -3.5f, 1, g);
        Afis(V(4.49f, 1.75f, -0.2f), 90f, "ÇÖK\nKAPAN\nTUTUN", new Color(0.78f, 0.22f, 0.10f), 1, g);
        Afis(V(4.49f, 1.75f, 0.9f), 90f, "SARSINTI\nBİTMEDEN\nKOŞMA", new Color(0.10f, 0.32f, 0.50f), 2, g);

        // Tahliye planı (kapının yanında)
        e.plan = TahliyePlani("Plan_Sinif", V(-1.98f, 1.55f, 3.495f), 0f, g);

        // Tavan lambaları ve projeksiyon
        for (int i = 0; i < 3; i++)
            for (int j = 0; j < 2; j++)
            {
                bool zz = i == 2 && j == 1;
                Vector3 p = V(zz ? 2.6f : -3.0f + i * 3f, 2.55f, zz ? 1.45f : j == 0 ? -1.5f : 1.5f);
                GameObject l = EkModel("TavanLambasi", "Model_TavanLambasi", p, 90f, g);
                ArtciYapi a = new ArtciYapi("Aski", g, false);
                foreach (float s in new[] { -0.5f, 0.5f }) a.Boru(Celik(), 0.005f, 6, p + new Vector3(0f, 0.10f, s), new Vector3(p.x, ETavan, p.z + s));
                a.Bitir(false, false);
                BoxCollider bc = l.AddComponent<BoxCollider>();
                Bounds b = AgSiniri(l); bc.center = b.center; bc.size = b.size;
                Rigidbody r = l.AddComponent<Rigidbody>();
                r.mass = 4f; r.isKinematic = true;
                l.AddComponent<CarpmaHasari>();
                if (zz) e.lamba = r;
                else if (i == 1 && j == 0) dusecekler.Add(r);
            }
        GameObject pr = EkModel("Projeksiyon", "Model_Projeksiyon", V(-1.1f, 3.1f - 0.61f, 0.1f), -90f, g);
        ArtciYapi.Duragan(pr);
    }

    static void Afis(Vector3 k, float yAci, string metin, Color c, int no, Transform g)
    {
        Transform t = Bos("Afis_" + no, g, k, Quaternion.Euler(0f, yAci, 0f));
        ArtciYapi y = new ArtciYapi("Kagit", t, false);
        y.Kutu(Duz("Afis_" + no, c, 0.4f), new Vector3(-0.35f, -0.5f, -0.004f), new Vector3(0.35f, 0.5f, 0f));
        y.Kutu(Duz("LevhaBeyaz", new Color(0.88f, 0.88f, 0.86f), 0.4f), new Vector3(-0.31f, -0.46f, -0.0046f), new Vector3(0.31f, -0.30f, -0.003f));
        y.Bitir(false, false);
        YerelYazi("Yazi", metin, t, new Vector3(0f, 0.08f, -0.006f), 0.022f, new Color(0.95f, 0.95f, 0.93f), TextAnchor.MiddleCenter);
        YerelYazi("Alt", "Deprem anında yapılacaklar", t, new Vector3(0f, -0.38f, -0.006f), 0.0075f, new Color(0.15f, 0.15f, 0.17f), TextAnchor.MiddleCenter);
    }

    static void OkulKoridorDose(OkulEsyasi e, Transform g)
    {
        // Öğrenci dolapları (güney duvarı, sınıf kapıları arasında)
        for (int i = 0; i < 3; i++) SabitEsya("Model_OkulDolabi", V(-1.2f + i * 1.5f, 0f, 3.84f), 0f, g);
        for (int i = 0; i < 2; i++) SabitEsya("Model_OkulDolabi", V(-11.6f + i * 1.5f, 0f, 3.84f), 0f, g);
        ArtciYapi.Duragan(EkModel("Asansor", "Model_Asansor", V(3.2f, 0f, 6.24f), 180f, g));
        GameObject dg = new GameObject("AsansorDugmesi");
        dg.transform.SetParent(g, false);
        dg.transform.position = V(4.08f, 1.1f, 6.16f);
        dg.AddComponent<BoxCollider>().size = new Vector3(0.20f, 0.32f, 0.08f);
        e.asansorDugmesi = dg;

        Material mantar = Yuzey("MantarPano", "Doku_Hali", 0.8f, new Color(0.62f, 0.45f, 0.28f), 0.6f, 0.1f), cer = Duz("AluminyumAcik", new Color(0.70f, 0.71f, 0.72f), 0.6f, 0.9f);
        ArtciYapi y = new ArtciYapi("DuyuruPanosu", g, false);
        y.Kutu(cer, V(-5.62f, 1.05f, 6.215f), V(-4.18f, 2.05f, 6.24f), 0.004f);
        y.Kutu(mantar, V(-5.59f, 1.08f, 6.210f), V(-4.21f, 2.02f, 6.22f));
        Color[] kk = { new Color(0.90f, 0.89f, 0.85f), new Color(0.95f, 0.86f, 0.45f), new Color(0.70f, 0.85f, 0.92f), new Color(0.92f, 0.72f, 0.70f) };
        for (int i = 0; i < 7; i++)
        {
            float a = -5.42f + (i % 4) * 0.34f, b = i < 4 ? 1.70f : 1.24f;
            y.Kutu(Duz("PanoKagit_" + i % 4, kk[i % 4], 0.15f), V(a - 0.105f, b - 0.10f, 6.206f), V(a + 0.105f, b + 0.20f, 6.212f));
        }
        y.Bitir(false, false);
        GameObject ys = EkModel("YanginSondurucu", "Model_YanginSondurucu", V(1.55f, 0.75f, 6.07f), 180f, g);
        ArtciYapi.Duragan(ys);
        ArtciYapi.Duragan(EkModel("YanginAlarmi", "Model_YanginAlarmi", V(1.85f, 1.45f, 6.235f), 180f, g));
        foreach (Vector3 p in new[] { V(-3.3f, 2.35f, 3.665f), V(4.9f, 2.45f, 3.665f) }) ArtciYapi.Duragan(EkModel("CikisLevhasi", "Model_AcilLamba", p, 0f, g));
        SabitEsya("Model_CopKutusu", V(5.35f, 0f, 5.95f), 0f, g);
        SabitEsya("Model_Saksi", V(-13.1f, 0f, 5.7f), 0f, g);
        Yazi("Tabela_10A", "10-A", V(-2.5f, 1.75f, 3.645f), 180f, 0.018f, new Color(0.14f, 0.16f, 0.18f), g);
        Yazi("Tabela_10B", "10-B", V(-5.6f, 1.75f, 3.645f), 180f, 0.018f, new Color(0.14f, 0.16f, 0.18f), g);
        Yazi("Tabela_Oda", "ÖĞRETMENLER ODASI", V(7.75f, 1.75f, 3.645f), 180f, 0.012f, new Color(0.14f, 0.16f, 0.18f), g);
    }

    static void OkulDepremIzleri(Kurulum k, OkulEsyasi e, Transform g)
    {
        DepremEfektleri d = k.sistem.gameObject.AddComponent<DepremEfektleri>();
        d.deprem = k.deprem;
        d.kapilar = new[] { e.sinifKapisi };
        d.tozlar = new[] { TavanTozu("Toz_On", -4.4f, -0.2f, -3.4f, 3.4f, g), TavanTozu("Toz_Arka", 0.2f, 4.4f, -3.4f, 3.4f, g), TavanTozu("Toz_Koridor", -6f, 2f, 3.7f, 6.1f, g), TavanTozu("Toz_Koridor2", 2f, 8.8f, 3.7f, 6.1f, g), TavanTozu("Toz_Bati", -13.5f, -11.1f, 7f, 14f, g), TavanTozu("Toz_Arka", -4f, 6f, 14.5f, 16.9f, g), TavanTozu("Toz_Merdiven", 6f, 8.8f, 6.3f, 8.1f, g) };
        List<GameObject> c = new List<GameObject>();
        c.Add(CatlakYap(true, 1.6f, 2.9f, 3.50f, -1, 1.7f, 1f, 3, g));
        c.Add(CatlakYap(false, 1.9f, 2.9f, -4.50f, 1, 1.4f, -0.8f, 5, g));
        c.Add(CatlakYap(false, -0.9f, 3.0f, 4.50f, -1, 1.8f, 1f, 8, g));
        c.Add(CatlakYap(true, -2.8f, 2.9f, 6.24f, -1, 0.4f, 1f, 13, g));
        c.Add(CatlakYap(true, 2.0f, 2.9f, 3.64f, 1, 1.0f, 0.8f, 21, g));
        c.Add(CatlakYap(true, -5.2f, 2.8f, 3.64f, 1, 1.6f, -0.9f, 34, g));
        c.Add(CatlakYap(false, 9.8f, 2.9f, -13.64f, 1, 1.8f, 1f, 55, g));
        c.Add(CatlakYap(true, -4.2f, 2.9f, 17.0f, -1, 1.7f, -1f, 89, g));
        c.Add(CatlakYap(true, 3.2f, 2.9f, 17.0f, -1, 1.9f, 0.8f, 144, g));
        c.Add(CatlakYap(false, 5.2f, 2.9f, 8.90f, -1, 1.6f, 0.9f, 233, g));
        Vector2[] s = { new Vector2(-12.3f, 8.3f), new Vector2(-9.2f, 15.4f), new Vector2(7.0f, 15.2f), new Vector2(-2.6f, -2.2f), new Vector2(-0.6f, 1.1f), new Vector2(1.0f, -1.2f), new Vector2(3.2f, 0.6f), new Vector2(3.4f, -2.4f), new Vector2(-3.6f, 1.6f), new Vector2(-1.5f, 5.0f), new Vector2(2.4f, 4.9f), new Vector2(5.1f, 5.3f), new Vector2(0.4f, 2.6f) };
        List<Rigidbody> r = new List<Rigidbody>();
        for (int i = 0; i < s.Length; i++) r.Add(SivaYap(s[i].x, s[i].y, 0.07f + (i * 5 % 4) * 0.022f, 700 + i * 17, g, c));
        foreach (GameObject o in c) o.SetActive(false);
        foreach (Rigidbody o in r) o.gameObject.SetActive(false);
        d.catlaklar = c.ToArray();
        d.sivalar = r.ToArray();
    }

    // =================================================================
    //  Işık
    // =================================================================
    /// Bütün seviyelerde ortak gündüz: güneş, gökyüzü, sis, genel görüntü profili.
    static void GunduzIsigi(Transform g, float yon)
    {
        Light gun = Gunes(g, 4.8f, new Color(1f, 0.94f, 0.84f), new Vector3(47.9f, yon, 0f));
        gun.lightmapBakeType = LightmapBakeType.Mixed;
        gun.shadowStrength = 1f;
        gun.shadowBias = 0.05f;
        RenderSettings.sun = gun;
        float boylam = Mathf.Atan2(-Mathf.Cos(yon * Mathf.Deg2Rad), -Mathf.Sin(yon * Mathf.Deg2Rad)) * Mathf.Rad2Deg;
        RenderSettings.skybox = GercekGokyuzu("Gunduz", "Assets/Models/ARTCI/Gokyuzu/Gokyuzu_Gunduz.hdr", boylam + 34.2f, 1.55f);
        RenderSettings.ambientMode = AmbientMode.Skybox;
        RenderSettings.ambientIntensity = 1f;
        RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
        RenderSettings.reflectionIntensity = 1f;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = new Color(0.68f, 0.76f, 0.85f);
        RenderSettings.fogDensity = 0.0035f;
        GameObject vo = new GameObject("PostProcess_Hacmi");
        vo.transform.SetParent(g, false);
        Volume v = vo.AddComponent<Volume>();
        v.isGlobal = true;
        v.priority = 1f;
        v.sharedProfile = GercekciProfil();
    }

    static Light TavanSpotu(string ad, Vector3 k, float guc, float menzil, bool titrer, LightmapBakeType tur, Transform g)
    {
        Light l = IcIsik(ad, k, g, new Color(1f, 0.96f, 0.90f), menzil, guc, titrer);
        l.type = LightType.Spot;
        l.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        l.spotAngle = 168f;
        l.innerSpotAngle = 70f;
        l.lightmapBakeType = tur;
        l.shadows = LightShadows.Soft;
        l.shadowStrength = 0.9f;
        return l;
    }

    static void OkulIsigi(Transform g)
    {
        GunduzIsigi(g, 24f);
        foreach (float sy in new[] { EY - 0.2f, EY + OKat - 0.1f })
        {
            GunesPerdesi(g, new Vector3(-2.4f, sy, -3.63f), new Vector3(23f, 0.42f, 0.20f));
            GunesPerdesi(g, new Vector3(-13.77f, sy, 8.6f), new Vector3(0.20f, 0.42f, 24.6f));
            GunesPerdesi(g, new Vector3(-0.9f, sy, 14.27f), new Vector3(19.8f, 0.42f, 0.20f));
            GunesPerdesi(g, new Vector3(-10.87f, sy, 10.3f), new Vector3(0.20f, 0.42f, 8f));
        }
        for (int i = 0; i < 3; i++) GunIsigiKapisi(true, -2.7f + i * 2.8f, 1.78f, -3.42f, 1, 1.9f, 1.5f, 9f, g);
        foreach (float x in new[] { -7.1f, -2.9f, 0.3f }) GunIsigiKapisi(true, x, 1.78f, 6.16f, -1, 1.6f, 1.5f, 10f, g);
        GunIsigiKapisi(false, 4.9f, 1.78f, 8.82f, -1, 1.2f, 1.5f, 9f, g);
        GunIsigiKapisi(false, 7.25f, 1.78f, 8.82f, -1, 1.1f, 1.5f, 9f, g);
        GunIsigiKapisi(true, 7.4f, 2.92f - OKat, 11.9f, -1, 1.6f, 0.7f, 12f, g);
        GunIsigiKapisi(false, 7.25f, 1.2f - OKat, 8.82f, -1, 1.2f, 2.1f, 10f, g);

        foreach (float z in new[] { 8.3f, 11.9f }) GunIsigiKapisi(false, z, 1.78f, -11.06f, -1, 1.6f, 1.5f, 8f, g);
        foreach (float x in new[] { -8.3f, -4.5f, -0.7f, 3.1f }) GunIsigiKapisi(true, x, 1.78f, 14.46f, 1, 1.6f, 1.5f, 8f, g);
        foreach (float z in new[] { 5.2f, 8.6f, 12.2f }) TavanSpotu("Bati_Isik", V(-12.32f, 2.95f, z), 3.4f, 7f, false, LightmapBakeType.Baked, g);
        foreach (float x in new[] { -11.2f, -4.5f, 3.1f, 7.2f }) TavanSpotu("Arka_Isik", V(x, 2.95f, 15.7f), 3.4f, 7f, false, LightmapBakeType.Baked, g);
        foreach (float z in new[] { 8.6f, 12.2f }) LambaYap("KoridorArmatur", V(-12.32f, 3.1f, z), g, 0.36f);
        foreach (float x in new[] { -11.2f, -4.5f, 3.1f, 7.2f }) LambaYap("KoridorArmatur", V(x, 3.1f, 15.7f), g, 0.36f);

        TavanSpotu("Sinif_Isik_1", V(-1.6f, 2.5f, 0f), 5.0f, 9f, true, LightmapBakeType.Mixed, g);
        TavanSpotu("Sinif_Isik_2", V(2.0f, 2.5f, 0f), 5.0f, 9f, true, LightmapBakeType.Mixed, g);
        TavanSpotu("Koridor_Isik_1", V(-1.5f, 2.95f, 4.95f), 3.6f, 7f, true, LightmapBakeType.Mixed, g);
        TavanSpotu("Koridor_Isik_2", V(4.2f, 2.95f, 4.95f), 3.6f, 7f, true, LightmapBakeType.Mixed, g);
        TavanSpotu("Koridor_Isik_3", V(-7f, 2.95f, 4.95f), 3.6f, 7f, false, LightmapBakeType.Baked, g);
        foreach (float x in new[] { -11f, -7f, -1.5f, 4.2f, 7.5f }) LambaYap("KoridorArmatur", V(x, 3.1f, 4.95f), g, 0.36f);

        YansimaKur("Yansima_Sinif", V(-4.5f, 0f, -3.5f), V(4.5f, 3.1f, 3.5f), 1f, g);
        YansimaKur("Yansima_Koridor", V(-13.6f, 0f, 3.64f), V(8.9f, 3.1f, 6.24f), 1f, g);
        YansimaKur("Yansima_BatiKoridor", V(-13.64f, 0f, 6.24f), V(-11f, 3.1f, 14.4f), 1f, g);
        YansimaKur("Yansima_ArkaKoridor", V(-13.64f, 0f, 14.4f), V(8.9f, 3.1f, 17f), 1f, g);
        SondaHacmi(g, "SondaHacmi_Bati", V(-12.32f, 1.5f, 10.4f), new Vector3(3.2f, 3.3f, 8.6f), 0, 1);
        SondaHacmi(g, "SondaHacmi_Arka", V(-2.3f, 1.5f, 15.7f), new Vector3(23.4f, 3.3f, 3.2f), 0, 1);
        SondaHacmi(g, "SondaHacmi_Avlu", new Vector3(-2.5f, 5f, 10.4f), new Vector3(17f, 10f, 8.4f), 1, 2);
        PozlamaHacmi("Pozlama_Kat", V(-13.7f, -0.1f, 6.3f), V(-10.9f, 3.2f, 14.3f), 0.40f, 0.9f, g);
        PozlamaHacmi("Pozlama_Kat", V(-13.7f, -0.1f, 14.3f), V(8.95f, 3.2f, 17.1f), 0.40f, 0.9f, g);
        YansimaKur("Yansima_Merdiven", new Vector3(5.9f, 0f, 6.24f), new Vector3(8.9f, 10f, 12f), 1f, g).importance = 0;
        SondaHacmi(g, "SondaHacmi_Kat", V(-2.4f, 1.5f, 1.35f), new Vector3(23.4f, 3.3f, 10.4f), 0, 1);
        SondaHacmi(g, "SondaHacmi_Merdiven", new Vector3(7.4f, 5f, 9.1f), new Vector3(3.4f, 10.4f, 6.4f), 0, 1);
        SondaHacmi(g, "SondaHacmi_Bahce", new Vector3(22f, 2f, 3f), new Vector3(28f, 4.5f, 34f), 1, 2);
        SondaHacmi(g, "SondaHacmi_Dis", new Vector3(3f, 9f, 0f), new Vector3(130f, 20f, 100f), 2, 3);
        foreach (Renderer r in GameObject.Find("--- DIS CEVRE ---").GetComponentsInChildren<Renderer>()) r.reflectionProbeUsage = ReflectionProbeUsage.Off;

        PozlamaHacmi("Pozlama_Kat", V(-13.7f, -0.1f, -3.6f), V(9f, 3.2f, 6.3f), 0.40f, 0.9f, g);
        PozlamaHacmi("Pozlama_Merdiven", new Vector3(5.8f, -0.2f, 6.3f), new Vector3(9f, 10f, 12.1f), 0.15f, 1.4f, g);
        IsikHaritasiAyari();
    }
}
