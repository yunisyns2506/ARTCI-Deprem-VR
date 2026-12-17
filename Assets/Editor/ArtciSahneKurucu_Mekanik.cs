// =====================================================================
//  ARTÇI — Fiziksel mekaniklerin kurulumu
//  (söndürücü, yangın, matkap, L demir, devrilen mobilya, kapı, vana)
// =====================================================================

using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

public static partial class ArtciSahneKurucu
{
    static Material Celik() { return Duz("Celik", new Color(0.62f, 0.63f, 0.65f), 0.72f, 1f); }
    static Material Galvaniz() { return Duz("Galvaniz", new Color(0.70f, 0.71f, 0.72f), 0.60f, 0.9f); }

    // =================================================================
    //  Yangın söndürücü
    // =================================================================
    static Sondurucu GercekSondurucuKur(Vector3 konum, float yAci, bool duvarda, Transform grup)
    {
        GameObject kok = new GameObject("YanginSondurucu");
        Transform k = kok.transform;
        k.SetParent(grup, false);
        k.position = konum;
        k.rotation = Quaternion.Euler(0f, yAci, 0f);

        ModelParcasi("Model_SondurucuParca_Govde", k, Vector3.zero);
        GameObject pim = ModelParcasi("Model_SondurucuParca_Pim", k, new Vector3(0f, 0.622f, -0.023f));
        GameObject kol = ModelParcasi("Model_SondurucuParca_Kol", k, new Vector3(0f, 0.62f, 0.013f));
        GameObject lule = ModelParcasi("Model_SondurucuParca_Lule", k, new Vector3(0f, 0.262f, 0.109f));

        CapsuleCollider govde = kok.AddComponent<CapsuleCollider>();
        govde.center = new Vector3(0f, 0.27f, -0.02f); govde.height = 0.54f; govde.radius = 0.084f;
        BoxCollider bas = kok.AddComponent<BoxCollider>();
        bas.center = new Vector3(0f, 0.585f, -0.04f); bas.size = new Vector3(0.05f, 0.11f, 0.22f);
        Rigidbody rb = kok.AddComponent<Rigidbody>();
        rb.mass = 9f;
        rb.centerOfMass = new Vector3(0f, 0.25f, -0.02f);
        rb.isKinematic = duvarda;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;

        Sondurucu s = kok.AddComponent<Sondurucu>();
        s.ad = "Yangın söndürücüyü";
        s.kisaAd = "Söndürücü";
        s.ikiElli = true;
        s.pim = pim.transform;
        s.kol = kol.transform;
        s.lule = lule.transform;
        s.hortumBasi = Bos("HortumBasi", k, new Vector3(0f, 0.597f, 0.060f), Quaternion.identity);
        s.uc = Bos("Uc", lule.transform, new Vector3(0f, -0.192f, 0f), Quaternion.LookRotation(Vector3.down, Vector3.forward));
        s.pimTutamak = TutamakYap(pim, new Vector3(0.05f, 0.03f, 0f), new Vector3(0.07f, 0.07f, 0.03f));
        s.luleTutamak = TutamakYap(lule, new Vector3(0f, -0.08f, 0f), new Vector3(0.07f, 0.24f, 0.07f));
        s.pimTutamak.enFazlaMesafe = 0.10f;
        s.luleTutamak.enFazlaMesafe = 0.18f;
        // El lüleyi gövdesinden kavrar; başparmak püskürtme yönüne bakar.
        s.luleSapi = Bos("LuleSapi", lule.transform, new Vector3(0f, -0.085f, 0f), Quaternion.LookRotation(Vector3.forward, Vector3.down));
        s.luleTutamak.sap = s.luleSapi;
        s.pimVurgu = VurguKabugu(pim);
        s.luleVurgu = VurguKabugu(lule);

        Transform tutma = Bos("TutmaNoktasi", k, new Vector3(0f, 0.612f, -0.085f), Quaternion.identity);
        Tutulur(kok, tutma, govde, bas);
        kok.GetComponent<YakinTutmaFiltresi>().tekEl = true;
        kok.AddComponent<CarpmaHasari>().carpan = 0f;

        GameObject h = new GameObject("Hortum");
        h.transform.SetParent(k, false);
        h.AddComponent<MeshFilter>();
        h.AddComponent<MeshRenderer>().sharedMaterial = Duz("Kaucuk", new Color(0.035f, 0.035f, 0.037f), 0.42f);
        Hortum ht = h.AddComponent<Hortum>();
        ht.bas = s.hortumBasi;
        ht.son = Bos("HortumGirisi", lule.transform, new Vector3(0f, 0.004f, 0f), Quaternion.LookRotation(Vector3.up, Vector3.forward));
        ht.uzunluk = 0.62f;
        s.hortumBoyu = 0.54f;

        // Toz jeti: dar ve hızlı çıkar, havada yavaşlayıp buluta döner.
        Material toz = BulutMat("Toz", new Color(0.93f, 0.92f, 0.86f, 1f));
        ParticleSystem jet = BulutSistemi("Jet", s.uc, Vector3.zero, toz, 0.7f, 1.35f, 12f, 14.5f, 0.05f, 0.09f, 12f, 210f, 0.95f, 420);
        jet.transform.localRotation = Quaternion.identity;
        var sk = jet.shape; sk.shapeType = ParticleSystemShapeType.Cone; sk.angle = 4.5f; sk.radius = 0.006f;
        var li = jet.limitVelocityOverLifetime; li.enabled = true; li.limit = 0.6f; li.dampen = 0.11f;
        var ana = jet.main; ana.gravityModifier = 0.10f;
        var cr = jet.collision; cr.enabled = true; cr.type = ParticleSystemCollisionType.World; cr.quality = ParticleSystemCollisionQuality.Medium;
        cr.bounce = 0.12f; cr.dampen = 0.75f; cr.lifetimeLoss = 0.25f; cr.radiusScale = 0.15f;
        // Lülenin ağzından itibaren görünür; uzaklaştıkça seyrelir.
        var jc = jet.colorOverLifetime;
        Gradient jg = new Gradient();
        jg.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0.55f, 0f), new GradientAlphaKey(0.9f, 0.05f), new GradientAlphaKey(0.5f, 0.4f), new GradientAlphaKey(0f, 1f) });
        jc.color = jg;
        s.jet = jet;

        // Çarptığı yerde kabaran bulut ve yüzeyde kalan toz lekesi (Emit ile verilir).
        ParticleSystem bulut = BulutSistemi("Bulut", k, Vector3.zero, toz, 1.8f, 3.6f, 0f, 0.2f, 0.20f, 0.36f, 3.6f, 0f, 0.62f, 160);
        var bl = bulut.limitVelocityOverLifetime; bl.enabled = true; bl.limit = 0.12f; bl.dampen = 0.08f;
        var ba = bulut.main; ba.gravityModifier = 0.015f;
        s.bulut = bulut;

        ParticleSystem iz = BulutSistemi("TozIzi", k, Vector3.zero, BulutMat("TozIzi", new Color(0.90f, 0.89f, 0.83f, 1f)), 400f, 500f, 0f, 0f, 0.2f, 0.2f, 1f, 0f, 0.55f, 900);
        var ia = iz.main; ia.startRotation3D = true;
        var ib = iz.sizeOverLifetime; ib.enabled = false;
        var ic = iz.colorOverLifetime; ic.enabled = false;
        var id = iz.rotationOverLifetime; id.enabled = false;
        ParticleSystemRenderer ir = iz.GetComponent<ParticleSystemRenderer>();
        ir.renderMode = ParticleSystemRenderMode.Mesh;
        ir.mesh = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
        ir.alignment = ParticleSystemRenderSpace.World;
        ir.sortingFudge = 5f;
        s.iz = iz;
        return s;
    }

    // =================================================================
    //  Yangın
    // =================================================================
    struct Yakit
    {
        public Vector3 k; public YakitTuru tur; public float boy;
        public Yakit(Vector3 k, YakitTuru tur, float boy) { this.k = k; this.tur = tur; this.boy = boy; }
    }

    static AtesAlani GercekYanginKur(string ad, Transform grup, Vector3 oda0, Vector3 oda1, params Yakit[] yakitlar)
    {
        GameObject kok = new GameObject(ad);
        kok.transform.SetParent(grup, false);
        Vector3 orta = Vector3.zero;
        for (int i = 0; i < yakitlar.Length; i++) orta += yakitlar[i].k / yakitlar.Length;
        kok.transform.position = orta;
        AtesAlani a = kok.AddComponent<AtesAlani>();

        for (int i = 0; i < yakitlar.Length; i++)
        {
            GameObject h = new GameObject("Hucre_" + i);
            h.transform.SetParent(kok.transform, false);
            h.transform.position = yakitlar[i].k;
            AtesHucresi c = h.AddComponent<AtesHucresi>();
            c.yakit = yakitlar[i].tur;
            c.alevBoyu = yakitlar[i].boy;
            c.alevKok = Bos("Alev", h.transform, Vector3.zero, Quaternion.identity);
            AlevSistemi("Alev_A", c.alevKok, AlevMat("Alev_A", "T_Alev_A", 3.2f), 2.4f, new Vector2(0.98f, 1.45f), 0.16f);
            AlevSistemi("Alev_B", c.alevKok, AlevMat("Alev_B", "T_Alev_B", 2.6f), 1.5f, new Vector2(0.72f, 1.20f), 0.24f);
            if (i % 3 == 0) KivilcimSistemi(c.alevKok);
            c.isMalzemesi = IsMat();
        }

        a.isiklar = new Light[2];
        for (int i = 0; i < 2; i++)
        {
            Light l = new GameObject("AtesIsigi_" + i).AddComponent<Light>();
            l.transform.SetParent(kok.transform, false);
            l.type = LightType.Point;
            l.color = i == 0 ? new Color(1f, 0.50f, 0.17f) : new Color(1f, 0.36f, 0.09f);
            l.range = i == 0 ? 6.5f : 3f;
            l.intensity = i == 0 ? 0.70f : 0.25f;
            l.shadows = i == 0 ? LightShadows.Soft : LightShadows.None;
            l.enabled = false;
            a.isiklar[i] = l;
        }

        ParticleSystem d = BulutSistemi("Duman", kok.transform, Vector3.up * 0.5f, DumanMat(), 2.6f, 4.2f, 0.5f, 1.1f, 0.25f, 0.45f, 4.2f, 16f, 0.42f, 160);
        d.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
        var ds = d.shape; ds.shapeType = ParticleSystemShapeType.Cone; ds.angle = 12f; ds.radius = 0.16f;
        var dc = d.collision; dc.enabled = true; dc.type = ParticleSystemCollisionType.World; dc.quality = ParticleSystemCollisionQuality.Medium;
        dc.bounce = 0f; dc.dampen = 0.15f; dc.radiusScale = 0.2f;
        a.duman = d;
        a.dumanKatmani = DumanKatmaniKur(ad + "_Tavan", oda0, oda1, kok.transform);
        return a;
    }

    static Material AlevMat(string ad, string doku, float guc)
    {
        string yol = "Assets/Materials/M_" + ad + ".mat", dy = "Assets/Models/ARTCI/Alev/" + doku + ".png";
        TextureImporter ti = AssetImporter.GetAtPath(dy) as TextureImporter;
        if (ti != null && (ti.wrapMode != TextureWrapMode.Clamp || ti.maxTextureSize < 2048))
        {
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.alphaIsTransparency = true;
            ti.maxTextureSize = 2048;
            ti.textureCompression = TextureImporterCompression.CompressedHQ;
            ti.SaveAndReimport();
        }
        Material m = AssetDatabase.LoadAssetAtPath<Material>(yol);
        bool yeni = m == null;
        if (yeni) m = new Material(Shader.Find("ARTCI/Alev"));
        m.SetTexture("_MainTex", AssetDatabase.LoadAssetAtPath<Texture2D>(dy));
        m.SetFloat("_Guc", guc);
        if (yeni) AssetDatabase.CreateAsset(m, yol); else EditorUtility.SetDirty(m);
        return m;
    }

    /// Yanan yüzeyde biriken is lekesi (oyunda AtesHucresi koyulaştırır).
    static Material IsMat()
    {
        Material m = BulutMat("Is", new Color(0.012f, 0.010f, 0.009f, 1f));
        m.shader = Shader.Find("Universal Render Pipeline/Unlit");
        m.DisableKeyword("_SOFTPARTICLES_ON");
        m.renderQueue = (int)RenderQueue.Transparent - 20;
        return m;
    }

    /// Üst üste binen 60 karelik alevler: her biri bir kez oynar, yumuşakça belirip kaybolur.
    static void AlevSistemi(string ad, Transform ebeveyn, Material m, float oran, Vector2 boy, float yayilim)
    {
        GameObject g = new GameObject(ad);
        g.transform.SetParent(ebeveyn, false);
        ParticleSystem ps = g.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var a = ps.main;
        a.playOnAwake = false;
        a.loop = true;
        a.startLifetime = new ParticleSystem.MinMaxCurve(1.7f, 2.1f);
        a.startSpeed = 0f;
        a.startSize3D = true;
        a.startSizeX = new ParticleSystem.MinMaxCurve(boy.x * 0.85f, boy.x * 1.15f);
        a.startSizeY = new ParticleSystem.MinMaxCurve(boy.y * 0.80f, boy.y * 1.15f);
        a.startSizeZ = 1f;
        a.simulationSpace = ParticleSystemSimulationSpace.Local;
        a.scalingMode = ParticleSystemScalingMode.Hierarchy;
        a.maxParticles = 10;
        a.prewarm = false;
        var y = ps.emission; y.rateOverTime = oran;
        var s = ps.shape; s.enabled = true; s.shapeType = ParticleSystemShapeType.Box; s.scale = new Vector3(yayilim * 2f, 0.01f, yayilim * 0.8f);
        var k = ps.textureSheetAnimation;
        k.enabled = true; k.mode = ParticleSystemAnimationMode.Grid; k.numTilesX = 15; k.numTilesY = 4;
        k.animation = ParticleSystemAnimationType.WholeSheet;
        k.frameOverTime = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0f, 1f, 1f));
        var c = ps.colorOverLifetime; c.enabled = true;
        Gradient gr = new Gradient();
        gr.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.16f), new GradientAlphaKey(1f, 0.72f), new GradientAlphaKey(0f, 1f) });
        c.color = gr;
        ParticleSystemRenderer r = g.GetComponent<ParticleSystemRenderer>();
        r.renderMode = ParticleSystemRenderMode.VerticalBillboard;
        r.pivot = new Vector3(0f, 0.43f, 0f);
        r.flip = new Vector3(0.5f, 0f, 0f);
        r.sharedMaterial = m;
        r.shadowCastingMode = ShadowCastingMode.Off;
        r.maxParticleSize = 5f;
        r.SetActiveVertexStreams(new System.Collections.Generic.List<ParticleSystemVertexStream> {
            ParticleSystemVertexStream.Position, ParticleSystemVertexStream.Color, ParticleSystemVertexStream.UV,
            ParticleSystemVertexStream.UV2, ParticleSystemVertexStream.AnimBlend });
    }

    static void KivilcimSistemi(Transform ebeveyn)
    {
        GameObject g = new GameObject("Kivilcim");
        g.transform.SetParent(ebeveyn, false);
        g.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
        ParticleSystem ps = g.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var a = ps.main;
        a.playOnAwake = false; a.loop = true;
        a.startLifetime = new ParticleSystem.MinMaxCurve(0.7f, 1.8f);
        a.startSpeed = new ParticleSystem.MinMaxCurve(0.5f, 1.3f);
        a.startSize = new ParticleSystem.MinMaxCurve(0.004f, 0.010f);
        a.gravityModifier = -0.06f;
        a.simulationSpace = ParticleSystemSimulationSpace.World;
        a.scalingMode = ParticleSystemScalingMode.Shape;
        a.maxParticles = 40;
        var y = ps.emission; y.rateOverTime = 7f;
        var s = ps.shape; s.shapeType = ParticleSystemShapeType.Cone; s.angle = 14f; s.radius = 0.12f;
        var n = ps.noise; n.enabled = true; n.strength = 0.35f; n.frequency = 1.4f; n.quality = ParticleSystemNoiseQuality.Low;
        var b = ps.sizeOverLifetime; b.enabled = true; b.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.1f));
        ParticleSystemRenderer r = g.GetComponent<ParticleSystemRenderer>();
        Material m = Duz("Kivilcim", new Color(1f, 0.45f, 0.10f), 0f);
        Parlat(m, new Color(9f, 3.2f, 0.6f));
        r.sharedMaterial = m;
        r.shadowCastingMode = ShadowCastingMode.Off;
    }

    static Material DumanMat() { return BulutMat("Duman", new Color(0.11f, 0.105f, 0.10f, 1f)); }

    static DumanKatmani DumanKatmaniKur(string ad, Vector3 oda0, Vector3 oda1, Transform grup)
    {
        GameObject g = new GameObject(ad);
        g.transform.SetParent(grup, true);
        g.transform.position = (oda0 + oda1) * 0.5f;
        BoxCollider b = g.AddComponent<BoxCollider>();
        b.size = oda1 - oda0;
        b.isTrigger = true;
        DumanKatmani k = g.AddComponent<DumanKatmani>();
        float alan = (oda1.x - oda0.x) * (oda1.z - oda0.z);
        ParticleSystem p = BulutSistemi("Katman", g.transform, Vector3.zero, DumanMat(),
            6f, 9f, 0f, 0.08f, 0.9f, 1.4f, 1.6f, Mathf.Clamp(alan * 1.1f, 6f, 18f), 0.50f, 170);
        var s = p.shape; s.shapeType = ParticleSystemShapeType.Box; s.scale = b.size;
        var n = p.noise; n.enabled = true; n.strength = 0.10f; n.frequency = 0.25f; n.quality = ParticleSystemNoiseQuality.Low;
        k.gorsel = p;
        return k;
    }

    // =================================================================
    //  Elde taşınan eşyalar
    // =================================================================
    /// Yerinde duran, sarsıntıda düşebilen eşya (model sınırlarına oturan kutu + fizik).
    static GameObject Esya(string model, Vector3 konum, float yAci, float kutle, Transform grup, bool hasarli = true)
    {
        GameObject g = EkModel(model.Replace("Model_", ""), model, konum, yAci, grup);
        if (g == null) return null;
        BicimeOturt(g, model);
        Rigidbody r = g.AddComponent<Rigidbody>();
        r.mass = kutle;
        r.interpolation = RigidbodyInterpolation.Interpolate;
        sarsilacaklar.Add(r);
        if (hasarli) g.AddComponent<CarpmaHasari>();
        string[] ad;
        if (kutle <= 12f && esyaAdlari.TryGetValue(model, out ad)) ElleTasinir(g, ad[0], ad[1], kutle > 5.5f, model.Contains("Sandalye"));
        return g;
    }

    /// Elle kaldırılıp taşınabilen eşya.
    static ElNesnesi TasinirEsya(string model, string ad, Vector3 konum, float yAci, float kutle, Transform grup)
    {
        GameObject g = Esya(model, konum, yAci, kutle, grup);
        ElNesnesi e = g.GetComponent<ElNesnesi>();
        e.ad = ad;
        return e;
    }

    static AkuluMatkap MatkapKur(Vector3 konum, float yAci, Transform grup)
    {
        GameObject kok = new GameObject("Matkap");
        kok.transform.SetParent(grup, false);
        kok.transform.position = konum;
        kok.transform.rotation = Quaternion.Euler(0f, yAci, 0f);
        ModelParcasi("Model_Matkap", kok.transform, Vector3.zero);
        BoxCollider a = kok.AddComponent<BoxCollider>();
        a.center = new Vector3(0f, 0.155f, 0f); a.size = new Vector3(0.18f, 0.06f, 0.05f);
        BoxCollider b = kok.AddComponent<BoxCollider>();
        b.center = new Vector3(-0.052f, 0.065f, 0f); b.size = new Vector3(0.075f, 0.13f, 0.05f);
        Rigidbody r = kok.AddComponent<Rigidbody>();
        r.mass = 1.4f;
        r.interpolation = RigidbodyInterpolation.Interpolate;
        AkuluMatkap m = kok.AddComponent<AkuluMatkap>();
        m.ad = "Akülü matkabı";
        m.kisaAd = "Matkap";
        Quaternion ileri = Quaternion.LookRotation(Vector3.right);
        m.uc = Bos("Uc", kok.transform, new Vector3(0.112f, 0.1585f, 0f), ileri);
        m.elKonumu = new Vector3(0.20f, -0.33f, 0.46f);
        m.elAcisi = new Vector3(0f, -90f, 0f);
        // Vida ucu (bit): mandrenle birlikte döner.
        Transform mandren = Bos("Mandren", kok.transform, new Vector3(0.088f, 0.1585f, 0f), ileri);
        ArtciYapi y = new ArtciYapi("Bit", mandren, false);
        Vector3[,] p = new Vector3[3, 6];
        for (int i = 0; i < 3; i++)
            for (int k = 0; k < 6; k++)
            {
                float ac = k * Mathf.PI / 3f, c = i == 2 ? 0.0012f : 0.0032f;
                p[i, k] = new Vector3(Mathf.Cos(ac) * c, Mathf.Sin(ac) * c, i == 0 ? 0f : i == 1 ? 0.018f : 0.024f);
            }
        y.Izgara(Celik(), p, true, Vector2.one, true);
        y.Bitir(true);
        m.mandren = mandren;
        Tutulur(kok, Bos("TutmaNoktasi", kok.transform, new Vector3(-0.040f, 0.10f, 0f), ileri), a, b);
        return m;
    }

    /// L demir ağı: köşe orijinde; bir kanat X boyunca duvarda, öbürü +Z boyunca mobilyanın yanında. yon: -1 aynalı.
    static void LDemirAgi(Transform ebeveyn, float yon, Material m)
    {
        ArtciYapi y = new ArtciYapi("L_Demir", ebeveyn, false);
        float x0 = yon > 0f ? 0f : -0.075f, x1 = yon > 0f ? 0.075f : 0f;
        y.Kutu(m, new Vector3(x0, -0.018f, 0f), new Vector3(x1, 0.018f, 0.004f), 0.0012f);
        y.Kutu(m, new Vector3(yon > 0f ? 0f : -0.004f, -0.018f, 0f), new Vector3(yon > 0f ? 0.004f : 0f, 0.018f, 0.098f), 0.0012f);
        y.Boru(m, 0.0025f, 6, new Vector3(yon * 0.003f, 0f, 0.028f), new Vector3(yon * 0.028f, 0f, 0.003f));
        y.Bitir(true);
    }

    static LDemir LDemirKur(Vector3 konum, float yAci, Transform grup)
    {
        GameObject g = new GameObject("L_Demir");
        g.transform.SetParent(grup, false);
        g.transform.position = konum;
        g.transform.rotation = Quaternion.Euler(0f, yAci, 0f);
        LDemirAgi(Bos("Gorsel", g.transform, new Vector3(-0.03f, 0f, -0.03f), Quaternion.identity), 1f, Galvaniz());
        BoxCollider b = g.AddComponent<BoxCollider>();
        b.size = new Vector3(0.078f, 0.036f, 0.078f);
        b.center = new Vector3(0.008f, 0f, 0.008f);
        Rigidbody r = g.AddComponent<Rigidbody>();
        r.mass = 0.12f;
        r.interpolation = RigidbodyInterpolation.Interpolate;
        LDemir l = g.AddComponent<LDemir>();
        l.ad = "L demiri";
        l.kisaAd = "L demir";
        l.solda = true;
        l.elKonumu = new Vector3(-0.20f, -0.16f, 0.42f);
        l.elAcisi = new Vector3(-50f, 20f, 0f);
        Tutulur(g, null, b);
        return l;
    }

    static Vida VidaKur(Transform ebeveyn, Vector3 yerel, Vector3 yon)
    {
        Transform g = Bos("Vida", ebeveyn, yerel, Quaternion.LookRotation(yon, Vector3.up));
        Transform d = Bos("Govde", g, Vector3.zero, Quaternion.identity);
        ArtciYapi y = new ArtciYapi("VidaAgi", d, false);
        Material m = Duz("Vida", new Color(0.78f, 0.66f, 0.38f), 0.66f, 1f), koyu = Duz("VidaYuvasi", new Color(0.05f, 0.05f, 0.05f), 0.2f);
        float[] r = { 0f, 0.0058f, 0.0062f, 0.0026f, 0.0024f, 0.0002f }, z = { -0.0030f, -0.0026f, -0.0016f, 0.0012f, 0.026f, 0.032f };
        Vector3[,] p = new Vector3[6, 12];
        for (int i = 0; i < 6; i++)
            for (int k = 0; k < 12; k++) p[i, k] = new Vector3(Mathf.Cos(k * Mathf.PI / 6f) * r[i], Mathf.Sin(k * Mathf.PI / 6f) * r[i], z[i]);
        y.Izgara(m, p, true, Vector2.one, true);
        y.KutuM(koyu, new Vector3(0f, 0f, -0.0029f), new Vector3(0.0070f, 0.0016f, 0.0008f));
        y.KutuM(koyu, new Vector3(0f, 0f, -0.0029f), new Vector3(0.0016f, 0.0070f, 0.0008f));
        y.Bitir(true);
        Vida v = g.gameObject.AddComponent<Vida>();
        v.govde = d;
        d.localPosition = Vector3.back * v.disarida;
        return v;
    }

    /// Duvara dayalı yüksek mobilya (arkası yerel -Z). demirY: L demirin yüksekliği. kayma: modelin yan panelinin içeride kalma payı.
    static DevrilenMobilya DevrilirMobilya(string model, string ad, Vector3 konum, float yAci, float kutle, float demirY, float kayma, Transform grup)
    {
        GameObject g = EkModel(ad, model, konum, yAci, grup);
        Bounds b = g.GetComponent<MeshFilter>().sharedMesh.bounds;
        BoxCollider c = g.AddComponent<BoxCollider>();
        c.center = b.center; c.size = b.size;
        Rigidbody r = g.AddComponent<Rigidbody>();
        r.mass = kutle;
        r.isKinematic = true;
        r.centerOfMass = new Vector3(0f, b.size.y * 0.55f, b.center.z);
        g.AddComponent<CarpmaHasari>().carpan = 1.3f;
        DevrilenMobilya m = g.AddComponent<DevrilenMobilya>();
        m.ad = ad;
        m.govde = r;
        m.devrilmeYonu = g.transform.forward;

        Material hayalet = Saydam("Kalip", new Color(0.35f, 0.85f, 1f, 0.35f), 0.2f, false);
        Parlat(hayalet, new Color(0.10f, 0.45f, 0.60f));
        m.noktalar = new MobilyaSabitleme[2];
        for (int i = 0; i < 2; i++)
        {
            float yon = i == 0 ? 1f : -1f;
            // Nokta duvarda kalır: mobilya devrilse de demir duvara bağlı görünür.
            Transform n = Bos("Sabitleme_" + (yon > 0f ? "A" : "B"), grup, Vector3.zero, Quaternion.identity);
            n.position = g.transform.TransformPoint(new Vector3(yon > 0f ? b.max.x - kayma : b.min.x + kayma, demirY, b.min.z - 0.012f));
            n.rotation = g.transform.rotation;
            MobilyaSabitleme s = n.gameObject.AddComponent<MobilyaSabitleme>();
            s.mobilya = m;
            s.takili = Bos("Takili", n, Vector3.zero, Quaternion.identity).gameObject;
            s.kalip = Bos("Kalip", n, Vector3.zero, Quaternion.identity).gameObject;
            LDemirAgi(s.takili.transform, yon, Galvaniz());
            LDemirAgi(s.kalip.transform, yon, hayalet);
            s.vidalar = new[]
            {
                VidaKur(s.takili.transform, new Vector3(yon * 0.052f, 0f, 0.004f), Vector3.back),
                VidaKur(s.takili.transform, new Vector3(yon * 0.004f, 0f, 0.074f), Vector3.left * yon)
            };
            s.takili.SetActive(false);
            s.kalip.SetActive(false);
            m.noktalar[i] = s;
        }
        return m;
    }

    // =================================================================
    //  Kapı ve vana
    // =================================================================
    /// Kapı modelinin çok koyu ahşabını ceviz tonuna açar (dokusu ve kolu aynı kalır).
    static void AcikCeviz(GameObject g)
    {
        foreach (MeshRenderer r in g.GetComponentsInChildren<MeshRenderer>())
        {
            Material[] m = r.sharedMaterials;
            for (int i = 0; i < m.Length; i++)
            {
                if (m[i] == null || !m[i].name.StartsWith("MM_Kapi")) continue;
                string yol = "Assets/Materials/Yuzey/MY_" + m[i].name + "_Ceviz.mat";
                Material c = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(yol);
                if (c == null) { c = new Material(m[i]); UnityEditor.AssetDatabase.CreateAsset(c, yol); }
                c.CopyPropertiesFromMaterial(m[i]);
                c.SetColor("_BaseColor", new Color(1.75f, 1.5f, 1.25f));
                UnityEditor.EditorUtility.SetDirty(c);
                m[i] = c;
            }
            r.sharedMaterials = m;
        }
    }

    /// yon: kapı duvarının açısı (0: X boyunca, 90: Z boyunca). mentese: +1 / -1. ac: +1 yerel +Z'ye, -1 yerel -Z'ye açılır.
    static DonerKol GercekKapi(string ad, Vector3 konum, float yon, float mentese, float ac, float baslangic, Transform grup)
    {
        GameObject kasa = EkModel(ad + "_Kasa", "Model_Kapi_Kasa", konum, yon, grup);
        ArtciYapi.Duragan(kasa);
        AcikCeviz(kasa);
        GameObject g = new GameObject(ad);
        g.transform.SetParent(grup, false);
        Quaternion q = Quaternion.Euler(0f, yon, 0f);
        g.transform.position = konum + q * new Vector3(0.425f * mentese, 0f, 0f);
        g.transform.rotation = q * Quaternion.Euler(0f, mentese > 0f ? 0f : 180f, 0f);
        AcikCeviz(ModelParcasi("Model_Kapi_Kanat", g.transform, Vector3.zero));
        BoxCollider b = g.AddComponent<BoxCollider>();
        b.center = new Vector3(-0.425f, 1.02f, 0f); b.size = new Vector3(0.84f, 2.03f, 0.045f);
        g.AddComponent<Rigidbody>().isKinematic = true;
        DonerKol d = g.AddComponent<DonerKol>();
        d.eksen = Vector3.up;
        d.sonAci = 92f * ac * mentese;
        d.oran = baslangic;
        d.uclaraOtur = false;
        d.otomatikHiz = 1.6f;
        d.ipucuBasta = "Kapıyı aç";
        d.ipucuSonda = "Kapıyı kapat";
        GameObject t = Bos("Kol", g.transform, new Vector3(-0.77f, 1.02f, 0f), Quaternion.identity).gameObject;
        d.tutamak = TutamakYap(t, Vector3.zero, new Vector3(0.17f, 0.09f, 0.20f));
        d.tutamak.enFazlaMesafe = 0.10f;
        return d;
    }

    /// Doğal gaz küresel vanası. Boru yerel Y boyunca; sarı kol boruya paralelken açıktır. +Z odaya bakar.
    static DonerKol GazVanasiKur(Vector3 konum, float yAci, Transform grup)
    {
        Transform k = Bos("GazVanasi", grup, Vector3.zero, Quaternion.identity);
        k.position = konum;
        k.rotation = Quaternion.Euler(0f, yAci, 0f);
        Material pirinc = Duz("Pirinc", new Color(0.80f, 0.64f, 0.34f), 0.72f, 1f), sari = GazSarisi();
        ArtciYapi y = new ArtciYapi("VanaGovde", k, false);
        y.Torna(pirinc, new Vector3(0f, -0.045f, 0f), 16, 1f, new Vector2(0f, 0f), new Vector2(0.017f, 0f), new Vector2(0.017f, 0.018f), new Vector2(0.013f, 0.022f),
            new Vector2(0.021f, 0.034f), new Vector2(0.023f, 0.045f), new Vector2(0.021f, 0.056f), new Vector2(0.013f, 0.068f), new Vector2(0.017f, 0.072f),
            new Vector2(0.017f, 0.090f), new Vector2(0f, 0.090f));
        y.Boru(pirinc, 0.007f, 10, new Vector3(0f, 0f, 0.015f), new Vector3(0f, 0f, 0.036f));
        y.Bitir(true);
        Transform kol = Bos("Kol", k, new Vector3(0f, 0f, 0.036f), Quaternion.identity);
        ArtciYapi z = new ArtciYapi("KolAgi", kol, false);
        z.Kutu(sari, new Vector3(-0.011f, -0.014f, 0f), new Vector3(0.011f, 0.115f, 0.005f), 0.002f);
        z.KutuM(sari, new Vector3(0f, 0.080f, 0.006f), new Vector3(0.020f, 0.070f, 0.010f), 0.004f);
        z.Boru(Celik(), 0.006f, 6, new Vector3(0f, 0f, 0.002f), new Vector3(0f, 0f, 0.010f));
        z.Bitir(true);
        DonerKol d = KolYap(kol, k, Vector3.forward, -90f, "Gaz vanasını kapat", "Gaz vanasını aç",
            new Vector3(0f, 0.06f, 0.005f), new Vector3(0.06f, 0.16f, 0.05f), new Vector3(0f, 0.03f, 0.02f), new Vector3(0.16f, 0.26f, 0.06f));
        return d;
    }

    static Material GazSarisi() { return Duz("GazSarisi", new Color(0.93f, 0.68f, 0.06f), 0.55f); }

    /// Döner kol bileşenlerini ekler: VR tutamağı (kolun üstünde) ve masaüstü ışını için sabit kutu (gövdede).
    static DonerKol KolYap(Transform kol, Transform govde, Vector3 eksen, float sonAci, string basta, string sonda,
        Vector3 tutMerkez, Vector3 tutBoyut, Vector3 kutuMerkez, Vector3 kutuBoyut)
    {
        DonerKol d = kol.gameObject.AddComponent<DonerKol>();
        d.eksen = eksen;
        d.sonAci = sonAci;
        d.ipucuBasta = basta;
        d.ipucuSonda = sonda;
        d.tutamak = TutamakYap(kol.gameObject, tutMerkez, tutBoyut);
        BoxCollider c = govde.gameObject.AddComponent<BoxCollider>();
        c.center = kutuMerkez;
        c.size = kutuBoyut;
        govde.gameObject.AddComponent<KolYonlendirici>().kol = d;
        return d;
    }
}
