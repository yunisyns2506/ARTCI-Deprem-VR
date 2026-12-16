using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Seçilebilen genel nesne: buton, ocak düğmesi, ayakkabı, komşu, düdük, menü butonları...
/// Seçilince "secildiginde" olayındaki her şey çalışır.
///  - VR'da: nesnedeki XR Simple Interactable'ın "Select Entered" olayı Sec()'i çağırır
///    (sahne kurucu bu bağlantıyı otomatik yapar).
///  - Masaüstünde: MasaustuTestKontrol sol tıkla Sec()'i çağırır.
/// </summary>
public class EtkilesimNesnesi : MonoBehaviour
{
    [Tooltip("Nişan alınınca masaüstünde gösterilen kısa ipucu.")]
    public string ipucu = "";

    [Tooltip("İşaretliyse yalnızca deprem bittikten sonra (tahliye aşamasında) seçilebilir.")]
    public bool sadeceTahliyede = false;

    [Tooltip("İşaretliyse yalnızca bir kez seçilebilir.")]
    public bool birKezlik = false;

    [Tooltip("Seçilince kısa bir onay sesi çalsın mı?")]
    public bool sesCal = true;

    [Tooltip("Buton olarak kullanılıyorsa normal rengi (kilitliyken griye döner).")]
    public Color butonRengi = new Color(0.16f, 0.38f, 0.72f);

    public UnityEvent secildiginde = new UnityEvent();

    [Header("Durum (otomatik)")]
    public bool kullanildi;

    [Tooltip("Panel düğmesi mi? Üzerine gelince hafifçe büyür.")]
    public bool buton;

    float sonSecim = -10f, vurguZamani = -1f, vurgu;
    Vector3 olcek;
    UnityEngine.XR.Interaction.Toolkit.Interactables.XRBaseInteractable xr;

    void Awake()
    {
        olcek = transform.localScale;
        xr = GetComponent<UnityEngine.XR.Interaction.Toolkit.Interactables.XRBaseInteractable>();
    }

    /// Masaüstünde nişan üstündeyken her kare çağrılır.
    public void UzerineGel() { vurguZamani = Time.unscaledTime; }

    void LateUpdate()
    {
        if (!buton) return;
        bool var = SecilebilirMi && (Time.unscaledTime - vurguZamani < 0.06f || (xr != null && xr.isHovered));
        vurgu = Mathf.MoveTowards(vurgu, var ? 1f : 0f, Time.unscaledDeltaTime * 9f);
        transform.localScale = new Vector3(olcek.x * (1f + 0.035f * vurgu), olcek.y * (1f + 0.07f * vurgu), olcek.z);
    }

    public bool SecilebilirMi
    {
        get
        {
            if (!isActiveAndEnabled) return false;
            if (birKezlik && kullanildi) return false;
            if (sadeceTahliyede)
            {
                OyunYoneticisi oyun = OyunYoneticisi.Ornek;
                if (oyun == null || oyun.asama != OyunAsamasi.Tahliye) return false;
            }
            return true;
        }
    }

    public void Sec()
    {
        if (!SecilebilirMi)
        {
            if (sadeceTahliyede && OyunYoneticisi.Ornek != null && OyunYoneticisi.Ornek.asama != OyunAsamasi.Tahliye)
                OyunYoneticisi.Ornek.Uyar("Şimdi değil.");
            return;
        }
        // Aynı tıklamanın iki kez sayılmasını önle
        if (Time.unscaledTime - sonSecim < 0.25f) return;
        sonSecim = Time.unscaledTime;

        kullanildi = true;
        if (sesCal) SesUretici.Cal(SesUretici.Bildirim, transform.position, 0.5f);
        if (secildiginde != null) secildiginde.Invoke();
    }
}
