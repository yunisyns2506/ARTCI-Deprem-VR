// =====================================================================
//  ARTÇI — Sahne kurucunun ortak yardımcıları
//  (materyaller, ilkel şekiller, yazılar, paneller, butonlar, ateş,
//   aletler, oyuncu, oyun sistemleri ve VR bağlantıları)
// =====================================================================

using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

public static partial class ArtciSahneKurucu
{
    const string OyuncuGrubu = "--- OYUNCU ---";
    const string VrOyuncuAdi = "XR Origin (VR Oyuncusu)";
    const string MasaustuOyuncuAdi = "MasaustuTestOyuncusu";

    static readonly Dictionary<string, Material> mat = new Dictionary<string, Material>();
    static readonly List<Rigidbody> sarsilacaklar = new List<Rigidbody>();
    static readonly List<Rigidbody> dusecekler = new List<Rigidbody>();
    static readonly List<Light> isiklar = new List<Light>();
    static readonly List<TehlikeNesnesi> secilebilirler = new List<TehlikeNesnesi>();
    static readonly List<EtkilesimNesnesi> etkilesimler = new List<EtkilesimNesnesi>();
    static readonly List<ElAleti> aletler = new List<ElAleti>();
    static readonly List<GameObject> zeminler = new List<GameObject>();
    static bool vrVar;
    static int vrBaglanacakSayisi;

    static readonly Color RenkKoyu = new Color(0.26f, 0.31f, 0.39f);
    static readonly Color RenkMavi = new Color(0.16f, 0.38f, 0.72f);
    static readonly Color RenkTuruncu = new Color(0.68f, 0.38f, 0.14f);
    static readonly Color RenkYesil = new Color(0.17f, 0.50f, 0.28f);
    static readonly Color RenkKirmizi = new Color(0.75f, 0.2f, 0.18f);
    static readonly Color RenkGri = new Color(0.35f, 0.37f, 0.4f);

    /// Oyun sistemlerinin kurulumdan sonra birbirine bağlanması için tutulur.
    class Kurulum
    {
        public OyunYoneticisi oyun;
        public OyuncuDurumu oyuncu;
        public DepremYoneticisi deprem;
        public SonucPaneli sonuc;
        public OyuncuSecici secici;
        public HudGosterge hud;
        public Transform sistem;
    }

    // =================================================================
    //  Başlangıç: klasörler ve materyaller
    // =================================================================
    static void SahneBaslat()
    {
        mat.Clear(); sarsilacaklar.Clear(); dusecekler.Clear(); isiklar.Clear();
        secilebilirler.Clear(); etkilesimler.Clear(); aletler.Clear(); zeminler.Clear();
        fizikselTutulabilirler.Clear();
        vrVar = false;
        vrBaglanacakSayisi = 0;
        ModelSayaclariniSifirla();
        KlasorleriOlustur();
        MateryalleriOlustur();
        UrpAyarlariniOptimizeEt();
    }

    static void KlasorleriOlustur()
    {
        string[] klasorler = { "Scenes", "Scripts", "Materials", "Prefabs", "Models" };
        for (int i = 0; i < klasorler.Length; i++)
            if (!AssetDatabase.IsValidFolder("Assets/" + klasorler[i]))
                AssetDatabase.CreateFolder("Assets", klasorler[i]);
    }

    static void MateryalleriOlustur()
    {
        Mat("Zemin_Parke", 0.74f, 0.60f, 0.42f, 0.35f);
        Mat("Zemin_Karo", 0.78f, 0.79f, 0.80f, 0.45f);
        Mat("Zemin_Fayans", 0.86f, 0.84f, 0.80f, 0.55f);
        Mat("Hali", 0.55f, 0.22f, 0.2f, 0.0f);
        Mat("Perde_Krem", 0.90f, 0.87f, 0.82f, 0.0f);
        Mat("Perde_Bordo", 0.48f, 0.16f, 0.19f, 0.0f);
        Mat("Duvar", 0.94f, 0.91f, 0.84f, 0.05f);
        Mat("Duvar_Alt", 0.62f, 0.72f, 0.74f, 0.05f);
        Mat("Duvar_Ev", 0.88f, 0.86f, 0.78f, 0.05f);
        Mat("Duvar_Mutfak", 0.80f, 0.88f, 0.86f, 0.15f);
        Mat("Dis_Cephe", 0.82f, 0.72f, 0.58f, 0.05f);
        Mat("Dis_Cephe_Okul", 0.88f, 0.82f, 0.68f, 0.05f);
        Mat("Dis_Cephe_Krem", 0.86f, 0.80f, 0.70f, 0.05f);
        Mat("Dis_Cephe_Gri", 0.66f, 0.68f, 0.70f, 0.05f);
        Mat("Mermer", 0.88f, 0.87f, 0.84f, 0.55f);
        Mat("Kiremit", 0.52f, 0.22f, 0.14f, 0.10f);
        Mat("Pencere_Koyu", 0.09f, 0.13f, 0.18f, 0.85f);
        Material pencereIsikli = Mat("Pencere_Isikli", 1f, 0.86f, 0.58f, 0.4f);
        Parlat(pencereIsikli, new Color(1f, 0.82f, 0.48f) * 1.4f);
        Mat("Beton", 0.55f, 0.55f, 0.54f, 0.05f);
        Mat("Enkaz_Beton", 0.42f, 0.41f, 0.40f, 0.02f);
        Mat("Demir_Pas", 0.45f, 0.25f, 0.15f, 0.3f);
        Mat("Asfalt", 0.25f, 0.25f, 0.27f, 0.1f);
        Mat("Tavan", 0.97f, 0.97f, 0.96f, 0.0f);
        Mat("Ahsap_Acik", 0.80f, 0.63f, 0.40f, 0.25f);
        Mat("Ahsap_Koyu", 0.42f, 0.27f, 0.15f, 0.30f);
        Mat("Metal_Gri", 0.56f, 0.59f, 0.63f, 0.60f);
        Mat("Metal_Koyu", 0.22f, 0.24f, 0.27f, 0.55f);
        Mat("Krom", 0.80f, 0.82f, 0.85f, 0.85f);
        Mat("Tahta_Yesil", 0.10f, 0.29f, 0.22f, 0.15f);
        Mat("Beyaz", 0.96f, 0.96f, 0.96f, 0.30f);
        Mat("Siyah", 0.08f, 0.08f, 0.09f, 0.30f);
        Mat("Kirmizi", 0.80f, 0.16f, 0.14f, 0.40f);
        Mat("Mavi", 0.16f, 0.38f, 0.72f, 0.40f);
        Mat("Sari", 0.93f, 0.74f, 0.18f, 0.40f);
        Mat("Yesil", 0.20f, 0.60f, 0.32f, 0.40f);
        Mat("Turuncu", 0.90f, 0.45f, 0.14f, 0.40f);
        Mat("Lacivert_Kumas", 0.13f, 0.17f, 0.33f, 0.05f);
        Mat("Yatak_Kumas", 0.55f, 0.65f, 0.80f, 0.0f);
        Mat("Koltuk_Kumas", 0.35f, 0.42f, 0.38f, 0.0f);
        Mat("Mantar_Pano", 0.72f, 0.55f, 0.36f, 0.05f);
        Mat("Cim", 0.33f, 0.56f, 0.26f, 0.0f);
        Mat("Yol_Tasi", 0.70f, 0.68f, 0.63f, 0.10f);
        Mat("Agac_Govde", 0.38f, 0.26f, 0.16f, 0.05f);
        Mat("Agac_Yaprak", 0.20f, 0.46f, 0.20f, 0.05f);
        Mat("Toplanma_Mavi", 0.12f, 0.45f, 0.85f, 0.20f);
        Mat("Ten", 0.87f, 0.68f, 0.55f, 0.1f);
        Mat("Mor_Hirka", 0.45f, 0.25f, 0.5f, 0.0f);
        Mat("Panel", 0.07f, 0.10f, 0.16f, 0.2f);
        Mat("Buton_Koyu", RenkKoyu.r, RenkKoyu.g, RenkKoyu.b, 0.3f);
        Mat("Buton_Mavi", RenkMavi.r, RenkMavi.g, RenkMavi.b, 0.3f);
        Mat("Buton_Turuncu", RenkTuruncu.r, RenkTuruncu.g, RenkTuruncu.b, 0.3f);
        Mat("Buton_Yesil", RenkYesil.r, RenkYesil.g, RenkYesil.b, 0.3f);
        Mat("Buton_Kirmizi", RenkKirmizi.r, RenkKirmizi.g, RenkKirmizi.b, 0.3f);
        Mat("Buton_Gri", RenkGri.r, RenkGri.g, RenkGri.b, 0.3f);
        Material cam = Mat("Cam", 0.62f, 0.82f, 0.93f, 0.90f);
        SeffafYap(cam, 0.35f);
        Material duman = Mat("Duman", 0.25f, 0.25f, 0.27f, 0.0f);
        SeffafYap(duman, 0.55f);
        Material camKirigi = Mat("Cam_Kirigi", 0.8f, 0.92f, 1f, 0.95f);
        SeffafYap(camKirigi, 0.7f);
        Material isikli = Mat("Isikli_Yesil", 0.3f, 1f, 0.45f, 0.2f);
        Parlat(isikli, new Color(0.2f, 1f, 0.35f) * 1.5f);
        Material turkuaz = Mat("Isikli_Turkuaz", 0.15f, 0.85f, 1f, 0.2f);
        Parlat(turkuaz, new Color(0.15f, 0.85f, 1f) * 1.6f);
        Material guvenliHacim = Mat("Guvenli_Hacim", 0.2f, 0.82f, 0.95f, 0.0f);
        SeffafYap(guvenliHacim, 0.22f);
        Material hudArka = Mat("Hud_Arka", 0.06f, 0.08f, 0.11f, 0.0f);
        SeffafYap(hudArka, 0.68f);
        Material ocakKirmizi = Mat("Ocak_Kor", 1f, 0.35f, 0.1f, 0.2f);
        Parlat(ocakKirmizi, new Color(1f, 0.3f, 0.05f) * 2f);
        Material ay = Mat("Ay_Isigi", 0.7f, 0.75f, 0.9f, 0.1f);
        Parlat(ay, new Color(0.5f, 0.55f, 0.75f));
    }

    /// Materyali Assets/Materials içinde oluşturur (varsa onu kullanır).
    static Material Mat(string ad, float r, float g, float b, float parlaklik)
    {
        string yol = "Assets/Materials/M_" + ad + ".mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(yol);
        if (m == null)
        {
            Shader sh = null;
            if (GraphicsSettings.currentRenderPipeline != null)
                sh = Shader.Find("Universal Render Pipeline/Lit");
            if (sh == null) sh = Shader.Find("Standard");
            m = new Material(sh);
            m.color = new Color(r, g, b, 1f);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", parlaklik);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", parlaklik);
            AssetDatabase.CreateAsset(m, yol);
        }
        mat[ad] = m;
        return m;
    }

    static void SeffafYap(Material m, float alfa)
    {
        Color c = m.color;
        c.a = alfa;
        m.color = c;
        if (m.HasProperty("_Surface"))
        {
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        }
        else if (m.HasProperty("_Mode"))
        {
            m.SetFloat("_Mode", 3f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.DisableKeyword("_ALPHATEST_ON");
            m.DisableKeyword("_ALPHABLEND_ON");
            m.EnableKeyword("_ALPHAPREMULTIPLY_ON");
        }
        if (m.HasProperty("_SrcBlend")) m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        if (m.HasProperty("_DstBlend")) m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        if (m.HasProperty("_ZWrite")) m.SetFloat("_ZWrite", 0f);
        m.renderQueue = (int)RenderQueue.Transparent;
        EditorUtility.SetDirty(m);
    }

    static void Parlat(Material m, Color isik)
    {
        m.EnableKeyword("_EMISSION");
        if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", isik);
        // URP, bu bayrak yoksa _EMISSION anahtarını siler (malzeme parlamaz).
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeDirectEmission;
        EditorUtility.SetDirty(m);
    }

    // ---------------- Parçacık (ateş, duman, toz) materyalleri ----------------
    static Texture2D yumusakDoku;

    /// Ortası dolu, kenarları yumuşak beyaz daire dokusu (parçacıklar için).
    static Texture2D YumusakDoku()
    {
        if (yumusakDoku != null) return yumusakDoku;
        const string yol = "Assets/Materials/T_YumusakDaire.png";
        yumusakDoku = AssetDatabase.LoadAssetAtPath<Texture2D>(yol);
        if (yumusakDoku != null) return yumusakDoku;

        const int boyut = 64;
        Texture2D t = new Texture2D(boyut, boyut, TextureFormat.RGBA32, false);
        for (int y = 0; y < boyut; y++)
        {
            for (int x = 0; x < boyut; x++)
            {
                float dx = (x + 0.5f) / boyut * 2f - 1f;
                float dy = (y + 0.5f) / boyut * 2f - 1f;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Clamp01(1f - d);
                a = a * a * (3f - 2f * a);
                t.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        }
        t.Apply();
        File.WriteAllBytes(yol, t.EncodeToPNG());
        Object.DestroyImmediate(t);
        AssetDatabase.ImportAsset(yol);
        TextureImporter ti = AssetImporter.GetAtPath(yol) as TextureImporter;
        if (ti != null)
        {
            ti.alphaIsTransparency = true;
            ti.mipmapEnabled = false;
            ti.SaveAndReimport();
        }
        yumusakDoku = AssetDatabase.LoadAssetAtPath<Texture2D>(yol);
        return yumusakDoku;
    }

    static Material ParcacikMat(string ad, bool toplamali)
    {
        string yol = "Assets/Materials/M_Parcacik_" + ad + ".mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(yol);
        if (m != null) return m;

        Shader sh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        bool urp = sh != null;
        if (sh == null) sh = Shader.Find(toplamali ? "Legacy Shaders/Particles/Additive" : "Legacy Shaders/Particles/Alpha Blended");
        if (sh == null) sh = Shader.Find("Sprites/Default");
        m = new Material(sh);
        Texture2D doku = YumusakDoku();
        if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", doku);
        if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", doku);
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", Color.white);
        if (urp)
        {
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", toplamali ? 2f : 0f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", toplamali ? (float)BlendMode.One : (float)BlendMode.OneMinusSrcAlpha);
            if (m.HasProperty("_SrcBlendAlpha")) m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            if (m.HasProperty("_DstBlendAlpha")) m.SetFloat("_DstBlendAlpha", toplamali ? (float)BlendMode.One : (float)BlendMode.OneMinusSrcAlpha);
            if (m.HasProperty("_ZWrite")) m.SetFloat("_ZWrite", 0f);
            m.renderQueue = (int)RenderQueue.Transparent;
        }
        AssetDatabase.CreateAsset(m, yol);
        return m;
    }

    /// Basit parçacık sistemi oluşturur (yukarı doğru, koni şeklinde).
    static ParticleSystem Parcacik(string ad, Transform ebeveyn, Vector3 yerelKonum, Material m,
        Color bas, Color son, float omur, float hiz, float boy, float oran, float koniAcisi, float yaricap, bool dunyaUzayi)
    {
        GameObject g = new GameObject(ad);
        g.transform.SetParent(ebeveyn, false);
        g.transform.localPosition = yerelKonum;
        g.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);   // koni yukarı baksın
        ParticleSystem ps = g.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var ana = ps.main;
        ana.loop = true;
        ana.playOnAwake = false;
        ana.startLifetime = omur;
        ana.startSpeed = hiz;
        ana.startSize = boy;
        ana.startColor = bas;
        ana.maxParticles = 400;
        ana.simulationSpace = dunyaUzayi ? ParticleSystemSimulationSpace.World : ParticleSystemSimulationSpace.Local;

        var yayim = ps.emission;
        yayim.rateOverTime = oran;

        var sekil = ps.shape;
        sekil.shapeType = ParticleSystemShapeType.Cone;
        sekil.angle = koniAcisi;
        sekil.radius = yaricap;

        var renk = ps.colorOverLifetime;
        renk.enabled = true;
        Gradient gr = new Gradient();
        gr.SetKeys(
            new GradientColorKey[] { new GradientColorKey(bas, 0f), new GradientColorKey(son, 1f) },
            new GradientAlphaKey[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(bas.a, 0.15f), new GradientAlphaKey(0f, 1f) });
        renk.color = new ParticleSystem.MinMaxGradient(gr);

        ParticleSystemRenderer pr = g.GetComponent<ParticleSystemRenderer>();
        pr.sharedMaterial = m;
        pr.renderMode = ParticleSystemRenderMode.Billboard;
        return ps;
    }

    // =================================================================
    //  İlkel şekiller ve yazılar
    // =================================================================
    static Transform Grup(string ad)
    {
        return new GameObject(ad).transform;
    }

    static Transform Nokta(string ad, Vector3 konum, float yAci, Transform ebeveyn)
    {
        GameObject g = new GameObject(ad);
        g.transform.position = konum;
        g.transform.rotation = Quaternion.Euler(0f, yAci, 0f);
        if (ebeveyn != null) g.transform.SetParent(ebeveyn, true);
        return g.transform;
    }

    static GameObject Kutu(string ad, Vector3 merkez, Vector3 boyut, string materyal, Transform ebeveyn)
    {
        GameObject g = GameObject.CreatePrimitive(PrimitiveType.Cube);
        g.name = ad;
        g.transform.position = merkez;
        g.transform.localScale = boyut;
        g.GetComponent<Renderer>().sharedMaterial = mat[materyal];
        DokuUygula(g.GetComponent<Renderer>(), materyal, boyut);
        if (ebeveyn != null) g.transform.SetParent(ebeveyn, true);
        return g;
    }

    /// Belirli bir açıyla döndürülmüş kutu (rampa, devrik kiriş, eğik levha).
    static GameObject EgikKutu(string ad, Vector3 merkez, Vector3 boyut, Vector3 aci, string materyal, Transform ebeveyn)
    {
        GameObject g = Kutu(ad, merkez, boyut, materyal, ebeveyn);
        g.transform.rotation = Quaternion.Euler(aci);
        return g;
    }

    static GameObject Silindir(string ad, Vector3 merkez, float cap, float yukseklik, string materyal, Transform ebeveyn)
    {
        GameObject g = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        g.name = ad;
        g.transform.position = merkez;
        g.transform.localScale = new Vector3(cap, yukseklik * 0.5f, cap);
        g.GetComponent<Renderer>().sharedMaterial = mat[materyal];
        // Unity silindirinin çarpışması kapsüldür; kutu daha doğru durur.
        if (ebeveyn != null) g.transform.SetParent(ebeveyn, true);
        return g;
    }

    static GameObject Kure(string ad, Vector3 merkez, float cap, string materyal, Transform ebeveyn)
    {
        GameObject g = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        g.name = ad;
        g.transform.position = merkez;
        g.transform.localScale = new Vector3(cap, cap, cap);
        g.GetComponent<Renderer>().sharedMaterial = mat[materyal];
        if (ebeveyn != null) g.transform.SetParent(ebeveyn, true);
        return g;
    }

    /// Kök nesnenin içine, köke göre yerel konumda küp parça ekler.
    static GameObject Parca(GameObject kok, string ad, Vector3 yerelMerkez, Vector3 boyut, string materyal)
    {
        GameObject g = GameObject.CreatePrimitive(PrimitiveType.Cube);
        g.name = ad;
        g.transform.SetParent(kok.transform, false);
        g.transform.localPosition = yerelMerkez;
        g.transform.localScale = boyut;
        g.GetComponent<Renderer>().sharedMaterial = mat[materyal];
        DokuUygula(g.GetComponent<Renderer>(), materyal, boyut);
        return g;
    }

    static GameObject ParcaSilindir(GameObject kok, string ad, Vector3 yerelMerkez, float cap, float yukseklik, Vector3 aci, string materyal)
    {
        GameObject g = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        g.name = ad;
        g.transform.SetParent(kok.transform, false);
        g.transform.localPosition = yerelMerkez;
        g.transform.localRotation = Quaternion.Euler(aci);
        g.transform.localScale = new Vector3(cap, yukseklik * 0.5f, cap);
        g.GetComponent<Renderer>().sharedMaterial = mat[materyal];
        return g;
    }

    static GameObject Susle(GameObject g)
    {
        ColliderKaldir(g);
        return g;
    }

    static void ColliderKaldir(GameObject g)
    {
        Collider c = g.GetComponent<Collider>();
        if (c != null) Object.DestroyImmediate(c);
    }

    /// Nesneye Rigidbody ekler. serbest = false ise deprem başlayana kadar asılı kalır.
    static Rigidbody Fizik(GameObject g, float kutle, bool serbest)
    {
        Rigidbody rb = g.AddComponent<Rigidbody>();
        rb.mass = kutle;
        rb.isKinematic = !serbest;
        if (serbest) sarsilacaklar.Add(rb); else dusecekler.Add(rb);
        return rb;
    }

    /// Level 1: hazırlıkta seçilebilen nesne. gercek = true ise tehlike, false ise tuzak.
    static void Tehlike(GameObject g, bool gercek, string aciklama)
    {
        TehlikeNesnesi t = g.AddComponent<TehlikeNesnesi>();
        t.gercekTehlike = gercek;
        t.aciklama = aciklama;
        secilebilirler.Add(t);
    }

    static readonly Dictionary<string, TMPro.TMP_FontAsset> yaziTipleri = new Dictionary<string, TMPro.TMP_FontAsset>();

    /// Barlow (açık lisans, Türkçe harfler tam): her boyutta keskin görünen SDF yazı tipi.
    static TMPro.TMP_FontAsset YaziTipi(bool kalin = false)
    {
        string ad = kalin ? "Barlow-SemiBold" : "Barlow-Medium";
        TMPro.TMP_FontAsset f;
        if (yaziTipleri.TryGetValue(ad, out f) && f != null) return f;
        string yol = "Assets/Fonts/" + ad + " SDF.asset";
        f = AssetDatabase.LoadAssetAtPath<TMPro.TMP_FontAsset>(yol);
        if (f == null)
        {
            Font kaynak = AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/" + ad + ".ttf");
            if (kaynak == null) return TMPro.TMP_Settings.defaultFontAsset;
            f = TMPro.TMP_FontAsset.CreateFontAsset(kaynak, 72, 8, UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA, 2048, 1024,
                TMPro.AtlasPopulationMode.Dynamic, false);
            AssetDatabase.CreateAsset(f, yol);
            f.atlasTexture.name = ad + " Atlas";
            f.material.name = ad + " Malzeme";
            AssetDatabase.AddObjectToAsset(f.atlasTexture, f);
            AssetDatabase.AddObjectToAsset(f.material, f);
            string harfler = " !\"#%&'()*+,-./0123456789:;<=>?@ABCDEFGHIJKLMNOPQRSTUVWXYZ[]_abcdefghijklmnopqrstuvwxyz{|}°·–—‘’“”•…ÇĞİÖŞÜçğıöşüâîû²×";
            string eksik;
            if (!f.TryAddCharacters(harfler, out eksik)) Debug.LogWarning("ARTCI: yazı tipinde eksik harf: " + eksik);
            EditorUtility.SetDirty(f);
            AssetDatabase.SaveAssets();
        }
        yaziTipleri[ad] = f;
        return f;
    }

    /// 3B yazı. yDonus = 180 ise yazı -Z yönüne bakan birine okunur.
    /// harfBoyu yaklaşık olarak "satır yüksekliği / 6.4" metredir.
    static GameObject Yazi(string ad, string metin, Vector3 konum, float yDonus, float harfBoyu, Color renk, Transform ebeveyn)
    {
        GameObject g = new GameObject(ad);
        TMPro.TextMeshPro tm = g.AddComponent<TMPro.TextMeshPro>();
        tm.font = YaziTipi(harfBoyu >= 0.0095f);
        tm.fontSize = harfBoyu * 54f;
        tm.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
        tm.overflowMode = TMPro.TextOverflowModes.Overflow;
        tm.rectTransform.sizeDelta = Vector2.zero;
        tm.alignment = TMPro.TextAlignmentOptions.Center;
        tm.color = renk;
        tm.text = metin;
        MeshRenderer mr = g.GetComponent<MeshRenderer>();
        mr.shadowCastingMode = ShadowCastingMode.Off;
        g.transform.position = konum;
        g.transform.rotation = Quaternion.Euler(0f, yDonus, 0f);
        if (ebeveyn != null) g.transform.SetParent(ebeveyn, true);
        return g;
    }

    /// Bir ebeveynin içinde yerel konumlu yazı (paneller için). Ebeveynin ölçeği telafi edilir.
    static TMPro.TextMeshPro YerelYazi(string ad, string metin, Transform ebeveyn, Vector3 yerel, float harfBoyu, Color renk, TextAnchor capa)
    {
        GameObject g = Yazi(ad, metin, Vector3.zero, 0f, harfBoyu, renk, null);
        g.transform.SetParent(ebeveyn, false);
        Vector3 s = ebeveyn.lossyScale;
        g.transform.localPosition = new Vector3(yerel.x / s.x, yerel.y / s.y, yerel.z / s.z);
        g.transform.localRotation = Quaternion.identity;
        g.transform.localScale = new Vector3(1f / s.x, 1f / s.y, 1f / s.z);
        TMPro.TextMeshPro tm = g.GetComponent<TMPro.TextMeshPro>();
        tm.alignment = capa == TextAnchor.UpperLeft ? TMPro.TextAlignmentOptions.TopLeft
            : capa == TextAnchor.MiddleLeft ? TMPro.TextAlignmentOptions.Left
            : capa == TextAnchor.UpperCenter ? TMPro.TextAlignmentOptions.Top : TMPro.TextAlignmentOptions.Center;
        return tm;
    }

    // =================================================================
    //  Işıklar
    // =================================================================
    static Light Gunes(Transform grup, float guc, Color renk, Vector3 aci)
    {
        GameObject o = new GameObject("Gunes_Isigi");
        Light g = o.AddComponent<Light>();
        g.type = LightType.Directional;
        g.intensity = guc;
        g.color = renk;
        g.shadows = LightShadows.Soft;
        o.transform.rotation = Quaternion.Euler(aci);
        o.transform.SetParent(grup, true);
        return g;
    }

    static Light IcIsik(string ad, Vector3 konum, Transform grup, Color renk, float menzil, float guc, bool depremdeTitresin)
    {
        GameObject o = new GameObject(ad);
        Light l = o.AddComponent<Light>();
        l.type = LightType.Point;
        l.range = menzil;
        l.intensity = guc;
        l.color = renk;
        o.transform.position = konum;
        o.transform.SetParent(grup, true);
        if (depremdeTitresin) isiklar.Add(l);
        return l;
    }

    static void Ortam(Color renk)
    {
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = renk;
    }

    // =================================================================
    //  Bölgeler
    // =================================================================
    static Bolge BolgeYap(string ad, BolgeTuru tur, Vector3 merkez, Vector3 boyut, Transform grup)
    {
        GameObject g = new GameObject(ad);
        g.transform.position = merkez;
        BoxCollider b = g.AddComponent<BoxCollider>();
        b.size = boyut;
        b.isTrigger = true;
        Bolge bolge = g.AddComponent<Bolge>();
        bolge.tur = tur;
        g.transform.SetParent(grup, true);
        return bolge;
    }

    static HasarBolgesi HasarBolgesiYap(string ad, HasarTuru tur, Vector3 merkez, Vector3 boyut, float saniyedeHasar, Transform grup)
    {
        GameObject g = new GameObject(ad);
        g.transform.position = merkez;
        BoxCollider b = g.AddComponent<BoxCollider>();
        b.size = boyut;
        b.isTrigger = true;
        HasarBolgesi h = g.AddComponent<HasarBolgesi>();
        h.tur = tur;
        h.saniyedeHasar = saniyedeHasar;
        g.transform.SetParent(grup, true);
        return h;
    }

    /// Toplanma alanı: yerde mavi daire, direk ve levha.
    static void ToplanmaAlaniGorseli(Vector3 merkez, float cap, float levhaYonu, Transform grup)
    {
        GameObject daire = Silindir("ToplanmaAlani_Zemin", merkez + new Vector3(0f, 0.012f, 0f), cap, 0.02f, "Toplanma_Mavi", grup);
        ColliderKaldir(daire);      // yassı silindirin kapsül çarpıştırıcısı görünmez bir kubbe olur
        zeminler.Add(daire);
        Vector3 geri = Quaternion.Euler(0f, levhaYonu, 0f) * Vector3.forward;
        Vector3 direk = merkez + geri * (cap * 0.5f + 0.4f);
        Silindir("ToplanmaAlani_Direk", direk + new Vector3(0f, 1.2f, 0f), 0.08f, 2.4f, "Metal_Gri", grup);
        GameObject levha = Kutu("ToplanmaAlani_Levha", direk + new Vector3(0f, 2.15f, 0f) - geri * 0.05f, new Vector3(1.9f, 0.7f, 0.05f), "Yesil", grup);
        levha.transform.rotation = Quaternion.Euler(0f, levhaYonu, 0f);
        Yazi("ToplanmaAlani_Yazi", "ACİL DURUM\nTOPLANMA ALANI", direk + new Vector3(0f, 2.15f, 0f) - geri * 0.09f, levhaYonu, 0.028f, Color.white, grup);
    }

    // =================================================================
    //  Etkileşim, görev ve butonlar
    // =================================================================
    static EtkilesimNesnesi Etkilesim(GameObject g, string ipucu, bool sadeceTahliyede, bool birKezlik)
    {
        EtkilesimNesnesi e = g.AddComponent<EtkilesimNesnesi>();
        e.ipucu = ipucu;
        e.sadeceTahliyede = sadeceTahliyede;
        e.birKezlik = birKezlik;
        etkilesimler.Add(e);
        return e;
    }

    static void Bagla(EtkilesimNesnesi e, UnityAction islem)
    {
        UnityEventTools.AddVoidPersistentListener(e.secildiginde, islem);
    }

    static void BaglaSayi(EtkilesimNesnesi e, UnityAction<int> islem, int sayi)
    {
        UnityEventTools.AddIntPersistentListener(e.secildiginde, islem, sayi);
    }

    static Gorev GorevEkle(Transform grup, string baslik, int sira, bool zorunlu, int puan, string dogruMesaji, string afadOnerisi)
    {
        GameObject g = new GameObject("Gorev_" + sira + "_" + baslik.Replace(' ', '_'));
        g.transform.SetParent(grup, false);
        Gorev gorev = g.AddComponent<Gorev>();
        gorev.baslik = baslik;
        gorev.sira = sira;
        gorev.zorunlu = zorunlu;
        gorev.puan = puan;
        gorev.dogruMesaji = dogruMesaji;
        gorev.afadOnerisi = afadOnerisi;
        return gorev;
    }

    static string ButonMatAdi(Color renk)
    {
        if (renk == RenkTuruncu) return "Buton_Turuncu";
        if (renk == RenkYesil) return "Buton_Yesil";
        if (renk == RenkKirmizi) return "Buton_Kirmizi";
        if (renk == RenkGri) return "Buton_Gri";
        if (renk == RenkKoyu) return "Buton_Koyu";
        return "Buton_Mavi";
    }

    /// Panel üzerinde 3B buton. Panel, oyuncuya -Z tarafından bakar.
    static EtkilesimNesnesi Buton(string ad, string yazi, Transform ebeveyn, Vector3 yerel, Vector2 boyut, Color renk, float harfBoyu)
    {
        GameObject b = GameObject.CreatePrimitive(PrimitiveType.Cube);
        b.name = ad;
        b.transform.SetParent(ebeveyn, false);
        b.transform.localPosition = yerel;
        b.transform.localScale = new Vector3(boyut.x, boyut.y, 0.04f);
        b.GetComponent<MeshFilter>().sharedMesh = YuvarlakLevha(boyut, Mathf.Min(0.028f, boyut.y * 0.25f));
        MeshRenderer br = b.GetComponent<MeshRenderer>();
        br.sharedMaterial = ArayuzMat(ButonMatAdi(renk), renk);
        br.shadowCastingMode = ShadowCastingMode.Off;
        YerelYazi("Yazi", yazi, b.transform, new Vector3(0f, 0f, -0.026f), harfBoyu, Color.white, TextAnchor.MiddleCenter);
        EtkilesimNesnesi e = Etkilesim(b, yazi.Replace('\n', ' '), false, false);
        e.butonRengi = renk;
        e.buton = true;
        return e;
    }

    static GameObject PanelArka(string ad, Transform ebeveyn, Vector3 yerel, Vector2 boyut)
    {
        GameObject p = GameObject.CreatePrimitive(PrimitiveType.Cube);
        p.name = ad;
        p.transform.SetParent(ebeveyn, false);
        p.transform.localPosition = yerel + new Vector3(0f, 0f, 0.03f);
        p.transform.localScale = new Vector3(boyut.x, boyut.y, 0.015f);
        p.GetComponent<MeshFilter>().sharedMesh = YuvarlakLevha(boyut, 0.045f);
        MeshRenderer pr = p.GetComponent<MeshRenderer>();
        pr.sharedMaterial = ArayuzMat("Panel", new Color(0.125f, 0.145f, 0.175f));
        pr.shadowCastingMode = ShadowCastingMode.Off;
        ColliderKaldir(p);
        return p;
    }

    // =================================================================
    //  Ateş ve aletler
    // =================================================================
    const float AtesOlcegi = 0.85f;

    static Yangin YanginKur(string ad, Vector3 konum, Transform grup)
    {
        GameObject kok = new GameObject(ad);
        kok.transform.position = konum;
        kok.transform.SetParent(grup, true);

        // Söndürücü ışını çarpsın diye görünmez bir hedef kutusu (oyuncuyu engellemez).
        BoxCollider hedef = kok.AddComponent<BoxCollider>();
        hedef.isTrigger = true;
        hedef.size = new Vector3(0.9f, 1.0f, 0.9f);
        hedef.center = new Vector3(0f, 0.4f, 0f);

        Yangin y = kok.AddComponent<Yangin>();
        y.alevler = Parcacik("Alevler", kok.transform, Vector3.zero, ParcacikMat("Ates", true),
            new Color(1f, 0.55f, 0.12f, 0.9f), new Color(0.9f, 0.15f, 0.02f, 1f), 0.8f, 1.1f, 0.45f, 60f, 18f, 0.22f, false);
        y.duman = Parcacik("Duman", kok.transform, new Vector3(0f, 0.6f, 0f), ParcacikMat("Duman", false),
            new Color(0.18f, 0.18f, 0.18f, 0.55f), new Color(0.35f, 0.35f, 0.35f, 1f), 3.2f, 0.7f, 0.9f, 14f, 25f, 0.25f, true);

        // Hazır ateş efekti (Vefects) projedeyse alevler ondan gelir; yoksa basit parçacık kalır.
        GameObject atesPrefab = ModelBul("VFX_Fire_01_Medium");
        if (atesPrefab != null)
        {
            Object.DestroyImmediate(y.alevler.gameObject);
            GameObject ates = Object.Instantiate(atesPrefab, kok.transform);
            ates.name = "Alevler_Vefects";
            ates.transform.localPosition = Vector3.zero;
            ates.transform.localRotation = Quaternion.identity;
            ates.transform.localScale = Vector3.one * AtesOlcegi;
            ParticleSystem[] ps = ates.GetComponentsInChildren<ParticleSystem>(true);
            for (int i = ps.Length - 1; i >= 0; i--)
            {
                // Isı dalgası ve parçacık ışıkları VR'da pahalıdır; ateşin kendi ışığı zaten var.
                if (ps[i].gameObject != ates && (ps[i].name.Contains("Distortion") || ps[i].name == "Lights")) { Object.DestroyImmediate(ps[i].gameObject); continue; }
                var ana = ps[i].main;
                ana.playOnAwake = false;
                ana.scalingMode = ParticleSystemScalingMode.Hierarchy;
            }
            y.alevler = ates.GetComponent<ParticleSystem>();
            y.alevKok = ates.transform;
            y.alevOlcegi = AtesOlcegi;
        }

        GameObject isik = new GameObject("Ates_Isigi");
        isik.transform.SetParent(kok.transform, false);
        isik.transform.localPosition = new Vector3(0f, 0.45f, 0f);
        Light l = isik.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = new Color(1f, 0.42f, 0.12f);
        l.range = 4.5f;
        l.intensity = 0.9f;
        l.enabled = false;
        y.atesIsigi = l;
        return y;
    }

    /// Yangın söndürücü: gövde + başlık + pim + hortum ucu. Ucu +Z yönündedir.
    static ElAleti SondurucuKur(Vector3 konum, float yAci, Transform grup)
    {
        GameObject kok = new GameObject("YanginSondurucu");
        kok.transform.position = konum;
        kok.transform.rotation = Quaternion.Euler(0f, yAci, 0f);
        kok.transform.SetParent(grup, true);

        GameObject govde = ParcaSilindir(kok, "Govde", new Vector3(0f, 0f, -0.05f), 0.15f, 0.45f, Vector3.zero, "Kirmizi");
        Susle(govde);
        Susle(ParcaSilindir(kok, "Baslik", new Vector3(0f, 0.27f, -0.05f), 0.07f, 0.09f, Vector3.zero, "Siyah"));
        Susle(Parca(kok, "Tetik", new Vector3(0f, 0.33f, -0.1f), new Vector3(0.03f, 0.02f, 0.12f), "Metal_Koyu"));
        GameObject pim = Susle(Parca(kok, "Pim", new Vector3(0.05f, 0.3f, -0.05f), new Vector3(0.08f, 0.01f, 0.01f), "Sari"));
        Susle(ParcaSilindir(kok, "Hortum", new Vector3(0f, 0.25f, 0.08f), 0.025f, 0.22f, new Vector3(90f, 0f, 0f), "Siyah"));
        GameObject uc = new GameObject("Uc");
        uc.transform.SetParent(kok.transform, false);
        uc.transform.localPosition = new Vector3(0f, 0.25f, 0.2f);
        GameObject tutma = new GameObject("TutmaNoktasi");
        tutma.transform.SetParent(kok.transform, false);
        tutma.transform.localPosition = new Vector3(0f, 0.28f, -0.04f);

        BoxCollider c = kok.AddComponent<BoxCollider>();
        c.size = new Vector3(0.18f, 0.68f, 0.3f);
        c.center = new Vector3(0f, 0.115f, 0f);
        Rigidbody rb = kok.AddComponent<Rigidbody>();
        rb.mass = 4f;

        ElAleti a = kok.AddComponent<ElAleti>();
        a.tur = AletTuru.Sondurucu;
        a.ad = "Yangın söndürücü";
        a.uc = uc.transform;
        a.pim = pim;
        a.puskurtme = Parcacik("Puskurtme", uc.transform, Vector3.zero, ParcacikMat("Toz", false),
            new Color(0.95f, 0.95f, 0.95f, 0.8f), new Color(0.85f, 0.85f, 0.85f, 1f), 0.55f, 7f, 0.25f, 120f, 9f, 0.02f, true);
        a.puskurtme.transform.localRotation = Quaternion.identity;   // ileri doğru püskürsün
        if (ModelUygula(kok, "Model_YanginSondurucu")) a.pim = null;
        aletler.Add(a);
        return a;
    }

    /// El feneri: gövde + ışık. Işık +Z yönüne bakar.
    static ElAleti FenerKur(Vector3 konum, float yAci, Transform grup)
    {
        GameObject kok = new GameObject("ElFeneri");
        kok.transform.position = konum;
        kok.transform.rotation = Quaternion.Euler(0f, yAci, 0f);
        kok.transform.SetParent(grup, true);

        Susle(ParcaSilindir(kok, "Govde", Vector3.zero, 0.045f, 0.2f, new Vector3(90f, 0f, 0f), "Sari"));
        Susle(ParcaSilindir(kok, "Kafa", new Vector3(0f, 0f, 0.11f), 0.07f, 0.05f, new Vector3(90f, 0f, 0f), "Siyah"));
        BoxCollider c = kok.AddComponent<BoxCollider>();
        c.size = new Vector3(0.08f, 0.08f, 0.28f);
        Rigidbody rb = kok.AddComponent<Rigidbody>();
        rb.mass = 0.4f;

        GameObject isik = new GameObject("Isik");
        isik.transform.SetParent(kok.transform, false);
        isik.transform.localPosition = new Vector3(0f, 0f, 0.14f);
        GameObject tutma = new GameObject("TutmaNoktasi");
        tutma.transform.SetParent(kok.transform, false);
        tutma.transform.localPosition = new Vector3(0f, 0f, -0.02f);
        Light l = isik.AddComponent<Light>();
        l.type = LightType.Spot;
        l.range = 14f;
        l.spotAngle = 55f;
        l.intensity = 4f;
        l.color = new Color(1f, 0.97f, 0.88f);
        l.shadows = LightShadows.Soft;

        ElAleti a = kok.AddComponent<ElAleti>();
        a.tur = AletTuru.Fener;
        a.ad = "El feneri";
        a.isik = l;
        ModelUygula(kok, "Model_ElFeneri");
        aletler.Add(a);
        return a;
    }

    // =================================================================
    //  Oyuncu ve oyun sistemleri
    // =================================================================
    /// VR ve masaüstü oyuncularını, OyuncuDurumu, Deprem/Oyun yöneticilerini, HUD'u
    /// ve sonuç panelini kurar, birbirine bağlar.
    static Kurulum SistemleriKur(int levelNo, Vector3 baslangic, float yAci)
    {
        Transform gOyuncu = Grup(OyuncuGrubu);
        Transform gSistem = Grup("--- OYUN SISTEMLERI ---");
        Kurulum k = new Kurulum();
        k.sistem = gSistem;

        GameObject oyuncuNesne = new GameObject("OyuncuDurumu");
        k.oyuncu = oyuncuNesne.AddComponent<OyuncuDurumu>();
        oyuncuNesne.transform.SetParent(gSistem, true);

        k.secici = OyuncuyuKur(gOyuncu, baslangic, yAci, k.oyuncu);

        if (levelNo == 0) return k;

        GameObject depremNesne = new GameObject("DepremYoneticisi");
        k.deprem = depremNesne.AddComponent<DepremYoneticisi>();
        depremNesne.transform.SetParent(gSistem, true);

        GameObject oyunNesne = new GameObject("OyunYoneticisi");
        k.oyun = oyunNesne.AddComponent<OyunYoneticisi>();
        k.oyun.levelNo = levelNo;
        k.oyun.deprem = k.deprem;
        k.oyun.oyuncu = k.oyuncu;
        oyunNesne.transform.SetParent(gSistem, true);

        GameObject hud = new GameObject("Arayuz");
        hud.transform.SetParent(gSistem, true);
        HudGosterge gosterge = hud.AddComponent<HudGosterge>();
        gosterge.yaziTipi = YaziTipi();
        gosterge.yaziTipiKalin = YaziTipi(true);
        k.hud = gosterge;

        k.sonuc = SonucPaneliKur(gSistem, k.oyun);
        k.oyun.sonucPaneli = k.sonuc;

        GameObject efekt = new GameObject("EkranEfekti");
        efekt.transform.SetParent(gSistem, false);
        efekt.AddComponent<EkranEfekti>().perdeMateryali = PerdeMateryali();
        return k;
    }

    /// Ekran kararması / kızarması için saydam, ışıksız materyal.
    static Material PerdeMateryali()
    {
        const string yol = "Assets/Materials/M_EkranPerdesi.mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(yol);
        if (m != null) return m;
        Shader sh = Shader.Find("Universal Render Pipeline/Unlit");
        bool urp = sh != null;
        if (sh == null) sh = Shader.Find("Sprites/Default");
        m = new Material(sh);
        m.color = new Color(0f, 0f, 0f, 0f);
        if (urp)
        {
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            if (m.HasProperty("_ZWrite")) m.SetFloat("_ZWrite", 0f);
            if (m.HasProperty("_Cull")) m.SetFloat("_Cull", 0f);
        }
        m.renderQueue = 4000;
        AssetDatabase.CreateAsset(m, yol);
        return m;
    }

    /// Deprem yöneticisine sarsılacak eşyaları ve titreyecek ışıkları verir.
    static void DepremiBagla(Kurulum k)
    {
        if (k.deprem == null) return;
        k.deprem.sarsilacaklar = new List<Rigidbody>(sarsilacaklar);
        k.deprem.dusecekler = new List<Rigidbody>(dusecekler);
        k.deprem.titreyenIsiklar = new List<Light>(isiklar);
    }

    static OyuncuSecici OyuncuyuKur(Transform grup, Vector3 baslangic, float yAci, OyuncuDurumu durum)
    {
        GameObject vr = VrOyuncusuEkle();
        if (vr != null)
        {
            vr.name = VrOyuncuAdi;
            vr.transform.position = baslangic;
            vr.transform.rotation = Quaternion.Euler(0f, yAci, 0f);
            vr.transform.SetParent(grup, true);
            KumandaMalzemeleriniDuzelt(vr);
            if (vr.GetComponent<VrGovdeTakip>() == null) vr.AddComponent<VrGovdeTakip>();
            Camera vrKam = vr.GetComponentInChildren<Camera>(true);
            if (vrKam != null) KameraPostProcessAc(vrKam);
            vrVar = true;
        }

        GameObject m = new GameObject(MasaustuOyuncuAdi);
        m.transform.position = baslangic;
        m.transform.rotation = Quaternion.Euler(0f, yAci, 0f);
        CharacterController govde = m.AddComponent<CharacterController>();
        govde.radius = 0.18f;
        govde.height = 1.7f;
        govde.center = new Vector3(0f, 0.85f, 0f);
        govde.skinWidth = 0.02f;
        govde.slopeLimit = 50f;
        govde.stepOffset = 0.22f;

        GameObject kamera = new GameObject("Kamera");
        kamera.tag = "MainCamera";
        Camera c = kamera.AddComponent<Camera>();
        c.nearClipPlane = 0.05f;
        KameraPostProcessAc(c);
        UniversalAdditionalCameraData ek = c.GetComponent<UniversalAdditionalCameraData>();
        ek.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;   // masaüstünde MSAA'ya ek; VR'da kapalı
        ek.antialiasingQuality = AntialiasingQuality.High;
        kamera.AddComponent<AudioListener>();
        kamera.transform.SetParent(m.transform, false);
        kamera.transform.localPosition = new Vector3(0f, 1.6f, 0f);

        GameObject el = new GameObject("ElNoktasi");
        el.transform.SetParent(kamera.transform, false);
        el.transform.localPosition = new Vector3(0.22f, -0.28f, 0.45f);

        MasaustuTestKontrol kontrol = m.AddComponent<MasaustuTestKontrol>();
        kontrol.kamera = kamera.transform;
        kontrol.elNoktasi = el.transform;
        m.transform.SetParent(grup, true);

        bool masaustu = vr == null || Ilerleme.MasaustuModu;
        m.SetActive(masaustu);
        if (vr != null) vr.SetActive(!masaustu);

        OyuncuSecici secici = grup.gameObject.AddComponent<OyuncuSecici>();
        secici.vrOyuncusu = vr;
        secici.masaustuOyuncusu = m;
        secici.oyuncuDurumu = durum;
        return secici;
    }

    /// Starter Assets kumandaları eski "Standard" shader kullanır; URP'de pembe görünür.
    static void KumandaMalzemeleriniDuzelt(GameObject vr)
    {
        Renderer[] r = vr.GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < r.Length; i++)
        {
            Material[] m = r[i].sharedMaterials;
            bool degisti = false;
            for (int k = 0; k < m.Length; k++)
            {
                if (m[k] == null) continue;
                string golgelendirici = m[k].shader.name;
                if (golgelendirici.StartsWith("XRIT/BiRP")) m[k] = mat["Cam"];
                else if (golgelendirici == "Standard") m[k] = mat[m[k].color.grayscale > 0.6f ? "Beyaz" : "Metal_Koyu"];
                else continue;
                degisti = true;
            }
            if (degisti) r[i].sharedMaterials = m;
        }
    }

    /// XR Interaction Toolkit'in hazır VR oyuncusunu sahneye ekler. Bulamazsa null döner.
    static GameObject VrOyuncusuEkle()
    {
        try
        {
            string[] bulunanlar = AssetDatabase.FindAssets("XR Origin (XR Rig) t:Prefab");
            string secilen = null;
            for (int i = 0; i < bulunanlar.Length; i++)
            {
                string yol = AssetDatabase.GUIDToAssetPath(bulunanlar[i]);
                if (!yol.EndsWith("XR Origin (XR Rig).prefab")) continue;
                if (secilen == null || yol.Contains("Starter Assets")) secilen = yol;
            }
            if (secilen != null)
            {
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(secilen);
                if (prefab != null)
                {
                    GameObject kopya = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                    if (kopya != null) return kopya;
                }
            }
        }
        catch (Exception e)
        {
            Debug.LogWarning("ARTCI: Starter Assets oyuncusu eklenemedi: " + e.Message);
        }

        try
        {
            Selection.activeGameObject = null;
            if (EditorApplication.ExecuteMenuItem("GameObject/XR/XR Origin (VR)") && Selection.activeGameObject != null)
                return Selection.activeGameObject;
        }
        catch (Exception e)
        {
            Debug.LogWarning("ARTCI: XR Origin menüden eklenemedi: " + e.Message);
        }

        Debug.LogWarning("ARTCI: XR Interaction Toolkit bulunamadı; sahne masaüstü oyuncusuyla kuruldu.");
        return null;
    }

    // ---------------- Arayüz yüzeyleri ----------------
    /// Işıktan etkilenmeyen düz renkli arayüz malzemesi (her ortamda aynı okunur).
    static Material ArayuzMat(string ad, Color renk)
    {
        string yol = "Assets/Materials/M_Arayuz_" + ad + ".mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(yol);
        if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Unlit")); AssetDatabase.CreateAsset(m, yol); }
        m.SetColor("_BaseColor", renk);
        EditorUtility.SetDirty(m);
        return m;
    }

    static readonly Dictionary<string, Mesh> arayuzAglari = new Dictionary<string, Mesh>();

    /// Birim küpe sığan, köşeleri yuvarlak levha. Nesnenin ölçeği "boyut" olunca köşeler düzgün daire olur.
    static Mesh YuvarlakLevha(Vector2 boyut, float yaricap)
    {
        string ad = "Levha_" + boyut.x.ToString("0.000") + "x" + boyut.y.ToString("0.000") + "_" + yaricap.ToString("0.000");
        Mesh m;
        if (arayuzAglari.TryGetValue(ad, out m) && m != null) return m;
        const int n = 8;
        List<Vector2> c = new List<Vector2>();
        for (int k = 0; k < 4; k++)
            for (int i = 0; i <= n; i++)
            {
                float a = (k + i / (float)n) * Mathf.PI * 0.5f;
                Vector2 o = new Vector2((k == 0 || k == 3 ? 1f : -1f) * (boyut.x * 0.5f - yaricap), (k < 2 ? 1f : -1f) * (boyut.y * 0.5f - yaricap));
                Vector2 p = o + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * yaricap;
                c.Add(new Vector2(p.x / boyut.x, p.y / boyut.y));
            }
        m = LevhaAgi(ad, c, 0.5f);
        arayuzAglari[ad] = m;
        return m;
    }

    static Mesh YildizAgi()
    {
        Mesh m;
        if (arayuzAglari.TryGetValue("Yildiz", out m) && m != null) return m;
        List<Vector2> c = new List<Vector2>();
        for (int i = 0; i < 10; i++)
        {
            float a = Mathf.PI * 0.5f + i * Mathf.PI / 5f, r = i % 2 == 0 ? 1f : 0.45f;
            c.Add(new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r);
        }
        m = LevhaAgi("Yildiz", c, 0.05f);
        arayuzAglari["Yildiz"] = m;
        return m;
    }

    /// Saat yönünün tersine verilen çokgenden ön yüzü -Z'ye bakan ince levha yapar.
    static Mesh LevhaAgi(string ad, List<Vector2> c, float yari)
    {
        List<Vector3> v = new List<Vector3> { new Vector3(0f, 0f, -yari) }, nr = new List<Vector3> { Vector3.back };
        List<int> t = new List<int>();
        int k = c.Count;
        foreach (Vector2 p in c) { v.Add(new Vector3(p.x, p.y, -yari)); nr.Add(Vector3.back); }
        for (int i = 0; i < k; i++) { t.Add(0); t.Add(1 + (i + 1) % k); t.Add(1 + i); }
        for (int i = 0; i < k; i++)
        {
            Vector2 a = c[i], b = c[(i + 1) % k];
            Vector3 y = new Vector3(b.y - a.y, a.x - b.x, 0f).normalized;
            int s0 = v.Count;
            v.Add(new Vector3(a.x, a.y, -yari)); v.Add(new Vector3(b.x, b.y, -yari)); v.Add(new Vector3(b.x, b.y, yari)); v.Add(new Vector3(a.x, a.y, yari));
            for (int q = 0; q < 4; q++) nr.Add(y);
            t.AddRange(new[] { s0, s0 + 1, s0 + 2, s0, s0 + 2, s0 + 3 });
        }
        Mesh m = new Mesh { name = ad };
        m.SetVertices(v); m.SetNormals(nr); m.SetTriangles(t, 0); m.RecalculateBounds();
        return m;
    }

    // ---------------- Sonuç paneli ----------------
    static SonucPaneli SonucPaneliKur(Transform grup, OyunYoneticisi oyun)
    {
        GameObject kok = new GameObject("SonucPaneli");
        kok.transform.SetParent(grup, false);
        SonucPaneli p = kok.AddComponent<SonucPaneli>();

        GameObject icerik = new GameObject("Icerik");
        icerik.transform.SetParent(kok.transform, false);
        p.icerik = icerik;

        PanelArka("Arka", icerik.transform, Vector3.zero, new Vector2(1.42f, 1.30f));
        p.baslik = YerelYazi("Baslik", "TEBRİKLER!", icerik.transform, new Vector3(0f, 0.53f, 0f), 0.020f, Color.white, TextAnchor.MiddleCenter);
        p.yildizYazisi = YerelYazi("Yildizlar", "", icerik.transform, new Vector3(0f, 0.16f, 0f), 0.008f, new Color(1f, 0.85f, 0.3f), TextAnchor.MiddleCenter);
        p.yildizlar = new Renderer[3];
        for (int i = 0; i < 3; i++)
        {
            GameObject y = new GameObject("Yildiz_" + (i + 1));
            y.transform.SetParent(icerik.transform, false);
            y.transform.localPosition = new Vector3((i - 1) * 0.17f, i == 1 ? 0.395f : 0.38f, 0f);
            y.transform.localScale = Vector3.one * (i == 1 ? 0.075f : 0.062f);
            y.AddComponent<MeshFilter>().sharedMesh = YildizAgi();
            MeshRenderer yr = y.AddComponent<MeshRenderer>();
            yr.sharedMaterial = ArayuzMat("Yildiz", new Color(1f, 0.74f, 0.20f));
            yr.shadowCastingMode = ShadowCastingMode.Off;
            p.yildizlar[i] = yr;
        }
        p.govdeYazisi = YerelYazi("Govde", "", icerik.transform, new Vector3(0f, 0.28f, 0f), 0.0105f, Color.white, TextAnchor.UpperCenter);

        p.sonrakiButonu = Buton("Buton_Sonraki", "SONRAKİ", icerik.transform, new Vector3(-0.44f, -0.54f, 0f), new Vector2(0.40f, 0.13f), RenkYesil, 0.0115f);
        p.tekrarButonu = Buton("Buton_Tekrar", "TEKRAR", icerik.transform, new Vector3(0f, -0.54f, 0f), new Vector2(0.40f, 0.13f), RenkTuruncu, 0.0115f);
        p.menuButonu = Buton("Buton_Menu", "MENÜ", icerik.transform, new Vector3(0.44f, -0.54f, 0f), new Vector2(0.40f, 0.13f), RenkKoyu, 0.0115f);
        Bagla(p.sonrakiButonu, oyun.SonrakiLevel);
        Bagla(p.tekrarButonu, oyun.YenidenBaslat);
        Bagla(p.menuButonu, oyun.AnaMenuyeDon);
        return p;
    }

    // ---------------- Soru paneli ----------------
    static SoruPaneli.Soru Soru(string metin, string a, string b, string c, int dogru, string aciklama)
    {
        SoruPaneli.Soru s = new SoruPaneli.Soru();
        s.metin = metin;
        s.secenekler = new string[] { a, b, c };
        s.dogruCevap = dogru;
        s.aciklama = aciklama;
        return s;
    }

    static SoruPaneli SoruPaneliKur(Transform grup, params SoruPaneli.Soru[] sorular)
    {
        GameObject kok = new GameObject("SoruPaneli");
        kok.transform.SetParent(grup, false);
        SoruPaneli p = kok.AddComponent<SoruPaneli>();
        p.sorular = new List<SoruPaneli.Soru>(sorular);

        GameObject icerik = new GameObject("Icerik");
        icerik.transform.SetParent(kok.transform, false);
        p.icerik = icerik;

        PanelArka("Arka", icerik.transform, Vector3.zero, new Vector2(1.42f, 1.22f));
        p.soruYazisi = YerelYazi("Soru", "", icerik.transform, new Vector3(0f, 0.55f, 0f), 0.0122f, Color.white, TextAnchor.UpperCenter);
        p.butonlar = new EtkilesimNesnesi[3];
        for (int i = 0; i < 3; i++)
        {
            EtkilesimNesnesi b = Buton("Secenek_" + (i + 1), "Seçenek", icerik.transform,
                new Vector3(0f, 0.09f - i * 0.17f, 0f), new Vector2(1.24f, 0.145f), RenkKoyu, 0.0112f);
            BaglaSayi(b, p.Cevapla, i);
            p.butonlar[i] = b;
        }
        p.geriBildirim = YerelYazi("GeriBildirim", "", icerik.transform, new Vector3(0f, -0.48f, 0f), 0.0090f, Color.white, TextAnchor.MiddleCenter);
        return p;
    }

    // ---------------- 112 telefonu ----------------
    static TelefonPaneli TelefonPaneliKur(Transform grup)
    {
        GameObject kok = new GameObject("TelefonPaneli_112");
        kok.transform.SetParent(grup, false);
        TelefonPaneli t = kok.AddComponent<TelefonPaneli>();

        GameObject icerik = new GameObject("Icerik");
        icerik.transform.SetParent(kok.transform, false);
        t.icerik = icerik;

        PanelArka("Telefon_Govde", icerik.transform, new Vector3(0f, 0.02f, 0f), new Vector2(0.74f, 1.0f));
        GameObject ekranArka = GameObject.CreatePrimitive(PrimitiveType.Cube);
        ekranArka.name = "Ekran";
        ekranArka.transform.SetParent(icerik.transform, false);
        ekranArka.transform.localPosition = new Vector3(0f, 0.34f, 0.012f);
        ekranArka.transform.localScale = new Vector3(0.66f, 0.26f, 0.01f);
        ekranArka.GetComponent<Renderer>().sharedMaterial = mat["Buton_Mavi"];
        ColliderKaldir(ekranArka);
        t.ekran = YerelYazi("EkranYazisi", "112'yi ara", icerik.transform, new Vector3(0f, 0.34f, -0.005f), 0.0052f, Color.white, TextAnchor.MiddleCenter);
        YerelYazi("Ust_Yazi", "ACİL ÇAĞRI", icerik.transform, new Vector3(0f, 0.49f, 0f), 0.0045f, new Color(1f, 0.6f, 0.5f), TextAnchor.MiddleCenter);

        // Tuş takımı: 1 2 3 / 4 5 6 / 7 8 9 / SİL 0 ARA
        GameObject tuslar = new GameObject("TusTakimi");
        tuslar.transform.SetParent(icerik.transform, false);
        t.tusTakimi = tuslar;
        string[] etiket = { "1", "2", "3", "4", "5", "6", "7", "8", "9", "SİL", "0", "ARA" };
        for (int i = 0; i < 12; i++)
        {
            int satir = i / 3, sutun = i % 3;
            Vector3 yer = new Vector3(-0.2f + sutun * 0.2f, 0.12f - satir * 0.13f, 0f);
            Color renk = i == 9 ? RenkGri : (i == 11 ? RenkYesil : RenkMavi);
            EtkilesimNesnesi b = Buton("Tus_" + etiket[i], etiket[i], tuslar.transform, yer, new Vector2(0.18f, 0.11f), renk, i == 9 || i == 11 ? 0.008f : 0.012f);
            b.sesCal = false;
            if (i == 9) Bagla(b, t.Sil);
            else if (i == 11) Bagla(b, t.Ara);
            else BaglaSayi(b, t.TusaBas, i == 10 ? 0 : i + 1);
        }

        // Görevliye verilecek bilgiler (bağlanınca görünür)
        GameObject bilgi = new GameObject("BilgiAlani");
        bilgi.transform.SetParent(icerik.transform, false);
        t.bilgiAlani = bilgi;
        t.bilgiButonlari = new EtkilesimNesnesi[5];
        for (int i = 0; i < 5; i++)
        {
            EtkilesimNesnesi b = Buton("Bilgi_" + (i + 1), "Bilgi", bilgi.transform, new Vector3(0f, 0.14f - i * 0.115f, 0f), new Vector2(0.66f, 0.1f), RenkTuruncu, 0.0052f);
            BaglaSayi(b, t.BilgiSec, i);
            t.bilgiButonlari[i] = b;
        }
        bilgi.SetActive(false);
        return t;
    }

    // ---------------- Elde tutulan küçük aletler (enkaz) ----------------
    static ElAleti DudukKur(Vector3 konum, float yAci, Transform grup)
    {
        GameObject kok = new GameObject("Duduk");
        kok.transform.position = konum;
        kok.transform.rotation = Quaternion.Euler(0f, yAci, 0f);
        kok.transform.SetParent(grup, true);
        Susle(Parca(kok, "Govde", Vector3.zero, new Vector3(0.05f, 0.04f, 0.09f), "Turuncu"));
        Susle(Parca(kok, "Agizlik", new Vector3(0f, 0.005f, 0.06f), new Vector3(0.025f, 0.015f, 0.04f), "Turuncu"));
        Susle(ParcaSilindir(kok, "Halka", new Vector3(0f, 0f, -0.06f), 0.04f, 0.01f, new Vector3(0f, 0f, 90f), "Metal_Gri"));
        BoxCollider c = kok.AddComponent<BoxCollider>();
        c.size = new Vector3(0.08f, 0.06f, 0.16f);
        Rigidbody rb = kok.AddComponent<Rigidbody>();
        rb.mass = 0.05f;
        GameObject uc = new GameObject("Agiz_Ucu");
        uc.transform.SetParent(kok.transform, false);
        uc.transform.localPosition = new Vector3(0f, 0f, 0.08f);
        GameObject tutma = new GameObject("TutmaNoktasi");
        tutma.transform.SetParent(kok.transform, false);
        tutma.transform.localPosition = Vector3.zero;
        ElAleti a = kok.AddComponent<ElAleti>();
        a.tur = AletTuru.Duduk;
        a.ad = "Düdük";
        a.uc = uc.transform;
        ModelUygula(kok, "Model_Duduk");
        aletler.Add(a);
        return a;
    }

    static ElAleti CubukKur(Vector3 konum, Vector3 aci, Transform grup)
    {
        GameObject kok = new GameObject("Demir_Cubuk");
        kok.transform.position = konum;
        kok.transform.rotation = Quaternion.Euler(aci);
        kok.transform.SetParent(grup, true);
        Susle(Parca(kok, "Govde", new Vector3(0f, 0f, 0.1f), new Vector3(0.03f, 0.03f, 0.6f), "Demir_Pas"));
        BoxCollider c = kok.AddComponent<BoxCollider>();
        c.size = new Vector3(0.05f, 0.05f, 0.6f);
        c.center = new Vector3(0f, 0f, 0.1f);
        Rigidbody rb = kok.AddComponent<Rigidbody>();
        rb.mass = 1.2f;
        GameObject uc = new GameObject("Vurma_Ucu");
        uc.transform.SetParent(kok.transform, false);
        uc.transform.localPosition = new Vector3(0f, 0f, 0.38f);
        GameObject tutma = new GameObject("TutmaNoktasi");
        tutma.transform.SetParent(kok.transform, false);
        tutma.transform.localPosition = new Vector3(0f, 0f, -0.14f);
        SphereCollider tetik = uc.AddComponent<SphereCollider>();
        tetik.isTrigger = true;
        tetik.radius = 0.07f;
        ElAleti a = kok.AddComponent<ElAleti>();
        a.tur = AletTuru.Vurucu;
        a.ad = "Demir çubuk";
        a.uc = uc.transform;
        ModelUygula(kok, "Model_Levye");
        aletler.Add(a);
        return a;
    }

    // =================================================================
    //  XR Interaction Toolkit bağlantıları (paket yoksa sessizce atlanır)
    // =================================================================
    static Type XriTipi(params string[] tamAdlar)
    {
        for (int i = 0; i < tamAdlar.Length; i++)
        {
            Type t = Type.GetType(tamAdlar[i] + ", Unity.XR.Interaction.Toolkit");
            if (t != null) return t;
        }
        return null;
    }

    /// Bütün zeminleri ışınlanma alanı yapar, seçilebilir nesneleri ve aletleri VR'a bağlar.
    static int VrBaglantilariniYap()
    {
        vrBaglanacakSayisi = secilebilirler.Count + etkilesimler.Count + aletler.Count + fizikselTutulabilirler.Count;
        if (!vrVar) return 0;
        int baglanan = 0;
        for (int i = 0; i < zeminler.Count; i++) IsinlanmaAlaniYap(zeminler[i]);
        for (int i = 0; i < secilebilirler.Count; i++)
            if (secilebilirler[i] != null && VrSecimBagla(secilebilirler[i].gameObject, secilebilirler[i].Sec)) baglanan++;
        for (int i = 0; i < etkilesimler.Count; i++)
            if (etkilesimler[i] != null && VrSecimBagla(etkilesimler[i].gameObject, etkilesimler[i].Sec)) baglanan++;
        for (int i = 0; i < aletler.Count; i++)
            if (aletler[i] != null && VrTutmaBagla(aletler[i])) baglanan++;
        for (int i = 0; i < fizikselTutulabilirler.Count; i++)
            if (fizikselTutulabilirler[i] != null && VrFizikselNesneBagla(fizikselTutulabilirler[i])) baglanan++;
        return baglanan;
    }

    static void IsinlanmaAlaniYap(GameObject zemin)
    {
        Type tip = XriTipi(
            "UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation.TeleportationArea",
            "UnityEngine.XR.Interaction.Toolkit.TeleportationArea");
        if (tip == null || zemin == null) return;
        try
        {
            Component alan = zemin.GetComponent(tip);
            if (alan == null) alan = zemin.AddComponent(tip);
            // Starter Assets'te ışınlanma ışını 31 numaralı ("Teleport") etkileşim katmanını kullanır.
            PropertyInfo katman = tip.GetProperty("interactionLayers");
            if (katman != null)
            {
                object maske = Activator.CreateInstance(katman.PropertyType);
                PropertyInfo deger = katman.PropertyType.GetProperty("value");
                if (deger != null)
                {
                    deger.SetValue(maske, unchecked((int)0x80000000), null);
                    katman.SetValue(alan, maske, null);
                }
            }
            EditorUtility.SetDirty(alan);
        }
        catch (Exception e)
        {
            Debug.LogWarning("ARTCI: Işınlanma alanı eklenemedi (" + zemin.name + "): " + e.Message);
        }
    }

    static UnityEventBase XriOlayi(Component c, string ad)
    {
        PropertyInfo p = c.GetType().GetProperty(ad);
        return p != null ? p.GetValue(c, null) as UnityEventBase : null;
    }

    /// "XR Simple Interactable" ekler; VR'da seçilince verilen işlem çağrılır.
    static bool VrSecimBagla(GameObject nesne, UnityAction islem)
    {
        Type tip = XriTipi(
            "UnityEngine.XR.Interaction.Toolkit.Interactables.XRSimpleInteractable",
            "UnityEngine.XR.Interaction.Toolkit.XRSimpleInteractable");
        if (tip == null || nesne == null) return false;
        try
        {
            Component c = nesne.GetComponent(tip);
            if (c == null) c = nesne.AddComponent(tip);
            UnityEventBase olay = XriOlayi(c, "selectEntered");
            if (olay == null) return false;
            UnityEventTools.AddVoidPersistentListener(olay, islem);
            EditorUtility.SetDirty(c);
            return true;
        }
        catch (Exception e)
        {
            Debug.LogWarning("ARTCI: VR seçimi bağlanamadı (" + nesne.name + "): " + e.Message);
            return false;
        }
    }

    /// "XR Grab Interactable" ekler: tutunca Alindi, bırakınca Birakildi,
    /// tetiğe basınca KullanBasla, tetiği bırakınca KullanBitir çağrılır.
    static bool VrTutmaBagla(ElAleti alet)
    {
        Type tip = XriTipi(
            "UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable",
            "UnityEngine.XR.Interaction.Toolkit.XRGrabInteractable");
        if (tip == null || alet == null) return false;
        try
        {
            Component c = alet.gameObject.GetComponent(tip);
            if (c == null) c = alet.gameObject.AddComponent(tip);

            // Uzaktan ışınla ele çekme kapalı: oyuncu yaklaşıp fiziksel olarak tutmalı.
            if (alet.GetComponent<YakinTutmaFiltresi>() == null) alet.gameObject.AddComponent<YakinTutmaFiltresi>();

            PropertyInfo uzak = tip.GetProperty("farAttachMode");
            if (uzak != null && uzak.PropertyType.IsEnum)
                uzak.SetValue(c, Enum.Parse(uzak.PropertyType, "DeferToInteractor"), null);

            PropertyInfo hareket = tip.GetProperty("movementType");
            if (hareket != null && hareket.PropertyType.IsEnum)
                hareket.SetValue(c, Enum.Parse(hareket.PropertyType, "VelocityTracking"), null);

            PropertyInfo dinamik = tip.GetProperty("useDynamicAttach");
            if (dinamik != null && dinamik.PropertyType == typeof(bool))
                dinamik.SetValue(c, false, null);

            Transform tutma = alet.transform.Find("TutmaNoktasi");
            PropertyInfo tutmaProp = tip.GetProperty("attachTransform");
            if (tutma != null && tutmaProp != null)
                tutmaProp.SetValue(c, tutma, null);

            UnityEventBase secildi = XriOlayi(c, "selectEntered");
            UnityEventBase birakildi = XriOlayi(c, "selectExited");
            UnityEventBase etkin = XriOlayi(c, "activated");
            UnityEventBase etkinDegil = XriOlayi(c, "deactivated");
            if (secildi == null || birakildi == null || etkin == null || etkinDegil == null) return false;
            UnityEventTools.AddVoidPersistentListener(secildi, alet.Alindi);
            UnityEventTools.AddVoidPersistentListener(birakildi, alet.Birakildi);
            UnityEventTools.AddVoidPersistentListener(etkin, alet.KullanBasla);
            UnityEventTools.AddVoidPersistentListener(etkinDegil, alet.KullanBitir);
            EditorUtility.SetDirty(c);
            return true;
        }
        catch (Exception e)
        {
            Debug.LogWarning("ARTCI: VR tutma bağlanamadı (" + alet.name + "): " + e.Message);
            return false;
        }
    }

    /// L-demir ve afet çantası eşyalarını VR'da sadece yakından fiziksel tutulabilir yapar.
    static bool VrFizikselNesneBagla(GameObject nesne)
    {
        Type tip = XriTipi(
            "UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable",
            "UnityEngine.XR.Interaction.Toolkit.XRGrabInteractable");
        if (tip == null || nesne == null) return false;
        try
        {
            Component c = nesne.GetComponent(tip);
            if (c == null) c = nesne.AddComponent(tip);
            if (nesne.GetComponent<YakinTutmaFiltresi>() == null) nesne.AddComponent<YakinTutmaFiltresi>();
            PropertyInfo uzak = tip.GetProperty("farAttachMode");
            if (uzak != null && uzak.PropertyType.IsEnum)
                uzak.SetValue(c, Enum.Parse(uzak.PropertyType, "DeferToInteractor"), null);
            PropertyInfo hareket = tip.GetProperty("movementType");
            if (hareket != null && hareket.PropertyType.IsEnum)
                hareket.SetValue(c, Enum.Parse(hareket.PropertyType, "VelocityTracking"), null);
            Transform tutma = nesne.transform.Find("TutmaNoktasi");
            PropertyInfo tutmaProp = tip.GetProperty("attachTransform");
            if (tutma != null && tutmaProp != null) tutmaProp.SetValue(c, tutma, null);
            EditorUtility.SetDirty(c);
            return true;
        }
        catch (Exception e)
        {
            Debug.LogWarning("ARTCI: VR fiziksel nesne bağlanamadı (" + nesne.name + "): " + e.Message);
            return false;
        }
    }
}
