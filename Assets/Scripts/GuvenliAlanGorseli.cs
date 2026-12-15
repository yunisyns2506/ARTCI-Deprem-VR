using UnityEngine;

/// <summary>
/// Güvenli bölge / Hayat Üçgeni hacmini 1. referans videodaki gibi yarı saydam
/// parlak bir alan olarak gösterir: hazırlıkta yumuşak turkuaz, depremde oyuncu
/// dışarıdayken kehribar/kırmızı, oyuncu içine girip çömelince parlak YEŞİL olur.
/// Tahliye başlayınca gizlenir.
/// </summary>
public class GuvenliAlanGorseli : MonoBehaviour
{
    public Bolge bolge;
    public Renderer hacimRenderer;

    Material dinamikMat;

    void Awake()
    {
        if (bolge == null) bolge = GetComponentInParent<Bolge>();
        if (hacimRenderer != null)
        {
            dinamikMat = new Material(hacimRenderer.sharedMaterial);
            hacimRenderer.sharedMaterial = dinamikMat;
        }
    }

    void Update()
    {
        if (hacimRenderer == null || dinamikMat == null || bolge == null) return;
        OyunYoneticisi oyun = OyunYoneticisi.Ornek;
        if (oyun == null) return;

        bool goster = oyun.asama == OyunAsamasi.Hazirlik
            || oyun.asama == OyunAsamasi.Deprem
            || oyun.ArtciSuruyor;
        hacimRenderer.enabled = goster;
        if (!goster) return;

        Color c;
        if (bolge.oyuncuIceride)
        {
            c = new Color(0.15f, 0.92f, 0.35f, 0.30f); // Güvende: parlak yeşil
        }
        else if (oyun.asama == OyunAsamasi.Deprem || oyun.ArtciSuruyor)
        {
            float nabiz = 0.20f + 0.14f * Mathf.Abs(Mathf.Sin(Time.time * 5f));
            c = new Color(0.95f, 0.32f, 0.15f, nabiz); // Deprem anında dikkat çeken kırmızı/turuncu
        }
        else
        {
            c = new Color(0.20f, 0.78f, 0.95f, 0.16f); // Hazırlıkta sakin turkuaz rehber
        }

        if (dinamikMat.HasProperty("_BaseColor")) dinamikMat.SetColor("_BaseColor", c);
        else dinamikMat.color = c;
    }
}
