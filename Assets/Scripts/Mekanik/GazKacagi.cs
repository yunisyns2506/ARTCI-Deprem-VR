using UnityEngine;

/// <summary>
/// Depremde kopan doğal gaz bağlantısı. Gaz görünmez: oyuncu tıslamayı ve kokuyu (uyarı) fark eder.
/// Doğru sıra: elektriğe dokunma, vanayı kapat, pencereyi aç, çık.
/// </summary>
public class GazKacagi : MonoBehaviour
{
    public Transform kaynak;
    public float kokuMesafesi = 6f;
    [Tooltip("Vana kapanmadan bu kadar saniye geçerse gaz tehlikeli düzeye çıkar.")]
    public float tehlikeSuresi = 75f;
    public Gorev vanaGorevi;

    public bool aktif, vanaKapali, havalandi;
    public float yogunluk;

    AudioSource ses;
    bool kokuUyarisi, tehlikeUyarisi;

    public void Baslat()
    {
        if (aktif || vanaKapali) return;
        aktif = true;
        ses = SesUretici.DonguKaynagi(kaynak.gameObject, SesUretici.Tislama, 0.6f, true);
        ses.minDistance = 0.8f;
        ses.maxDistance = 12f;
        ses.Play();
    }

    public void VanaKapandi()
    {
        vanaKapali = true;
        if (ses != null) ses.Stop();
    }

    public void VanaAcildi()
    {
        vanaKapali = false;
        if (aktif && ses != null) ses.Play();
    }

    public void Havalandir() { havalandi = true; }

    /// Elektrik düğmesi ya da şalter kullanıldı. Ortamda gaz varsa kıvılcım tutuşturur.
    public bool Kivilcim()
    {
        if (!aktif || yogunluk < 0.12f) return false;
        OyunYoneticisi o = OyunYoneticisi.Ornek;
        if (o == null || o.asama != OyunAsamasi.Tahliye) return false;
        o.HataYap("Gaz kokusu varken elektrik düğmesine dokundun",
            "Gaz kokusu alırsan elektrik düğmelerine, prizlere ve şaltere dokunma; kıvılcım patlamaya yol açar. Önce gaz vanasını kapat, pencereyi aç.");
        o.Bitir(false, "Gaz varken şaltere dokundun, çıkan kıvılcım gazı patlattı. Önce vana, sonra pencere.");
        return true;
    }

    void Update()
    {
        if (!aktif) return;
        if (!vanaKapali) yogunluk = Mathf.Min(1f, yogunluk + Time.deltaTime / tehlikeSuresi);
        else yogunluk = Mathf.Max(0f, yogunluk - Time.deltaTime / (havalandi ? 14f : 90f));

        OyuncuDurumu p = OyuncuDurumu.Ornek;
        OyunYoneticisi o = OyunYoneticisi.Ornek;
        if (p == null || o == null || o.asama != OyunAsamasi.Tahliye) return;
        if (!kokuUyarisi && Vector3.Distance(p.KafaKonumu, kaynak.position) < kokuMesafesi)
        {
            kokuUyarisi = true;
            o.Uyar("Tıslama sesi var ve keskin bir gaz kokusu alıyorsun.");
        }
        if (yogunluk > 0.85f)
        {
            if (!tehlikeUyarisi) { tehlikeUyarisi = true; o.Uyar("Gaz yoğunlaşıyor! Vanayı hemen kapat ya da evi terk et."); }
            p.HasarAl(5f * Time.deltaTime);
        }
    }
}
