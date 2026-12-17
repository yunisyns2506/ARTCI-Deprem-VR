using UnityEngine;

public enum AletTuru
{
    Sondurucu,   // yangın söndürücü: önce pimi çek, sonra sık
    Fener,       // el feneri: aç/kapa, pili azalır
    Duduk,       // düdük: ağza götürüp tetiğe bas
    Vurucu       // demir çubuk: boruya vur
}

/// <summary>
/// Elde tutulan alet (yangın söndürücü, el feneri).
///  - VR'da: nesnedeki XR Grab Interactable ile tutulur; tetik basılınca KullanBasla(),
///    bırakılınca KullanBitir() çağrılır (sahne kurucu bağlar).
///  - Masaüstünde: E ile alınır, F basılı tutularak kullanılır, Q ile bırakılır.
/// Nesnenin ileri yönü (+Z) aletin ucudur.
/// </summary>
public class ElAleti : MonoBehaviour
{
    public AletTuru tur = AletTuru.Sondurucu;
    public string ad = "Yangın söndürücü";

    [Tooltip("Aletin ucu (püskürtme / ışık buradan çıkar). Boşsa nesnenin kendisi.")]
    public Transform uc;

    [Header("Söndürücü")]
    public ParticleSystem puskurtme;
    public GameObject pim;
    public float menzil = 4f;
    [Tooltip("Söndürücüdeki toz miktarı (saniye)")]
    public float doluluk = 14f;

    [Header("Fener")]
    public Light isik;
    [Tooltip("Pil süresi (saniye)")]
    public float pil = 240f;

    [Tooltip("Alınca tamamlanacak görev (boş olabilir).")]
    public Gorev almaGorevi;

    [Header("Durum (otomatik)")]
    public bool elde;
    public bool kullaniliyor;
    public bool pimCekildi;
    public bool acik;

    public static ElAleti MasaustundeTutulan;

    Rigidbody govde;
    float isikGucu;
    float sesSayaci;
    float beklemeSayaci;
    Vector3 sonUcKonumu;
    float ucHizi, enHizli;       // enHizli: son anların en yüksek hızı (çarpınca uç yavaşlar)

    /// Elin kavradığı yer: +Y başparmağın yönü (aletin ucu).
    public Transform Sap { get; private set; }

    UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable tutma;

    /// VR'da verilen kumandanın tuttuğu alet.
    public static ElAleti VrTutulan(Transform kumanda)
    {
        for (int i = 0; i < hepsi.Count; i++)
        {
            ElAleti a = hepsi[i];
            if (a.tutma == null || !a.tutma.isSelected) continue;
            Component c = a.tutma.firstInteractorSelecting as Component;
            if (c != null && c.transform.IsChildOf(kumanda)) return a;
        }
        return null;
    }

    static readonly System.Collections.Generic.List<ElAleti> hepsi = new System.Collections.Generic.List<ElAleti>();
    void OnEnable() { hepsi.Add(this); }
    void OnDisable() { hepsi.Remove(this); }

    void Awake()
    {
        govde = GetComponent<Rigidbody>();
        tutma = GetComponent<UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable>();
        Transform tn = transform.Find("TutmaNoktasi");
        Sap = new GameObject("Sap").transform;
        Sap.SetParent(transform, false);
        Sap.localPosition = tn != null ? tn.localPosition : Vector3.zero;
        Sap.localRotation = Quaternion.Euler(90f, 0f, 0f);
        if (uc == null) uc = transform;
        if (isik != null)
        {
            isikGucu = isik.intensity;
            isik.enabled = false;
        }
        if (puskurtme != null) puskurtme.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
    }

    // ---------------- VR olayları ve masaüstü kontrolü burayı çağırır ----------------
    public void Alindi()
    {
        elde = true;
        if (almaGorevi != null) almaGorevi.Tamamla();
        OyunYoneticisi oyun = OyunYoneticisi.Ornek;
        if (oyun == null) return;
        if (tur == AletTuru.Sondurucu)
            oyun.Uyar(pimCekildi ? "Söndürücü elinde. Tetiğe (masaüstü: sol tık) basılı tutarak sık." : "Söndürücüyü aldın. Önce pimi çek: tetiğe (masaüstü: sol tık) bir kez bas.");
        else if (tur == AletTuru.Fener)
            oyun.Uyar("Feneri aldın. Tetik (masaüstü: sol tık) ile aç / kapa.");
        else if (tur == AletTuru.Duduk)
            oyun.Uyar(Masaustu ? "Düdük elinde. Sol tıkla çal; sessizlik anını bekle." : "Düdük elinde. Ağzına götür, tetikle üfle; sessizlik anını bekle.");
        else
            oyun.Uyar(Masaustu ? "Demir çubuk elinde. Boruya bakıp sol tıkla sertçe vur." : "Demir çubuk elinde. Kolunu savurup boruya sertçe vur.");
    }

    static bool Masaustu { get { return OyuncuSecici.Ornek == null || OyuncuSecici.Ornek.masaustuAcik; } }

    /// Masaüstünde yumruğun içindeki duruş: çubuk ve düdük başparmağın yanından yukarı çıkar.
    Quaternion Durus { get { return tur == AletTuru.Vurucu ? Quaternion.Euler(-56f, -14f, 0f) : tur == AletTuru.Duduk ? Quaternion.Euler(-48f, -24f, 0f) : Quaternion.identity; } }

    /// Masaüstünde elin hareketi: çubuk savrulur, düdük ağza gider. 0: yok.
    float savurma;
    Vurulabilir vurulacak;

    void Savur()
    {
        if (savurma <= 0f) return;
        float sure = tur == AletTuru.Duduk ? 0.75f : 0.42f, once = savurma;
        savurma = Mathf.Max(0f, savurma - Time.deltaTime / sure);
        float o = 1f - savurma;
        if (tur == AletTuru.Duduk)
        {
            float a = Mathf.SmoothStep(0f, 1f, o / 0.25f) * Mathf.SmoothStep(1f, 0f, (o - 0.75f) / 0.25f);
            Transform k = OyuncuDurumu.Ornek.kafa;
            transform.position = Vector3.Lerp(transform.parent.position, k.position + k.forward * 0.20f - k.up * 0.11f, a);
            transform.rotation = Quaternion.Slerp(transform.parent.rotation * Durus, k.rotation * Quaternion.Euler(-12f, 180f, 0f), a);
            if (once > 0.72f && savurma <= 0.72f) DudukUfle();
        }
        else
        {
            // Geri çekilir, hızla vurur, geri seker.
            float a = o < 0.35f ? -34f * Mathf.SmoothStep(0f, 1f, o / 0.35f) : o < 0.5f ? Mathf.Lerp(-34f, 44f, (o - 0.35f) / 0.15f) : Mathf.Lerp(44f, 0f, Mathf.SmoothStep(0f, 1f, (o - 0.5f) / 0.5f));
            float v = o < 0.35f ? -0.25f * Mathf.SmoothStep(0f, 1f, o / 0.35f) : o < 0.5f ? Mathf.Lerp(-0.25f, 1f, (o - 0.35f) / 0.15f) : 1f - Mathf.SmoothStep(0f, 1f, (o - 0.5f) / 0.5f);
            transform.localRotation = Quaternion.Euler(-56f + a, -14f * (1f - Mathf.Max(0f, v)), 0f);
            transform.localPosition = new Vector3(-0.10f, 0.12f, 0.10f) * v;
            if (once > 0.5f && savurma <= 0.5f && vurulacak != null) { vurulacak.Vuruldu(0.85f, vurulacak.GetComponent<Collider>().ClosestPoint(uc.position)); vurulacak = null; }
        }
        if (savurma <= 0f) { transform.localPosition = Vector3.zero; transform.localRotation = Durus; }
    }

    void DudukUfle()
    {
        SesUretici.Cal(SesUretici.Duduk, transform.position, 0.85f);
        OyuncuEli.Titret(OyuncuEli.Yakin(transform.position), 0.5f, 0.35f);
        if (EnkazYoneticisi.Ornek != null) EnkazYoneticisi.Ornek.DudukCal();
    }

    public void Birakildi()
    {
        elde = false;
        KullanBitir();
    }

    public void KullanBasla()
    {
        if (tur == AletTuru.Sondurucu)
        {
            if (!pimCekildi)
            {
                pimCekildi = true;
                if (pim != null) pim.SetActive(false);
                SesUretici.Cal(SesUretici.MetalKucuk, transform.position, 0.6f);
                if (OyunYoneticisi.Ornek != null)
                    OyunYoneticisi.Ornek.Uyar("Pim çekildi. Ateşin dibine nişan al ve sık!");
                return;
            }
            if (doluluk <= 0f)
            {
                if (OyunYoneticisi.Ornek != null) OyunYoneticisi.Ornek.Uyar("Söndürücü boşaldı!");
                return;
            }
            kullaniliyor = true;
            if (puskurtme != null) puskurtme.Play();
        }
        else if (tur == AletTuru.Fener)
        {
            acik = !acik && pil > 0f;
            if (isik != null) isik.enabled = acik;
            SesUretici.Cal(SesUretici.Tik, transform.position, 0.4f);
        }
        else if (tur == AletTuru.Duduk)
        {
            if (beklemeSayaci > 0f) return;
            beklemeSayaci = 0.9f;
            if (Masaustu) { savurma = 1f; return; }
            OyuncuDurumu oyuncu = OyuncuDurumu.Ornek;
            if (oyuncu == null || oyuncu.kafa == null) return;
            Vector3 agiz = oyuncu.kafa.position + oyuncu.kafa.forward * 0.07f - oyuncu.kafa.up * 0.08f;
            if (Vector3.Distance(uc.position, agiz) > 0.16f)
            {
                beklemeSayaci = 0.3f;
                if (OyunYoneticisi.Ornek != null) OyunYoneticisi.Ornek.Uyar("Düdüğü ağzına götür, sonra tetiğe bas.");
                return;
            }
            DudukUfle();
        }
        else if (tur == AletTuru.Vurucu)
        {
            // VR'da tetik gerekmez: çubuk gerçekten savrulur. Masaüstünde sol tık savurur.
            if (!Masaustu || savurma > 0f) return;
            savurma = 1f;
            vurulacak = null;
            Transform k = OyuncuDurumu.Ornek.kafa;
            foreach (RaycastHit h in Physics.SphereCastAll(k.position - k.forward * 0.1f, 0.10f, k.forward, 1.5f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide))
            {
                Vurulabilir v = h.collider.GetComponentInParent<Vurulabilir>();
                if (v != null) vurulacak = v;
            }
            if (vurulacak == null)
            {
                SesUretici.Cal(SesUretici.Kumas, transform.position, 0.3f);
                if (OyunYoneticisi.Ornek != null) OyunYoneticisi.Ornek.Uyar("Boruya bakarak vur.");
            }
        }
    }

    void Vur(Vurulabilir hedef)
    {
        if (beklemeSayaci > 0f) return;
        beklemeSayaci = 0.35f;
        hedef.Vuruldu(Mathf.Max(enHizli, ucHizi) / 2.6f, uc.position);
        enHizli = 0f;
    }

    // VR'da çubuğun ucu boruya hızla çarpınca
    void OnTriggerEnter(Collider diger)
    {
        if (tur != AletTuru.Vurucu || !elde) return;
        Vurulabilir v = diger.GetComponentInParent<Vurulabilir>();
        if (v != null && Mathf.Max(ucHizi, enHizli) > 0.4f) Vur(v);
    }

    void OnCollisionEnter(Collision carpisma)
    {
        if (tur != AletTuru.Vurucu || !elde) return;
        Vurulabilir v = carpisma.collider.GetComponentInParent<Vurulabilir>();
        if (v != null && Mathf.Max(ucHizi, enHizli) > 0.4f) Vur(v);
    }

    public void KullanBitir()
    {
        if (tur == AletTuru.Sondurucu)
        {
            kullaniliyor = false;
            if (puskurtme != null) puskurtme.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }
    }

    void Update()
    {
        if (beklemeSayaci > 0f) beklemeSayaci -= Time.deltaTime;
        Savur();
        if (uc != null)
        {
            ucHizi = Time.deltaTime > 0f ? Vector3.Distance(uc.position, sonUcKonumu) / Time.deltaTime : 0f;
            sonUcKonumu = uc.position;
            enHizli = Mathf.Max(ucHizi, enHizli * Mathf.Exp(-9f * Time.deltaTime));
        }

        if (tur == AletTuru.Sondurucu && kullaniliyor)
        {
            doluluk -= Time.deltaTime;
            if (doluluk <= 0f)
            {
                doluluk = 0f;
                KullanBitir();
                if (OyunYoneticisi.Ornek != null) OyunYoneticisi.Ornek.Uyar("Söndürücü boşaldı!");
                return;
            }

            // Ucun önündeki yangını bul (biraz geniş bir ışınla).
            Ray isin = new Ray(uc.position, uc.forward);
            RaycastHit[] carpanlar = Physics.SphereCastAll(isin, 0.35f, menzil, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide);
            for (int i = 0; i < carpanlar.Length; i++)
            {
                Yangin y = carpanlar[i].collider.GetComponentInParent<Yangin>();
                if (y != null) y.Sondur(Time.deltaTime);
            }

            sesSayaci -= Time.deltaTime;
            if (sesSayaci <= 0f)
            {
                sesSayaci = 0.2f;
                Titret(0.3f);
            }
        }

        if (tur == AletTuru.Fener && acik)
        {
            pil -= Time.deltaTime;
            if (isik != null)
            {
                float oran = Mathf.Clamp01(pil / 30f);   // son 30 saniyede kararır
                isik.intensity = isikGucu * Mathf.Lerp(0.25f, 1f, oran);
            }
            if (pil <= 0f)
            {
                pil = 0f;
                acik = false;
                if (isik != null) isik.enabled = false;
            }
        }
    }

    void Titret(float guc)
    {
        UnityEngine.XR.InputDevice sag = UnityEngine.XR.InputDevices.GetDeviceAtXRNode(UnityEngine.XR.XRNode.RightHand);
        if (sag.isValid) sag.SendHapticImpulse(0u, guc, 0.15f);
    }

    // ---------------- Masaüstü test modu: elde taşıma ----------------
    public void MasaustundeAl(Transform elNoktasi)
    {
        if (MasaustundeTutulan != null && MasaustundeTutulan != this) MasaustundeTutulan.MasaustundeBirak();
        MasaustundeTutulan = this;
        if (govde != null) govde.isKinematic = true;
        Collider[] c = GetComponentsInChildren<Collider>();
        for (int i = 0; i < c.Length; i++) c[i].enabled = false;
        transform.SetParent(elNoktasi, false);
        transform.localPosition = Vector3.zero;
        transform.localRotation = Durus;
        Alindi();
    }

    public void MasaustundeBirak()
    {
        savurma = 0f;
        if (MasaustundeTutulan == this) MasaustundeTutulan = null;
        transform.SetParent(null, true);
        Collider[] c = GetComponentsInChildren<Collider>();
        for (int i = 0; i < c.Length; i++) c[i].enabled = true;
        if (govde != null) govde.isKinematic = false;
        Birakildi();
    }
}
