using UnityEngine;

/// <summary>
/// Gerçekçi kuru tozlu yangın söndürücü (6 kg ABC).
///  1) Gövde taşıma kolundan tutulur.
///  2) Öbür elle PİM yana doğru çekilip çıkarılır. Pim takılıyken kol sıkılamaz.
///  3) Öbür elle LÜLE (hortumun ucu) tutulur; toz lülenin baktığı yere gider.
///  4) İki elden birinin tetiği sıkılınca kol iner, toz çıkar. Hortum boştayken sıkılamaz.
/// Toz parça parça hesaplanır: her parça düşer, yavaşlar ve çarptığı yere göre ateşi etkiler.
/// </summary>
public class Sondurucu : ElNesnesi
{
    [Header("Parçalar")]
    public Transform pim;
    public VrTutamak pimTutamak;
    public Transform kol;
    public Transform lule;
    public VrTutamak luleTutamak;
    [Tooltip("Lülenin elle kavranan yeri (+Y püskürtme yönü).")]
    public Transform luleSapi;
    [Tooltip("Sıradaki iş için parlayan kabuklar.")]
    public Renderer pimVurgu, luleVurgu;
    [Tooltip("Lülenin ağzı (+Z püskürtme yönü).")]
    public Transform uc;
    [Tooltip("Hortumun vanadan çıktığı yer.")]
    public Transform hortumBasi;
    public float hortumBoyu = 0.5f;

    [Header("Görsel")]
    public ParticleSystem jet;
    public ParticleSystem bulut;
    public ParticleSystem iz;

    [Header("Doluluk")]
    [Tooltip("Kol tam sıkılıyken kaç saniye yeter (6 kg tüp yaklaşık 15 sn).")]
    public float tamSure = 16f;

    [Header("Durum (otomatik)")]
    public bool pimCekildi;
    public float kalan;

    Vector3 lule0, pim0, elBas;
    Quaternion luleAci0, kolAci0;
    float jetOrani, birikim, titresim, uyariSayaci, pimAnim = -1f, debi;
    bool pimElde;
    AudioSource ses;
    readonly RaycastHit[] carpan = new RaycastHit[6];

    public float Debi { get { return debi; } }
    public float DolulukOrani { get { return kalan / tamSure; } }

    protected override void Awake()
    {
        base.Awake();
        kalan = tamSure;
        lule0 = lule.localPosition; luleAci0 = lule.localRotation;
        pim0 = pim.localPosition; kolAci0 = kol.localRotation;
        jetOrani = jet.emission.rateOverTimeMultiplier;
        jet.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        if (luleTutamak != null) luleTutamak.yapiskan = true;      // hortum ucu bir kez basınca elde kalır
        if (pimTutamak != null) { pimTutamak.Tutuldu += PimTutuldu; pimTutamak.Birakildi += PimBirakildi; }
    }

    protected override void Alindi()
    {
        kullanimIpucu = pimCekildi ? "Sol tık: sık   Q: bırak" : "Sağ tık: pimi çek   Q: bırak";
        if (!masaustunde) Uyar(pimCekildi ? "Öbür elinle hortumun ucunu tut, alevin dibine çevir ve tetiği sık." : "Öbür elinle pimin halkasını tutup yana çek.");
    }

    // ---------------- Pim ----------------
    void PimTutuldu()
    {
        pimElde = true;
        elBas = pim.parent.InverseTransformPoint(pimTutamak.El.position);
    }

    void PimBirakildi()
    {
        pimElde = false;
        if (pimCekildi) PimiDusur();
    }

    void PimGuncelle()
    {
        if (pim == null) return;
        if (pimElde && pimTutamak.El != null)
        {
            Transform el2 = pimTutamak.El;
            if (pimCekildi)
            {
                pim.position = el2.position;
                return;
            }
            // Pim yalnızca kendi ekseninde (+X) kayar; yanlış yöne çekince çıkmaz.
            Vector3 fark = pim.parent.InverseTransformPoint(el2.position) - elBas;
            float cekme = Mathf.Clamp(fark.x, 0f, 0.09f);
            float onceki = pim.localPosition.x - pim0.x;
            pim.localPosition = pim0 + Vector3.right * cekme;
            if (Mathf.Abs(cekme - onceki) > 0.0015f) pimTutamak.Titret(0.25f, 0.02f);
            if (cekme > 0.062f) PimCikti();
        }
        else if (!pimCekildi && pimAnim < 0f)
            pim.localPosition = Vector3.MoveTowards(pim.localPosition, pim0, Time.deltaTime * 0.3f);

        if (pimAnim >= 0f)                       // masaüstü: çekme hareketi
        {
            pimAnim += Time.deltaTime * 2.2f;
            pim.localPosition = pim0 + Vector3.right * (0.09f * Mathf.SmoothStep(0f, 1f, pimAnim));
            if (pimAnim >= 1f) { pimAnim = -1f; PimCikti(); PimiDusur(); }
        }
    }

    void PimCikti()
    {
        pimCekildi = true;
        pimTutamak.Titret(0.9f, 0.08f);
        SesUretici.Cal(SesUretici.MetalKucuk, pim.position, 0.8f);
        pim.SetParent(null, true);
        if (Elde) Alindi();
    }

    void PimiDusur()
    {
        if (pim == null) return;
        if (pimTutamak != null) pimTutamak.enabled = false;
        Collider c = pim.GetComponent<Collider>();
        if (c == null) c = pim.gameObject.AddComponent<BoxCollider>();
        c.isTrigger = false;
        c.enabled = true;
        Rigidbody r = pim.gameObject.AddComponent<Rigidbody>();
        r.mass = 0.02f;
        r.linearVelocity = transform.right * 0.6f;
        Destroy(pim.gameObject, 20f);
        pim = null;
    }

    public override void IkinciEl()
    {
        if (!pimCekildi && pimAnim < 0f && pim != null) pimAnim = 0f;
    }

    // ---------------- Her kare ----------------
    protected override void Update()
    {
        base.Update();
        if (uyariSayaci > 0f) uyariSayaci -= Time.deltaTime;
        PimGuncelle();
        LuleGuncelle();

        // Bir el tüpü, öbür el hortumu tutar; tetik ikisinden de sıkılır.
        bool hortumElde = masaustunde || luleTutamak.Tutuluyor;
        float tetik = !Elde ? 0f : masaustunde ? Tetik : Mathf.Max(Tetik, luleTutamak.Tetik);
        bool hazir = pimCekildi && hortumElde;
        float kolOrani = hazir ? tetik : Mathf.Min(tetik, 0.06f);
        if (pimVurgu != null) pimVurgu.enabled = Elde && !pimCekildi && pimAnim < 0f;
        if (luleVurgu != null) luleVurgu.enabled = Elde && pimCekildi && !hortumElde;
        kol.localRotation = kolAci0 * Quaternion.Euler(-11f * kolOrani, 0f, 0f);

        if (!pimCekildi && tetik > 0.5f && uyariSayaci <= 0f)
        {
            uyariSayaci = 4f;
            Titret(0.7f, 0.1f);
            SesUretici.Cal(SesUretici.Tik, kol.position, 0.5f);
            Uyar(masaustunde ? "Kol kilitli: önce emniyet pimini çek (sağ tık)." : "Kol kilitli: öbür elinle pimin halkasını tutup yana çek.");
        }

        else if (pimCekildi && !hortumElde && tetik > 0.5f && uyariSayaci <= 0f)
        {
            uyariSayaci = 4f;
            Titret(0.5f, 0.08f);
            Uyar("Tek elle olmaz: öbür elinle hortumun ucunu tut.");
        }

        // Basınç tüp boşaldıkça düşer.
        float basinc = kalan <= 0f ? 0f : Mathf.Lerp(0.45f, 1f, Mathf.Clamp01(kalan / (tamSure * 0.35f)));
        float hedef = hazir ? Mathf.InverseLerp(0.12f, 0.95f, tetik) * basinc : 0f;
        debi = Mathf.MoveTowards(debi, hedef, Time.deltaTime * 6f);

        if (debi > 0.01f)
        {
            if (kalan > 0f)
            {
                kalan = Mathf.Max(0f, kalan - debi * Time.deltaTime);
                if (kalan <= 0f) Uyar("Söndürücü boşaldı. Yangın sürüyorsa kapıyı kapatıp çık.");
            }
            Puskurt();
            titresim -= Time.deltaTime;
            if (titresim <= 0f)
            {
                titresim = 0.05f;
                Titret(0.25f + 0.35f * debi, 0.06f);
                luleTutamak.Titret(0.35f + 0.45f * debi, 0.06f);
            }
        }
        JetGuncelle();
    }

    void LuleGuncelle()
    {
        Vector3 k = transform.TransformPoint(lule0);
        Quaternion a = transform.rotation * luleAci0;
        float hiz = 10f;

        if (luleTutamak != null && luleTutamak.Tutuluyor)
        {
            // Lüle elin işaret ettiği yöne bakar (lülenin ucu yerel -Y'dir).
            Transform e = luleTutamak.El;
            a = e.rotation * Quaternion.Euler(-90f, 0f, 0f);
            k = e.position + e.forward * luleSapi.localPosition.y;      // avuç, lülenin sapında kalır
            hiz = 60f;
        }
        else if (masaustunde && pimCekildi)
        {
            Vector3 nisan = kamera.position + kamera.forward * 6f;
            RaycastHit c;
            if (Physics.Raycast(kamera.position, kamera.forward, out c, 8f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) nisan = c.point;
            k = kamera.TransformPoint(new Vector3(0.17f, -0.215f, 0.37f));
            a = Quaternion.LookRotation(nisan - k, kamera.up) * Quaternion.Euler(-90f, 0f, 0f);
            hiz = 30f;
        }

        // Hortum uzamaz.
        Vector3 fark = k - hortumBasi.position;
        float enUzak = hortumBoyu * 0.96f;
        if (fark.magnitude > enUzak)
        {
            if (luleTutamak != null && luleTutamak.Tutuluyor && fark.magnitude > hortumBoyu + 0.30f) luleTutamak.Birak();
            k = hortumBasi.position + fark.normalized * enUzak;
        }
        float o = 1f - Mathf.Exp(-hiz * Time.deltaTime);
        // Gövdeye göre yumuşatılır: yürürken lüle geride kalıp sallanmaz.
        Transform g = lule.parent;
        lule.localPosition = Vector3.Lerp(lule.localPosition, g.InverseTransformPoint(k), o);
        lule.localRotation = Quaternion.Slerp(lule.localRotation, Quaternion.Inverse(g.rotation) * a, o);
    }

    void JetGuncelle()
    {
        bool acik = debi > 0.03f;
        if (acik && !jet.isEmitting) jet.Play(true);
        else if (!acik && jet.isEmitting) jet.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        if (acik)
        {
            var y = jet.emission;
            y.rateOverTimeMultiplier = jetOrani * Mathf.Lerp(0.25f, 1f, debi);
            var m = jet.main;
            m.startSpeedMultiplier = Mathf.Lerp(5f, 13f, debi);
        }
        if (ses == null)
        {
            if (!acik) return;
            ses = SesUretici.DonguKaynagi(lule.gameObject, SesUretici.Puskurme, 0f, true);
            ses.Play();
        }
        ses.volume = debi * 0.85f;
        ses.pitch = Mathf.Lerp(0.75f, 1.05f, debi);
    }

    // ---------------- Toz ----------------
    void Puskurt()
    {
        birikim += debi * 75f * Time.deltaTime;
        while (birikim >= 1f) { birikim -= 1f; TozParcasi(); }
    }

    void TozParcasi()
    {
        Vector3 bas = uc.position, p = bas;
        Vector3 v = (uc.forward + Random.insideUnitSphere * 0.10f).normalized * Mathf.Lerp(8f, 15f, debi);
        const float dt = 0.04f;
        float yol = 0f;
        for (int i = 0; i < 16; i++)
        {
            Vector3 adim = v * dt;
            float uzun = adim.magnitude;
            int n = Physics.RaycastNonAlloc(p, adim / uzun, carpan, uzun, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            int en = -1;
            for (int k = 0; k < n; k++)
            {
                Transform t = carpan[k].transform;
                if (t.IsChildOf(transform) || carpan[k].collider is CharacterController) continue;
                if (en < 0 || carpan[k].distance < carpan[en].distance) en = k;
            }
            if (en >= 0) { Carpti(bas, carpan[en].point, carpan[en].normal, yol + carpan[en].distance); return; }
            p += adim;
            yol += uzun;
            v = v * 0.93f + Physics.gravity * (dt * 0.6f);
            if (yol > 6f) break;
        }
        Carpti(bas, p, Vector3.zero, yol);
    }

    void Carpti(Vector3 bas, Vector3 nokta, Vector3 normal, float mesafe)
    {
        // Toz uzakta dağılır: 3 metreden sonra etkisi hızla azalır.
        float etki = Mathf.Clamp01(Mathf.InverseLerp(5.4f, 2.8f, mesafe));
        for (int i = 0; i < AtesAlani.Hepsi.Count; i++)
            AtesAlani.Hepsi[i].TozGeldi(bas, nokta, 0.042f * etki, mesafe);

        if (normal == Vector3.zero) return;
        if (iz != null && Random.value < 0.35f)
        {
            ParticleSystem.EmitParams e = new ParticleSystem.EmitParams();
            e.position = nokta + normal * (0.004f + Random.value * 0.004f);
            e.rotation3D = (Quaternion.LookRotation(-normal) * Quaternion.Euler(0f, 0f, Random.value * 360f)).eulerAngles;
            e.startSize = Mathf.Lerp(0.10f, 0.34f, Mathf.InverseLerp(0.5f, 4f, mesafe)) * Random.Range(0.8f, 1.3f);
            iz.Emit(e, 1);
        }
        if (bulut != null && Random.value < 0.16f)
        {
            ParticleSystem.EmitParams e = new ParticleSystem.EmitParams();
            e.position = nokta + normal * 0.08f;
            e.velocity = normal * Random.Range(0.3f, 0.9f) + Random.insideUnitSphere * 0.5f;
            bulut.Emit(e, 1);
        }
    }

    /// Masaüstünde sol el kolu, sağ el önce pimi sonra hortumu tutar.
    public override ElYeri ElDurusu(float s, out Vector3 yer, out Quaternion aci)
    {
        yer = transform.position; aci = transform.rotation;
        if (!masaustunde || s < 0f) return ElYeri.Kendisi;
        if (pim != null && !pimCekildi)
        {
            if (pimAnim < 0f) return ElYeri.Serbest;
            Vector3 z = (transform.forward * 0.8f - transform.right).normalized;
            aci = Quaternion.LookRotation(z, transform.up + transform.right * 0.3f);
            yer = pimTutamak.colliders[0].bounds.center;
            BoxCollider b = pimTutamak.colliders[0] as BoxCollider;
            if (b != null) yer = b.transform.TransformPoint(b.center);
            yer -= z * 0.06f;
            return ElYeri.Ozel;
        }
        VrElGorseli.SapiKavra(luleSapi, kamera.TransformDirection(new Vector3(-1f, 0.35f, 0f)), s, out yer, out aci);
        return ElYeri.Ozel;
    }

    protected override void MasaustuDurus(out Vector3 konum, out Quaternion aci)
    {
        // Gövde solda, kolun hizasında taşınır; yukarı bakınca gözün önüne gelmez.
        konum = new Vector3(-0.16f, -0.86f, 0.46f);
        aci = Quaternion.Inverse(kamera.rotation) * Quaternion.Euler(0f, kamera.eulerAngles.y, 0f);
        konum = aci * konum;
        konum.z = Mathf.Max(konum.z, 0.30f);
    }

    static void Uyar(string s) { if (OyunYoneticisi.Ornek != null) OyunYoneticisi.Ornek.Uyar(s); }
}
