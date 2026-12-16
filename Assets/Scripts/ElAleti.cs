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
    float ucHizi;

    void Awake()
    {
        govde = GetComponent<Rigidbody>();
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
            oyun.Uyar("Düdüğü aldın. Ağzına götür ve tetiğe bas (masaüstü: sol tık). Sessizlik anını bekle!");
        else
            oyun.Uyar("Demir çubuğu aldın. Boruya vur (masaüstü: boruya bakıp sol tık).");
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
                SesUretici.Cal(SesUretici.Vurma, transform.position, 0.4f);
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
            SesUretici.Cal(SesUretici.Bildirim, transform.position, 0.25f);
        }
        else if (tur == AletTuru.Duduk)
        {
            if (beklemeSayaci > 0f) return;
            beklemeSayaci = 0.7f;
            OyuncuDurumu oyuncu = OyuncuDurumu.Ornek;
            bool masaustu = OyuncuSecici.Ornek != null && OyuncuSecici.Ornek.masaustuAcik;
            bool agizda = masaustu || (oyuncu != null && Vector3.Distance(uc.position, oyuncu.KafaKonumu) < 0.35f);
            if (!agizda)
            {
                if (OyunYoneticisi.Ornek != null) OyunYoneticisi.Ornek.Uyar("Düdüğü ağzına götür, sonra tetiğe bas.");
                return;
            }
            if (EnkazYoneticisi.Ornek != null) EnkazYoneticisi.Ornek.DudukCal();
            else SesUretici.Cal(SesUretici.Duduk, transform.position, 0.8f);
        }
        else if (tur == AletTuru.Vurucu)
        {
            // Masaüstünde ya da VR'da tetikle: çubuk boruya yakınsa vurmuş sayılır.
            Vurulabilir hedef = YakindakiHedef(1.4f);
            if (hedef != null) Vur(hedef);
            else if (OyunYoneticisi.Ornek != null) OyunYoneticisi.Ornek.Uyar("Boruya yaklaş ya da çubuğu boruya çarp.");
        }
    }

    Vurulabilir YakindakiHedef(float yaricap)
    {
        Collider[] yakinlar = Physics.OverlapSphere(uc.position, yaricap, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide);
        Vurulabilir enYakin = null;
        float enKisa = float.MaxValue;
        for (int i = 0; i < yakinlar.Length; i++)
        {
            Vurulabilir v = yakinlar[i].GetComponentInParent<Vurulabilir>();
            if (v == null) continue;
            float d = Vector3.Distance(uc.position, yakinlar[i].ClosestPoint(uc.position));
            if (d < enKisa) { enKisa = d; enYakin = v; }
        }
        return enYakin;
    }

    void Vur(Vurulabilir hedef)
    {
        if (beklemeSayaci > 0f) return;
        beklemeSayaci = 0.45f;
        hedef.Vuruldu();
        Titret(0.8f);
    }

    // VR'da çubuğun ucu boruya hızla çarpınca
    void OnTriggerEnter(Collider diger)
    {
        if (tur != AletTuru.Vurucu || !elde) return;
        Vurulabilir v = diger.GetComponentInParent<Vurulabilir>();
        if (v != null && ucHizi > 0.7f) Vur(v);
    }

    void OnCollisionEnter(Collision carpisma)
    {
        if (tur != AletTuru.Vurucu || !elde) return;
        Vurulabilir v = carpisma.collider.GetComponentInParent<Vurulabilir>();
        if (v != null && (ucHizi > 0.7f || carpisma.relativeVelocity.magnitude > 0.7f)) Vur(v);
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
        if (uc != null)
        {
            ucHizi = Time.deltaTime > 0f ? Vector3.Distance(uc.position, sonUcKonumu) / Time.deltaTime : 0f;
            sonUcKonumu = uc.position;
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
        transform.localRotation = Quaternion.identity;
        Alindi();
    }

    public void MasaustundeBirak()
    {
        if (MasaustundeTutulan == this) MasaustundeTutulan = null;
        transform.SetParent(null, true);
        Collider[] c = GetComponentsInChildren<Collider>();
        for (int i = 0; i < c.Length; i++) c[i].enabled = true;
        if (govde != null) govde.isKinematic = false;
        Birakildi();
    }
}
