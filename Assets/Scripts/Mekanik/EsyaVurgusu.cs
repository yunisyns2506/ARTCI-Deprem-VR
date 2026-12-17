using UnityEngine;

/// <summary>
/// Görevle ilgili eşyanın camgöbeği dış çizgisi. Yalnızca işe yaradığı sürece görünür:
/// görev bitince, eşya ele alınınca ya da aşama değişince söner.
/// </summary>
public class EsyaVurgusu : MonoBehaviour
{
    public Renderer kabuk;
    [Tooltip("Bunlardan biri bitmemişse vurgu açıktır.")]
    public Gorev[] gorevler = new Gorev[0];
    [Tooltip("Önce bu görev bitmeli (boş olabilir).")]
    public Gorev once;
    public bool tahliyede;
    [Tooltip("Sıfırdan büyükse eşya bu yüksekliğin altına inince vurgu söner (koli).")]
    public float enAlt = 0f;

    ElNesnesi esya;
    float denetim;

    void Awake()
    {
        esya = GetComponentInParent<ElNesnesi>();
        if (kabuk != null) kabuk.enabled = false;
        denetim = Random.value * 0.15f;
    }

    void Update()
    {
        if (kabuk == null) return;
        if (esya != null && esya.Elde) { kabuk.enabled = false; return; }
        denetim -= Time.deltaTime;
        if (denetim > 0f) return;
        denetim = 0.15f;
        kabuk.enabled = Gerekli();
    }

    bool Gerekli()
    {
        OyunYoneticisi o = OyunYoneticisi.Ornek;
        if (o == null || o.asama != (tahliyede ? OyunAsamasi.Tahliye : OyunAsamasi.Hazirlik)) return false;
        if (once != null && !once.tamamlandi) return false;
        if (enAlt > 0f && transform.position.y < enAlt) return false;
        for (int i = 0; i < gorevler.Length; i++) if (gorevler[i] != null && !gorevler[i].tamamlandi) return true;
        return false;
    }
}
