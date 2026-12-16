using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Birbirine bağlı ateş hücrelerinden oluşan gerçekçi yangın.
///  - Yayılır: yanan hücre komşularını ısıtır.
///  - Söndürme: toz alevin DİBİNE gelmeli ve bütün hücreler süpürülmelidir.
///  - Yağ yangınına çok yakından sıkmak yağı sıçratıp ateşi yayar.
///  - Gaz açıksa ya da toz tabakası inceyse ateş yeniden parlar.
///  - Çok büyürse taşınabilir söndürücü yetmez: kapıyı kapatıp çıkmak gerekir.
/// </summary>
public class AtesAlani : MonoBehaviour
{
    public static readonly List<AtesAlani> Hepsi = new List<AtesAlani>();

    [Header("Kaynak")]
    public bool gazAcik = true;

    [Header("Hız")]
    public float buyumeHizi = 0.05f;
    public float yayilmaHizi = 0.055f;
    [Tooltip("Tozun ateşi boğma gücü.")]
    public float bogmaGucu = 1.15f;

    [Header("Görsel")]
    public Light[] isiklar = new Light[0];
    public ParticleSystem duman;
    public DumanKatmani dumanKatmani;

    [Header("Oyuncu")]
    public float isiMesafesi = 1.5f;
    public float saniyedeHasar = 12f;

    public Gorev sondurmeGorevi;

    [Header("Durum (otomatik)")]
    public bool yaniyor;
    public bool sonduruldu;
    public bool kontrolsuz;
    public float toplamGuc;

    AtesHucresi[] hucreler;
    bool alevVardi;
    float[] isikGucu;
    float dumanOrani;
    AudioSource ses;
    float adim, guvenliSure, mesajSayaci;
    int tepeyeIsabet, dibeIsabet;
    float sonTepe, sonDip;            // son birkaç saniyenin isabetleri (uyarı için)

    public AtesHucresi[] Hucreler { get { return hucreler; } }
    public float Oran { get { return hucreler != null && hucreler.Length > 0 ? toplamGuc / hucreler.Length : 0f; } }

    /// Sıkılan tozun ne kadarı alevin dibine gitti (karne için, 0-1).
    public float NisanOrani { get { int t = tepeyeIsabet + dibeIsabet; return t > 0 ? dibeIsabet / (float)t : 0f; } }

    void OnEnable() { Hepsi.Add(this); }
    void OnDisable() { Hepsi.Remove(this); }

    void Awake()
    {
        hucreler = GetComponentsInChildren<AtesHucresi>(true);
        for (int i = 0; i < hucreler.Length; i++)
            for (int k = 0; k < hucreler.Length; k++)
                if (i != k && Vector3.Distance(hucreler[i].transform.position, hucreler[k].transform.position) < 0.62f)
                    hucreler[i].komsular.Add(hucreler[k]);

        isikGucu = new float[isiklar.Length];
        for (int i = 0; i < isiklar.Length; i++) { isikGucu[i] = isiklar[i].intensity; isiklar[i].enabled = false; }
        if (duman != null)
        {
            dumanOrani = duman.emission.rateOverTimeMultiplier;
            duman.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
    }

    public void Tutustur()
    {
        if (yaniyor || sonduruldu) return;
        yaniyor = true;
        for (int i = 0; i < hucreler.Length; i++)
            if (hucreler[i].beslenen) hucreler[i].siddet = 0.55f;
        if (duman != null) duman.Play();
        if (ses == null) ses = SesUretici.DonguKaynagi(gameObject, SesUretici.Ates, 0.7f, true);
        ses.Play();
    }

    /// Gaz vanası ya da ocak kapatıldı: beslenen hücreler artık sönebilir.
    public void GaziKes() { gazAcik = false; }

    /// <summary>Söndürücünün bir toz parçası buraya ulaştı.</summary>
    /// <param name="nokta">Tozun çarptığı yer</param>
    /// <param name="miktar">Toz miktarı (mesafe kaybı düşülmüş)</param>
    /// <param name="mesafe">Lüleden çarpma noktasına uzaklık</param>
    /// <param name="baslangic">Lüle ağzı</param>
    public void TozGeldi(Vector3 baslangic, Vector3 nokta, float miktar, float mesafe)
    {
        if (!yaniyor) return;
        bool dip = false, tepe = false;
        for (int i = 0; i < hucreler.Length; i++)
        {
            AtesHucresi h = hucreler[i];
            float d = Vector3.Distance(nokta, h.transform.position);
            if (d > 0.1f)
            {
                // Dibin hemen yanından geçip arkadaki duvara çarpan toz da kaplar (dolap altı gibi asılı yüzeyler).
                Vector3 yl = nokta - baslangic;
                float tt = Mathf.Clamp01(Vector3.Dot(h.transform.position - baslangic, yl) / Mathf.Max(0.001f, yl.sqrMagnitude));
                d = Mathf.Min(d, Vector3.Distance(h.transform.position, baslangic + yl * tt) + 0.06f);
            }
            const float R = 0.30f;
            if (d < R)
            {
                float m = miktar * (1f - d / R);
                h.toz = Mathf.Min(1f, h.toz + m);
                h.siddet = Mathf.Max(0f, h.siddet - m * bogmaGucu);
                if (h.Tehlikeli) dip = true;

                // Kızgın yağa dibinden basınçlı toz: yağ sıçrar.
                if (h.yakit == YakitTuru.Yag && h.siddet > 0.25f && mesafe < 1.15f)
                {
                    for (int k = 0; k < h.komsular.Count; k++)
                        h.komsular[k].isi = Mathf.Min(1f, h.komsular[k].isi + miktar * 1.6f * (1.15f - mesafe));
                    Mesaj("Çok yakınsın, kızgın yağı sıçratıyorsun! 2-3 metre geri çekil.", 5f);
                }
            }
            else if (h.Yaniyor)
            {
                // Toz alevin gövdesinden geçip arkaya gittiyse yalnızca bir an zayıflatır.
                Vector3 govde = h.transform.position + Vector3.up * (h.alevBoyu * 0.55f);
                Vector3 yol = nokta - baslangic;
                float t = Mathf.Clamp01(Vector3.Dot(govde - baslangic, yol) / Mathf.Max(0.001f, yol.sqrMagnitude));
                if (Vector3.Distance(govde, baslangic + yol * t) < h.alevBoyu * 0.45f)
                {
                    h.siddet = Mathf.Max(0.12f, h.siddet - miktar * 0.05f);
                    tepe = true;
                }
            }
        }
        if (dip) { dibeIsabet++; sonDip += 1f; }
        else if (tepe)
        {
            tepeyeIsabet++;
            sonTepe += 1f;
            if (sonTepe > 45f && sonDip < sonTepe * 0.4f)
                Mesaj("Toz alevin içinden geçip gidiyor. Lüleyi alevin dibine, yanan yüzeye çevir.", 7f);
        }
    }

    void Mesaj(string metin, float bekle)
    {
        if (mesajSayaci > 0f || OyunYoneticisi.Ornek == null) return;
        mesajSayaci = bekle;
        OyunYoneticisi.Ornek.Uyar(metin);
    }

    void Update()
    {
        if (mesajSayaci > 0f) mesajSayaci -= Time.deltaTime;
        float unut = Mathf.Exp(-Time.deltaTime * 0.8f);
        sonTepe *= unut; sonDip *= unut;
        if (!yaniyor) { GorseliAyarla(); return; }

        adim += Time.deltaTime;
        while (adim >= 0.05f) { Ilerle(0.05f); adim -= 0.05f; }
        GorseliAyarla();
        OyuncuyuYak();
    }

    void Ilerle(float dt)
    {
        toplamGuc = 0f;
        bool tehlike = false;
        for (int i = 0; i < hucreler.Length; i++)
        {
            AtesHucresi h = hucreler[i];
            bool besleniyor = h.beslenen && gazAcik;

            if (h.Yaniyor)
            {
                h.isi = 1f;
                h.korSuresi = 9f;
                float hava = 1f - h.toz;
                float hiz = buyumeHizi * (h.yakit == YakitTuru.Yag ? 1.6f : 1f);
                h.siddet = Mathf.Clamp01(h.siddet + hiz * hava * dt - Mathf.Max(0f, h.toz - 0.45f) * 0.9f * dt);
                if (besleniyor && h.siddet < 0.30f)
                {
                    h.siddet = 0.30f;
                    if (h.toz > 0.4f) Mesaj("Alev sönmüyor, gaz hâlâ geliyor. Önce gaz vanasını kapat!", 6f);
                }
                for (int k = 0; k < h.komsular.Count; k++)
                {
                    AtesHucresi n = h.komsular[k];
                    if (n.Yaniyor) continue;
                    float yukari = n.transform.position.y > h.transform.position.y + 0.15f ? 1.7f : 1f;   // ateş yukarı tırmanır
                    n.isi += h.siddet * yayilmaHizi * yukari * (1f - n.toz) * dt;
                }
            }
            else
            {
                if (h.korSuresi > 0f)
                {
                    // Sönmüş ama kızgın: toz tabakası inceyse yeniden parlar.
                    h.korSuresi -= dt;
                    h.isi = h.toz < 0.35f ? Mathf.Min(1f, h.isi) : Mathf.Max(0f, h.isi - 0.25f * dt);
                    if (h.toz < 0.35f && h.korSuresi < 6f) h.siddet = 0.14f;
                }
                else h.isi = Mathf.Max(0f, h.isi - 0.01f * dt);
                if (besleniyor && h.toz < 0.7f) h.siddet = 0.2f;
                if (h.isi >= 1f && h.korSuresi <= 0f && h.toz < 0.35f) h.siddet = 0.12f;
            }

            h.toz = Mathf.Max(0f, h.toz - (besleniyor ? 0.30f : 0.012f) * dt);
            toplamGuc += h.siddet;
            if (h.Tehlikeli) tehlike = true;
        }

        if (!kontrolsuz && Oran > 0.72f)
        {
            kontrolsuz = true;
            Mesaj("Yangın büyüdü, söndürücü artık yetmez. Kapıyı kapat, evi terk et ve 112'yi ara!", 12f);
        }

        bool alevVar = toplamGuc > 0.01f;
        if (alevVardi && !alevVar && tehlike) Mesaj("Alev söndü. Hemen gitme, kor yeniden parlayabilir.", 6f);
        alevVardi = alevVar;

        guvenliSure = tehlike ? 0f : guvenliSure + dt;
        if (guvenliSure > 1.5f) Sondu();
    }

    void Sondu()
    {
        yaniyor = false;
        sonduruldu = true;
        toplamGuc = 0f;
        if (duman != null) duman.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        if (ses != null) ses.Stop();
        if (sondurmeGorevi != null) sondurmeGorevi.Tamamla();
    }

    void GorseliAyarla()
    {
        float oran = Oran;
        if (dumanKatmani != null) dumanKatmani.kaynakGucu = yaniyor ? toplamGuc : 0f;

        Vector3 merkez = Vector3.zero;
        float agirlik = 0f;
        for (int i = 0; i < hucreler.Length; i++)
        {
            merkez += hucreler[i].transform.position * hucreler[i].siddet;
            agirlik += hucreler[i].siddet;
        }
        if (agirlik > 0.01f) merkez /= agirlik;

        for (int i = 0; i < isiklar.Length; i++)
        {
            isiklar[i].enabled = agirlik > 0.02f;
            if (!isiklar[i].enabled) continue;
            float t = Time.time * 7f + i * 31.7f;
            float titre = 0.72f + 0.38f * Mathf.PerlinNoise(t, 0.3f) + 0.14f * Mathf.PerlinNoise(t * 2.7f, 4.1f);
            isiklar[i].intensity = isikGucu[i] * Mathf.Clamp(agirlik * 0.45f, 0.12f, 1.7f) * titre;
            Vector3 oynama = new Vector3(Mathf.PerlinNoise(t, 1f) - 0.5f, Mathf.PerlinNoise(t, 2f) * 0.5f, Mathf.PerlinNoise(t, 3f) - 0.5f) * 0.10f;
            // Işık duvarın dibinde değil, alevin odaya bakan yüzünde durur; yoksa duvarda beyaz leke yapar.
            Vector3 odaya = dumanKatmani != null ? Vector3.ProjectOnPlane(dumanKatmani.transform.position - merkez, Vector3.up).normalized : Vector3.zero;
            isiklar[i].transform.position = merkez + Vector3.up * 0.30f + odaya * 0.50f + oynama;
        }
        if (duman != null && yaniyor && agirlik > 0.01f)
        {
            duman.transform.position = merkez + Vector3.up * 0.55f;
            var y = duman.emission;
            y.rateOverTimeMultiplier = dumanOrani * Mathf.Clamp(0.25f + oran * 1.6f, 0.25f, 1.6f);
        }
        if (ses != null) ses.volume = Mathf.Clamp(0.25f + oran, 0.25f, 1f);
    }

    void OyuncuyuYak()
    {
        OyuncuDurumu oyuncu = OyuncuDurumu.Ornek;
        OyunYoneticisi oyun = OyunYoneticisi.Ornek;
        if (oyuncu == null || (oyun != null && !oyun.OyunSuruyor)) return;
        float isiToplam = 0f;
        Vector3 k = oyuncu.KafaKonumu;
        for (int i = 0; i < hucreler.Length; i++)
        {
            if (!hucreler[i].Yaniyor) continue;
            Vector3 f = k - hucreler[i].transform.position;
            f.y *= 0.6f;
            isiToplam += hucreler[i].siddet * Mathf.Clamp01(1f - f.magnitude / isiMesafesi);
        }
        if (isiToplam > 0.02f) oyuncu.HasarAl(saniyedeHasar * Mathf.Min(1.5f, isiToplam) * Time.deltaTime);
    }
}
