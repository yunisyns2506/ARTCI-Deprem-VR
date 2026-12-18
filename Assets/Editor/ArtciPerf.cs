using System.Diagnostics;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Geliştirme aracı: oyun açıkken ana kameranın gördüğünü Quest 3S'in iki gözü boyutunda (2 × 1832×1920)
/// birkaç kez çizip ortalama kare süresini ölçer. Ayar değişikliklerini karşılaştırmak içindir.
/// </summary>
public static class ArtciPerf
{
    public static float Olc(Vector3 konum, Quaternion aci, int tekrar = 12, int gen = 3664, int yuk = 1920)
    {
        Camera ana = Camera.main;
        GameObject g = new GameObject("PerfKamera");
        Camera k = g.AddComponent<Camera>();
        k.CopyFrom(ana);
        k.stereoTargetEye = StereoTargetEyeMask.None;
        g.transform.SetPositionAndRotation(konum, aci);
        k.fieldOfView = 96f;
        k.aspect = gen / (float)yuk;
        UniversalAdditionalCameraData a = k.GetUniversalAdditionalCameraData();
        a.renderPostProcessing = true;
        UniversalRenderPipelineAsset rp = (UniversalRenderPipelineAsset)GraphicsSettings.currentRenderPipeline;
        RenderTexture rt = new RenderTexture(gen, yuk, 24, RenderTextureFormat.ARGB32) { antiAliasing = Mathf.Max(1, rp.msaaSampleCount) };
        k.targetTexture = rt;
        k.enabled = false;
        Texture2D t = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        // Isınma
        for (int i = 0; i < 3; i++) Ciz(k, rt, t);
        Stopwatch s = Stopwatch.StartNew();
        for (int i = 0; i < tekrar; i++) Ciz(k, rt, t);
        s.Stop();
        k.targetTexture = null;
        rt.Release();
        Object.DestroyImmediate(rt);
        Object.DestroyImmediate(t);
        Object.DestroyImmediate(g);
        return (float)s.Elapsed.TotalMilliseconds / tekrar;
    }

    /// Masaüstü: ana kameranın kendi gördüğü kare için çizim sayıları (oyun açıkken, birkaç kare sonra okunur).
    public static ProfilerRecorder[] SayacBaslat()
    {
        string[] ad = { "Triangles Count", "Draw Calls Count", "SetPass Calls Count", "Shadow Casters Count", "Visible Skinned Meshes Count" };
        ProfilerRecorder[] r = new ProfilerRecorder[ad.Length];
        for (int i = 0; i < ad.Length; i++) r[i] = ProfilerRecorder.StartNew(ProfilerCategory.Render, ad[i]);
        return r;
    }

    public static string SayacOku(ProfilerRecorder[] r)
    {
        string s = "tri=" + r[0].LastValue / 1000 + "k draw=" + r[1].LastValue + " setpass=" + r[2].LastValue + " golgeci=" + r[3].LastValue + " skin=" + r[4].LastValue;
        foreach (ProfilerRecorder x in r) x.Dispose();
        return s;
    }

    static void Ciz(Camera k, RenderTexture rt, Texture2D t)
    {
        k.Render();
        RenderTexture e = RenderTexture.active;
        RenderTexture.active = rt;
        t.ReadPixels(new Rect(0, 0, 1, 1), 0, 0, false);      // GPU bitene kadar bekler
        RenderTexture.active = e;
    }
}
