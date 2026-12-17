using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

/// <summary>
/// Elde taşınan her şeyin ortak tabanı (söndürücü, matkap, L demir, koli, sandalye, vazo...).
///  VR         : XR Grab Interactable ile tutulur, tetik analog okunur; her el ayrı bir şey tutar.
///  Masaüstü   : E al, Q bırak. İki el vardır: matkap sağda, L demir solda durur.
///               Aletler kameraya bağlanır; "fiziksel" eşyalar ise fizikle taşınır, duvarın içinden geçmez.
/// </summary>
public class ElNesnesi : MonoBehaviour
{
    /// Masaüstünde iki elde olanlar.
    public static ElNesnesi SagEl, SolEl;
    static ElNesnesi sonAlinan;

    /// En son ele alınan nesne.
    public static ElNesnesi Eldeki
    {
        get
        {
            if (sonAlinan != null && sonAlinan.masaustunde) return sonAlinan;
            return SagEl != null ? SagEl : SolEl;
        }
    }

    /// Elde T türünden bir şey var mı?
    public static T Tutulan<T>() where T : ElNesnesi
    {
        T t = SagEl as T;
        return t != null ? t : SolEl as T;
    }

    /// Fizikle taşınan eşya (sandalye, koli, vazo...).
    public static ElNesnesi Tasinan
    {
        get
        {
            if (SagEl != null && SagEl.fiziksel) return SagEl;
            return SolEl != null && SolEl.fiziksel ? SolEl : null;
        }
    }

    public static int BosEl { get { return (SagEl == null ? 1 : 0) + (SolEl == null ? 1 : 0); } }

    public string ad = "Eşya";
    [Tooltip("Arayüzde görünen kısa ad (\"Matkap\").")]
    public string kisaAd = "";
    [Tooltip("Elindeyken görünen kısa kullanım ipucu (masaüstü).")]
    public string kullanimIpucu = "";

    [Header("Masaüstünde eldeki duruş (kameraya göre)")]
    public Vector3 elKonumu = new Vector3(0.24f, -0.26f, 0.55f);
    public Vector3 elAcisi = Vector3.zero;
    [Tooltip("Boşsa sol ele alınır (L demir).")]
    public bool solda;
    [Tooltip("İki elle tutulur; iki el de boş olmalı.")]
    public bool ikiElli;

    [Header("Fizikle taşıma")]
    [Tooltip("Kameraya yapışmaz; fizikle taşınır, çarpışmaları açık kalır.")]
    public bool fiziksel;
    [Tooltip("Sandalye gibi: yerden hafifçe kaldırılıp dik taşınır.")]
    public bool yerdeSurukle;

    protected Rigidbody govde;
    protected XRGrabInteractable tutma;
    protected XRBaseInputInteractor el;
    protected Transform kamera;
    protected bool masaustunde;
    float masaTetik, masaTetikHedef;
    Collider[] kapatilan;
    bool tersEl;

    // Fizikle taşıma durumu
    CharacterController oyuncu;
    float mesafe, yukseklik, donus, takilma, carpismaBekle;
    Quaternion tasimaAcisi;
    bool yercekimi;
    int[] katmanlar;

    public bool Elde { get { return el != null || masaustunde; } }
    /// Masaüstü oyuncusunun elinde mi?
    public bool MasaElinde { get { return masaustunde; } }
    /// Son kez ne zaman elden bırakıldı?
    public float BirakmaZamani { get; private set; }

    /// Tetiğin ne kadar sıkıldığı (0-1).
    public float Tetik
    {
        get
        {
            if (el != null) return el.activateInput != null ? el.activateInput.ReadValue() : 0f;
            return masaTetik;
        }
    }

    protected virtual void Awake()
    {
        BirakmaZamani = -100f;
        govde = GetComponent<Rigidbody>();
        tutma = GetComponent<XRGrabInteractable>();
        if (tutma == null) return;
        tutma.selectEntered.AddListener(VrTutuldu);
        tutma.selectExited.AddListener(VrBirakildi);
    }

    void VrTutuldu(SelectEnterEventArgs a)
    {
        el = a.interactorObject as XRBaseInputInteractor;
        if (govde != null) govde.isKinematic = false;
        if (!vrTutulanlar.Contains(this)) vrTutulanlar.Add(this);
        Titret(0.4f, 0.06f);
        Alindi();
    }

    void VrBirakildi(SelectExitEventArgs a)
    {
        el = null;
        // Duvara asılı duran alet bir kez alındıktan sonra havada donmasın.
        if (govde != null) govde.isKinematic = false;
        BirakmaZamani = Time.time;
        Birakildi();
    }

    /// Aletin sapı: el tam buradan kavrar (yoksa null, eşya yanından tutulur).
    public Transform KavramaNoktasi { get { return tutma != null ? tutma.attachTransform : null; } }

    /// El görselinin yeri: Kendisi = genel kavrama, Ozel = verilen duruş, Serbest = bu el boşta görünür.
    public enum ElYeri { Kendisi, Ozel, Serbest }
    /// s: sağ el +1, sol el -1. yer/aci: avuç ortasının dünya duruşu (+Z parmaklar, +Y elin sırtı).
    public virtual ElYeri ElDurusu(float s, out Vector3 yer, out Quaternion aci) { yer = transform.position; aci = transform.rotation; return ElYeri.Kendisi; }

    static readonly System.Collections.Generic.List<ElNesnesi> vrTutulanlar = new System.Collections.Generic.List<ElNesnesi>();

    /// VR'da verilen kumandanın tuttuğu eşya.
    public static ElNesnesi VrTutulan(Transform kumanda)
    {
        for (int i = vrTutulanlar.Count - 1; i >= 0; i--)
        {
            ElNesnesi e = vrTutulanlar[i];
            if (e == null || e.el == null) { vrTutulanlar.RemoveAt(i); continue; }
            if (e.el.transform.IsChildOf(kumanda)) return e;
        }
        return null;
    }

    protected virtual void Alindi() { }
    protected virtual void Birakildi() { }

    public void Titret(float guc, float sure)
    {
        if (el != null) el.SendHapticImpulse(Mathf.Clamp01(guc), sure);
    }

    /// VR elinden ya da masaüstünden zorla bırakır.
    public void EldenBirak()
    {
        if (masaustunde) MasaustundeBirak();
        else if (tutma != null && tutma.isSelected && tutma.interactionManager != null)
            tutma.interactionManager.CancelInteractableSelection((IXRSelectInteractable)tutma);
    }

    // ---------------- Masaüstü ----------------
    /// Şu an ele alınabilir mi? Alınamıyorsa nedenini yazar.
    public bool ElUygun(out string neden)
    {
        neden = "";
        if (fiziksel && ikiElli && BosEl < 2) { neden = "İki elin de boş olmalı   [Q] bırak"; return false; }
        if (fiziksel && BosEl == 0) { neden = "İki elin de dolu   [Q] bırak"; return false; }
        return true;
    }

    public virtual void MasaustundeAl(Transform kameraNoktasi)
    {
        if (masaustunde) return;
        kamera = kameraNoktasi;
        if (ikiElli)
        {
            if (SagEl != null) SagEl.MasaustundeBirak();
            if (SolEl != null) SolEl.MasaustundeBirak();
            SagEl = SolEl = this;
            tersEl = false;
        }
        else
        {
            bool sol = solda ? SolEl == null || SagEl != null : SagEl != null && SolEl == null;
            ElNesnesi eski = sol ? SolEl : SagEl;
            if (eski != null) eski.MasaustundeBirak();
            if (sol) SolEl = this; else SagEl = this;
            tersEl = sol != solda;
        }
        sonAlinan = this;
        masaustunde = true;
        if (fiziksel) FizikleTut();
        else
        {
            if (govde != null) { govde.isKinematic = true; govde.interpolation = RigidbodyInterpolation.None; }
            kapatilan = GetComponentsInChildren<Collider>();
            for (int i = 0; i < kapatilan.Length; i++) kapatilan[i].enabled = false;
            transform.SetParent(kamera, true);
        }
        Alindi();
    }

    public virtual void MasaustundeBirak()
    {
        if (!masaustunde) return;
        if (SagEl == this) SagEl = null;
        if (SolEl == this) SolEl = null;
        if (sonAlinan == this) sonAlinan = null;
        masaustunde = false;
        masaTetik = masaTetikHedef = 0f;
        BirakmaZamani = Time.time;
        if (fiziksel) { FizikleBirak(); Birakildi(); return; }
        transform.SetParent(null, true);

        // Duvarın içine bırakma: kameradan ileriye bakıp boş yere koy.
        Vector3 ileri = kamera.forward;
        Bounds b = Sinir();
        float r = Mathf.Clamp(Mathf.Max(b.extents.x, b.extents.z), 0.05f, 0.35f);
        float uzak = 0.75f;
        RaycastHit c;
        if (Physics.SphereCast(kamera.position, r, ileri, out c, uzak, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            uzak = Mathf.Max(0.1f, c.distance);
        Vector3 hedef = kamera.position + ileri * uzak;
        transform.position += hedef - b.center;
        transform.rotation = Quaternion.Euler(0f, kamera.eulerAngles.y, 0f);

        if (kapatilan != null) for (int i = 0; i < kapatilan.Length; i++) if (kapatilan[i] != null) kapatilan[i].enabled = true;
        if (govde != null)
        {
            govde.isKinematic = false;
            govde.interpolation = RigidbodyInterpolation.Interpolate;
            govde.linearVelocity = Vector3.zero;
            govde.angularVelocity = Vector3.zero;
        }
        Birakildi();
    }

    // ---------------- Fizikle taşıma ----------------
    void FizikleTut()
    {
        oyuncu = kamera.GetComponentInParent<CharacterController>();
        kapatilan = GetComponentsInChildren<Collider>();
        OyuncuyaCarpma(false);
        // Bakış ışını elindeki eşyaya takılmasın.
        katmanlar = new int[kapatilan.Length];
        for (int i = 0; i < kapatilan.Length; i++) { katmanlar[i] = kapatilan[i].gameObject.layer; kapatilan[i].gameObject.layer = 2; }
        govde.isKinematic = false;
        yercekimi = govde.useGravity;
        govde.useGravity = false;
        Bounds b = Sinir();
        float yari = Mathf.Max(b.extents.x, b.extents.z);
        float uzak = Vector3.ProjectOnPlane(govde.worldCenterOfMass - kamera.position, Vector3.up).magnitude;
        mesafe = Mathf.Clamp(uzak, 0.35f + yari, 0.65f + yari);
        yukseklik = govde.worldCenterOfMass.y - b.min.y;
        donus = 0f;
        takilma = 0f;
        float y = kamera.eulerAngles.y;
        tasimaAcisi = Quaternion.Euler(0f, yerdeSurukle ? transform.eulerAngles.y - y : 0f, 0f);
        if (!yerdeSurukle) tasimaAcisi = Quaternion.Inverse(Quaternion.Euler(0f, y, 0f)) * transform.rotation;
    }

    void FizikleBirak()
    {
        if (govde == null) return;
        for (int i = 0; i < kapatilan.Length; i++) if (kapatilan[i] != null) kapatilan[i].gameObject.layer = katmanlar[i];
        govde.useGravity = yercekimi;
        govde.linearVelocity = Vector3.ClampMagnitude(govde.linearVelocity, 1.2f);
        govde.angularVelocity *= 0.2f;
        carpismaBekle = 0.4f;
    }

    void OyuncuyaCarpma(bool ac)
    {
        if (oyuncu == null || kapatilan == null) return;
        for (int i = 0; i < kapatilan.Length; i++)
            if (kapatilan[i] != null) Physics.IgnoreCollision(oyuncu, kapatilan[i], !ac);
    }

    /// Fare tekeri: elindeki eşyayı çevir.
    public void Cevir(float derece) { if (fiziksel) donus += derece; }

    void FixedUpdate()
    {
        if (!fiziksel || kamera == null) return;
        if (!masaustunde)
        {
            // Oyuncu eşyanın içinden çıkınca çarpışma geri gelir.
            if (carpismaBekle <= 0f) return;
            carpismaBekle -= Time.fixedDeltaTime;
            if (carpismaBekle <= 0f)
            {
                if (oyuncu != null && Sinir().Intersects(oyuncu.bounds)) carpismaBekle = 0.2f;
                else OyuncuyaCarpma(true);
            }
            return;
        }
        Quaternion yatay = Quaternion.Euler(0f, kamera.eulerAngles.y + donus, 0f);
        Vector3 hedef;
        if (yerdeSurukle)
        {
            float zemin = oyuncu != null ? oyuncu.transform.position.y : kamera.position.y - 1.6f;
            // Yukarı bakınca eşya da kalkar; yoksa yerden iki parmak yukarıda süzülür.
            float kaldir = Mathf.Clamp01((kamera.forward.y + 0.25f) * 1.4f) * 0.7f;
            hedef = kamera.position + Vector3.ProjectOnPlane(kamera.forward, Vector3.up).normalized * mesafe;
            hedef.y = zemin + yukseklik + 0.03f + kaldir;
        }
        else
        {
            hedef = kamera.position + kamera.forward * mesafe + kamera.right * (ikiElli ? 0f : SolEl == this ? -0.12f : 0.12f) - kamera.up * 0.06f;
        }
        Vector3 fark = hedef - govde.worldCenterOfMass;
        float hafif = Mathf.Clamp(7f / Mathf.Max(0.5f, govde.mass), 0.35f, 1f);
        Vector3 istenen = Vector3.ClampMagnitude(fark * 11f, 4.5f * Mathf.Lerp(0.6f, 1f, hafif));
        govde.linearVelocity = Vector3.MoveTowards(govde.linearVelocity, istenen, 60f * hafif * Time.fixedDeltaTime);

        Quaternion d = yatay * tasimaAcisi * Quaternion.Inverse(govde.rotation);
        if (d.w < 0f) d = new Quaternion(-d.x, -d.y, -d.z, -d.w);
        float aci; Vector3 eksen;
        d.ToAngleAxis(out aci, out eksen);
        if (aci > 0.05f && !float.IsInfinity(eksen.x)) govde.angularVelocity = Vector3.ClampMagnitude(eksen.normalized * (aci * Mathf.Deg2Rad * 10f), 7f);
        else govde.angularVelocity = Vector3.zero;

        // Bir yere takılıp uzakta kaldıysa elden kayar.
        takilma = fark.magnitude > 0.75f ? takilma + Time.fixedDeltaTime : 0f;
        if (takilma > 0.8f) MasaustundeBirak();
    }

    Bounds Sinir()
    {
        Bounds b = new Bounds(transform.position, Vector3.one * 0.05f);
        Renderer[] r = GetComponentsInChildren<Renderer>();
        bool ilk = true;
        for (int i = 0; i < r.Length; i++)
        {
            if (r[i] is ParticleSystemRenderer || !r[i].enabled) continue;
            if (ilk) { b = r[i].bounds; ilk = false; } else b.Encapsulate(r[i].bounds);
        }
        return b;
    }

    public void MasaustuTetik(bool basili) { masaTetikHedef = basili ? 1f : 0f; }

    /// Sağ tık: öbür elle yapılan iş (pim çekmek gibi).
    public virtual void IkinciEl() { }

    protected virtual void Update()
    {
        masaTetik = Mathf.MoveTowards(masaTetik, masaTetikHedef, Time.deltaTime * 5f);
        if (!masaustunde || fiziksel || kamera == null) return;
        Vector3 k; Quaternion a;
        MasaustuDurus(out k, out a);
        float o = 1f - Mathf.Exp(-14f * Time.deltaTime);
        transform.localPosition = Vector3.Lerp(transform.localPosition, k, o);
        transform.localRotation = Quaternion.Slerp(transform.localRotation, a, o);
    }

    protected virtual void MasaustuDurus(out Vector3 konum, out Quaternion aci)
    {
        konum = tersEl ? new Vector3(-elKonumu.x, elKonumu.y, elKonumu.z) : elKonumu;
        aci = Quaternion.Euler(elAcisi);
    }

    protected virtual void OnDestroy()
    {
        if (SagEl == this) SagEl = null;
        if (SolEl == this) SolEl = null;
        if (sonAlinan == this) sonAlinan = null;
    }
}
