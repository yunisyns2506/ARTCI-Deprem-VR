// =====================================================================
//  ARTÇI — Yüzey malzemeleri, duman/toz parçacıkları ve VR tutma ayarları
// =====================================================================

using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.XR.Interaction.Toolkit.Attachment;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using Object = UnityEngine.Object;

public static partial class ArtciSahneKurucu
{
    static readonly Dictionary<string, Material> yuzeyler = new Dictionary<string, Material>();

    /// Bu dokularda verilen renk "son görünen ortalama renk"tir; dokunun kendi ortalaması bölünerek çıkarılır.
    static readonly Dictionary<string, Vector3> dokuOrtalamasi = new Dictionary<string, Vector3>
    {
        { "Doku_DuvarBoya", new Vector3(0.62f, 0.55f, 0.47f) }, { "Doku_Stucco", new Vector3(0.84f, 0.83f, 0.82f) }, { "Doku_FircaBeton", new Vector3(0.42f, 0.37f, 0.30f) },
        { "Doku_YunHali", new Vector3(0.47f, 0.46f, 0.44f) }, { "Doku_Keten", new Vector3(0.57f, 0.67f, 0.81f) }, { "Doku_Siva", new Vector3(0.84f, 0.80f, 0.75f) },
        { "Doku_Granit", new Vector3(0.31f, 0.31f, 0.31f) }, { "Doku_KirikBeton", new Vector3(0.53f, 0.52f, 0.48f) }, { "Doku_DosemeAlti", new Vector3(0.52f, 0.51f, 0.48f) }
    };

    /// Dünya ölçüsünde döşenen yüzey malzemesi (metre: dokunun gerçek kenarı).
    static Material Yuzey(string ad, string doku, float metre, Color renk, float normalGucu = 1f, float parlaklik = 1f)
    {
        Material m;
        if (yuzeyler.TryGetValue(ad, out m) && m != null) return m;
        if (!AssetDatabase.IsValidFolder("Assets/Materials/Yuzey")) AssetDatabase.CreateFolder("Assets/Materials", "Yuzey");
        string yol = "Assets/Materials/Yuzey/MY_" + ad + ".mat";
        m = AssetDatabase.LoadAssetAtPath<Material>(yol);
        bool yeni = m == null;
        if (yeni) m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        Vector3 ort;
        if (doku != null && dokuOrtalamasi.TryGetValue(doku, out ort)) renk = new Color(renk.r / ort.x, renk.g / ort.y, renk.b / ort.z, renk.a);
        m.SetColor("_BaseColor", renk);
        if (doku != null)
        {
            m.SetTexture("_BaseMap", DokuBul(doku, false));
            m.SetTextureScale("_BaseMap", Vector2.one / metre);
            Texture2D n = DokuBul(doku, true);
            m.SetTexture("_BumpMap", n);
            m.SetFloat("_BumpScale", normalGucu);
            AnahtarAyarla(m, "_NORMALMAP", n != null);
            MaskeUygula(m, DokuBul(doku + "_Maske", false));
        }
        m.SetFloat("_Smoothness", parlaklik);
        if (yeni) AssetDatabase.CreateAsset(m, yol); else EditorUtility.SetDirty(m);
        yuzeyler[ad] = m;
        return m;
    }

    static Material Duz(string ad, Color renk, float parlaklik, float metal = 0f)
    {
        Material m = Yuzey(ad, null, 1f, renk, 1f, parlaklik);
        m.SetFloat("_Metallic", metal);
        return m;
    }

    static Material Saydam(string ad, Color renk, float parlaklik, bool ciftYuz)
    {
        Material m = Yuzey(ad, null, 1f, renk, 1f, parlaklik);
        SeffafYap(m, renk.a);
        m.SetFloat("_Cull", ciftYuz ? 0f : 2f);
        m.doubleSidedGI = ciftYuz;
        return m;
    }

    static Material PencereCami() { return Saydam("PencereCami", new Color(0.86f, 0.93f, 0.92f, 0.07f), 0.96f, false); }

    /// Duman / toz bulutu dokusu: gürültülü kenarlı, gerçek bulut gibi.
    static Texture2D BulutDokusu()
    {
        const string yol = "Assets/Materials/T_Bulut.png";
        Texture2D t = AssetDatabase.LoadAssetAtPath<Texture2D>(yol);
        if (t != null) return t;
        const int n = 256;
        t = new Texture2D(n, n, TextureFormat.RGBA32, false);
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float u = (x + 0.5f) / n * 2f - 1f, v = (y + 0.5f) / n * 2f - 1f;
                float g = 0f, a = 0.5f, f = 2.2f;
                for (int k = 0; k < 5; k++) { g += a * Mathf.PerlinNoise(u * f + 11.3f + k * 7f, v * f + 4.7f + k * 3f); a *= 0.5f; f *= 2.05f; }
                float r = Mathf.Sqrt(u * u + v * v);
                float al = Mathf.Clamp01((1f - r) * 1.7f) * Mathf.Clamp01((g - 0.22f - r * 0.22f) * 3.2f);
                float golge = Mathf.Lerp(0.72f, 1f, Mathf.Clamp01(g * 1.2f + v * 0.15f));
                t.SetPixel(x, y, new Color(golge, golge, golge, al * al * (3f - 2f * al)));
            }
        t.Apply();
        File.WriteAllBytes(yol, t.EncodeToPNG());
        Object.DestroyImmediate(t);
        AssetDatabase.ImportAsset(yol);
        TextureImporter ti = (TextureImporter)AssetImporter.GetAtPath(yol);
        ti.alphaIsTransparency = true;
        ti.wrapMode = TextureWrapMode.Clamp;
        ti.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(yol);
    }

    static Material BulutMat(string ad, Color renk)
    {
        string yol = "Assets/Materials/M_Bulut_" + ad + ".mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(yol);
        bool yeni = m == null;
        if (yeni) m = new Material(Shader.Find("Universal Render Pipeline/Particles/Simple Lit"));
        m.SetTexture("_BaseMap", BulutDokusu());
        m.SetColor("_BaseColor", renk);
        m.SetFloat("_Surface", 1f);
        m.SetFloat("_Blend", 0f);
        m.SetOverrideTag("RenderType", "Transparent");
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        m.SetFloat("_ZWrite", 0f);
        m.SetFloat("_SpecularHighlights", 0f);
        m.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
        m.SetFloat("_SoftParticlesEnabled", 1f);
        m.SetVector("_SoftParticleFadeParams", new Vector4(0f, 1f / 0.35f, 0f, 0f));
        m.EnableKeyword("_SOFTPARTICLES_ON");
        m.renderQueue = (int)RenderQueue.Transparent;
        if (yeni) AssetDatabase.CreateAsset(m, yol); else EditorUtility.SetDirty(m);
        return m;
    }

    static ParticleSystem BulutSistemi(string ad, Transform ebeveyn, Vector3 yerel, Material m, float omurMin, float omurMax, float hizMin, float hizMax,
        float boyMin, float boyMax, float buyume, float oran, float alfa, int enCok)
    {
        GameObject g = new GameObject(ad);
        g.transform.SetParent(ebeveyn, false);
        g.transform.localPosition = yerel;
        ParticleSystem ps = g.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var a = ps.main;
        a.playOnAwake = false;
        a.loop = true;
        a.startLifetime = new ParticleSystem.MinMaxCurve(omurMin, omurMax);
        a.startSpeed = new ParticleSystem.MinMaxCurve(hizMin, hizMax);
        a.startSize = new ParticleSystem.MinMaxCurve(boyMin, boyMax);
        a.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        a.startColor = new Color(1f, 1f, 1f, alfa);
        a.simulationSpace = ParticleSystemSimulationSpace.World;
        a.maxParticles = enCok;
        var y = ps.emission;
        y.rateOverTime = oran;
        var b = ps.sizeOverLifetime;
        b.enabled = true;
        b.size = new ParticleSystem.MinMaxCurve(buyume, new AnimationCurve(new Keyframe(0f, 1f / buyume, 0f, 2.2f), new Keyframe(1f, 1f, 0.3f, 0f)));
        var c = ps.colorOverLifetime;
        c.enabled = true;
        Gradient gr = new Gradient();
        gr.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.08f), new GradientAlphaKey(0.55f, 0.5f), new GradientAlphaKey(0f, 1f) });
        c.color = gr;
        var d = ps.rotationOverLifetime;
        d.enabled = true;
        d.z = new ParticleSystem.MinMaxCurve(-0.6f, 0.6f);
        ParticleSystemRenderer r = g.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = m;
        r.shadowCastingMode = ShadowCastingMode.Off;
        r.lightProbeUsage = LightProbeUsage.BlendProbes;   // yoksa odada gökyüzü mavisiyle aydınlanır
        r.maxParticleSize = 3f;
        r.sortingFudge = -2f;
        return ps;
    }

    // ---------------- Ortak küçük yardımcılar ----------------
    static Transform Bos(string ad, Transform ebeveyn, Vector3 yerel, Quaternion aci)
    {
        GameObject g = new GameObject(ad);
        g.transform.SetParent(ebeveyn, false);
        g.transform.localPosition = yerel;
        g.transform.localRotation = aci;
        return g.transform;
    }

    static GameObject ModelParcasi(string model, Transform ebeveyn, Vector3 yerel)
    {
        GameObject g = EkModel(model, model, Vector3.zero, 0f, null);
        g.transform.SetParent(ebeveyn, false);
        g.transform.localPosition = yerel;
        g.transform.localRotation = Quaternion.identity;
        return g;
    }

    /// VR'da elle tutulup taşınan nesne. tutma yoksa tuttuğun yerden kavrarsın.
    static XRGrabInteractable Tutulur(GameObject g, Transform tutma, params Collider[] carpisicilar)
    {
        XRGrabInteractable t = g.AddComponent<XRGrabInteractable>();
        t.movementType = XRBaseInteractable.MovementType.VelocityTracking;
        t.farAttachMode = InteractableFarAttachMode.DeferToInteractor;
        t.useDynamicAttach = tutma == null;
        t.attachTransform = tutma;
        t.throwOnDetach = true;
        t.colliders.Clear();
        t.colliders.AddRange(carpisicilar);
        g.AddComponent<YakinTutmaFiltresi>().enFazlaMesafe = 0.16f;
        return t;
    }

    /// Yerinde tutulan parça (pim, lüle, vana kolu, kapı kolu).
    static VrTutamak TutamakYap(GameObject g, Vector3 merkez, Vector3 boyut)
    {
        BoxCollider b = g.AddComponent<BoxCollider>();
        b.center = merkez;
        b.size = boyut;
        b.isTrigger = true;
        VrTutamak t = g.AddComponent<VrTutamak>();
        t.colliders.Clear();
        t.colliders.Add(b);
        return t;
    }
}
