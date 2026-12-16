using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// VR gözlük olmadan oynamak için klavye-fare kontrolü.
///   W A S D       : yürü            Fare          : etrafa bak
///   E             : al / aç / çevir Q             : elindekini bırak
///   Sol tık       : elindeki aleti kullan (basılı tut) ya da bakılanı seç
///   Sağ tık       : öbür elin işi (söndürücünün pimini çekmek)
///   C / Shift     : çömel           Tab           : hedefleri göster
///   Teker         : taşıdığın eşyayı çevir
///   G             : depremi hemen başlat (test)   R : yeniden   Esc : imleci bırak / menü
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class MasaustuTestKontrol : MonoBehaviour
{
    public static bool hareketKilitli;
    /// Deprem sırasında kamera oynaması (metre). Yalnızca masaüstünde uygulanır.
    public static float sarsinti;
    /// Arayüzün gösterdiği ipucu; boşsa nişan noktası küçük kalır.
    public static string Ipucu = "";
    public static bool HedefGoster;

    public Transform kamera;
    [Tooltip("Alınan aletin tutulduğu nokta (kameranın çocuğu).")]
    public Transform elNoktasi;
    public float yurumeHizi = 2.4f;
    public float fareHassasiyeti = 0.09f;
    public float ayaktaGozYuksekligi = 1.62f;
    public float comelmeGozYuksekligi = 0.55f;
    [Tooltip("Çömelince gövde yüksekliği. Masanın kuşağı 64 cm'de; pay bırakılmalı.")]
    public float comelmeBoyu = 0.50f;
    public float secimMesafesi = 12f;
    public float uzanma = 2.0f;

    CharacterController govde;
    float yatayAci, dikeyAci, goz = 1.62f, adimSayaci;
    bool egikKaldik;

    void Awake()
    {
        govde = GetComponent<CharacterController>();
        govde.radius = 0.18f;
        gameObject.layer = 2;    // Ignore Raycast: aşağı bakınca ışın kendi gövdesine çarpmasın
        govde.skinWidth = 0.02f;
        goz = ayaktaGozYuksekligi;
        sarsinti = 0f;
        Ipucu = "";
    }

    void OnEnable()
    {
        yatayAci = transform.eulerAngles.y;
        ImleciKilitle(true);
    }

    void OnDisable() { ImleciKilitle(false); Ipucu = ""; }

    static void ImleciKilitle(bool kilitle)
    {
        Cursor.lockState = kilitle ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !kilitle;
    }

    void Update()
    {
        Keyboard k = Keyboard.current;
        Mouse f = Mouse.current;
        if (k == null || f == null) return;

        bool kilitli = Cursor.lockState == CursorLockMode.Locked;
        bool solBasildi = f.leftButton.wasPressedThisFrame;
        if (!kilitli && solBasildi) { ImleciKilitle(true); solBasildi = false; }

        Bak(f, kilitli);
        Yuru(k);
        Etkiles(k, f, solBasildi);

        HedefGoster = k.tabKey.isPressed;
        OyunYoneticisi oyun = OyunYoneticisi.Ornek;
        if (k.escapeKey.wasPressedThisFrame)
        {
            if (kilitli) ImleciKilitle(false);
            else if (oyun != null) oyun.AnaMenuyeDon();
        }
        if (oyun != null)
        {
            if (k.gKey.wasPressedThisFrame) oyun.DepremiBaslat();
            if (k.rKey.wasPressedThisFrame) oyun.YenidenBaslat();
        }
    }

    void Bak(Mouse f, bool kilitli)
    {
        // Işınlanınca dışarıdan verilen yönü koru.
        if (Mathf.Abs(Mathf.DeltaAngle(transform.eulerAngles.y, yatayAci)) > 1f) { yatayAci = transform.eulerAngles.y; dikeyAci = 0f; }
        if (kilitli || f.rightButton.isPressed)
        {
            Vector2 d = f.delta.ReadValue();
            yatayAci += d.x * fareHassasiyeti;
            dikeyAci = Mathf.Clamp(dikeyAci - d.y * fareHassasiyeti, -82f, 82f);
        }
        transform.rotation = Quaternion.Euler(0f, yatayAci, 0f);
    }

    void Yuru(Keyboard k)
    {
        // Masa altındayken tuş bırakılırsa üstte engel varsa kalkma.
        // Ctrl kullanılmaz: editörde Ctrl+S "sahneyi kaydet" kısayoluna denk geliyor.
        bool comel = k.cKey.isPressed || k.leftShiftKey.isPressed;
        if (!comel && egikKaldik && UstteEngelVarMi()) comel = true;
        egikKaldik = comel;

        govde.height = comel ? comelmeBoyu : 1.7f;
        govde.stepOffset = comel ? 0.05f : 0.22f;   // basamak 17 cm; sehpanın üstüne çıkılmasın
        govde.center = new Vector3(0f, govde.height * 0.5f, 0f);
        goz = Mathf.Lerp(goz, comel ? comelmeGozYuksekligi : ayaktaGozYuksekligi, 1f - Mathf.Exp(-11f * Time.deltaTime));

        Vector2 h = Vector2.zero;
        if (!hareketKilitli)
        {
            if (k.wKey.isPressed) h.y += 1f;
            if (k.sKey.isPressed) h.y -= 1f;
            if (k.dKey.isPressed) h.x += 1f;
            if (k.aKey.isPressed) h.x -= 1f;
        }
        Vector3 yon = Vector3.ClampMagnitude(transform.forward * h.y + transform.right * h.x, 1f);
        // Sarsıntıda ayakta yürümek çok zor; emekleyen dengesini korur.
        float hiz = yurumeHizi * (comel ? 0.55f * (1f - Mathf.Clamp01(sarsinti * 8f)) : 1f - Mathf.Clamp01(sarsinti * 22f));
        govde.SimpleMove(yon * hiz);

        if (kamera == null) return;
        float t = Time.time;
        Vector3 s = new Vector3(Mathf.PerlinNoise(t * 9f, 0f) - 0.5f, (Mathf.PerlinNoise(0f, t * 11f) - 0.5f) * 0.6f, Mathf.PerlinNoise(t * 8f, 7f) - 0.5f) * (2f * sarsinti);
        kamera.localPosition = new Vector3(0f, goz, 0f) + s;
        kamera.localRotation = Quaternion.Euler(dikeyAci + s.x * 22f, 0f, s.z * 30f);
    }

    // ------------------------------------------------------------------
    void Etkiles(Keyboard k, Mouse f, bool solBasildi)
    {
        ElNesnesi elde = ElNesnesi.Eldeki, tasinan = ElNesnesi.Tasinan;
        LDemir demir = ElNesnesi.Tutulan<LDemir>();
        AkuluMatkap matkap = ElNesnesi.Tutulan<AkuluMatkap>();
        Component hedef = tasinan != null && tasinan.ikiElli ? null : BakilanNesne();
        bool yerlestiriyor = false, eKullanildi = false;
        OyunYoneticisi oyun = OyunYoneticisi.Ornek;
        bool panelVar = oyun != null && !oyun.OyunSuruyor;
        bool e = k.eKey.wasPressedThisFrame;
        Ipucu = "";

        // Masa altında tutunma
        OyuncuDurumu o = OyuncuDurumu.Ornek;
        bool masaAltinda = o != null && (o.guvenliBolgede || Tutunma.Yakin) && sarsinti > 0f;
        Tutunma.MasaustuTut(masaAltinda && k.eKey.isPressed);
        if (masaAltinda) { Ipucu = Tutunma.Tutunuyor ? "Tutunuyorsun" : "[E] basılı tut: tutun"; e = false; }

        bool secti = solBasildi && (elde == null || panelVar);
        if (hedef is DonerKol)
        {
            DonerKol d = (DonerKol)hedef;
            Ipucu = "[E] " + (d.oran > 0.5f ? d.ipucuSonda : d.ipucuBasta);
            if (e || secti) { d.Cevir(); eKullanildi = true; }
        }
        else if (hedef is MobilyaSabitleme)
        {
            if (demir != null)
            {
                Ipucu = "[Sol tık] L demiri yerleştir";
                yerlestiriyor = true;
                if (solBasildi || e) { ((MobilyaSabitleme)hedef).Tak(demir); solBekle = true; return; }
            }
        }
        else if (hedef is ElNesnesi)
        {
            ElNesnesi n = (ElNesnesi)hedef;
            string neden;
            bool uygun = n.ElUygun(out neden);
            if (!uygun) { if (!e || tasinan == null) { Ipucu = neden; e = false; } }
            else
            {
                Ipucu = "[E] " + n.ad + (n.yerdeSurukle ? " tut" : " al");
                if (e && tasinan == null) { EskileriBirak(); n.MasaustundeAl(kamera); return; }
            }
        }
        else if (hedef is EtkilesimNesnesi)
        {
            EtkilesimNesnesi n = (EtkilesimNesnesi)hedef;
            if (n.buton) n.UzerineGel();
            else if (n.SecilebilirMi) Ipucu = string.IsNullOrEmpty(n.ipucu) ? "[E] Seç" : "[E] " + n.ipucu;
            if (e || secti) { n.Sec(); eKullanildi = true; }
        }
        else EskiNesneler(hedef, e, secti || (solBasildi && elde == null), k);

        if (demir != null && koseGizli && Ipucu == "") Ipucu = "Mobilyanın yanına geç, köşeyi görmen gerek";
        if (matkap != null && matkap.Hedef != null && !yerlestiriyor) Ipucu = "[Sol tık] basılı tut: vidayı sık";

        if (elde != null)
        {
            if (!f.leftButton.isPressed) solBekle = false;
            bool tetik = f.leftButton.isPressed && !panelVar && !yerlestiriyor && !solBekle;
            if (ElNesnesi.SagEl != null) ElNesnesi.SagEl.MasaustuTetik(tetik);
            if (ElNesnesi.SolEl != null) ElNesnesi.SolEl.MasaustuTetik(tetik);
            if (f.rightButton.wasPressedThisFrame) elde.IkinciEl();
            if (tasinan != null)
            {
                float teker = f.scroll.ReadValue().y;
                if (Mathf.Abs(teker) > 0.01f) tasinan.Cevir(Mathf.Sign(teker) * 15f);
                if (Ipucu == "") Ipucu = "[E] bırak   [Teker] çevir";
                if (k.eKey.wasPressedThisFrame && !panelVar && !eKullanildi) { tasinan.MasaustundeBirak(); return; }
            }
            if (k.qKey.wasPressedThisFrame) elde.MasaustundeBirak();
        }
    }

    bool solBekle;   // L demir yerleştiren tık, tuş bırakılmadan matkabı çalıştırmasın

    /// Yürürken çarptığın hafif eşya (sandalye, sepet) itilir; masanın altına girerken yolu açar.
    void OnControllerColliderHit(ControllerColliderHit c)
    {
        Rigidbody r = c.rigidbody;
        if (r == null || r.isKinematic || r.mass > 25f || c.moveDirection.y < -0.3f) return;
        Vector3 yon = Vector3.ProjectOnPlane(c.moveDirection, Vector3.up).normalized;
        float v = Mathf.Lerp(1.3f, 0.5f, r.mass / 25f);
        Vector3 h = r.linearVelocity;
        float eksik = v - Vector3.Dot(h, yon);
        if (eksik > 0f) r.linearVelocity = h + yon * eksik;
    }

    static void EskileriBirak()
    {
        if (ElAleti.MasaustundeTutulan != null) ElAleti.MasaustundeTutulan.MasaustundeBirak();
        if (LDemirAparati.MasaustundeTutulan != null) LDemirAparati.MasaustundeTutulan.MasaustundeBirak();
        if (CantaEsyasi.MasaustundeTutulan != null) CantaEsyasi.MasaustundeTutulan.MasaustundeBirak();
    }

    /// Henüz yenilenmemiş seviyelerdeki aletler.
    void EskiNesneler(Component hedef, bool e, bool sec, Keyboard k)
    {
        LDemirAparati demir = LDemirAparati.MasaustundeTutulan;
        CantaEsyasi esya = CantaEsyasi.MasaustundeTutulan;
        ElAleti alet = ElAleti.MasaustundeTutulan;
        Mouse f = Mouse.current;

        if (hedef is SabitlemeYuvasi)
        {
            Ipucu = demir != null ? "[Sol tık] L demiri tak" : "Önce L demiri al";
            if (demir != null && (e || sec)) ((SabitlemeYuvasi)hedef).Sabitle(demir);
        }
        else if (hedef is AfetCantasi)
        {
            if (esya != null) Ipucu = "[Sol tık] " + esya.esyaAdi + " çantaya koy";
            if (esya != null && (e || sec)) ((AfetCantasi)hedef).EsyaEkle(esya);
        }
        else if (hedef is LDemirAparati) { Ipucu = "[E] L demiri al"; if (e) ((LDemirAparati)hedef).MasaustundeAl(elNoktasi); }
        else if (hedef is CantaEsyasi) { Ipucu = "[E] " + ((CantaEsyasi)hedef).esyaAdi + " al"; if (e) ((CantaEsyasi)hedef).MasaustundeAl(elNoktasi); }
        else if (hedef is ElAleti) { Ipucu = "[E] " + ((ElAleti)hedef).ad + " al"; if (e) ((ElAleti)hedef).MasaustundeAl(elNoktasi); }
        else if (hedef is TehlikeNesnesi && !((TehlikeNesnesi)hedef).secildi)
        {
            Ipucu = "[E] Tehlikeli olarak işaretle";
            if (e || sec) ((TehlikeNesnesi)hedef).Sec();
        }

        if (alet != null)
        {
            if (f.leftButton.wasPressedThisFrame) alet.KullanBasla();
            if (f.leftButton.wasReleasedThisFrame) alet.KullanBitir();
        }
        if (k.qKey.wasPressedThisFrame) EskileriBirak();
    }

    /// Ekranın ortasındaki nesneyi bulur (duvarın arkasındakileri değil).
    Component BakilanNesne()
    {
        if (kamera == null) return null;
        koseGizli = false;
        RaycastHit c;
        if (!Physics.Raycast(kamera.position, kamera.forward, out c, secimMesafesi, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return SabitlemeAra(uzanma);

        if (c.distance <= uzanma + 0.4f)
        {
            // Demir takılacak köşeler küçüktür: bakışa en yakın olan seçilir.
            Component s = SabitlemeAra(uzanma + 0.2f);
            if (s != null) return s;
        }
        // Küçük eşyalar için hafif tolerans
        Component n = Bul(c.collider, c.distance);
        if (n != null)
        {
            // Devrilen sandalyenin arkasında kalan alet yine de alınabilsin.
            ElNesnesi esya = n as ElNesnesi;
            if (esya == null || !esya.fiziksel) return n;
            Component alet = ArkadakiAlet();
            return alet != null ? alet : n;
        }
        if (Physics.SphereCast(kamera.position, 0.06f, kamera.forward, out c, uzanma, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            return Bul(c.collider, c.distance);
        return null;
    }

    readonly RaycastHit[] arka = new RaycastHit[12];

    /// Bakış çizgisinde, taşınabilir mobilyanın arkasında duran alet (söndürücü, matkap, L demir).
    Component ArkadakiAlet()
    {
        int n = Physics.RaycastNonAlloc(kamera.position, kamera.forward, arka, uzanma, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        ElNesnesi en = null;
        float yakin = float.MaxValue, duvar = float.MaxValue;
        for (int i = 0; i < n; i++)
        {
            ElNesnesi e = arka[i].collider.GetComponentInParent<ElNesnesi>();
            if (e == null) duvar = Mathf.Min(duvar, arka[i].distance);
            else if (!e.fiziksel && arka[i].distance < yakin) { yakin = arka[i].distance; en = e; }
        }
        return yakin < duvar ? en : null;
    }

    bool koseGizli;

    Component SabitlemeAra(float uzak)
    {
        if (ElNesnesi.Tutulan<LDemir>() == null) return null;
        MobilyaSabitleme en = null;
        float aci = 14f;
        for (int i = 0; i < MobilyaSabitleme.Hepsi.Count; i++)
        {
            MobilyaSabitleme m = MobilyaSabitleme.Hepsi[i];
            if (m.DemirTakili) continue;
            Vector3 y = m.transform.position - kamera.position;
            float a = Vector3.Angle(y, kamera.forward);
            if (y.magnitude >= uzak || a >= aci) continue;
            if (!m.Goruluyor(kamera.position)) { koseGizli = true; continue; }
            aci = a; en = m;
        }
        return en;
    }

    Component Bul(Collider c, float d)
    {
        if (d <= uzanma)
        {
            DonerKol kol = c.GetComponentInParent<DonerKol>();
            KolYonlendirici yon = c.GetComponentInParent<KolYonlendirici>();
            if (kol == null && yon != null) kol = yon.kol;
            if (kol != null && !kol.kilitli) return kol;
            ElNesnesi e = c.GetComponentInParent<ElNesnesi>();
            if (e != null && !e.Elde) return e;
            SabitlemeYuvasi y = c.GetComponentInParent<SabitlemeYuvasi>();
            if (y != null && !y.sabitlendi) return y;
            AfetCantasi a = c.GetComponentInParent<AfetCantasi>();
            if (a != null) return a;
            LDemirAparati l = c.GetComponentInParent<LDemirAparati>();
            if (l != null && !l.kullanildi) return l;
            CantaEsyasi s = c.GetComponentInParent<CantaEsyasi>();
            if (s != null && !s.cantayaKondu) return s;
            ElAleti t = c.GetComponentInParent<ElAleti>();
            if (t != null && t != ElAleti.MasaustundeTutulan) return t;
        }
        EtkilesimNesnesi n = c.GetComponentInParent<EtkilesimNesnesi>();
        if (n != null && n.enabled && (d <= uzanma + 0.6f || OyunYoneticisi.Ornek == null || !OyunYoneticisi.Ornek.OyunSuruyor)) return n;
        return c.GetComponentInParent<TehlikeNesnesi>();
    }

    bool UstteEngelVarMi()
    {
        float r = Mathf.Max(0.12f, govde.radius - 0.02f);
        Vector3 alt = transform.position + Vector3.up * 0.66f;
        Vector3 ust = transform.position + Vector3.up * (1.7f - r);
        Collider[] c = Physics.OverlapCapsule(alt, ust, r, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < c.Length; i++)
            if (!c[i].transform.IsChildOf(transform)) return true;
        return false;
    }
}
