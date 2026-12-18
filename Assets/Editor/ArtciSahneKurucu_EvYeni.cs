// =====================================================================
//  ARTÇI — Level 2 EV: sahne kurulumu, görevler, ışık ve ışık haritası
//   Öncesi : deprem çantası (8 eşya), kitaplık ve gardırobu duvara vidala, kolileri indir
//   Keşif  : 30 saniye, yeşil halkalı güvenli alanlar (hayat üçgeni)
//   Deprem : Çök-Kapan-Tutun (koltuk, yatak, masa, iç duvar)
//   Sonrası: yangın, gaz vanası, ana şalter, çantayı al, merdiven, toplanma alanı
// =====================================================================

using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static partial class ArtciSahneKurucu
{
    static void KatAyarla(float zemin, float tavan) { EY = zemin; ETavan = zemin + tavan; }

    static void EvSahnesiniKur()
    {
        KatAyarla(6f, 2.7f);
        yuzeyler.Clear();
        if (!AssetDatabase.IsValidFolder("Assets/Scenes/Veri")) AssetDatabase.CreateFolder("Assets/Scenes", "Veri");
        disbukeyler.Clear();
        ArtciYapi.DosyaBaslat("Assets/Scenes/Veri/Ev_Aglar.asset");

        EvYapisi yapi = DaireKur();
        Transform gEsya = Grup("--- ESYALAR ---"), gEfekt = Grup("--- EFEKTLER ---"), gIsik = Grup("--- ISIKLAR ---"), gBolge = Grup("--- BOLGELER ---");
        EvEsyasi e = new EvEsyasi();
        SalonDose(e, gEsya);
        MutfakDose(e, gEsya);
        BanyoDose(e, gEsya);
        YatakOdasiDose(e, gEsya);
        CalismaOdasiDose(e, gEsya);
        OturmaOdasiDose(e, gEsya);
        KoridorVeAntreDose(e, gEsya);

        Kurulum k = SistemleriKur(2, V(-1.40f, 0.02f, 4.45f), 166f);
        OyunYoneticisi oyun = k.oyun;
        oyun.hazirlikSuresi = 540f;
        oyun.hazirlikOynama = 0f;
        oyun.kesifSuresi = 30f;
        oyun.kesifMesaji = "Yeşil halkalara git: güvenli alanlar. Kırmızı halkalardan uzak dur.";
        oyun.gorevSesi = Efekt("gorev_tamam");
        oyun.sureGizli = true;
        oyun.tahliyeSuresi = 330f;
        oyun.artciVar = true;
        oyun.artciEnErken = 45f;
        oyun.artciEnGec = 80f;
        // Yönergeleri eğitim asistanı söyler ve alt yazıda gösterir.
        oyun.hazirlikMesaji = "";
        oyun.depremMesaji = "DEPREM! 6.8 büyüklüğünde. Yeşil halkaya geç!";
        oyun.tahliyeMesaji = "";
        k.deprem.enAzSure = 19f;
        k.deprem.enCokSure = 24f;
        k.deprem.oncuSure = 3f;

        Gorev gCanta = GorevEkle(k.sistem, "Deprem çantasını hazırla", 1, false, "Deprem çantan hazır",
            "Su, gıda, ilk yardım, ilaç, fener, pil, düdük ve telefonu kapıya yakın bir çantada hazır tut.");
        Gorev gKesif = GorevEkle(k.sistem, "Güvenli alanları öğren", 1, false, "Evdeki güvenli alanları öğrendin",
            "Her odada sarsıntıda korunacağın yeri önceden belirle: sağlam masa altı, koltuk ya da yatak yanı.");
        Gorev gCok = GorevEkle(k.sistem, "Çök – Kapan – Tutun", 1, false, "Çöktün, başını korudun ve tutundun",
            "Sarsıntıda çök, başını ve enseni koru, sağlam bir yere tutun.");
        Gorev gAl = GorevEkle(k.sistem, "Deprem çantanı al", 1, false, "Deprem çantanı yanına aldın",
            "Tahliyede deprem çantanı yanına al; ilk saatlerde suya, ilaca ve fenere ihtiyacın olur.");
        gCanta.hazirlikta = gKesif.hazirlikta = gCok.depremde = true;
        Gorev gKitap = GorevEkle(k.sistem, "Kitaplığı duvara sabitle", 1, false, "Kitaplığı L demirle duvara vidaladın",
            "Devrilebilecek kitaplık ve dolapları L demirle duvara, mobilyanın sağlam yan paneline vidala.");
        Gorev gGardirop = GorevEkle(k.sistem, "Gardırobu duvara sabitle", 1, false, "Gardırobu L demirle duvara vidaladın",
            "Yatak odasında yatağa ve kapıya devrilebilecek dolapları mutlaka sabitle.");
        Gorev gKoli = GorevEkle(k.sistem, "Dolap üstündeki kolileri yere indir", 1, false, "Ağır kolileri yere indirdin",
            "Ağır eşyaları dolapların üstüne değil, alt raflara ya da yere koy.");
        gKitap.hazirlikta = gGardirop.hazirlikta = gKoli.hazirlikta = true;
        Gorev gYangin = GorevEkle(k.sistem, "Mutfaktaki yangına müdahale et", 1, false, "Yangını büyümeden söndürdün",
            "Küçük yangına söndürücüyle, çıkışı arkana alarak müdahale et. Büyüyorsa kapıyı kapat ve çık.");
        Gorev gVana = GorevEkle(k.sistem, "Gaz vanasını kapat", 1, false, "Gaz vanasını kapattın",
            "Deprem sonrası gaz vanasını kapat; gaz kokusu varsa elektriğe dokunma.");
        Gorev gSalter = GorevEkle(k.sistem, "Ana şalteri indir", 1, false, "Evden çıkmadan ana şalteri indirdin",
            "Evden çıkarken elektriği ana şalterden kes; elektrik geri gelince yangın çıkabilir.");
        oyun.gorevler = new[] { gCanta, gKitap, gGardirop, gKoli, gKesif, gCok, gYangin, gVana, gSalter, gAl };

        // Deprem çantası: 8 eşya odalara dağıtılır
        float sehpaY = AgSiniri(GameObject.Find("OrtaSehpa")).max.y + 0.018f, uniteY = AgSiniri(GameObject.Find("TvUnitesi")).max.y + 0.005f, masaY = AgSiniri(GameObject.Find("CalismaMasasi")).max.y + 0.004f;
        CantaEsyasi[] ce =
        {
            SuSisesi(V(-0.10f, 0.757f, -2.17f), 200f, gCanta, gEsya),
            Konserve(V(1.06f, 0.902f, -4.60f), 60f, gCanta, gEsya),
            IlkYardim(V(0.82f, 0.852f, 1.50f), 90f, gCanta, gEsya),
            Ilac(V(-6.12f, 0.553f, 1.17f), 80f, gCanta, gEsya),
            ModelEsya("Canta_Fener", "Model_ElFeneri", "El feneri", "El fenerini", "salon sehpası", V(-4.58f, sehpaY, -2.88f), 70f, 0.3f, Vector3.zero, gCanta, gEsya),
            Pil(V(-6.12f, uniteY, -3.42f), 70f, gCanta, gEsya),
            ModelEsya("Canta_Duduk", "Model_Duduk", "Düdük", "Düdüğü", "çalışma odası", V(CMX - 0.05f, masaY, CMZ - 0.12f), 160f, 0.05f, new Vector3(0f, 180f, 0f), gCanta, gEsya),
            ModelEsya("Canta_Telefon", "Model_Telefon", "Telefon", "Telefonu", "yatak odası", V(-6.12f, 0.553f, 3.66f), 75f, 0.2f, new Vector3(-60f, 0f, 0f), gCanta, gEsya)
        };
        AfetCantasi canta = CantaIstasyonu(gCanta, gAl, ce, gEsya);
        VurguKur(e.matkap.gameObject, gCanta, gKitap, gGardirop);
        foreach (GameObject dm in e.demirler) VurguKur(dm, gCanta, gKitap, gGardirop);
        foreach (Transform kl in e.koliler) VurguKur(kl.gameObject, gCanta, gKoli).enAlt = EY + 0.9f;
        VurguKur(e.sondurucu.gameObject, null, gYangin).tahliyede = true;

        GorevPanosuYap(V(-1.10f, 1.52f, -0.845f), 180f, gEsya, new[] { gCanta, gKitap, gGardirop, gKoli, gKesif }, new[] { gCok, gYangin, gVana, gSalter, gAl });
        AsistanKur(k.sistem, "Ev", evReplikleri);
        EllerKur(k.sistem);
        e.yangin.sondurmeGorevi = gYangin;

        // Olay örgüsü
        GameObject so = new GameObject("EvSenaryosu");
        so.transform.SetParent(k.sistem, false);
        so.transform.position = new Vector3(0f, EY, 0f);
        EvSenaryosu s = so.AddComponent<EvSenaryosu>();
        s.oyun = oyun;
        s.mobilyalar = new[] { e.kitaplik, e.gardirop };
        s.mobilyaGorevleri = new[] { gKitap, gGardirop };
        s.agirEsyalar = e.koliler.ToArray();
        s.agirEsyaGorevi = gKoli;
        s.yangin = e.yangin;
        AtesHucresi[] h = e.yangin.GetComponentsInChildren<AtesHucresi>(true);
        s.tava = h[0];
        s.priz = h[h.Length - 1];
        s.ocakDugmesi = e.ocak;
        s.gazVanasi = e.vana;
        s.mutfakKapisi = yapi.mutfakKapi;
        s.ocakAlevi = e.ocakAlevi;
        s.tavaBuhari = e.buhar;
        s.koridorDumani = DumanKatmaniKur("KoridorDumani", V(-2.4f, 0f, -0.85f), V(6.4f, 2.7f, 0.6f), gEfekt);
        s.anaSalter = e.salter;
        s.daireKapisi = yapi.daireKapi;
        s.canta = canta;
        s.cantaGorevi = gCanta;
        s.kesifGorevi = gKesif;
        s.cokGorevi = gCok;
        s.yanginGorevi = gYangin;
        s.vanaGorevi = gVana;
        s.salterGorevi = gSalter;
        Bagla(Etkilesim(yapi.asansorDugmesi, "Asansörü çağır", true, false), s.AsansoreBasti);

        // Bölgeler
        GuvenliAlanlariKur(e, gBolge);
        BolgeYap("Cikis_Sahanlik", BolgeTuru.CikisKoridoru, new Vector3(-1.2f, EY + 1.2f, 8f), new Vector3(3f, 4f, 5.2f), gBolge);
        Vector3 top = new Vector3(-22f, 0f, 6.5f);
        ToplanmaAlaniYap(top, 2.2f, Vector3.right, gBolge);
        oyun.toplanmaAlani = BolgeYap("ToplanmaAlani", BolgeTuru.ToplanmaAlani, top + Vector3.up * 1.2f, new Vector3(4.4f, 3f, 4.4f), gBolge);
        foreach (KirilanCam c in yapi.camlar)
        {
            Vector3 m = c.transform.position;
            c.yerdekiler = HasarBolgesiYap(c.name + "_Yer", HasarTuru.CamKirigi, new Vector3(m.x, EY + 0.15f, m.z) + c.icYon * 0.75f, new Vector3(1.9f, 0.4f, 1.3f), 5f, gBolge);
        }

        oyun.soruPaneli = SoruPaneliKur(k.sistem,
            Soru("Sarsıntı başladı, yakında sağlam bir masa yok. Nereye çökersin?",
                "Pencere önüne", "Sağlam koltuğun ya da yatağın yanına", "Kapı eşiğine", 1,
                "Sağlam eşyanın hemen yanında hayat üçgeni oluşur. Cam kırılır, kapı eşiği ise korumaz."),
            Soru("Tavadaki yağ alev aldı. Aşağıdakilerden hangisi yangını büyütür?",
                "Ocağı kapatmak", "Üzerine su dökmek", "Söndürücüyü dibine tutmak", 1,
                "Su kızgın yağın altında bir anda buharlaşır ve alevi etrafa sıçratır. Yağ yangınına asla su dökme."),
            Soru("Söndürücü yetmiyor, alev dolaplara geçti. Ne yaparsın?",
                "Kapıyı kapatıp çıkar, 112'yi ararım", "Pencereyi açıp dumanı boşaltırım", "İkinci bir söndürücü ararım", 0,
                "Kapalı kapı dumanı ve alevi odada tutar. Açık pencere ateşe oksijen taşır."),
            Soru("L demiri mobilyanın neresine vidalamalısın?",
                "İnce arka panele", "Sağlam yan panele", "Cam kapağa", 1,
                "Arka panel incecik bir levhadır, vida kolayca sıyrılır. Yan paneli duvara bağla."));

        DepremIzleri(k, yapi, gEfekt);
        DepremEfektleri de = k.sistem.GetComponent<DepremEfektleri>();
        List<DonerKol> dl = new List<DonerKol>(e.dolaplar);
        dl.RemoveAll(q => q.transform.position.y < EY + 1.2f && q.kayma == Vector3.zero);   // alt kapaklar mandallı
        de.dolaplar = dl.ToArray();
        SarsilanlariKur(gEsya);
        DepremiBagla(k);
        EvIsigi(gIsik, yapi);
    }

    // =================================================================
    //  Işık
    // =================================================================
    static Material GercekGokyuzu(string ad, string doku, float donus, float pozlama)
    {
        string yol = "Assets/Materials/M_Gok_" + ad + ".mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(yol);
        bool yeni = m == null;
        if (yeni) m = new Material(Shader.Find("Skybox/Panoramic"));
        m.SetTexture("_MainTex", AssetDatabase.LoadAssetAtPath<Texture>(doku));
        m.SetFloat("_Mapping", 1f);
        m.SetFloat("_ImageType", 0f);
        m.SetFloat("_Rotation", Mathf.Repeat(donus, 360f));
        m.SetFloat("_Exposure", pozlama);
        if (yeni) AssetDatabase.CreateAsset(m, yol); else EditorUtility.SetDirty(m);
        return m;
    }

    static ReflectionProbe YansimaKur(string ad, Vector3 min, Vector3 max, float guc, Transform g)
    {
        GameObject o = new GameObject(ad);
        o.transform.SetParent(g, false);
        o.transform.position = (min + max) * 0.5f;
        ReflectionProbe p = o.AddComponent<ReflectionProbe>();
        p.mode = ReflectionProbeMode.Baked;
        p.resolution = 128;
        p.size = max - min;
        p.boxProjection = true;
        p.blendDistance = 0.15f;
        p.intensity = guc;
        p.nearClipPlane = 0.1f;
        p.farClipPlane = 80f;
        return p;
    }

    static void GunesPerdesi(Transform g, Vector3 k, Vector3 boyut)
    {
        GameObject o = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Object.DestroyImmediate(o.GetComponent<Collider>());
        o.name = "GunesPerdesi";
        o.transform.SetParent(g, false);
        o.transform.position = k;
        o.transform.localScale = boyut;
        MeshRenderer r = o.GetComponent<MeshRenderer>();
        r.sharedMaterial = BetonY();
        r.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
        GameObjectUtility.SetStaticEditorFlags(o, StaticEditorFlags.BatchingStatic);
    }

    static void GunIsigiKapisi(bool x, float a, float yk, float n, int yon, float en, float boy, float guc, Transform g)
    {
        Light l = new GameObject("GunIsigi").AddComponent<Light>();
        l.transform.SetParent(g, false);
        l.transform.position = Pn(x, a, EY + yk, n);
        l.transform.rotation = Quaternion.LookRotation(Pn(x, 0f, 0f, yon));
        l.type = LightType.Rectangle;
        l.areaSize = new Vector2(en, boy);
        l.color = new Color(0.90f, 0.95f, 1f);
        l.intensity = guc;
        l.range = 12f;
        l.lightmapBakeType = LightmapBakeType.Baked;
    }

    static void EvIsigi(Transform g, EvYapisi yapi)
    {
        // Tavan parçalarının ek yerinden ince güneş çizgisi sızmasın: görünmez, yalnızca gölge düşüren kapak.
        GameObject kapak = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Object.DestroyImmediate(kapak.GetComponent<Collider>());
        kapak.name = "TavanGolgesi";
        kapak.transform.SetParent(g, false);
        kapak.transform.position = V(0f, 2.80f, 0f);
        kapak.transform.localScale = new Vector3(13.1f, 0.12f, 10.1f);
        kapak.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.ShadowsOnly;
        // Güneş güney-güneybatıdan, 48 derece yükseklikte; gökyüzündeki güneşle aynı yerde.
        const float yon = 24f;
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

        // Duvar-döşeme birleşiminden güneş sızmasın (yalnızca gölge düşürür, görünmez).
        foreach (float sy in new[] { EY - 0.15f, EY + 2.84f })
        {
            GunesPerdesi(g, new Vector3(0f, sy, -5.13f), new Vector3(13.5f, 0.34f, 0.20f));
            GunesPerdesi(g, new Vector3(-6.63f, sy, 0f), new Vector3(0.20f, 0.34f, 10.4f));
        }
        foreach (float kx in new[] { -6.63f, 6.63f }) GunesPerdesi(g, new Vector3(kx, EY + 1.35f, -5.13f), new Vector3(0.22f, 3f, 0.22f));

        // Pencerelerden giren gök ışığı (yalnızca pişirilir): gündüz odaları lamba değil pencere aydınlatır.
        GunIsigiKapisi(true, -4.6f, 1.62f, -4.93f, 1, 1.8f, 1.3f, 9f, g);
        GunIsigiKapisi(true, -2.1f, 1.25f, -4.93f, 1, 1.1f, 2.1f, 8f, g);
        GunIsigiKapisi(true, 0.3f, 1.75f, -4.93f, 1, 1.2f, 1.05f, 11f, g);
        GunIsigiKapisi(true, 4.8f, 1.62f, -4.93f, 1, 1.6f, 1.3f, 8f, g);
        GunIsigiKapisi(true, -5.6f, 1.62f, 4.93f, -1, 1.0f, 1.3f, 15f, g);
        GunIsigiKapisi(true, 5.0f, 1.62f, 4.93f, -1, 1.6f, 1.3f, 9f, g);
        GunIsigiKapisi(false, -0.15f, 1.62f, 6.43f, -1, 0.6f, 1.3f, 8f, g);

        YansimaKur("Yansima_Salon", V(-6.5f, 0f, -5f), V(-1.07f, 2.7f, 0.6f), 1f, g);
        YansimaKur("Yansima_Mutfak", V(-0.93f, 0f, -5f), V(2.93f, 2.7f, -1f), 1f, g);
        YansimaKur("Yansima_Calisma", V(3.07f, 0f, -5f), V(6.5f, 2.7f, -1f), 1f, g);
        YansimaKur("Yansima_Koridor", V(-2.43f, 0f, -0.86f), V(6.5f, 2.7f, 0.6f), 1f, g);
        YansimaKur("Yansima_Antre", V(-2.43f, 0f, 0.6f), V(0.3f, 2.7f, 5.24f), 1f, g).resolution = 512;   // ayna var
        YansimaKur("Yansima_Banyo", V(0.44f, 0f, 0.74f), V(2.9f, 2.7f, 3.23f), 1f, g).resolution = 512;
        YansimaKur("Yansima_Yatak", V(-6.5f, 0f, 0.74f), V(-2.57f, 2.7f, 5f), 1f, g);
        YansimaKur("Yansima_Oturma", V(3.04f, 0f, 0.74f), V(6.5f, 2.7f, 5f), 1f, g);
        YansimaKur("Yansima_Merdiven", new Vector3(-2.7f, 0f, 5.26f), new Vector3(0.3f, 11.8f, 10.8f), 1f, g).importance = 0;

        // Işık sondaları: odaların içinde sık, dışarıda seyrek
        Physics.SyncTransforms();
        List<Vector3> n = new List<Vector3>();
        System.Action<Vector3, Vector3, float, float[]> doldur = (a, b, ara, ys) =>
        {
            int nx = Mathf.Max(1, Mathf.RoundToInt((b.x - a.x) / ara)), nz = Mathf.Max(1, Mathf.RoundToInt((b.z - a.z) / ara));
            for (int i = 0; i <= nx; i++)
                for (int j = 0; j <= nz; j++)
                    foreach (float yy in ys)
                    {
                        Vector3 p = new Vector3(Mathf.Lerp(a.x, b.x, i / (float)nx), a.y + yy, Mathf.Lerp(a.z, b.z, j / (float)nz));
                        if (!Physics.CheckSphere(p, 0.06f, ~0, QueryTriggerInteraction.Ignore)) n.Add(p);
                    }
        };
        float[] ic = { 0.12f, 0.95f, 1.75f, 2.5f };
        doldur(V(-6.35f, 0f, -4.85f), V(-1.22f, 0f, -1.1f), 0.85f, ic);
        doldur(V(-6.35f, 0f, -0.75f), V(-2.75f, 0f, 0.45f), 0.8f, ic);
        doldur(V(-0.78f, 0f, -4.3f), V(2.78f, 0f, -1.15f), 0.75f, ic);
        doldur(V(3.22f, 0f, -4.85f), V(6.35f, 0f, -1.15f), 0.85f, ic);
        doldur(V(-2.3f, 0f, -0.7f), V(6.35f, 0f, 0.45f), 0.7f, ic);
        doldur(V(-2.3f, 0f, 0.8f), V(0.15f, 0f, 4.85f), 0.8f, ic);
        doldur(V(0.6f, 0f, 0.9f), V(2.75f, 0f, 3.1f), 0.8f, ic);
        doldur(V(-6.35f, 0f, 0.9f), V(-2.75f, 0f, 4.85f), 0.85f, ic);
        doldur(V(3.2f, 0f, 0.9f), V(6.35f, 0f, 4.85f), 0.85f, ic);
        for (int f = 0; f < 4; f++)
        {
            doldur(new Vector3(-2.5f, f * EvKatH, 5.45f), new Vector3(0.1f, 0f, 7.0f), 0.9f, new[] { 0.15f, 1.3f, 2.6f });
            if (f < 3) doldur(new Vector3(-2.5f, f * EvKatH + 1.5f, 8.2f), new Vector3(0.1f, 0f, 10.6f), 0.9f, new[] { 0.4f, 1.5f });
        }
        doldur(new Vector3(-31f, 0f, -8f), new Vector3(-3.6f, 0f, 13f), 5f, new[] { 0.3f, 2.5f });
        doldur(new Vector3(-40f, 0f, -22f), new Vector3(40f, 0f, -7f), 8f, new[] { 0.3f, 4f, 14f });
        doldur(new Vector3(-40f, 0f, 14f), new Vector3(40f, 0f, 40f), 12f, new[] { 0.3f, 14f });
        doldur(new Vector3(8f, 0f, -6f), new Vector3(8.5f, 0f, 12f), 5f, new[] { 0.3f, 4f, 14f });
        GameObject sg = new GameObject("IsikSondalari");
        sg.transform.SetParent(g, false);
        sg.AddComponent<LightProbeGroup>().probePositions = n.ToArray();

        // Dış cephenin büyük ağları ışığı dışarıdaki bir noktadan almalı (merkezleri binanın içinde kalıyor).
        Transform dn = Bos("DisSondaNoktasi", g, new Vector3(-12f, 4f, -7.5f), Quaternion.identity);
        foreach (Renderer r in yapi.dis.GetComponentsInChildren<Renderer>())
        {
            if (r.bounds.size.magnitude > 8f) r.probeAnchor = dn;
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;   // oda sondasını değil gökyüzünü yansıtsın
        }

        SondaHacmi(g, "SondaHacmi_Daire", V(0f, 1.35f, 0f), new Vector3(13.6f, 3.0f, 10.6f), 0, 1);
        SondaHacmi(g, "SondaHacmi_Merdiven", new Vector3(-1.2f, 7f, 8f), new Vector3(3.6f, 14.4f, 6.2f), 0, 1);
        SondaHacmi(g, "SondaHacmi_Dis", new Vector3(-4f, 9f, 2f), new Vector3(130f, 20f, 84f), 2, 3);

        GameObject vo = new GameObject("PostProcess_Hacmi");
        vo.transform.SetParent(g, false);
        Volume v = vo.AddComponent<Volume>();
        v.isGlobal = true;
        v.priority = 1f;
        v.sharedProfile = GercekciProfil();
        // Göz uyumu: içeride pozlama yükselir, dışarı çıkınca düşer (yerel hacimler yumuşak geçer).
        PozlamaHacmi("Pozlama_Daire", V(-6.6f, -0.1f, -5.1f), V(6.6f, 2.8f, 5.2f), 0.55f, 0.9f, g);
        // Ana şalter inince lambaların pişirilmiş payı da gitsin: daire belirgin biçimde kararır.
        Volume sl = PozlamaHacmi("Pozlama_Elektriksiz", V(-6.6f, -0.1f, -5.1f), V(6.6f, 2.8f, 5.2f), 0.20f, 0.9f, g);
        sl.priority = 3f;
        sl.weight = 0f;
        EvSenaryosu es = Object.FindAnyObjectByType<EvSenaryosu>();
        if (es != null) es.daireIsigi = new[] { sl }; else Debug.LogError("ARTCI: EvSenaryosu ışıktan önce kurulmalı.");
        PozlamaHacmi("Pozlama_Merdiven", new Vector3(-2.9f, -0.2f, 5.3f), new Vector3(0.4f, 11.9f, 10.9f), 0.35f, 1.6f, g);
        IsikHaritasiAyari();
    }

    /// Işık sondası ızgarası. Seviye 0: 45 cm, 1: 1.35 m, 2: 4 m, 3: 12 m aralık.
    static void SondaHacmi(Transform g, string ad, Vector3 merkez, Vector3 boyut, int ince, int kaba)
    {
        GameObject o = new GameObject(ad);
        o.transform.SetParent(g, false);
        o.transform.position = merkez;
        ProbeVolume v = o.AddComponent<ProbeVolume>();
        v.mode = ProbeVolume.Mode.Local;
        v.size = boyut;
        v.overridesSubdivLevels = true;
        v.lowestSubdivLevelOverride = ince;
        v.highestSubdivLevelOverride = kaba;
        v.fillEmptySpaces = ince > 0;
    }

    /// Sahnenin sonda seti: ışık haritasıyla birlikte pişer.
    static void SondaSetiHazirla()
    {
        UnityEngine.SceneManagement.Scene s = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        string yol = "Assets/Scenes/Veri/" + s.name + "_SondaSeti.asset", guid = AssetDatabase.AssetPathToGUID(s.path);
        if (Object.FindAnyObjectByType<ProbeVolume>() == null || string.IsNullOrEmpty(guid)) return;
        ProbeVolumeBakingSet set = AssetDatabase.LoadAssetAtPath<ProbeVolumeBakingSet>(yol);
        const System.Reflection.BindingFlags B = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;
        if (set == null)
        {
            set = ScriptableObject.CreateInstance<ProbeVolumeBakingSet>();
            typeof(ProbeVolumeBakingSet).GetMethod("SetDefaults", B).Invoke(set, null);
            AssetDatabase.CreateAsset(set, yol);
        }
        set.minDistanceBetweenProbes = 0.45f;
        set.simplificationLevels = 3;
        set.TryAddScene(guid);
        EditorUtility.SetDirty(set);
        ProbeReferenceVolume.instance.SetActiveBakingSet(set);
    }

    static Volume PozlamaHacmi(string ad, Vector3 min, Vector3 max, float pozlama, float gecis, Transform g)
    {
        string yol = "Assets/Settings/" + ad + "_" + pozlama.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture).Replace('.', '_') + ".asset";
        VolumeProfile p = AssetDatabase.LoadAssetAtPath<VolumeProfile>(yol);
        if (p == null)
        {
            p = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(p, yol);
            ColorAdjustments c = p.Add<ColorAdjustments>(false);
            c.postExposure.Override(pozlama);
            AssetDatabase.AddObjectToAsset(c, p);
            EditorUtility.SetDirty(p);
        }
        GameObject o = new GameObject(ad);
        o.transform.SetParent(g, false);
        o.transform.position = (min + max) * 0.5f;
        o.layer = LayerMask.NameToLayer("Default");
        BoxCollider b = o.AddComponent<BoxCollider>();
        b.size = max - min;
        b.isTrigger = true;
        Volume v = o.AddComponent<Volume>();
        v.isGlobal = false;
        v.blendDistance = gecis;
        v.priority = 2f;
        v.sharedProfile = p;
        return v;
    }

    static VolumeProfile GercekciProfil()
    {
        const string yol = "Assets/Settings/PostProcess_Gercekci.asset";
        VolumeProfile p = AssetDatabase.LoadAssetAtPath<VolumeProfile>(yol);
        if (p == null) { p = ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(p, yol); }
        Tonemapping tm; if (!p.TryGet(out tm)) tm = p.Add<Tonemapping>(true);
        tm.mode.Override(TonemappingMode.ACES);
        Bloom b; if (!p.TryGet(out b)) b = p.Add<Bloom>(true);
        b.threshold.Override(1.25f); b.intensity.Override(0.28f); b.scatter.Override(0.68f); b.maxIterations.Override(4); b.downscale.Override(BloomDownscaleMode.Quarter); b.highQualityFiltering.Override(false); b.clamp.Override(40f);
        ColorAdjustments c; if (!p.TryGet(out c)) c = p.Add<ColorAdjustments>(true);
        c.postExposure.Override(0.0f); c.contrast.Override(4f); c.saturation.Override(-8f);
        WhiteBalance w; if (!p.TryGet(out w)) w = p.Add<WhiteBalance>(true);
        w.temperature.Override(1f); w.tint.Override(0f);
        ProbeVolumesOptions po; if (!p.TryGet(out po)) po = p.Add<ProbeVolumesOptions>(true);
        po.normalBias.Override(0.12f); po.viewBias.Override(0.05f); po.samplingNoise.Override(0f);
        Vignette vg; if (!p.TryGet(out vg)) vg = p.Add<Vignette>(true);
        vg.intensity.Override(0.12f); vg.smoothness.Override(0.5f);
        EditorUtility.SetDirty(p);
        foreach (VolumeComponent vc in p.components)
        {
            vc.active = true;
            if (!AssetDatabase.Contains(vc)) AssetDatabase.AddObjectToAsset(vc, p);
            EditorUtility.SetDirty(vc);
        }
        return p;
    }

    static void IsikHaritasiAyari()
    {
        const string yol = "Assets/Settings/IsikHaritasi.lighting";
        LightingSettings a = AssetDatabase.LoadAssetAtPath<LightingSettings>(yol);
        bool yeni = a == null;
        if (yeni) a = new LightingSettings();
        a.bakedGI = true;
        a.realtimeGI = false;
        a.autoGenerate = false;
        a.mixedBakeMode = MixedLightingMode.Shadowmask;
        a.lightmapper = LightingSettings.Lightmapper.ProgressiveGPU;
        a.lightmapResolution = 22f;
        a.lightmapPadding = 4;
        a.lightmapMaxSize = 2048;
        a.directionalityMode = LightmapsMode.NonDirectional;
        a.directSampleCount = 32;
        a.indirectSampleCount = 384;
        a.environmentSampleCount = 256;
        a.maxBounces = 5;
        a.ao = false;
        a.albedoBoost = 1f;
        a.indirectScale = 1f;
        a.filteringMode = LightingSettings.FilterMode.Auto;
        if (yeni) AssetDatabase.CreateAsset(a, yol); else EditorUtility.SetDirty(a);
        Lightmapping.lightingSettings = a;
        QualitySettings.shadowmaskMode = ShadowmaskMode.DistanceShadowmask;   // yakında keskin gerçek gölge, uzakta pişmiş
        UrpAyarlariniOptimizeEt();
    }

    /// Açık sahnenin ışık haritasını arka planda pişirir.
    public static bool IsikPisir()
    {
        IsikHaritasiAyari();
        SondaSetiHazirla();
        return Lightmapping.BakeAsync();
    }
}
