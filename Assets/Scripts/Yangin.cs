using UnityEngine;

/// <summary>
/// Deprem sonrası çıkan yangın. Zamanla büyür, yakınındaki oyuncuyu yakar.
/// Söndürücüyle sıkılınca küçülür ve söner.
/// Kaynağı (ocak) açıkken tamamen sönmez, kısa sürede yeniden alevlenir;
/// önce ocağı kapatmak gerekir.
/// </summary>
public class Yangin : MonoBehaviour
{
    [Header("Görsel")]
    public ParticleSystem alevler;
    public ParticleSystem duman;
    public Light atesIsigi;
    [Tooltip("Hazır ateş efektinin kökü (varsa alevler bu nesneyle büyüyüp küçülür).")]
    public Transform alevKok;
    public float alevOlcegi = 1f;

    [Header("Ayarlar")]
    [Tooltip("Başlangıç büyüklüğü (0-1)")]
    public float baslangicGucu = 0.45f;
    [Tooltip("Saniyede büyüme miktarı")]
    public float buyumeHizi = 0.012f;
    [Tooltip("Söndürücü sıkılınca saniyede azalma miktarı")]
    public float sonmeHizi = 0.28f;
    [Tooltip("Tam büyüklükteyken oyuncuya hasar verdiği mesafe (metre)")]
    public float hasarYaricapi = 1.6f;
    public float saniyedeHasar = 10f;

    [Tooltip("Ateşin kaynağı açık mı? (ocak). Açıkken yangın tamamen sönmez.")]
    public bool kaynakAcik = true;

    [Tooltip("Söndürülünce tamamlanacak görev (boş olabilir).")]
    public Gorev sondurmeGorevi;

    [Header("Durum (otomatik)")]
    public bool yaniyor;
    [Range(0f, 1f)] public float guc;
    public bool sonduruldu;

    float sonSikma = -10f;
    float uyariSayaci;
    AudioSource ses;
    float isikGucu = 2.5f;
    float alevBoyu = 1f;
    float dumanBoyu = 1f;

    void Awake()
    {
        if (atesIsigi != null) isikGucu = atesIsigi.intensity;
        if (alevler != null) alevBoyu = alevler.main.startSizeMultiplier;
        if (duman != null) dumanBoyu = duman.main.startSizeMultiplier;
        GorseliAyarla(0f);
        if (alevler != null) alevler.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        if (duman != null) duman.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        if (atesIsigi != null) atesIsigi.enabled = false;
    }

    /// Yangını başlatır (OyunYoneticisi deprem bitince çağırır).
    public void Tutustur()
    {
        if (yaniyor || sonduruldu) return;
        yaniyor = true;
        guc = baslangicGucu;
        GorseliAyarla(guc);
        if (alevler != null) alevler.Play();
        if (duman != null) duman.Play();
        if (atesIsigi != null) atesIsigi.enabled = true;
        if (ses == null) ses = SesUretici.DonguKaynagi(gameObject, SesUretici.Ates, 0.7f, true);
        ses.Play();
        OyunYoneticisi oyun = OyunYoneticisi.Ornek;
        if (oyun != null) oyun.Uyar("Mutfakta yangın çıktı!");
    }

    /// Ateşin kaynağını kapatır (ocak düğmesi çağırır).
    public void KaynagiKapat()
    {
        kaynakAcik = false;
    }

    /// Söndürücü her karede çağırır.
    public void Sondur(float sure)
    {
        if (!yaniyor) return;
        sonSikma = Time.time;
        guc -= sonmeHizi * sure;

        if (kaynakAcik)
        {
            // Ocak açıkken alev hep geri gelir.
            if (guc < 0.25f)
            {
                guc = 0.25f;
                if (uyariSayaci <= 0f && OyunYoneticisi.Ornek != null)
                {
                    uyariSayaci = 5f;
                    OyunYoneticisi.Ornek.Uyar("Ateş sönmüyor! Ocak hâlâ açık, önce ocağı kapat.");
                }
            }
            return;
        }

        if (guc <= 0f) Sondu();
    }

    void Sondu()
    {
        yaniyor = false;
        sonduruldu = true;
        guc = 0f;
        if (alevler != null) alevler.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        if (duman != null) duman.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        if (atesIsigi != null) atesIsigi.enabled = false;
        if (ses != null) ses.Stop();
        if (sondurmeGorevi != null) sondurmeGorevi.Tamamla();
    }

    void Update()
    {
        if (uyariSayaci > 0f) uyariSayaci -= Time.deltaTime;
        if (!yaniyor) return;

        // Sıkılmıyorsa yavaşça büyür; ocak açıksa daha hızlı.
        if (Time.time - sonSikma > 0.5f)
            guc = Mathf.Min(1f, guc + buyumeHizi * (kaynakAcik ? 1.5f : 1f) * Time.deltaTime);

        GorseliAyarla(guc);

        OyuncuDurumu oyuncu = OyuncuDurumu.Ornek;
        OyunYoneticisi oyun = OyunYoneticisi.Ornek;
        if (oyuncu != null && (oyun == null || oyun.OyunSuruyor))
        {
            Vector3 fark = oyuncu.KafaKonumu - transform.position;
            fark.y *= 0.5f;
            float yaricap = hasarYaricapi * Mathf.Lerp(0.5f, 1f, guc);
            if (fark.magnitude < yaricap)
                oyuncu.HasarAl(saniyedeHasar * guc * Time.deltaTime);
        }
    }

    void GorseliAyarla(float g)
    {
        if (alevKok != null) alevKok.localScale = Vector3.one * alevOlcegi * Mathf.Lerp(0.45f, 1.2f, g);
        else if (alevler != null)
        {
            var ana = alevler.main;
            ana.startSizeMultiplier = alevBoyu * Mathf.Lerp(0.3f, 1.2f, g);
        }
        if (duman != null)
        {
            var ana = duman.main;
            ana.startSizeMultiplier = dumanBoyu * Mathf.Lerp(0.4f, 1.3f, g);
        }
        if (atesIsigi != null)
            atesIsigi.intensity = isikGucu * Mathf.Lerp(0.4f, 1f, g) * (0.85f + 0.15f * Mathf.PerlinNoise(Time.time * 6f, 0f));
        if (ses != null) ses.volume = Mathf.Lerp(0.3f, 0.9f, g);
    }
}
