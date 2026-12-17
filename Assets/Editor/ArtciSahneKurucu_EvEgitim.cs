// =====================================================================
//  ARTÇI — Ev eğitim akışı: görev panosu, güvenli alan halkaları, sesli eğitim asistanı, 3B eller
// =====================================================================

using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

public static partial class ArtciSahneKurucu
{
    static MeshRenderer Levha(string ad, Transform ebeveyn, Vector3 yer, Vector2 boyut, float yaricap, Material m, float kalinlik)
    {
        Transform t = Bos(ad, ebeveyn, yer, Quaternion.identity);
        t.localScale = new Vector3(boyut.x, boyut.y, kalinlik);
        t.gameObject.AddComponent<MeshFilter>().sharedMesh = YuvarlakLevha(boyut, yaricap);
        MeshRenderer r = t.gameObject.AddComponent<MeshRenderer>();
        r.sharedMaterial = m;
        r.shadowCastingMode = ShadowCastingMode.Off;
        return r;
    }

    // =================================================================
    //  Görev panosu
    // =================================================================
    static GorevPanosu GorevPanosuYap(Vector3 konum, float yAci, Transform g, Gorev[] once, Gorev[] sonra)
    {
        Transform k = Bos("GorevPanosu", g, konum, Quaternion.Euler(0f, yAci, 0f));
        GorevPanosu p = k.gameObject.AddComponent<GorevPanosu>();
        const float EN = 1.78f, BOY = 1.02f;
        Levha("Cerceve", k, new Vector3(0f, 0f, 0.006f), new Vector2(EN + 0.05f, BOY + 0.05f), 0.035f, Yuzey("PanoMese", "Doku_Mese", 1.83f, new Color(0.62f, 0.52f, 0.42f), 0.7f, 0.6f), 0.024f);
        Levha("Arka", k, new Vector3(0f, 0f, -0.008f), new Vector2(EN, BOY), 0.022f, ArayuzMat("GorevPano", new Color(0.035f, 0.050f, 0.075f)), 0.004f);
        YerelYazi("Baslik", "GÖREVLER", k, new Vector3(-EN * 0.5f + 0.05f, BOY * 0.5f - 0.095f, -0.013f), 0.0175f, Color.white, TextAnchor.MiddleLeft);
        p.asamaYazisi = YerelYazi("Asama", "DEPREM ÖNCESİ", k, new Vector3(0.13f, BOY * 0.5f - 0.095f, -0.013f), 0.0100f, new Color(1f, 0.80f, 0.36f), TextAnchor.MiddleCenter);
        p.sureYazisi = YerelYazi("Sure", "0:00", k, new Vector3(EN * 0.5f - 0.15f, BOY * 0.5f - 0.095f, -0.013f), 0.0175f, Color.white, TextAnchor.MiddleCenter);
        List<GorevPanosu.Satir> s = new List<GorevPanosu.Satir>();
        Material sm = ArayuzMat("GorevSatir", Color.white), km = ArayuzMat("OnayKutusu", new Color(0.90f, 0.93f, 0.96f)), om = ArayuzMat("OnayIsareti", new Color(0.08f, 0.42f, 0.22f));
        for (int sut = 0; sut < 2; sut++)
        {
            float x = (sut == 0 ? -1f : 1f) * (EN * 0.25f - 0.006f), w = EN * 0.5f - 0.045f;
            YerelYazi("Sutun_" + sut, sut == 0 ? "DEPREM ÖNCESİ" : "SARSINTI VE SONRASI", k, new Vector3(x - w * 0.5f + 0.01f, BOY * 0.5f - 0.215f, -0.013f), 0.0084f, new Color(0.70f, 0.80f, 0.90f), TextAnchor.MiddleLeft);
            Gorev[] l = sut == 0 ? once : sonra;
            for (int i = 0; i < l.Length; i++)
            {
                float yy = BOY * 0.5f - 0.315f - i * 0.142f, kx = x - w * 0.5f + 0.058f;
                GorevPanosu.Satir q = new GorevPanosu.Satir { gorev = l[i] };
                q.arka = Levha("Satir_" + sut + i, k, new Vector3(x, yy, -0.011f), new Vector2(w, 0.126f), 0.018f, sm, 0.003f);
                q.yazi = YerelYazi("Yazi_" + sut + i, l[i].baslik, k, new Vector3(x - w * 0.5f + 0.115f, yy, -0.015f), 0.0086f, Color.white, TextAnchor.MiddleLeft);
                Levha("Kutu_" + sut + i, k, new Vector3(kx, yy, -0.0135f), new Vector2(0.062f, 0.062f), 0.012f, km, 0.002f);
                Transform o = Bos("Onay_" + sut + i, k, new Vector3(kx, yy, -0.0155f), Quaternion.identity);
                Levha("Kisa", o, new Vector3(-0.0135f, -0.006f, 0f), new Vector2(0.026f, 0.009f), 0.003f, om, 0.002f).transform.localRotation = Quaternion.Euler(0f, 0f, -45f);
                Levha("Uzun", o, new Vector3(0.0075f, 0.002f, 0f), new Vector2(0.046f, 0.009f), 0.003f, om, 0.002f).transform.localRotation = Quaternion.Euler(0f, 0f, 50f);
                o.gameObject.SetActive(false);
                q.onay = o.gameObject;
                s.Add(q);
            }
        }
        p.satirlar = s.ToArray();
        return p;
    }

    // =================================================================
    //  Güvenli alan halkaları
    // =================================================================
    /// Yatay halka: soluk disk, parlak kenar bandı ve yukarı doğru sönen ışık perdesi (saydamlık köşe renginde).
    static Mesh HalkaAgi(float R, float bant, float dolgu, float perde, bool dik)
    {
        const int N = 72;
        List<Vector3> v = new List<Vector3>();
        List<Color> c = new List<Color>();
        List<int> t = new List<int>();
        System.Action<float, float, float> sira = (r, y, a) =>
        {
            for (int i = 0; i <= N; i++)
            {
                float b = i * Mathf.PI * 2f / N;
                v.Add(dik ? new Vector3(Mathf.Cos(b) * r, Mathf.Sin(b) * r, y) : new Vector3(Mathf.Cos(b) * r, y, Mathf.Sin(b) * r));
                c.Add(new Color(1f, 1f, 1f, a));
            }
        };
        System.Action<int> bagla = k =>
        {
            for (int i = 0; i < N; i++) { int a = k * (N + 1) + i, b = a + N + 1; t.AddRange(new[] { a, b, a + 1, a + 1, b, b + 1 }); }
        };
        if (dolgu > 0f) { sira(0.001f, 0f, dolgu * 0.5f); sira(R - bant * 1.6f, 0f, dolgu); bagla(0); }
        int n = v.Count / (N + 1);
        sira(R - bant * 1.6f, 0f, dolgu); sira(R - bant, 0f, 0.95f); sira(R - bant * 0.15f, 0f, 1f); sira(R, 0f, 0f);
        bagla(n); bagla(n + 1); bagla(n + 2);
        if (perde > 0f) { n += 4; sira(R - bant * 0.5f, 0.001f, 0.42f); sira(R - bant * 0.5f, perde * 0.4f, 0.15f); sira(R - bant * 0.5f, perde, 0f); bagla(n); bagla(n + 1); }
        Mesh m = new Mesh { name = "Halka_" + R.ToString("0.00") };
        m.SetVertices(v); m.SetColors(c); m.SetTriangles(t, 0);
        m.RecalculateBounds();
        ArtciYapi.AgKaydet(m);
        return m;
    }

    static MeshRenderer HalkaYap(GameObject g, float R, float bant, float dolgu, float perde, Material m, bool dik = false)
    {
        g.AddComponent<MeshFilter>().sharedMesh = HalkaAgi(R, bant, dolgu, perde, dik);
        MeshRenderer r = g.AddComponent<MeshRenderer>();
        r.sharedMaterial = m;
        r.shadowCastingMode = ShadowCastingMode.Off;
        r.receiveShadows = false;
        r.lightProbeUsage = LightProbeUsage.Off;
        r.reflectionProbeUsage = ReflectionProbeUsage.Off;
        return r;
    }

    static GuvenliAlanHalkasi AlanHalkasi(string ad, string yazi, Vector3 yer, float R, float yaziY, bool tehlike, Transform g)
    {
        Transform t = Bos(ad, g, Vector3.zero, Quaternion.identity);
        t.position = yer + Vector3.up * 0.022f;       // halının üstünde
        GuvenliAlanHalkasi h = t.gameObject.AddComponent<GuvenliAlanHalkasi>();
        h.tehlike = tehlike;
        h.yaricap = R;
        h.halka = HalkaYap(t.gameObject, R, 0.055f, tehlike ? 0.22f : 0.18f, 0.34f, GolgeMat(tehlike ? "Halka_Kirmizi" : "Halka_Yesil", "ARTCI/Halka", tehlike ? new Color(1f, 0.16f, 0.10f, 1f) : new Color(0.16f, 1f, 0.42f, 1f)));
        h.halka.enabled = false;
        h.etiket = YerelYazi("Etiket", (tehlike ? "BURADA DURMA" : "GÜVENLİ ALAN") + "\n<size=75%>" + yazi + "</size>", t, new Vector3(0f, yaziY, 0f), 0.0098f, tehlike ? new Color(1f, 0.42f, 0.36f) : new Color(0.55f, 1f, 0.70f), TextAnchor.MiddleCenter);
        return h;
    }

    /// Üstü açık güvenli yer: çömelince sayılır, yanında tutunulacak bir nokta vardır.
    static GuvenliAlanHalkasi GuvenliYer(string ad, string yazi, Vector3 yer, float R, Vector3 tutunma, Vector3 tutunmaBoyu, Transform g)
    {
        GuvenliAlanHalkasi h = AlanHalkasi(ad, yazi, yer, R, 1.18f, false, g);
        h.bolge = BolgeYap(ad + "_Bolge", BolgeTuru.GuvenliBolge, yer + Vector3.up * 0.65f, new Vector3(R * 2.1f, 1.3f, R * 2.1f), g);
        h.bolge.comelmeGerekli = true;
        Transform t = Bos(ad + "_Tutunma", g, Vector3.zero, Quaternion.identity);
        t.position = tutunma;
        VrTutamak v = TutamakYap(t.gameObject, Vector3.zero, tutunmaBoyu);
        t.gameObject.AddComponent<Tutunma>().tutamak = v;
        return h;
    }

    static void TehlikeliYer(string ad, string yazi, Vector3 yer, float R, DevrilenMobilya m, Transform g)
    {
        GuvenliAlanHalkasi h = AlanHalkasi(ad, yazi, yer, R, 1.25f, true, g);
        h.mobilya = m;
        h.etiketUzakligi = 3.2f;
    }

    static void GuvenliAlanlariKur(EvEsyasi e, Transform g)
    {
        GuvenliYer("Guvenli_Koltuk", "Koltuk yanı, hayat üçgeni", V(-2.95f, 0f, -0.98f), 0.46f, V(-2.95f, 0.42f, -1.50f), new Vector3(0.80f, 0.60f, 0.14f), g);
        GuvenliYer("Guvenli_Yatak", "Yatak yanı, hayat üçgeni", V(-5.05f, 0f, 1.10f), 0.34f, V(-5.05f, 0.40f, 1.43f), new Vector3(0.90f, 0.40f, 0.14f), g);
        GuvenliYer("Guvenli_Koridor", "İç taşıyıcı duvar dibi", V(3.05f, 0f, -0.46f), 0.38f, V(2.70f, 0.75f, -0.80f), new Vector3(0.14f, 1.0f, 0.20f), g);
        // Masa altları: bölge zaten var ya da burada kurulur
        Vector3 mm = V(0.15f, 0f, -1.95f);
        MasaAltiGuvenli("MasaAlti_Mutfak", mm + Vector3.up * 0.40f, new Vector3(0.80f, 0.95f, 0.80f), mm + new Vector3(0.35f, 0.36f, 0.35f), g);
        AlanHalkasi("Guvenli_MutfakMasasi", "Sağlam masa altı", mm, 0.44f, 1.20f, false, g);
        AlanHalkasi("Guvenli_YemekMasasi", "Sağlam masa altı", V(-4.70f, 0f, 0.02f), 0.55f, 1.20f, false, g);
        AlanHalkasi("Guvenli_CalismaMasasi", "Sağlam masa altı", V(CMX, 0f, CMZ), 0.48f, 1.35f, false, g);

        TehlikeliYer("Tehlike_SalonCam", "Cam kırılabilir", V(-4.60f, 0f, -4.40f), 0.48f, null, g);
        TehlikeliYer("Tehlike_BalkonCam", "Cam kırılabilir", V(-2.10f, 0f, -4.35f), 0.50f, null, g);
        TehlikeliYer("Tehlike_MutfakCam", "Cam ve ocak önü", V(0.75f, 0f, -3.85f), 0.46f, null, g);
        TehlikeliYer("Tehlike_CalismaCam", "Cam kırılabilir", V(4.80f, 0f, -4.40f), 0.50f, null, g);
        TehlikeliYer("Tehlike_YatakCam", "Cam kırılabilir", V(-5.60f, 0f, 4.42f), 0.46f, null, g);
        TehlikeliYer("Tehlike_OturmaCam", "Cam kırılabilir", V(5.00f, 0f, 4.35f), 0.50f, null, g);
        TehlikeliYer("Tehlike_Kitaplik", "Sabitlenmemiş kitaplık devrilebilir", V(-2.00f, 0f, -2.56f), 0.36f, e.kitaplik, g);
        TehlikeliYer("Tehlike_Gardirop", "Sabitlenmemiş dolap devrilebilir", V(-3.94f, 0f, 3.62f), 0.60f, e.gardirop, g);
    }

    // =================================================================
    //  Eğitim asistanı ve eller
    // =================================================================
    static readonly string[,] evReplikleri =
    {
        { "01_karsilama", "Merhaba, ben deprem eğitim asistanıyım. Şimdi tipik bir aile evinde deprem öncesi, sırası ve sonrasında hayat kurtaran adımları birlikte uygulayacağız. Koridordaki görev panosundan adımları takip edebilirsin." },
        { "02_canta_basla", "İlk görevimiz deprem çantası hazırlamak. Dış kapının yanındaki kırmızı çantayı bir eline al, odalarda mavi ışıkla vurgulanan sekiz hayati eşyayı öbür elinle içine at." },
        { "03_canta_yanlis", "Bu eşya deprem çantası için uygun değil. Çantaya yalnızca su, gıda, ilk yardım, fener, düdük gibi hayati malzemeleri koymalıyız." },
        { "04_canta_bitti", "Harika! Su, konserve, ilk yardım çantası, ilaç, fener, pil, düdük ve telefonla deprem çantan hazır. Şimdi devrilebilecek yüksek dolapları matkap ve L-demirle duvara sabitle, dolap üstündeki ağır kolileri yere indir." },
        { "05_ocak_odul", "Çok iyi fark ettin! Başında kimse yokken açık kalan ocak, depremde yangın çıkarabilir." },
        { "06_sabitleme_bitti", "Tebrikler, yüksek mobilyaları sabitledin. Artık sarsıntıda üzerimize devrilemez veya kaçış yolumuzu kapatamazlar." },
        { "07_kesif_30sn", "Birazdan 6.8 büyüklüğünde bir deprem simülasyonu başlayacak. Sana 30 saniye veriyorum: tüm odaları gez ve yeşil halkalarla gösterilen hayat üçgeni ve güvenli korunma noktalarını öğren." },
        { "08_deprem_basladi", "Deprem başladı! Hemen en yakın yeşil güvenli alana geç; çök, başını ellerinle koruyarak kapan ve sağlam bir eşyaya tutun!" },
        { "09_deprem_uyari_cam", "Pencere ve camlardan uzak dur, yeşil güvenli alana geçip çök!" },
        { "10_deprem_dogru", "Çok iyi! Sarsıntı tamamen bitene kadar başını korumaya ve tutunmaya devam et." },
        { "11_tahliye_basla", "Sarsıntı durdu. Çıkmadan önce mutfaktaki gaz vanasını ve girişteki ana elektrik şalterini kapat; yangın varsa söndürücüyle müdahale et, ardından deprem çantanı alarak merdivenden binayı tahliye et." },
        { "12_asansor_uyari", "Sakın asansörü kullanma! Elektrik kesilebilir veya artçı sarsıntıda içeride kalabilirsin. Merdivenden in." },
        { "13_artci_uyari", "Artçı sarsıntı oluyor! Merdiven korkuluğuna veya iç duvara yakın çöküp başını koru." },
        { "14_bitis_tebrik", "Tebrikler! Toplanma alanına güvenle ulaştın. Evinde alacağın bu basit önlemlerle kendinin ve sevdiklerinin hayatını koruyabilirsin." }
    };

    static EgitimAsistani AsistanKur(Transform sistem, string klasor, string[,] metinler)
    {
        EgitimAsistani a = Bos("EgitimAsistani", sistem, Vector3.zero, Quaternion.identity).gameObject.AddComponent<EgitimAsistani>();
        a.replikler = new EgitimAsistani.Replik[metinler.GetLength(0)];
        for (int i = 0; i < a.replikler.Length; i++)
        {
            string ad = metinler[i, 0];
            AudioClip c = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Seslendirme/" + klasor + "/" + ad + ".ogg");
            if (c == null) Debug.LogError("ARTCI: replik sesi yok: " + ad);
            a.replikler[i] = new EgitimAsistani.Replik { ad = ad, ses = c, metin = metinler[i, 1] };
        }
        return a;
    }

    static VrElGorseli EllerKur(Transform sistem)
    {
        Transform k = Bos("Eller", sistem, Vector3.zero, Quaternion.identity);
        VrElGorseli v = k.gameObject.AddComponent<VrElGorseli>();
        Material hm = GolgeMat("Halka_El", "ARTCI/Halka", new Color(0.30f, 1f, 0.52f, 0.6f));
        for (int i = 0; i < 2; i++)
        {
            GameObject e = (GameObject)PrefabUtility.InstantiatePrefab(ArtciElUretici.Prefab(i == 0).gameObject);
            e.transform.SetParent(k, false);
            Transform h = Bos(i == 0 ? "Halka_Sag" : "Halka_Sol", k, Vector3.zero, Quaternion.identity);
            MeshRenderer r = HalkaYap(h.gameObject, 0.115f, 0.012f, 0.10f, 0f, hm, true);
            r.enabled = false;
            if (i == 0) { v.sag = e.GetComponent<ElModeli>(); v.sagHalka = r; } else { v.sol = e.GetComponent<ElModeli>(); v.solHalka = r; }
        }
        return v;
    }
}
