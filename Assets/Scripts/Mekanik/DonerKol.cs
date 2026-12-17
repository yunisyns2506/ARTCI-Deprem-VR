using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Elle çevrilen her şey: gaz vanası, sigorta şalteri, kapı, pencere kanadı.
/// VR'da kolu tutup çevirirsin; masaüstünde tıklayınca kendiliğinden döner.
/// </summary>
public class DonerKol : MonoBehaviour
{
    public VrTutamak tutamak;
    [Tooltip("Dönüş ekseni (bu nesnenin yerel ekseni).")]
    public Vector3 eksen = Vector3.up;
    [Tooltip("0 ile bu açı arasında döner (derece, eksi olabilir).")]
    public float sonAci = 90f;
    [Tooltip("Sıfır değilse dönmez, bu yönde kayar (çekmece). Üst nesneye göre, metre.")]
    public Vector3 kayma = Vector3.zero;
    [Tooltip("Bırakınca en yakın uca oturur (vana, şalter). Kapıda kapalı.")]
    public bool uclaraOtur = true;
    public float otomatikHiz = 2.2f;
    public AudioClip sesKlibi;
    [Tooltip("Masaüstünde bakınca görünen yazı: başta ve sonda.")]
    public string ipucuBasta = "Çevir";
    public string ipucuSonda = "Geri çevir";
    [Tooltip("Yalnızca deprem bittikten sonra çevrilebilir.")]
    public bool kilitli;


    [Tooltip("Son açıya ulaşınca.")]
    public UnityEvent sonaGeldi = new UnityEvent();
    [Tooltip("Başlangıca dönünce.")]
    public UnityEvent basaGeldi = new UnityEvent();

    [Range(0f, 1f)] public float oran;

    Quaternion aci0;
    Vector3 yer0;
    float elAcisi, hedef = -1f;
    int uc;
    bool kuruldu;

    public bool Sonda { get { return oran > 0.97f; } }
    public bool Basta { get { return oran < 0.03f; } }

    void Awake() { Kur(); }

    void Kur()
    {
        if (kuruldu) return;
        kuruldu = true;
        aci0 = transform.localRotation;
        yer0 = transform.localPosition;
        uc = oran > 0.97f ? 1 : 0;
        tur = Kayar ? Tur.Cekmece : ipucuBasta.Contains("Dolab") ? Tur.Dolap : ipucuBasta.ToLowerInvariant().Contains("kapıyı") || ipucuBasta.Contains("kapısını") ? Tur.Kapi : Tur.Kol;
        if (tutamak != null)
        {
            tutamak.Tutuldu += () => { elAcisi = ElAcisi(); hedef = -1f; };
            tutamak.Birakildi += () => { if (uclaraOtur) hedef = oran > 0.5f ? 1f : 0f; };
        }
        Uygula();
    }

    /// Masaüstünde ve olaylarda: öbür uca döndürür.
    public void Cevir() { Git(oran > 0.5f ? 0f : 1f); }
    public void Git(float o) { hedef = Mathf.Clamp01(o); }

    float ElAcisi()
    {
        Transform e = tutamak.El;
        if (e == null) return 0f;
        Transform p = transform.parent;
        if (Kayar) return Vector3.Dot(p != null ? p.InverseTransformPoint(e.position) : e.position, kayma.normalized);
        Vector3 y = e.position - transform.position;
        y = p != null ? p.InverseTransformDirection(y) : y;
        y = Quaternion.Inverse(aci0) * y;
        Vector3 ex = eksen.normalized;
        Vector3 a = Vector3.Cross(ex, Mathf.Abs(ex.y) < 0.9f ? Vector3.up : Vector3.right).normalized;
        Vector3 b = Vector3.Cross(ex, a);
        return Mathf.Atan2(Vector3.Dot(y, b), Vector3.Dot(y, a)) * Mathf.Rad2Deg;
    }

    void Update()
    {
        float eski = oran;
        if (tutamak != null && tutamak.Tutuluyor)
        {
            float a = ElAcisi();
            oran = Mathf.Clamp01(oran + (Kayar ? (a - elAcisi) / kayma.magnitude : Mathf.DeltaAngle(elAcisi, a) / sonAci));
            elAcisi = a;
            if (Mathf.Abs(oran - eski) * (Kayar ? 120f : Mathf.Abs(sonAci)) > 1.5f) tutamak.Titret(0.2f, 0.02f);
        }
        else if (hedef >= 0f)
        {
            oran = Mathf.MoveTowards(oran, hedef, Time.deltaTime * otomatikHiz);
            if (Mathf.Approximately(oran, hedef)) hedef = -1f;
        }
        if (Mathf.Approximately(eski, oran)) return;
        Uygula();
        bool kapak = tur != Tur.Kol;
        if (kapak && eski < 0.03f && oran >= 0.03f) SesUretici.Cal(UcSesi(true), transform.position, 0.6f);

        int yeni = oran > 0.97f ? 1 : oran < 0.03f ? 0 : uc;
        if (yeni == uc) return;
        uc = yeni;
        if (tutamak != null) tutamak.Titret(0.8f, 0.06f);
        if (!kapak || uc == 0) SesUretici.Cal(sesKlibi != null ? sesKlibi : UcSesi(uc == 1), transform.position, 0.6f);
        (uc == 1 ? sonaGeldi : basaGeldi).Invoke();
    }

    enum Tur { Kol, Kapi, Dolap, Cekmece }
    Tur tur;

    AudioClip UcSesi(bool sonda)
    {
        if (tur == Tur.Kapi) return sonda ? SesUretici.KapiAc : SesUretici.KapiKapat;
        if (tur == Tur.Dolap) return sonda ? SesUretici.DolapAc : SesUretici.DolapKapat;
        return tur == Tur.Cekmece ? (sonda ? SesUretici.Cekmece : SesUretici.DolapKapat) : SesUretici.Tik;
    }

    bool Kayar { get { return kayma != Vector3.zero; } }

    void Uygula()
    {
        if (Kayar) transform.localPosition = yer0 + kayma * oran;
        else transform.localRotation = aci0 * Quaternion.AngleAxis(sonAci * oran, eksen);
    }

    /// Depremde kapı gibi serbest kollar sallanır.
    public void Salla(float miktar)
    {
        if (uclaraOtur || (tutamak != null && tutamak.Tutuluyor) || oran < 0.03f) return;
        oran = Mathf.Clamp(oran + miktar, 0.04f, 1f);
        Uygula();
    }
}
