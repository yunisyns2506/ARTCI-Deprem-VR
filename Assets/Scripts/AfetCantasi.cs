using System.Collections;
using TMPro;
using UnityEngine;

/// <summary>
/// Açık deprem çantası. Bir elle kulpundan tutulup odalarda taşınır; istenirse yere ya da sıraya bırakılır.
///  Öncesi : vurgulu eşyalar öbür elle ağzına atılır, sayaç artar; uygun olmayan eşya geri çevrilir.
///  Sonrası: kapalı çanta elle alınır ve sırta takılır.
/// </summary>
public class AfetCantasi : ElNesnesi
{
    [Header("Deprem çantası")]
    public Gorev gorev;
    public Gorev almaGorevi;
    public CantaEsyasi[] esyalar = new CantaEsyasi[0];
    [Tooltip("Çantanın ağzı: eşyalar buraya bırakılır.")]
    public Transform agiz;
    public float yakalamaMesafesi = 0.38f;
    [Tooltip("Üstteki taşıma kulpu.")]
    public Transform kulp;

    [Header("Görsel")]
    public GameObject acikGorsel;
    public GameObject kapaliGorsel;
    public Renderer hedefHalka;
    public TextMeshPro sayacYazisi;
    public TextMeshPro[] liste = new TextMeshPro[0];

    [Header("Sesler")]
    public AudioClip koymaSesi;
    public AudioClip fermuarSesi;
    public AudioClip kumasSesi;

    public int konulan;
    public bool Hazir { get { return konulan >= esyalar.Length; } }
    /// Tahliyede ele alınabilir mi?
    public bool Alinabilir { get; private set; }
    public bool Sirtta { get; private set; }
    /// Oyuncu çantayı yanına aldı mı? (elinde ya da sırtında)
    public bool Yaninda { get { return Sirtta || Elde; } }

    public event System.Action<CantaEsyasi> EsyaKondu;
    public event System.Action YanlisEsya;

    static readonly Color Yesil = new Color(0.36f, 0.92f, 0.52f), Soluk = new Color(0.82f, 0.86f, 0.90f);
    readonly Collider[] yakin = new Collider[12];
    float tarama, redBekle;
    string temelBaslik;
    Material halkaMat;

    void Start()
    {
        if (gorev != null) temelBaslik = gorev.baslik;
        govde.isKinematic = true;
        yer0 = transform.position; aci0 = transform.rotation;
        // Taşırken eşyaları ve oyuncuyu itmesin.
        Collider kutu = GetComponent<Collider>();
        for (int i = 0; i < esyalar.Length; i++)
            foreach (Collider c in esyalar[i].GetComponentsInChildren<Collider>(true)) Physics.IgnoreCollision(kutu, c);
        foreach (CharacterController c in FindObjectsByType<CharacterController>(FindObjectsInactive.Include)) Physics.IgnoreCollision(kutu, c);
        kapaliGorsel.SetActive(false);
        if (hedefHalka != null) halkaMat = hedefHalka.material;
        OyunYoneticisi.Ornek.AsamaDegisti += a => { if (a == OyunAsamasi.Tahliye) AlinabilirYap(); else if (a == OyunAsamasi.Deprem && hedefHalka != null) hedefHalka.enabled = false; };
        Guncelle();
    }

    Vector3 yer0;
    Quaternion aci0;

    /// Çanta kulpundan asılı durur: hep dik kalır, önü oyuncudan uzağa bakar.
    void FixedUpdate()
    {
        if (Sirtta || govde == null) return;
        if (!Elde && transform.position.y < yer0.y - 1.6f)       // pencereden, merdiven boşluğundan düşerse geri gelir
        {
            govde.linearVelocity = Vector3.zero;
            transform.SetPositionAndRotation(yer0, aci0);
        }
        OyuncuDurumu o = OyuncuDurumu.Ornek;
        if (el == null || govde.isKinematic || o == null) return;
        float fark = Mathf.DeltaAngle(transform.eulerAngles.y, Quaternion.LookRotation(o.YatayBakis).eulerAngles.y);
        govde.angularVelocity = Vector3.up * Mathf.Clamp(fark * Mathf.Deg2Rad * 7f, -5f, 5f);
    }

    public override ElYeri ElDurusu(float s, out Vector3 yer, out Quaternion aci)
    {
        aci = Quaternion.LookRotation(transform.forward + Vector3.down * 0.15f, Vector3.up);
        yer = kulp.position + Vector3.up * 0.012f - transform.forward * 0.012f;
        return ElYeri.Ozel;
    }

    /// Masaüstü: çanta sol elde, ağzı görünür biçimde bel hizasında durur; aşağı yukarı bakınca dönmez.
    protected override void MasaustuDurus(out Vector3 konum, out Quaternion aci)
    {
        aci = Quaternion.Inverse(kamera.rotation) * Quaternion.Euler(0f, kamera.eulerAngles.y, 0f);
        konum = aci * new Vector3(-0.30f, -0.80f, 0.50f);
    }

    public bool Toplaniyor { get { OyunYoneticisi o = OyunYoneticisi.Ornek; return o != null && o.asama == OyunAsamasi.Hazirlik && !Hazir; } }

    protected override void Update()
    {
        base.Update();
        if (redBekle > 0f) redBekle -= Time.deltaTime;
        if (!Toplaniyor) return;
        if (halkaMat != null)
        {
            bool elinde = Tutulan<CantaEsyasi>() != null;
            float p = 0.5f + 0.5f * Mathf.Sin(Time.time * 4f);
            halkaMat.SetColor("_Renk", new Color(0.16f, 0.84f, 1f, Mathf.Lerp(0.35f, elinde ? 1f : 0.6f, p)));
        }

        for (int i = 0; i < esyalar.Length; i++)
        {
            CantaEsyasi e = esyalar[i];
            if (e == null || e.cantayaKondu) continue;
            float u = Vector3.Distance(e.transform.position, agiz.position);
            // Bırakılan eşya düşer; elde tutulan (VR) çantanın ağzına sokulunca girer.
            if (u <= yakalamaMesafesi && !e.Elde && Time.time - e.BirakmaZamani < 1.5f || u <= 0.17f && e.Elde && !e.MasaElinde) { EsyaEkle(e); return; }
        }

        tarama -= Time.deltaTime;
        if (tarama > 0f) return;
        tarama = 0.15f;
        int n = Physics.OverlapSphereNonAlloc(agiz.position, 0.26f, yakin, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < n; i++)
        {
            ElNesnesi e = yakin[i].GetComponentInParent<ElNesnesi>();
            if (e == null || e == this || e is CantaEsyasi || e.Elde || Time.time - e.BirakmaZamani > 1.2f) continue;
            Rigidbody r = e.GetComponent<Rigidbody>();
            if (r != null && !r.isKinematic) r.linearVelocity = transform.forward * 1.1f + Vector3.up * 1.4f;
            Reddet(e);
            return;
        }
    }

    public bool EsyaEkle(CantaEsyasi e)
    {
        if (e == null || e.cantayaKondu || !Toplaniyor) return false;
        Vector3 p0 = e.transform.position;
        Quaternion q0 = e.transform.rotation;
        e.CantayaGir();
        e.transform.SetPositionAndRotation(p0, q0);
        konulan++;
        StartCoroutine(Yerlestir(e.transform));
        Guncelle();
        OyunYoneticisi o = OyunYoneticisi.Ornek;
        if (Hazir) { kullanimIpucu = "Q: bırak"; if (gorev != null) gorev.Tamamla(); }
        else o.Uyar(e.esyaAdi + " çantada   " + konulan + " / " + esyalar.Length);
        if (EsyaKondu != null) EsyaKondu(e);
        return true;
    }

    /// Çantaya uygun olmayan eşya.
    public void Reddet(ElNesnesi e)
    {
        if (redBekle > 0f) return;
        redBekle = 4f;
        SesUretici.Cal(SesUretici.Hata, agiz.position, 0.5f);
        OyunYoneticisi.Ornek.Uyar((string.IsNullOrEmpty(e.kisaAd) ? "Bu eşya" : e.kisaAd) + " çantaya uygun değil");
        if (YanlisEsya != null) YanlisEsya();
    }

    /// Eşya ağzın üstüne gelir, sonra küçülerek içine iner.
    IEnumerator Yerlestir(Transform t)
    {
        Vector3 p0 = t.position, b0 = t.localScale;
        Quaternion q0 = t.rotation, q1 = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
        for (float s = 0f; s < 1f; s += Time.deltaTime / 0.28f)
        {
            float o = Mathf.SmoothStep(0f, 1f, s);
            t.SetPositionAndRotation(Vector3.Lerp(p0, agiz.position + Vector3.up * 0.10f, o) + Vector3.up * (0.06f * Mathf.Sin(o * Mathf.PI)), Quaternion.Slerp(q0, q1, o));
            yield return null;
        }
        if (koymaSesi != null) SesUretici.Cal(koymaSesi, agiz.position, 0.9f);
        for (float s = 0f; s < 1f; s += Time.deltaTime / 0.30f)
        {
            t.position = agiz.position + Vector3.up * Mathf.Lerp(0.10f, -0.16f, s * s);
            t.localScale = b0 * Mathf.Lerp(1f, 0.45f, s);
            yield return null;
        }
        t.gameObject.SetActive(false);
        t.localScale = b0;
        if (Hazir) yield return Kapat();
    }

    IEnumerator Kapat()
    {
        if (fermuarSesi != null) SesUretici.Cal(fermuarSesi, agiz.position, 0.9f);
        yield return new WaitForSeconds(0.35f);
        Kapali();
    }

    void Kapali()
    {
        if (acikGorsel != null) acikGorsel.SetActive(false);
        kapaliGorsel.SetActive(true);
        if (hedefHalka != null) hedefHalka.enabled = false;
    }

    void Guncelle()
    {
        int n = esyalar.Length;
        if (gorev != null) gorev.baslik = temelBaslik + "  " + konulan + " / " + n;
        if (sayacYazisi != null)
        {
            sayacYazisi.text = konulan + " / " + n;
            sayacYazisi.color = Hazir ? Yesil : Color.white;
        }
        for (int i = 0; i < liste.Length && i < n; i++)
        {
            bool var = esyalar[i].cantayaKondu;
            liste[i].text = esyalar[i].esyaAdi + (var || esyalar[i].yeri == "" ? "" : "  <size=72%><color=#9FB4C4>" + esyalar[i].yeri + "</color></size>");
            liste[i].color = var ? Yesil : Soluk;
        }
    }

    // ---------------- Tahliye: çantayı al ----------------
    void AlinabilirYap()
    {
        Kapali();
        Alinabilir = true;
        if (MasaElinde) { base.MasaustundeBirak(); StartCoroutine(SirtaTak()); }
        else if (Elde) AlmaTamam();
    }

    /// Masaüstü: hazırlıkta sol elde taşınır, tahliyede hemen sırta takılır.
    public override void MasaustundeAl(Transform kameraNoktasi)
    {
        if (Sirtta) return;
        if (!Alinabilir) { base.MasaustundeAl(kameraNoktasi); return; }
        StartCoroutine(SirtaTak());
    }

    protected override void Alindi()
    {
        kullanimIpucu = Hazir ? "Q: bırak" : "Parlayan eşyaya bak, E: çantaya at   Q: bırak";
        if (Alinabilir) AlmaTamam();
        else if (kumasSesi != null) SesUretici.Cal(kumasSesi, transform.position, 0.5f);
    }

    protected override void Birakildi()
    {
        OyuncuDurumu o = OyuncuDurumu.Ornek;
        if (Alinabilir && !Sirtta && o != null && Vector3.Distance(transform.position, o.KafaKonumu) < 0.85f) StartCoroutine(SirtaTak());
    }

    void AlmaTamam()
    {
        if (kumasSesi != null) SesUretici.Cal(kumasSesi, transform.position, 0.8f);
        if (almaGorevi != null) almaGorevi.Tamamla();
    }

    IEnumerator SirtaTak()
    {
        Sirtta = true;
        OyuncuDurumu o = OyuncuDurumu.Ornek;
        if (tutma != null) tutma.enabled = false;
        govde.isKinematic = true;
        govde.interpolation = RigidbodyInterpolation.None;
        Collider[] c = GetComponentsInChildren<Collider>();
        for (int i = 0; i < c.Length; i++) c[i].enabled = false;
        AlmaTamam();
        Vector3 p0 = o.kafa.InverseTransformPoint(transform.position);
        Quaternion q0 = Quaternion.Inverse(o.kafa.rotation) * transform.rotation;
        // Önüne gelir, omzunun üstünden arkaya geçer.
        Vector3[] yol = { p0, new Vector3(0.20f, -0.42f, 0.55f), new Vector3(0.38f, -0.25f, 0.10f), new Vector3(0.10f, -0.45f, -0.35f) };
        for (float s = 0f; s < 1f; s += Time.deltaTime / 1.1f)
        {
            float x = Mathf.SmoothStep(0f, 1f, s) * 3f;
            int i = Mathf.Min(2, (int)x);
            transform.position = o.kafa.TransformPoint(Vector3.Lerp(yol[i], yol[i + 1], x - i));
            transform.rotation = o.kafa.rotation * Quaternion.Slerp(q0, Quaternion.Euler(0f, 180f, 0f), x);
            yield return null;
        }
        if (kumasSesi != null) SesUretici.Cal(kumasSesi, o.KafaKonumu, 0.6f);
        foreach (Renderer r in GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        sirtTakip = true;
    }

    bool sirtTakip;

    void LateUpdate()
    {
        if (!sirtTakip) return;
        OyuncuDurumu o = OyuncuDurumu.Ornek;
        Vector3 b = o.YatayBakis;
        transform.SetPositionAndRotation(o.KafaKonumu - b * 0.34f + Vector3.down * 0.62f, Quaternion.LookRotation(-b));
    }
}
