using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.XR;

/// <summary>
/// VR'da kare hızını korur: ekran kartı bir karede gözlüğün süresini (72 Hz'de 13,9 ms) aşıyorsa
/// göz görüntüsünün çözünürlüğünü adım adım düşürür, rahatlayınca yeniden yükseltir (%70–%100).
/// Değişiklik ani gelmesin diye her adımdan sonra birkaç saniye bekler. Yalnız VR'da çalışır.
/// </summary>
[DefaultExecutionOrder(1000)]
public class DinamikCozunurluk : MonoBehaviour
{
    public float enAz = 0.7f, enCok = 1f, adim = 0.1f;
    [Tooltip("Kare süresinin bu oranı aşılınca çözünürlük düşer (Link'in görüntüyü sıkıştırmasına pay).")]
    public float ustSinir = 0.9f;
    [Tooltip("Kare süresi bu oranın altında kalırsa çözünürlük yükselir.")]
    public float altSinir = 0.62f;

    public float Olcek { get; private set; } = 1f;
    public float SonGpuMs { get; private set; }

    UniversalRenderPipelineAsset rp;
    float ilkOlcek = 1f, ortalama, bekleme = 3f, asim, rahat;
    readonly FrameTiming[] zaman = new FrameTiming[1];

    void OnEnable()
    {
        rp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
        if (rp == null) { enabled = false; return; }
        ilkOlcek = rp.renderScale;
        Olcek = Mathf.Clamp(ilkOlcek, enAz, enCok);
        ortalama = 0f;
    }

    // Editörde URP ayar dosyası kalıcı olarak değişmesin.
    void OnDisable() { if (rp != null) rp.renderScale = ilkOlcek; }

    float KareSuresi
    {
        get
        {
            float hz = 72f;
            XRDisplaySubsystem d = XRGeneralSettingsYardim.Ekran;
            if (d != null && d.TryGetDisplayRefreshRate(out float h) && h > 30f) hz = h;
            return 1000f / hz;
        }
    }

    void Update()
    {
        if (OyuncuSecici.Ornek == null || OyuncuSecici.Ornek.masaustuAcik || !XRSettings.isDeviceActive) return;
        FrameTimingManager.CaptureFrameTimings();
        // GPU süresi okunamazsa kare süresine bakılır: gözlük kareyi zaten 13,9 ms'ye kilitlediği için
        // yalnız kaçan kareler (bütçenin %30 üstü) sayılır, yükseltmek için de uzun süre kaçmaması beklenir.
        bool gpuVar = FrameTimingManager.GetLatestTimings(1, zaman) > 0 && zaman[0].gpuFrameTime > 0.0;
        float ms = gpuVar ? (float)zaman[0].gpuFrameTime : Time.unscaledDeltaTime * 1000f;
        SonGpuMs = ms;
        ortalama = ortalama <= 0f ? ms : Mathf.Lerp(ortalama, ms, 0.08f);

        float dt = Time.unscaledDeltaTime;
        bekleme -= dt;
        float butce = KareSuresi;
        asim = ortalama > butce * (gpuVar ? ustSinir : 1.3f) ? asim + dt : 0f;
        rahat = (gpuVar ? ortalama < butce * altSinir : ortalama < butce * 1.1f) ? rahat + dt : 0f;
        if (bekleme > 0f) return;

        if (asim > 0.6f && Olcek > enAz + 0.001f) Ayarla(Olcek - adim);
        else if (rahat > (gpuVar ? 4f : 12f) && Olcek < enCok - 0.001f) Ayarla(Olcek + adim);
    }

    void Ayarla(float yeni)
    {
        Olcek = Mathf.Clamp(Mathf.Round(yeni * 20f) / 20f, enAz, enCok);
        rp.renderScale = Olcek;
        bekleme = 2.5f;
        asim = rahat = 0f;
        ortalama = 0f;
    }
}

/// XR ekran alt sistemine kısa yol.
static class XRGeneralSettingsYardim
{
    public static XRDisplaySubsystem Ekran
    {
        get
        {
            UnityEngine.XR.Management.XRGeneralSettings g = UnityEngine.XR.Management.XRGeneralSettings.Instance;
            if (g == null || g.Manager == null || g.Manager.activeLoader == null) return null;
            return g.Manager.activeLoader.GetLoadedSubsystem<XRDisplaySubsystem>();
        }
    }
}
