// =====================================================================
//  ARTÇI — Gerçekçi ışıklandırma, gökyüzü, yansıma probu ve
//  VR için optimize edilmiş URP Post-Processing (ACES, hafif Bloom,
//  renk dengesi; Motion Blur / DoF / Chromatic Aberration YOK)
// =====================================================================

using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static partial class ArtciSahneKurucu
{
    public enum AtmosferTuru
    {
        Gunduz,   // Ana Menü & Level 1 Okul (berrak gün ışığı)
        Aksam,    // Level 2 Ev (altın saat / akşamüstü)
        Gece,     // Level 3 Apartman (gece yarısı, karanlık gökyüzü)
        Enkaz     // Final Enkaz Altı (karanlık boşluk, çatlaktan sızan gün ışığı)
    }

    /// Sahneye zamana uygun gökyüzü, üçlü ortam ışığı (Trilight), hafif sis,
    /// yansıma probu ve VR dostu URP Global Volume (Post-Processing) kurar.
    static void AtmosferKur(AtmosferTuru tur, Transform isikGrubu, Vector3 yansimaMerkezi, Vector3 yansimaBoyutu)
    {
        // 1) Prosedürel gökyüzü materyali
        Material gokyuzu = GokyuzuMateryali(tur);
        if (gokyuzu != null) RenderSettings.skybox = gokyuzu;

        // 2) Üçlü ortam ışığı (düz tek renk yerine gökyüzü / ufuk / yer yansıması)
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
        RenderSettings.reflectionIntensity = (tur == AtmosferTuru.Gece || tur == AtmosferTuru.Enkaz) ? 0.35f : 0.75f;

        if (tur == AtmosferTuru.Gunduz)
        {
            RenderSettings.ambientSkyColor = new Color(0.56f, 0.68f, 0.84f);
            RenderSettings.ambientEquatorColor = new Color(0.54f, 0.52f, 0.48f);
            RenderSettings.ambientGroundColor = new Color(0.28f, 0.25f, 0.22f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.76f, 0.82f, 0.89f);
            RenderSettings.fogDensity = 0.0055f;
        }
        else if (tur == AtmosferTuru.Aksam)
        {
            RenderSettings.ambientSkyColor = new Color(0.45f, 0.38f, 0.44f);
            RenderSettings.ambientEquatorColor = new Color(0.52f, 0.38f, 0.28f);
            RenderSettings.ambientGroundColor = new Color(0.22f, 0.17f, 0.15f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.62f, 0.45f, 0.35f);
            RenderSettings.fogDensity = 0.007f;
        }
        else if (tur == AtmosferTuru.Gece)
        {
            RenderSettings.ambientSkyColor = new Color(0.055f, 0.07f, 0.12f);
            RenderSettings.ambientEquatorColor = new Color(0.045f, 0.05f, 0.075f);
            RenderSettings.ambientGroundColor = new Color(0.025f, 0.025f, 0.03f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.035f, 0.045f, 0.075f);
            RenderSettings.fogDensity = 0.014f;
        }
        else // Enkaz
        {
            RenderSettings.ambientSkyColor = new Color(0.06f, 0.055f, 0.048f);
            RenderSettings.ambientEquatorColor = new Color(0.045f, 0.042f, 0.038f);
            RenderSettings.ambientGroundColor = new Color(0.022f, 0.02f, 0.018f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.06f, 0.055f, 0.048f);
            RenderSettings.fogDensity = 0.045f;
        }

        // 3) Hafif yansıma probu (oyun açılışında 1 kez hesaplanır -> kare başı 0 maliyet)
        GameObject probObj = new GameObject("Yansima_Probu");
        probObj.transform.position = yansimaMerkezi;
        probObj.transform.SetParent(isikGrubu, true);
        ReflectionProbe prob = probObj.AddComponent<ReflectionProbe>();
        prob.mode = ReflectionProbeMode.Realtime;
        prob.refreshMode = ReflectionProbeRefreshMode.OnAwake;
        prob.timeSlicingMode = ReflectionProbeTimeSlicingMode.AllFacesAtOnce;
        prob.resolution = 128;
        prob.size = yansimaBoyutu;
        prob.boxProjection = true;
        prob.intensity = (tur == AtmosferTuru.Gece || tur == AtmosferTuru.Enkaz) ? 0.5f : 0.85f;
        prob.farClipPlane = 45f;

        // 4) VR için optimize Global Post-Processing Volume
        GameObject volObj = new GameObject("PostProcess_Hacmi");
        volObj.transform.SetParent(isikGrubu, true);
        Volume vol = volObj.AddComponent<Volume>();
        vol.isGlobal = true;
        vol.priority = 1f;
        vol.sharedProfile = PostProcessProfili(tur);
    }

    static Material GokyuzuMateryali(AtmosferTuru tur)
    {
        string yol = "Assets/Materials/M_Gokyuzu_" + tur + ".mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(yol);
        Shader sh = Shader.Find("Skybox/Procedural");
        if (sh == null) return null;
        if (m == null)
        {
            m = new Material(sh);
            AssetDatabase.CreateAsset(m, yol);
        }
        else if (m.shader != sh) m.shader = sh;

        if (tur == AtmosferTuru.Gunduz)
        {
            m.SetFloat("_SunSize", 0.035f);
            m.SetFloat("_SunSizeConvergence", 6f);
            m.SetFloat("_AtmosphereThickness", 0.95f);
            m.SetColor("_SkyTint", new Color(0.45f, 0.62f, 0.86f));
            m.SetColor("_GroundColor", new Color(0.38f, 0.36f, 0.32f));
            m.SetFloat("_Exposure", 1.15f);
        }
        else if (tur == AtmosferTuru.Aksam)
        {
            m.SetFloat("_SunSize", 0.055f);
            m.SetFloat("_SunSizeConvergence", 5f);
            m.SetFloat("_AtmosphereThickness", 1.85f);
            m.SetColor("_SkyTint", new Color(0.65f, 0.44f, 0.34f));
            m.SetColor("_GroundColor", new Color(0.24f, 0.19f, 0.16f));
            m.SetFloat("_Exposure", 0.95f);
        }
        else if (tur == AtmosferTuru.Gece)
        {
            m.SetFloat("_SunSize", 0.025f);
            m.SetFloat("_SunSizeConvergence", 9f);
            m.SetFloat("_AtmosphereThickness", 0.25f);
            m.SetColor("_SkyTint", new Color(0.05f, 0.08f, 0.18f));
            m.SetColor("_GroundColor", new Color(0.02f, 0.025f, 0.04f));
            m.SetFloat("_Exposure", 0.16f);
        }
        else // Enkaz
        {
            m.SetFloat("_SunSize", 0.01f);
            m.SetFloat("_AtmosphereThickness", 0.1f);
            m.SetColor("_SkyTint", new Color(0.02f, 0.02f, 0.02f));
            m.SetColor("_GroundColor", new Color(0.01f, 0.01f, 0.01f));
            m.SetFloat("_Exposure", 0.05f);
        }

        EditorUtility.SetDirty(m);
        return m;
    }

    static VolumeProfile PostProcessProfili(AtmosferTuru tur)
    {
        if (!AssetDatabase.IsValidFolder("Assets/Settings")) AssetDatabase.CreateFolder("Assets", "Settings");
        string yol = "Assets/Settings/PostProcess_" + tur + ".asset";
        VolumeProfile p = AssetDatabase.LoadAssetAtPath<VolumeProfile>(yol);
        if (p == null)
        {
            p = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(p, yol);
        }

        // ACES Tonemapping: gerçekçi kontrast ve parlaklık geçişi
        Tonemapping tm;
        if (!p.TryGet(out tm)) tm = p.Add<Tonemapping>(true);
        tm.active = true;
        tm.mode.Override(TonemappingMode.ACES);

        // Hafif HDR Bloom (VR dostu: maxIterations=4, highQualityFiltering=false)
        Bloom bloom;
        if (!p.TryGet(out bloom)) bloom = p.Add<Bloom>(true);
        bloom.active = true;
        bloom.highQualityFiltering.Override(false);
        bloom.maxIterations.Override(4);
        bloom.downscale.Override(BloomDownscaleMode.Quarter);              // VR: parlama çeyrek çözünürlükte yeter
        bloom.threshold.Override(tur == AtmosferTuru.Gece ? 0.95f : 1.08f);
        bloom.intensity.Override(tur == AtmosferTuru.Gece ? 0.36f : (tur == AtmosferTuru.Aksam ? 0.30f : 0.22f));
        bloom.scatter.Override(0.62f);

        // Renk ve pozlama ayarı
        ColorAdjustments ca;
        if (!p.TryGet(out ca)) ca = p.Add<ColorAdjustments>(true);
        ca.active = true;
        if (tur == AtmosferTuru.Gunduz)
        {
            ca.postExposure.Override(0.12f);
            ca.contrast.Override(10f);
            ca.saturation.Override(5f);
        }
        else if (tur == AtmosferTuru.Aksam)
        {
            ca.postExposure.Override(0.10f);
            ca.contrast.Override(12f);
            ca.saturation.Override(4f);
        }
        else if (tur == AtmosferTuru.Gece)
        {
            ca.postExposure.Override(0.25f);
            ca.contrast.Override(12f);
            ca.saturation.Override(-4f);
        }
        else
        {
            ca.postExposure.Override(0.15f);
            ca.contrast.Override(14f);
            ca.saturation.Override(-10f);
        }

        // Beyaz dengesi
        WhiteBalance wb;
        if (!p.TryGet(out wb)) wb = p.Add<WhiteBalance>(true);
        wb.active = true;
        wb.temperature.Override(tur == AtmosferTuru.Aksam ? 10f : (tur == AtmosferTuru.Gece ? -10f : (tur == AtmosferTuru.Enkaz ? 4f : 2f)));
        wb.tint.Override(0f);

        // Çok hafif kenar kararması (VR'da görüş alanını bozmaz)
        Vignette vig;
        if (!p.TryGet(out vig)) vig = p.Add<Vignette>(true);
        vig.active = true;
        vig.intensity.Override(tur == AtmosferTuru.Enkaz ? 0.22f : (tur == AtmosferTuru.Gece ? 0.16f : 0.10f));
        vig.smoothness.Override(0.45f);

        EditorUtility.SetDirty(p);
        return p;
    }

    /// Kamerada URP Post-Processing'i açar (VR'da MSAA kullanıldığı için kamera AA=None bırakılır).
    static void KameraPostProcessAc(Camera c)
    {
        if (c == null) return;
        UniversalAdditionalCameraData uac = c.GetComponent<UniversalAdditionalCameraData>();
        if (uac == null) uac = c.gameObject.AddComponent<UniversalAdditionalCameraData>();
        uac.renderPostProcessing = true;
        uac.antialiasing = AntialiasingMode.None;
    }

    /// VR + masaüstü için URP ayarlarını optimize eder (MSAA 4x, makul gölge mesafesi).
    static void UrpAyarlariniOptimizeEt()
    {
        UniversalRenderPipelineAsset rp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/PC_RPAsset.asset");
        if (rp != null)
        {
            // 18.12 Quest 3S + RTX 2060 ölçümü: kare süresinin çoğu iki gözün piksel işi. 2x MSAA, iki kademeli gölge ve
            // orta yumuşaklık, 4x / 4 kademe / yüksek yumuşaklığa göre gözle zor ayrılır ama ekran kartını ~%20 rahatlatır.
            rp.msaaSampleCount = 2;
            // Nesne başına tek yansıma sondası: Forward+ sonda atlası pişmiş sondaları çizmiyor, bu yol hem doğru hem ucuz.
            SerializedObject so = new SerializedObject(rp);
            so.FindProperty("m_ReflectionProbeBlending").boolValue = false;
            so.FindProperty("m_LightProbeSystem").intValue = 1;     // Adaptive Probe Volumes: eşyalar piksel piksel aydınlanır
            so.FindProperty("m_ColorGradingMode").intValue = 1;     // HDR: parlak yerler bembeyaz patlamaz
            so.FindProperty("m_MainLightShadowmapResolution").intValue = 4096;   // yakın gölgeler eşyanın dibinden başlasın
            so.FindProperty("m_ShadowCascadeCount").intValue = 2;               // ilk kademe 4 m: yakın gölge yine keskin
            so.FindProperty("m_Cascade2Split").floatValue = 0.2f;
            so.FindProperty("m_Cascade4Split").vector3Value = new Vector3(0.075f, 0.22f, 0.5f);
            so.FindProperty("m_SoftShadowQuality").intValue = 2;                 // orta
            so.FindProperty("m_RequireOpaqueTexture").boolValue = false;        // hiçbir gölgelendirici kullanmıyor; her karede boşa kopyalanıyordu
            // Tavan lambalarının gerçek zamanlı gölgesi kapalı: duvar/eşya gölgeleri pişmiş shadowmask'tan tam gelir
            // (URP ek ışık gölgesi kapalıyken bakedShadow'u tam güçte uygular). Çizilen üçgen yarıya iner.
            so.FindProperty("m_AdditionalLightShadowsSupported").boolValue = false;
            so.ApplyModifiedProperties();
            rp.shadowDistance = 20f;                                              // ötesi pişmiş gölge (Distance Shadowmask)
            EditorUtility.SetDirty(rp);
        }
    }
}
