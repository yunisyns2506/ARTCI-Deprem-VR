using UnityEngine;

/// <summary>
/// Uzun süre ilerleme olmazsa sıradaki görevin nasıl yapılacağını kumanda tuşlarıyla söyler (Meta Quest 3S).
/// Bölüm başında bir kez temel kontrolleri gösterir; sarsıntıda Çök-Kapan-Tutun'u hatırlatır.
/// Masaüstünde nesneye bakınca zaten [E] ipucu çıktığı için yalnızca VR'da çalışır. OyuncuSecici ekler.
/// </summary>
public class KontrolIpucu : MonoBehaviour
{
    [Tooltip("Bu kadar saniye ilerleme olmazsa ipucu çıkar.")]
    public float bekleme = 20f;
    [Tooltip("İpucu yeniden gösterilmeden önce geçen süre.")]
    public float tekrar = 25f;

    const string Temel = "Kumanda: sol çubukla yürü, sağ çubukla dön. Yan tuş (orta parmak): tut / bırak. Tetik (işaret parmağı): kullan.";

    const string DepremIpucu = "Çök – Kapan – Tutun: masanın altına gir ve gerçekten çömel. Ellerini başının üstündeki yeşil halkalara götür; bir elinle yan tuşu basılı tutarak masa ayağına tutun.";

    float sonIlerleme, sonGosterim = -100f, sonDeprem = -100f, depremBasi = -1f;
    int bitenSayisi = -1;
    OyunAsamasi sonAsama;
    bool temelGosterildi;
    Gorev[] gorevler;

    void Start()
    {
        gorevler = FindObjectsByType<Gorev>(FindObjectsInactive.Include);
        sonIlerleme = Time.time;
    }

    void Update()
    {
        OyunYoneticisi oyun = OyunYoneticisi.Ornek;
        OyuncuSecici sec = OyuncuSecici.Ornek;
        if (oyun == null || sec == null || sec.masaustuAcik || !oyun.OyunSuruyor) return;

        int biten = 0;
        for (int i = 0; i < gorevler.Length; i++) if (gorevler[i] != null && gorevler[i].tamamlandi) biten++;
        if (biten != bitenSayisi || oyun.asama != sonAsama)
        {
            if (oyun.asama == OyunAsamasi.Deprem && sonAsama != OyunAsamasi.Deprem) depremBasi = Time.time;
            bitenSayisi = biten;
            sonAsama = oyun.asama;
            sonIlerleme = Time.time;
        }
        // Sarsıntı: korunmuyorsa 4 saniye sonra hatırlat (en önemli söz, öbür yazıların önüne geçer).
        if (oyun.asama == OyunAsamasi.Deprem)
        {
            OyuncuDurumu o = OyuncuDurumu.Ornek;
            bool korunuyor = (o != null && o.guvenliBolgede) || VrElGorseli.BasKorunuyor;
            if (!korunuyor && Time.time - depremBasi > 4f && Time.time - sonDeprem > 9f)
            {
                sonDeprem = Time.time;
                Goster(oyun, DepremIpucu);
            }
            return;
        }

        if (!string.IsNullOrEmpty(oyun.uyari)) return;          // başka bir söz ekrandayken araya girme

        if (!temelGosterildi && Time.time > 4f)
        {
            temelGosterildi = true;
            Goster(oyun, Temel);
            return;
        }

        if (Time.time - sonIlerleme < bekleme || Time.time - sonGosterim < tekrar) return;
        Gorev g = Siradaki(oyun);
        string ipucu = g != null ? Ipucu(g.baslik) : null;
        Goster(oyun, ipucu ?? (g != null ? "Sıradaki işin: " + g.baslik + ". " + Temel : Temel));
    }

    void Goster(OyunYoneticisi oyun, string metin)
    {
        sonGosterim = Time.time;
        oyun.Uyar(metin);
    }

    Gorev Siradaki(OyunYoneticisi oyun)
    {
        Gorev en = null;
        for (int i = 0; i < gorevler.Length; i++)
        {
            Gorev g = gorevler[i];
            if (g == null || g.tamamlandi || g.gizli || !g.gameObject.activeInHierarchy) continue;
            if (oyun.asama == OyunAsamasi.Hazirlik && !g.hazirlikta) continue;
            if (oyun.asama == OyunAsamasi.Tahliye && g.depremde) continue;
            if (en == null || g.sira < en.sira) en = g;
        }
        return en;
    }

    /// Görev başlığına göre kumanda tuşlarıyla anlatım.
    public static string Ipucu(string baslik)
    {
        string b = baslik.ToLowerInvariant();
        if (b.Contains("çök")) return "Masanın altına gir, çömel; ellerini başının üstündeki yeşil halkalara götür, bir elinle yan tuşu basılı tutup masa ayağına tutun.";
        if (b.Contains("çantanla koru")) return "Çantayı yan tuşa bir kez basarak al (tuşu bırakınca düşmez), sonra çantayı başının hemen üstüne kaldır ve öyle yürü.";
        if (b.Contains("çantanı al")) return "Çantaya elini uzat ve yan tuşa bir kez bas: çanta elinde kalır. Bırakmak için yan tuşa yeniden bas.";
        if (b.Contains("çantasını hazırla")) return "Çantayı bir elinle yan tuşa basarak al. Öbür elinle eşyaları al ve çantanın üstüne götürüp yan tuşa yeniden basarak içine bırak.";
        if (b.Contains("sabitle")) return "L demiri yan tuşla al, mobilyanın üstü ile duvarın birleştiği köşeye götürüp yan tuşa yeniden basarak bırak; yerine oturur. Sonra matkabı al, ucunu vidaya dik dayayıp tetiğe bas.";
        if (b.Contains("koli")) return "Koliyi yan tuşa bir kez basarak al, yere indir ve yan tuşa yeniden basarak bırak.";
        if (b.Contains("yangın")) return "Söndürücüyü yan tuşla al. Öbür elinle pimin halkasını yan tuşu basılı tutarak çek, sonra hortumun ucunu tut ve ateşin dibine doğru tetiğe bas.";
        if (b.Contains("vana")) return "Vananın koluna elini uzat, yan tuşu basılı tutarak kolu borunun yönüne dik gelecek şekilde çevir.";
        if (b.Contains("şalter")) return "Sigorta kutusundaki şalterin koluna uzan, yan tuşu basılı tutarak kolu aşağı indir.";
        if (b.Contains("plan")) return "Kapının yanındaki tahliye planına yaklaş ve bir iki saniye ona bak ya da işaret parmağınla dokun.";
        if (b.Contains("levha")) return "Koridorda yeşil ACİL ÇIKIŞ levhasını ara ve o yöne yürü. Sol çubukla yürü, sağ çubukla dön.";
        if (b.Contains("güvenli alan")) return "Öğretmeni dinle ve gösterdiği güvenli yerlere (sağlam masanın altı, iç duvar dibi) yürü.";
        if (b.Contains("otur")) return "Sırana yürü ve sandalyenin arkalığını yan tuşa basarak tut: oturursun.";
        if (b.Contains("söyle") || b.Contains("yardım çağır")) return "Kişilere yaklaş, elini ağzının yanına götür ya da sol kumandada X düğmesine basarak seslen.";
        if (b.Contains("çocuğu")) return "Etrafa bak, sesi takip et. Çocuğu görünce yaklaş, elini ağzının yanına götür ya da X düğmesine basarak seslen.";
        if (b.Contains("yoklama")) return "Bahçedeki öğretmenin yanına yürü. Seni arayınca elini ağzının yanına götür ya da X düğmesine bas: 'Buradayım!'";
        if (b.Contains("güvenli yolu")) return "Yeşil acil çıkış levhalarını izleyerek merdivenden in. Asansörü kullanma.";
        if (b.Contains("bez")) return "Yerdeki bezi yan tuşa basarak al ve ağzına, burnuna götür.";
        if (b.Contains("vurarak")) return "Sol yandaki duvara elinle sertçe vur. İki vuruş yeter.";
        if (b.Contains("ses ver")) return "Makineler susunca düdüğü ağzına götürüp tetiğe bas ya da demir çubukla boruya sertçe vur.";
        return null;
    }
}
