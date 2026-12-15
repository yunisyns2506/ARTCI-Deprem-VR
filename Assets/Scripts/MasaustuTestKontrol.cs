using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// VR gözlük olmadan oynamak/test etmek için klavye-fare kontrolü.
///   W A S D        : yürü
///   Sağ fare tuşu  : basılı tutup etrafa bak
///   Sol fare tuşu  : ortadaki (+) işaretinin gösterdiği nesneyi seç / butona bas
///   E              : baktığın aleti al (söndürücü, fener)
///   F              : elindeki aleti kullan (basılı tut)
///   Q              : elindeki aleti bırak
///   C              : basılı tutunca çömel / eğil
///   G              : depremi hemen başlat (test)
///   R              : level'ı yeniden başlat
///   Esc            : ana menüye dön
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class MasaustuTestKontrol : MonoBehaviour
{
    public static bool hareketKilitli;

    public Transform kamera;
    [Tooltip("Alınan aletin tutulduğu nokta (kameranın çocuğu).")]
    public Transform elNoktasi;
    public float yurumeHizi = 2.8f;
    public float fareHassasiyeti = 0.15f;
    public float ayaktaGozYuksekligi = 1.6f;
    public float comelmeGozYuksekligi = 0.48f;
    public float secimMesafesi = 12f;
    public float aletAlmaMesafesi = 1.7f;

    CharacterController govde;
    float yatayAci;
    float dikeyAci;
    string hedefIpucu = "";
    bool egikKaldik;

    struct Girdi
    {
        public Vector2 hareket, fare;
        public bool bakiyor, tikladi, comeliyor, depremTusu, yenidenTusu, alTusu, kullanBasili, kullanBasildi, kullanBirakildi, birakTusu, menuTusu;
    }

    void Awake()
    {
        govde = GetComponent<CharacterController>();
        if (govde != null)
        {
            govde.radius = 0.18f;
            govde.skinWidth = 0.02f;
        }
        yatayAci = transform.eulerAngles.y;
    }

    void OnEnable()
    {
        yatayAci = transform.eulerAngles.y;
    }

    void Update()
    {
        Girdi g = GirdiOku();

        if (g.bakiyor)
        {
            yatayAci += g.fare.x * fareHassasiyeti;
            dikeyAci = Mathf.Clamp(dikeyAci - g.fare.y * fareHassasiyeti, -80f, 80f);
        }
        transform.rotation = Quaternion.Euler(0f, yatayAci, 0f);

        // Masa altındayken C bırakılırsa üstte engel varsa kalkma (masaya takılma).
        bool comel = g.comeliyor;
        if (!comel && egikKaldik && UstteEngelVarMi()) comel = true;
        egikKaldik = comel;

        float gozYuksekligi = comel ? comelmeGozYuksekligi : ayaktaGozYuksekligi;
        govde.height = comel ? 0.56f : 1.7f;
        govde.center = new Vector3(0f, govde.height * 0.5f, 0f);
        if (kamera != null)
        {
            Vector3 hedef = new Vector3(0f, gozYuksekligi, 0f);
            kamera.localPosition = Vector3.Lerp(kamera.localPosition, hedef, Mathf.Clamp01(12f * Time.deltaTime));
            kamera.localRotation = Quaternion.Euler(dikeyAci, 0f, 0f);
        }

        Vector3 yon = Vector3.zero;
        if (!hareketKilitli)
        {
            yon = transform.forward * g.hareket.y + transform.right * g.hareket.x;
            if (yon.sqrMagnitude > 1f) yon.Normalize();
        }
        govde.SimpleMove(yon * (comel ? yurumeHizi * 0.55f : yurumeHizi));

        // Bakılan nesne
        hedefIpucu = "";
        Component hedefNesne = BakilanNesne();
        if (hedefNesne is SabitlemeYuvasi)
        {
            SabitlemeYuvasi yuva = (SabitlemeYuvasi)hedefNesne;
            if (!yuva.sabitlendi)
                hedefIpucu = LDemirAparati.MasaustundeTutulan != null
                    ? "[Sol tık / F] " + yuva.mobilyaAdi + " L-demirle sabitle"
                    : "Önce masadan L-Demir aparatı al ([E])";
        }
        else if (hedefNesne is AfetCantasi)
        {
            AfetCantasi canta = (AfetCantasi)hedefNesne;
            if (canta.konulan < canta.toplamEsya)
                hedefIpucu = CantaEsyasi.MasaustundeTutulan != null
                    ? "[Sol tık / F] " + CantaEsyasi.MasaustundeTutulan.esyaAdi + " çantaya koy"
                    : "Afet Çantası (" + canta.konulan + "/" + canta.toplamEsya + ") — etraftan eşya getir";
        }
        else if (hedefNesne is LDemirAparati)
        {
            hedefIpucu = "[E] " + ((LDemirAparati)hedefNesne).ad + " al";
        }
        else if (hedefNesne is CantaEsyasi)
        {
            hedefIpucu = "[E] " + ((CantaEsyasi)hedefNesne).esyaAdi + " al";
        }
        else if (hedefNesne is EtkilesimNesnesi)
        {
            EtkilesimNesnesi e = (EtkilesimNesnesi)hedefNesne;
            if (e.SecilebilirMi) hedefIpucu = string.IsNullOrEmpty(e.ipucu) ? "[Sol tık]" : "[Sol tık] " + e.ipucu;
        }
        else if (hedefNesne is ElAleti)
        {
            hedefIpucu = "[E] " + ((ElAleti)hedefNesne).ad + " al";
        }
        else if (hedefNesne is TehlikeNesnesi)
        {
            if (!((TehlikeNesnesi)hedefNesne).secildi) hedefIpucu = "[Sol tık] Tehlikeli mi?";
        }

        if (g.tikladi && hedefNesne != null)
        {
            if (hedefNesne is SabitlemeYuvasi && LDemirAparati.MasaustundeTutulan != null)
                ((SabitlemeYuvasi)hedefNesne).Sabitle(LDemirAparati.MasaustundeTutulan);
            else if (hedefNesne is AfetCantasi && CantaEsyasi.MasaustundeTutulan != null)
                ((AfetCantasi)hedefNesne).EsyaEkle(CantaEsyasi.MasaustundeTutulan);
            else if (hedefNesne is EtkilesimNesnesi) ((EtkilesimNesnesi)hedefNesne).Sec();
            else if (hedefNesne is TehlikeNesnesi) ((TehlikeNesnesi)hedefNesne).Sec();
        }

        // Alet / L-demir / çanta eşyası al, kullan, bırak
        if (g.alTusu && elNoktasi != null)
        {
            if (hedefNesne is ElAleti) ((ElAleti)hedefNesne).MasaustundeAl(elNoktasi);
            else if (hedefNesne is LDemirAparati) ((LDemirAparati)hedefNesne).MasaustundeAl(elNoktasi);
            else if (hedefNesne is CantaEsyasi) ((CantaEsyasi)hedefNesne).MasaustundeAl(elNoktasi);
        }
        if (g.kullanBasildi)
        {
            if (hedefNesne is SabitlemeYuvasi && LDemirAparati.MasaustundeTutulan != null)
                ((SabitlemeYuvasi)hedefNesne).Sabitle(LDemirAparati.MasaustundeTutulan);
            else if (hedefNesne is AfetCantasi && CantaEsyasi.MasaustundeTutulan != null)
                ((AfetCantasi)hedefNesne).EsyaEkle(CantaEsyasi.MasaustundeTutulan);
        }
        if (g.birakTusu)
        {
            if (LDemirAparati.MasaustundeTutulan != null) LDemirAparati.MasaustundeTutulan.MasaustundeBirak();
            if (CantaEsyasi.MasaustundeTutulan != null) CantaEsyasi.MasaustundeTutulan.MasaustundeBirak();
        }
        ElAleti elde = ElAleti.MasaustundeTutulan;
        if (elde != null)
        {
            if (g.kullanBasildi) elde.KullanBasla();
            if (g.kullanBirakildi) elde.KullanBitir();
            if (g.birakTusu) elde.MasaustundeBirak();
        }

        OyunYoneticisi oyun = OyunYoneticisi.Ornek;
        if (oyun != null)
        {
            if (g.depremTusu) oyun.DepremiBaslat();
            if (g.yenidenTusu) oyun.YenidenBaslat();
            if (g.menuTusu) oyun.AnaMenuyeDon();
        }
    }

    /// Ekranın ortasındaki nesneyi bulur (duvarın arkasındakileri değil).
    Component BakilanNesne()
    {
        if (kamera == null) return null;
        RaycastHit carpan;
        if (!Physics.Raycast(kamera.position, kamera.forward, out carpan, secimMesafesi,
                             Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            return null;

        Collider c = carpan.collider;
        SabitlemeYuvasi yuva = c.GetComponentInParent<SabitlemeYuvasi>();
        if (yuva != null && !yuva.sabitlendi && carpan.distance <= 2.6f) return yuva;
        AfetCantasi canta = c.GetComponentInParent<AfetCantasi>();
        if (canta != null && carpan.distance <= 2.4f) return canta;
        LDemirAparati demir = c.GetComponentInParent<LDemirAparati>();
        if (demir != null && !demir.kullanildi && demir != LDemirAparati.MasaustundeTutulan && carpan.distance <= aletAlmaMesafesi) return demir;
        CantaEsyasi esya = c.GetComponentInParent<CantaEsyasi>();
        if (esya != null && !esya.cantayaKondu && esya != CantaEsyasi.MasaustundeTutulan && carpan.distance <= aletAlmaMesafesi) return esya;
        ElAleti alet = c.GetComponentInParent<ElAleti>();
        if (alet != null && alet != ElAleti.MasaustundeTutulan && carpan.distance <= aletAlmaMesafesi) return alet;
        EtkilesimNesnesi e = c.GetComponentInParent<EtkilesimNesnesi>();
        if (e != null && e.enabled) return e;
        TehlikeNesnesi t = c.GetComponentInParent<TehlikeNesnesi>();
        if (t != null) return t;
        return null;
    }

    bool UstteEngelVarMi()
    {
        float r = Mathf.Max(0.12f, govde.radius - 0.02f);
        Vector3 alt = transform.position + Vector3.up * 0.62f;
        Vector3 ust = transform.position + Vector3.up * (1.7f - r);
        Collider[] carpanlar = Physics.OverlapCapsule(alt, ust, r, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < carpanlar.Length; i++)
        {
            if (carpanlar[i].transform.IsChildOf(transform)) continue;
            return true;
        }
        return false;
    }

    Girdi GirdiOku()
    {
        Girdi g = new Girdi();
#if ENABLE_INPUT_SYSTEM
        Keyboard k = Keyboard.current;
        Mouse f = Mouse.current;
        if (k != null)
        {
            if (k.wKey.isPressed) g.hareket.y += 1f;
            if (k.sKey.isPressed) g.hareket.y -= 1f;
            if (k.dKey.isPressed) g.hareket.x += 1f;
            if (k.aKey.isPressed) g.hareket.x -= 1f;
            g.comeliyor = k.cKey.isPressed || k.leftCtrlKey.isPressed;
            g.depremTusu = k.gKey.wasPressedThisFrame;
            g.yenidenTusu = k.rKey.wasPressedThisFrame;
            g.alTusu = k.eKey.wasPressedThisFrame;
            g.kullanBasili = k.fKey.isPressed;
            g.kullanBasildi = k.fKey.wasPressedThisFrame;
            g.kullanBirakildi = k.fKey.wasReleasedThisFrame;
            g.birakTusu = k.qKey.wasPressedThisFrame;
            g.menuTusu = k.escapeKey.wasPressedThisFrame;
        }
        if (f != null)
        {
            g.fare = f.delta.ReadValue();
            g.bakiyor = f.rightButton.isPressed;
            g.tikladi = f.leftButton.wasPressedThisFrame;
        }
#else
        if (Input.GetKey(KeyCode.W)) g.hareket.y += 1f;
        if (Input.GetKey(KeyCode.S)) g.hareket.y -= 1f;
        if (Input.GetKey(KeyCode.D)) g.hareket.x += 1f;
        if (Input.GetKey(KeyCode.A)) g.hareket.x -= 1f;
        g.comeliyor = Input.GetKey(KeyCode.C) || Input.GetKey(KeyCode.LeftControl);
        g.depremTusu = Input.GetKeyDown(KeyCode.G);
        g.yenidenTusu = Input.GetKeyDown(KeyCode.R);
        g.alTusu = Input.GetKeyDown(KeyCode.E);
        g.kullanBasili = Input.GetKey(KeyCode.F);
        g.kullanBasildi = Input.GetKeyDown(KeyCode.F);
        g.kullanBirakildi = Input.GetKeyUp(KeyCode.F);
        g.birakTusu = Input.GetKeyDown(KeyCode.Q);
        g.menuTusu = Input.GetKeyDown(KeyCode.Escape);
        g.fare = new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y")) * 10f;
        g.bakiyor = Input.GetMouseButton(1);
        g.tikladi = Input.GetMouseButtonDown(0);
#endif
        return g;
    }

    GUIStyle stil;

    // Nişan işareti, bakılan nesnenin ipucu ve tuş listesi (yalnızca masaüstünde görünür).
    void OnGUI()
    {
        if (stil == null)
        {
            stil = new GUIStyle(GUI.skin.label);
            stil.fontSize = 16;
            stil.alignment = TextAnchor.MiddleCenter;
            stil.normal.textColor = Color.white;
        }
        GUI.Label(new Rect(Screen.width * 0.5f - 10f, Screen.height * 0.5f - 12f, 20f, 24f), "+", stil);
        if (!string.IsNullOrEmpty(hedefIpucu))
            GUI.Label(new Rect(Screen.width * 0.5f - 250f, Screen.height * 0.5f + 16f, 500f, 26f), hedefIpucu, stil);

        GUIStyle kucuk = new GUIStyle(stil);
        kucuk.fontSize = 12;
        kucuk.alignment = TextAnchor.LowerLeft;
        GUI.Label(new Rect(10f, Screen.height - 30f, Screen.width - 20f, 24f),
            "WASD yürü | Sağ tık bak | Sol tık seç | E al | F kullan | Q bırak | C eğil | R yeniden | Esc menü", kucuk);
    }
}
