using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;

/// <summary>
/// Depremi oynatır. Kamerayı SARSMAZ (mide bulantısı yapmasın diye);
/// bunun yerine listedeki eşyalara sağa sola kuvvet uygular, asılı nesneleri
/// düşürür, ışıkları titretir ve kumandaları titreştirir.
///
/// Şiddet ve süre her oynayışta verilen aralıktan rastgele seçilir.
/// Oyuncu güvenli bölgede değilse deprem boyunca canı azalır.
/// </summary>
public class DepremYoneticisi : MonoBehaviour
{
    [Header("Şiddet: eşyalara uygulanan yatay ivme (m/s²)")]
    public float enAzSiddet = 5f;
    public float enCokSiddet = 9f;

    [Header("Süre (saniye)")]
    public float enAzSure = 12f;
    public float enCokSure = 18f;

    [Tooltip("0 = her oynayışta farklı deprem. Başka bir sayı = hep aynı deprem (test için).")]
    public int tohum = 0;

    [Header("Sarsılacak eşyalar (Rigidbody)")]
    public List<Rigidbody> sarsilacaklar = new List<Rigidbody>();

    [Tooltip("Deprem başlayınca serbest kalıp düşecek asılı nesneler (lamba, projeksiyon).")]
    public List<Rigidbody> dusecekler = new List<Rigidbody>();

    [Header("Oyuncuya hasar")]
    [Tooltip("Açıkta duran oyuncunun saniyede kaybettiği can.")]
    public float saniyedeHasar = 7f;
    [Tooltip("Güvenli bölgedeyken hasar bu sayıyla çarpılır (0.2 = %80 azalır).")]
    public float guvenliBolgeCarpani = 0.2f;

    [Header("Titreyen ışıklar")]
    public List<Light> titreyenIsiklar = new List<Light>();

    [Header("Durum (otomatik)")]
    public bool depremVar = false;
    [Tooltip("Artçı sırasında çömelmek (kafa yere yakın) de korur.")]
    public bool comelmekKorur = false;
    public float siddet;
    public float sure;
    public float kalanSure;

    [Header("Öncü titreşim (P dalgası)")]
    [Tooltip("Asıl sarsıntıdan önceki hafif titreşim (saniye). Dikkatli oyuncu bu sürede korunur.")]
    public float oncuSure = 0f;

    /// Sarsıntının o andaki gücü (0-1).
    public float Guc { get { return depremVar ? Zarf() : 0f; } }

    float yonAcisi;
    float gecenSure;
    float titresimSayaci;
    float[] isikGucleri;
    AudioSource gurleme;

    /// Depremi başlatır. OyunYoneticisi çağırır.
    public void Baslat()
    {
        System.Random rastgele = (tohum == 0) ? new System.Random() : new System.Random(tohum);
        siddet = Mathf.Lerp(enAzSiddet, enCokSiddet, (float)rastgele.NextDouble());
        sure = Mathf.Lerp(enAzSure, enCokSure, (float)rastgele.NextDouble());
        kalanSure = sure;
        gecenSure = 0f;
        depremVar = true;
        comelmekKorur = false;

        yonAcisi = (float)rastgele.NextDouble() * 360f;
        sure += oncuSure;
        kalanSure = sure;
        for (int i = 0; i < DevrilenMobilya.Hepsi.Count; i++) DevrilenMobilya.Hepsi[i].DepremBasladi();

        // Asılı nesneleri serbest bırak.
        for (int i = 0; i < dusecekler.Count; i++)
        {
            if (dusecekler[i] == null) continue;
            dusecekler[i].isKinematic = false;
            dusecekler[i].WakeUp();
        }

        // Derin gürleme sesi
        if (gurleme == null) gurleme = SesUretici.DonguKaynagi(gameObject, SesUretici.Gurleme, 0f, false);
        gurleme.volume = 0f;
        gurleme.Play();

        // Işıkların normal parlaklığını sakla.
        isikGucleri = new float[titreyenIsiklar.Count];
        for (int i = 0; i < titreyenIsiklar.Count; i++)
            isikGucleri[i] = titreyenIsiklar[i] != null ? titreyenIsiklar[i].intensity : 0f;
    }

    /// Daha kısa ve zayıf bir artçı sarsıntı başlatır (tahliye sırasında).
    public void ArtciBaslat(float siddetOrani, float artciSuresi)
    {
        siddet = Mathf.Lerp(enAzSiddet, enCokSiddet, 0.5f) * siddetOrani;
        sure = artciSuresi;
        kalanSure = sure;
        gecenSure = 0f;
        depremVar = true;
        comelmekKorur = true;
        if (gurleme == null) gurleme = SesUretici.DonguKaynagi(gameObject, SesUretici.Gurleme, 0f, false);
        gurleme.volume = 0f;
        gurleme.Play();
        isikGucleri = new float[titreyenIsiklar.Count];
        for (int i = 0; i < titreyenIsiklar.Count; i++)
            isikGucleri[i] = titreyenIsiklar[i] != null ? titreyenIsiklar[i].intensity : 0f;
    }

    /// Oyuncu şu an sarsıntıdan korunuyor mu?
    public bool OyuncuKorunuyor(OyuncuDurumu oyuncu)
    {
        if (oyuncu == null) return false;
        if (oyuncu.guvenliBolgede || (comelmekKorur && Tutunma.Tutunuyor)) return true;
        return comelmekKorur && oyuncu.KafaYuksekligi < 1.15f;
    }

    public void Durdur()
    {
        depremVar = false;
        kalanSure = 0f;
        if (gurleme != null) gurleme.Stop();
        if (isikGucleri != null)
        {
            for (int i = 0; i < titreyenIsiklar.Count; i++)
                if (titreyenIsiklar[i] != null) titreyenIsiklar[i].intensity = isikGucleri[i];
        }
    }

    /// Depremin o andaki gücü (0-1). Yavaş başlar, sonuna doğru söner.
    float Zarf()
    {
        if (gecenSure < oncuSure) return 0.10f * Mathf.Clamp01(gecenSure / 0.5f);
        float baslangic = Mathf.Clamp01((gecenSure - oncuSure) / 2f);
        if (oncuSure > 0f) baslangic = Mathf.Max(0.10f, baslangic);
        float bitis = Mathf.Clamp01(kalanSure / 3f);
        return Mathf.Min(baslangic, bitis);
    }

    void FixedUpdate()
    {
        if (!depremVar) return;

        // Sağa-sola ve ileri-geri, birbirinden farklı hızlarda salınan ivme.
        float t = Time.time;
        Vector3 ivme = new Vector3(
            Mathf.Sin(t * 11f) + 0.5f * Mathf.Sin(t * 23f),
            0f,
            Mathf.Sin(t * 9f + 1.3f) + 0.5f * Mathf.Sin(t * 19f));
        // Uzun periyotlu ana dalga: yüksek mobilyayı asıl deviren budur. Yönü her depremde farklıdır.
        ivme += Quaternion.Euler(0f, yonAcisi + 25f * Mathf.Sin(t * 0.7f), 0f) * Vector3.forward * (1.1f * Mathf.Sin(t * 5.2f));
        ivme *= siddet * Zarf();

        for (int i = 0; i < DevrilenMobilya.Hepsi.Count; i++) DevrilenMobilya.Hepsi[i].Sars(ivme * 0.55f);
        for (int i = 0; i < Sarsilan.Hepsi.Count; i++) Sarsilan.Hepsi[i].Sars(ivme);

        for (int i = 0; i < sarsilacaklar.Count; i++)
        {
            Rigidbody rb = sarsilacaklar[i];
            if (rb == null || rb.isKinematic) continue;
            rb.WakeUp();
            rb.AddForce(ivme, ForceMode.Acceleration);
        }
        for (int i = 0; i < dusecekler.Count; i++)
        {
            Rigidbody rb = dusecekler[i];
            if (rb == null || rb.isKinematic) continue;
            rb.AddForce(ivme * 0.5f, ForceMode.Acceleration);
        }
    }

    void Update()
    {
        if (!depremVar) return;

        gecenSure += Time.deltaTime;
        kalanSure -= Time.deltaTime;
        if (kalanSure <= 0f)
        {
            Durdur();
            return;
        }

        float guc = Zarf();
        if (gurleme != null) gurleme.volume = Mathf.Clamp01(guc * 0.9f);

        // Oyuncuya hasar: güvenli bölgede çok daha az.
        OyuncuDurumu oyuncu = OyuncuDurumu.Ornek;
        if (oyuncu != null && EnkazYoneticisi.Ornek == null)      // enkaz altında hasarı başını koruyup korumadığı belirler
        {
            float carpan = oyuncu.guvenliBolgede ? (Tutunma.Tutunuyor ? 0f : guvenliBolgeCarpani) : (OyuncuKorunuyor(oyuncu) ? 0.3f : 1f);
            if (VrElGorseli.BasKorunuyor) carpan *= 0.5f;
            oyuncu.HasarAl(saniyedeHasar * carpan * guc * Time.deltaTime);
        }

        // Işıklar titresin.
        for (int i = 0; i < titreyenIsiklar.Count; i++)
        {
            if (titreyenIsiklar[i] == null) continue;
            float oran = (Random.value < 0.25f * guc) ? 0.15f : 1f;
            titreyenIsiklar[i].intensity = isikGucleri[i] * oran;
        }

        // Kumandalar saniyede 10 kez kısa kısa titresin.
        titresimSayaci -= Time.deltaTime;
        if (titresimSayaci <= 0f)
        {
            titresimSayaci = 0.1f;
            float titresim = Mathf.Clamp01(guc * siddet / Mathf.Max(0.01f, enCokSiddet));
            Titret(XRNode.LeftHand, titresim);
            Titret(XRNode.RightHand, titresim);
        }
    }

    static void Titret(XRNode el, float guc)
    {
        InputDevice cihaz = InputDevices.GetDeviceAtXRNode(el);
        if (cihaz.isValid) cihaz.SendHapticImpulse(0u, guc, 0.1f);
    }
}
