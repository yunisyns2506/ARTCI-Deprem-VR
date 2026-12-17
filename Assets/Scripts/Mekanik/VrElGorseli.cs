using UnityEngine;
using UnityEngine.XR;

/// <summary>
/// Oyuncunun görünen iki eli (VR ve masaüstü).
///  VR        : kumandanın kavrama duruşunu izler; kumanda modeli gizlenir.
///  Masaüstü  : kameranın alt köşelerinde durur; eşyayı kavrar, dokunduğu yere uzanır, depremde başa kalkar.
/// Depremde baş hizasında iki yeşil halka belirir: el halkaya gelince baş korunmuş sayılır (KAPAN).
/// </summary>
[DefaultExecutionOrder(200)]
public class VrElGorseli : MonoBehaviour
{
    public static VrElGorseli Ornek;
    /// Masaüstünde sağ tık basılı: baş koruma isteği.
    public static bool MasaustuKorun;
    /// En az bir el başını koruyor mu?
    public static bool BasKorunuyor { get; private set; }

    public ElModeli sag, sol;
    public Renderer sagHalka, solHalka;

    class Durum
    {
        public ElModeli m;
        public Renderer halka;
        public float s;                 // sağ +1, sol -1
        public Vector3 p;               // kameraya göre yer
        public Quaternion q = Quaternion.identity;
        public ElPozu poz;
        public float sikma = 1f, isaret;
        public ElNesnesi nesne;
        public Vector3 merkez, yari;    // eldeki eşyanın kendi yerelindeki sınırı
        public float uzan = 1f, uzanSure = 0.55f;
        public bool yumruk;
        public Vector3 uzanNokta;
        public Material halkaMat;
        public float korunma;
        public bool basta;
        public XRNode dugum;
        public Transform kumanda;
        public float yakinBekle;
        public bool yakin;
    }

    static readonly Color Bekle = new Color(0.30f, 1f, 0.52f, 0.55f), Tamam = new Color(0.10f, 1f, 0.32f, 1f);
    Durum a, b;
    /// Masaüstünde sağ el bunu tutar (itfaiyecinin eli): avuç ortası, +Z parmaklar, +Y elin sırtı.
    public static Transform MasaustuKenet;
    float adim, geri;
    Vector3 eskiKonum;
    readonly Collider[] cevre = new Collider[8];

    void Awake()
    {
        Ornek = this;
        MasaustuKorun = BasKorunuyor = false;
        MasaustuKenet = null;
        a = Yap(sag, sagHalka, 1f, XRNode.RightHand);
        b = Yap(sol, solHalka, -1f, XRNode.LeftHand);
    }

    void OnDestroy() { if (Ornek == this) { Ornek = null; BasKorunuyor = false; } }

    static Durum Yap(ElModeli m, Renderer h, float s, XRNode n)
    {
        Durum d = new Durum { m = m, halka = h, s = s, dugum = n, p = new Vector3(s * 0.24f, -0.5f, 0.3f) };
        d.halkaMat = h.material;
        h.enabled = false;
        return d;
    }

    /// Masaüstü: boş el bir an verilen noktaya uzanır (kapı kolu, şalter, düğme, alınan eşya).
    /// yumruk: kısa ve hızlı vuruş. sol: sol el boşsa o kullanılır.
    public static void Uzan(Vector3 nokta, bool yumruk = false, bool sol = false)
    {
        if (Ornek == null) return;
        bool sagBos = ElNesnesi.SagEl == null && ElAleti.MasaustundeTutulan == null, solBos = ElNesnesi.SolEl == null;
        Durum d = sol && solBos ? Ornek.b : sagBos ? Ornek.a : solBos ? Ornek.b : null;
        if (d == null) return;
        d.uzan = 0f;
        d.uzanSure = yumruk ? 0.32f : 0.55f;
        d.yumruk = yumruk;
        d.uzanNokta = nokta;
    }

    /// Görünen elin dünya duruşu (avuç ortası).
    public void ElDurusu(bool sol, out Vector3 yer, out Quaternion aci) { Transform t = (sol ? b : a).m.transform; yer = t.position; aci = t.rotation; }

    /// İşaret parmağının ucu.
    public Vector3 ParmakUcu(bool sol)
    {
        ElModeli m = (sol ? b : a).m;
        return m.parmak[5] != null ? m.parmak[5].position + (m.parmak[5].position - m.parmak[4].position).normalized * 0.022f : m.transform.position;
    }

    public static bool Sarsinti
    {
        get { OyunYoneticisi o = OyunYoneticisi.Ornek; return o != null && (o.asama == OyunAsamasi.Deprem || o.ArtciSuruyor); }
    }

    void LateUpdate()
    {
        OyuncuDurumu o = OyuncuDurumu.Ornek;
        OyunYoneticisi oyun = OyunYoneticisi.Ornek;
        if (o == null || o.kafa == null || oyun == null || Time.deltaTime <= 0f) return;
        bool masaustu = OyuncuSecici.Ornek == null || OyuncuSecici.Ornek.masaustuAcik;
        bool gorunur = !masaustu || oyun.OyunSuruyor;
        if (a.m.gameObject.activeSelf != gorunur) { a.m.gameObject.SetActive(gorunur); b.m.gameObject.SetActive(gorunur); }
        bool sarsinti = Sarsinti;
        if (masaustu)
        {
            Vector3 k = o.kafa.parent.position;
            float v = Vector3.ProjectOnPlane(k - eskiKonum, Vector3.up).magnitude / Time.deltaTime;
            eskiKonum = k;
            if (v < 8f) adim += Mathf.Min(v, 2.6f) * Time.deltaTime * 4.2f;
            RaycastHit c;
            float on = Physics.SphereCast(o.kafa.position, 0.10f, Quaternion.AngleAxis(18f, o.kafa.right) * o.kafa.forward, out c, 0.62f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ? c.distance : 0.62f;
            geri = Mathf.Lerp(geri, Mathf.Clamp(0.58f - on, 0f, 0.26f), 1f - Mathf.Exp(-12f * Time.deltaTime));
            Masaustu(a, o, sarsinti);
            Masaustu(b, o, sarsinti);
        }
        else { Vr(a, o, sarsinti); Vr(b, o, sarsinti); }
        Halka(a, o, sarsinti && gorunur, masaustu);
        Halka(b, o, sarsinti && gorunur, masaustu);
        BasKorunuyor = sarsinti && (a.basta || b.basta);
    }

    static Vector3 HalkaYeri(Durum d) { return new Vector3(d.s * 0.185f, 0.085f, 0.42f); }

    // ---------------------------------------------------------------- Masaüstü
    void Masaustu(Durum d, OyuncuDurumu o, bool sarsinti)
    {
        Transform kam = o.kafa;
        ElNesnesi n = d.s > 0f ? ElNesnesi.SagEl : ElNesnesi.SolEl;
        if (n != d.nesne) { d.nesne = n; if (n != null) Olc(d, n); }
        Vector3 oy = Vector3.zero; Quaternion oq = Quaternion.identity;
        ElNesnesi.ElYeri yeri = n != null ? n.ElDurusu(d.s, out oy, out oq) : ElNesnesi.ElYeri.Kendisi;
        if (yeri == ElNesnesi.ElYeri.Serbest) n = null;
        ElAleti alet = d.s > 0f && n == null ? ElAleti.MasaustundeTutulan : null;

        float t = Time.time, hiz = 13f;
        Vector3 p = new Vector3(d.s * 0.215f, -0.265f, 0.40f - geri);
        Quaternion q = Quaternion.LookRotation(new Vector3(-d.s * 0.22f, 0.20f, 1f), new Vector3(d.s * 0.55f, 0.85f, 0f));
        // Nefes ve yürüyüş salınımı
        p += new Vector3(Mathf.Sin(adim + (d.s > 0 ? 0f : Mathf.PI)) * 0.006f, Mathf.Sin(t * 1.5f + d.s) * 0.0035f + Mathf.Abs(Mathf.Sin(adim)) * 0.008f, Mathf.Sin(adim + (d.s > 0 ? 0f : Mathf.PI)) * 0.018f);
        d.poz = MasaustuTestKontrol.Ipucu.StartsWith("[E]") && n == null ? ElPozu.Uzanma : ElPozu.Serbest;
        d.sikma = 1f; d.isaret = 0f;
        d.basta = false;

        bool koru = sarsinti && MasaustuKorun, tutun = Tutunma.Tutunuyor;
        if (d.s > 0f && MasaustuKenet != null)
        {
            p = kam.InverseTransformPoint(MasaustuKenet.position);
            q = Quaternion.Inverse(kam.rotation) * MasaustuKenet.rotation;
            d.poz = ElPozu.Kavrama; d.sikma = 0.5f;
            hiz = 11f;
        }
        else if (alet != null)
        {
            // Çubuk ve düdük yumruğun içinde tutulur.
            SapiKavra(alet.Sap, alet.Sap.position - kam.TransformPoint(new Vector3(0.22f, -0.42f, 0.05f)), 1f, out oy, out oq);
            p = kam.InverseTransformPoint(oy);
            q = Quaternion.Inverse(kam.rotation) * oq;
            d.poz = ElPozu.Kavrama; d.sikma = 0.97f;
            hiz = 60f;
        }
        else if (n != null && yeri == ElNesnesi.ElYeri.Ozel)
        {
            p = kam.InverseTransformPoint(oy);
            q = Quaternion.Inverse(kam.rotation) * oq;
            d.poz = ElPozu.Kavrama; d.sikma = 0.88f; d.isaret = 0f;
            hiz = 22f;
        }
        else if (n != null)
        {
            Kavra(d, n, kam, out p, out q);
            hiz = 34f;
        }
        else if (tutun && (d.s < 0f || ElNesnesi.SolEl != null))
        {
            // Öbür el sağlam eşyaya tutunur.
            Tutunma tt = Tutunma.EnYakin(kam.position);
            Vector3 w = tt != null ? tt.transform.position : kam.TransformPoint(new Vector3(d.s * 0.3f, -0.15f, 0.5f));
            UzanmaDurusu(d, kam, w, out p, out q);
            d.poz = ElPozu.Kavrama; d.sikma = 0.9f;
        }
        else if (koru)
        {
            p = HalkaYeri(d) + new Vector3(0f, Mathf.Sin(t * 13f + d.s) * 0.004f, 0f);
            q = Quaternion.LookRotation(new Vector3(-d.s * 0.42f, 1f, -0.15f), new Vector3(d.s * 0.15f, 0.1f, 1f));
            d.poz = ElPozu.BasKoruma;
            d.basta = (d.p - p).magnitude < 0.06f;
        }
        else if (d.uzan < 1f)
        {
            d.uzan += Time.deltaTime / d.uzanSure;
            float u = Mathf.Sin(Mathf.Clamp01(d.uzan) * Mathf.PI);
            Vector3 hp; Quaternion hq;
            UzanmaDurusu(d, kam, d.uzanNokta, out hp, out hq);
            p = Vector3.Lerp(p, hp, u); q = Quaternion.Slerp(q, hq, u);
            d.poz = d.yumruk || d.uzan > 0.38f && d.uzan < 0.75f ? ElPozu.Kavrama : ElPozu.Uzanma;
            d.sikma = d.yumruk ? 1.1f : 0.75f;
            hiz = d.yumruk ? 40f : 26f;
        }

        float or = 1f - Mathf.Exp(-hiz * Time.deltaTime);
        d.p = Vector3.Lerp(d.p, p, or);
        d.q = Quaternion.Slerp(d.q, q, or);
        d.m.transform.SetPositionAndRotation(kam.TransformPoint(d.p), kam.rotation * d.q);
        d.m.Poz(d.poz, d.sikma, d.isaret, Time.deltaTime);
        d.m.Kol(kam.TransformPoint(new Vector3(d.s * 0.21f, -0.32f, -0.10f)), kam.TransformDirection(new Vector3(d.s * 0.55f, -1f, -0.2f)), true);
    }

    static void UzanmaDurusu(Durum d, Transform kam, Vector3 nokta, out Vector3 p, out Quaternion q)
    {
        Vector3 y = kam.InverseTransformPoint(nokta), omuz = new Vector3(d.s * 0.18f, -0.25f, 0f);
        p = omuz + Vector3.ClampMagnitude(y - omuz, 0.60f);
        Vector3 yon = (p - omuz).normalized;
        q = Quaternion.LookRotation(yon, new Vector3(d.s * 0.8f, 0.6f, 0f));
        p -= yon * 0.05f;
    }

    /// Eşyanın sınırı, kendi yerelinde (bir kez ölçülür).
    static void Olc(Durum d, ElNesnesi n)
    {
        Bounds s = new Bounds();
        bool ilk = true;
        foreach (MeshFilter f in n.GetComponentsInChildren<MeshFilter>())
        {
            Renderer r = f.GetComponent<Renderer>();
            if (r == null || !r.enabled && f.name != "Vurgu" || f.sharedMesh == null) continue;
            Bounds m = f.sharedMesh.bounds;
            for (int k = 0; k < 8; k++)
            {
                Vector3 w = n.transform.InverseTransformPoint(f.transform.TransformPoint(m.center + Vector3.Scale(m.extents, new Vector3((k & 1) * 2 - 1, (k & 2) - 1, (k & 4) / 2 - 1))));
                if (ilk) { s = new Bounds(w, Vector3.zero); ilk = false; } else s.Encapsulate(w);
            }
        }
        d.merkez = s.center; d.yari = s.extents;
    }

    static void Kavra(Durum d, ElNesnesi n, Transform kam, out Vector3 p, out Quaternion q)
    {
        d.poz = ElPozu.Kavrama;
        Transform sap = n.KavramaNoktasi;
        if (sap != null)
        {
            // Sapı olan alet: avuç sapta, tetik parmağı önde.
            p = kam.InverseTransformPoint(sap.position);
            q = Quaternion.Inverse(kam.rotation) * Quaternion.LookRotation(sap.forward, sap.right * d.s);
            d.sikma = 0.92f;
            d.isaret = n.Tetik;
            return;
        }
        Transform t = n.transform;
        Vector3 sagEksen = kam.right, yukari = kam.up;
        float gx = Izdusum(t, d.yari, sagEksen), gy = Izdusum(t, d.yari, yukari);
        Vector3 w = t.TransformPoint(d.merkez) + sagEksen * (d.s * Mathf.Max(0f, gx - 0.018f));
        if (gy > 0.15f) w += yukari * gy * 0.35f;
        p = kam.InverseTransformPoint(w);
        Vector3 omuz = new Vector3(d.s * 0.18f, -0.28f, 0f);
        p = omuz + Vector3.ClampMagnitude(p - omuz, 0.68f);
        q = Quaternion.LookRotation(new Vector3(-d.s * 0.12f, 0.22f, 1f), new Vector3(d.s, 0.12f, 0.1f));
        d.sikma = Mathf.Lerp(1f, 0.42f, Mathf.InverseLerp(0.012f, 0.055f, gx));
        if (gx > 0.07f) d.sikma = 0.30f;
    }

    static float Izdusum(Transform t, Vector3 y, Vector3 eksen)
    {
        Vector3 s = t.lossyScale;
        return Mathf.Abs(Vector3.Dot(t.right, eksen)) * y.x * s.x + Mathf.Abs(Vector3.Dot(t.up, eksen)) * y.y * s.y + Mathf.Abs(Vector3.Dot(t.forward, eksen)) * y.z * s.z;
    }

    /// Silindirik sapı kavrayan elin duruşu. sap.up başparmağın yönü; parmak: parmakların istenen yönü.
    public static void SapiKavra(Transform sap, Vector3 parmak, float s, out Vector3 yer, out Quaternion aci)
    {
        Vector3 z = Vector3.ProjectOnPlane(parmak, sap.up);
        if (z.sqrMagnitude < 1e-4f) z = sap.forward;
        z.Normalize();
        Vector3 sirt = s * Vector3.Cross(sap.up, z);
        aci = Quaternion.LookRotation(z, sirt);
        yer = sap.position + sirt * 0.024f;
    }

    // ---------------------------------------------------------------- VR
    void Vr(Durum d, OyuncuDurumu o, bool sarsinti)
    {
        Transform k = d.s > 0f ? OyuncuEli.Sag : OyuncuEli.Sol;
        if (k == null) return;
        if (k != d.kumanda)
        {
            d.kumanda = k;
            foreach (Transform c in k.GetComponentsInChildren<Transform>(true))
                if (c.name.Contains("Controller Visual")) foreach (Renderer r in c.GetComponentsInChildren<Renderer>(true)) r.enabled = false;
        }
        // Kumandanın kavrama duruşu (OpenXR): +Z serçeden başparmağa, düz parmaklar -Y.
        InputDevice c0 = InputDevices.GetDeviceAtXRNode(d.dugum);
        Vector3 gp, w = k.position; Quaternion gq, wq = k.rotation * Quaternion.Euler(-40f, 0f, 0f);
        if (c0.isValid && c0.TryGetFeatureValue(CommonUsages.devicePosition, out gp) && c0.TryGetFeatureValue(CommonUsages.deviceRotation, out gq) && k.parent != null)
        {
            w = k.parent.TransformPoint(gp);
            wq = k.parent.rotation * gq;
        }
        Quaternion hq = wq * Quaternion.LookRotation(Vector3.down, Vector3.right * d.s);
        float kavra = 0f, tetik = 0f;
        c0.TryGetFeatureValue(CommonUsages.grip, out kavra);
        c0.TryGetFeatureValue(CommonUsages.trigger, out tetik);

        d.yakinBekle -= Time.deltaTime;
        if (d.yakinBekle <= 0f)
        {
            d.yakinBekle = 0.1f;
            d.yakin = false;
            int n = Physics.OverlapSphereNonAlloc(w, 0.13f, cevre, Physics.AllLayers, QueryTriggerInteraction.Collide);
            for (int i = 0; i < n && !d.yakin; i++) d.yakin = cevre[i].GetComponentInParent<ElNesnesi>() != null || cevre[i].GetComponentInParent<VrTutamak>() != null || cevre[i].GetComponentInParent<ElAleti>() != null || cevre[i].GetComponentInParent<DokunmaYeri>() != null;
        }

        Vector3 yer = o.kafa.InverseTransformPoint(w);
        d.basta = sarsinti && ((yer - HalkaYeri(d)).magnitude < 0.17f || yer.magnitude < 0.27f && yer.y > -0.06f);
        ElNesnesi e = ElNesnesi.VrTutulan(k);
        VrTutamak tt = e == null ? VrTutamak.Tutulan(k) : null;
        ElAleti alet = e == null && tt == null ? ElAleti.VrTutulan(k) : null;
        Vector3 oy; Quaternion oq;
        if (alet != null) SapiKavra(alet.Sap, hq * Vector3.forward, d.s, out w, out hq);
        else if (tt != null && tt.sap != null)
        {
            // Boru gibi parça: yumruk parçanın eksenine oturur, parmaklar bileğe en yakın yönde kalır.
            SapiKavra(tt.sap, hq * Vector3.forward, d.s, out w, out hq);
        }
        else if (e != null && e.ElDurusu(d.s, out oy, out oq) == ElNesnesi.ElYeri.Ozel) { w = oy; hq = oq; }
        else if (e != null && e.KavramaNoktasi != null)
        {
            Transform sap = e.KavramaNoktasi;
            w = sap.position;
            hq = Quaternion.LookRotation(sap.forward, sap.right * d.s);
        }
        bool dolu = e != null || tt != null || alet != null;
        d.poz = kavra > 0.12f || dolu ? ElPozu.Kavrama : d.basta ? ElPozu.BasKoruma : d.yakin ? ElPozu.Uzanma : ElPozu.Serbest;
        d.m.transform.SetPositionAndRotation(w, hq);
        d.m.Poz(d.poz, dolu ? 0.86f : Mathf.Max(0.35f, kavra), tetik, Time.deltaTime);
        Vector3 b0 = o.YatayBakis, yan = Vector3.Cross(Vector3.up, b0);
        d.m.Kol(o.KafaKonumu + yan * (d.s * 0.30f) + Vector3.down * 0.45f - b0 * 0.06f, Vector3.down, false);
    }

    // ---------------------------------------------------------------- Baş koruma halkaları
    void Halka(Durum d, OyuncuDurumu o, bool goster, bool masaustu)
    {
        // Elinde eşya olan ya da tutunan elin halkası gerekmez.
        if (masaustu && (d.nesne != null || (d.s > 0f && ElAleti.MasaustundeTutulan != null) || (Tutunma.Tutunuyor && d.s < 0f))) goster = false;
        d.korunma = Mathf.MoveTowards(d.korunma, d.basta ? 1f : 0f, Time.deltaTime * 6f);
        if (d.halka.enabled != goster) d.halka.enabled = goster;
        if (!goster) return;
        d.halka.transform.SetPositionAndRotation(o.kafa.TransformPoint(HalkaYeri(d) + new Vector3(0f, 0.005f, 0.03f)), o.kafa.rotation);
        d.halka.transform.localScale = Vector3.one * (1f + (1f - d.korunma) * 0.07f * Mathf.Sin(Time.time * 6f));
        d.halkaMat.SetColor("_Renk", Color.Lerp(Bekle, Tamam, d.korunma));
    }
}
