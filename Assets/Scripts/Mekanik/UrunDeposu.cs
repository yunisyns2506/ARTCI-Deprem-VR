using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Attachment;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

/// <summary>
/// Market ürünlerinin ortak bilgisi: adları, ölçüleri ve tek tek ağları. Raftan alınan ürün buradan üretilir.
/// VR'da el rafa yaklaşınca en yakın ürün gerçek bir nesneye dönüşür; oyuncu onu kavrar, çekilince yine rafın parçası olur.
/// </summary>
public class UrunDeposu : MonoBehaviour
{
    public static UrunDeposu Ornek;

    public static readonly string[] Adlar =
    {
        "Çay", "Makarna", "Pirinç", "Nohut", "Un", "Şeker", "Tuz", "Bisküvi", "Kraker", "Çikolata", "Kahve", "Mısır gevreği", "Süt", "Ayran", "Yoğurt", "Peynir",
        "Tereyağı", "Portakal suyu", "Su", "Gazoz", "Salça", "Ton balığı", "Mısır", "Bezelye", "Zeytinyağı", "Ayçiçek yağı", "Sirke", "Çamaşır suyu", "Tuz ruhu",
        "Deterjan", "Bulaşık sıvısı", "Sabun", "Şampuan", "Kağıt havlu", "Peçete", "Pil", "Bebek maması", "Bal", "Reçel", "Mercimek"
    };

    public Mesh[] aglar;
    public Vector3[] olculer;          // en, boy, derinlik
    public bool[] kutuMu;
    public Material malzeme;

    void Awake() { Ornek = this; }

    public static bool Acik
    {
        get
        {
            OyunYoneticisi o = OyunYoneticisi.Ornek;
            return Ornek != null && o != null && o.OyunSuruyor && o.asama == OyunAsamasi.Hazirlik;
        }
    }

    /// Tek bir ürün üretir. Tabanı verilen noktada, önü -Z.
    public MarketUrunu Uret(int tur, Vector3 konum, Quaternion aci)
    {
        GameObject g = new GameObject("Urun_" + Adlar[tur]);
        g.SetActive(false);
        g.transform.SetPositionAndRotation(konum, aci);
        g.AddComponent<MeshFilter>().sharedMesh = aglar[tur];
        g.AddComponent<MeshRenderer>().sharedMaterial = malzeme;
        Vector3 o = olculer[tur];
        BoxCollider b = g.AddComponent<BoxCollider>();
        b.center = new Vector3(0f, o.y * 0.5f, 0f);
        b.size = o;
        b.excludeLayers = 1 << 2;      // oyuncunun gövdesine takılmaz
        Rigidbody r = g.AddComponent<Rigidbody>();
        r.mass = Mathf.Clamp(o.x * o.y * o.z * 350f, 0.2f, 2.5f);
        r.isKinematic = true;
        XRGrabInteractable t = g.AddComponent<XRGrabInteractable>();
        t.movementType = XRBaseInteractable.MovementType.VelocityTracking;
        t.farAttachMode = InteractableFarAttachMode.DeferToInteractor;
        t.useDynamicAttach = true;
        t.retainTransformParent = false;
        t.throwOnDetach = true;
        t.colliders.Clear();
        t.colliders.Add(b);
        g.AddComponent<YakinTutmaFiltresi>().enFazlaMesafe = 0.12f;
        MarketUrunu u = g.AddComponent<MarketUrunu>();
        u.tur = tur;
        u.olcu = o;
        u.ad = Adlar[tur];
        u.kisaAd = Adlar[tur];
        u.kullanimIpucu = "Q: bırak";
        u.elKonumu = new Vector3(0.24f, -0.24f - o.y * 0.4f, 0.48f);
        g.SetActive(true);
        return u;
    }

    // ---------------- VR: elin yanındaki ürün hazır beklesin ----------------
    class Hazir { public UrunRafi raf; public int no; public MarketUrunu urun; }
    readonly Hazir[] hazir = { new Hazir(), new Hazir() };
    float bekle;

    void Update()
    {
        if (OyuncuSecici.Ornek == null || OyuncuSecici.Ornek.masaustuAcik) return;
        for (int i = 0; i < 2; i++)
            if (hazir[i].urun != null && hazir[i].urun.Elde) { hazir[i].urun.RaftanCikti(); hazir[i].urun = null; }
        bekle -= Time.deltaTime;
        if (bekle > 0f) return;
        bekle = 0.04f;
        bool acik = Acik;
        for (int i = 0; i < 2; i++)
        {
            Transform el = i == 0 ? OyuncuEli.Sol : OyuncuEli.Sag;
            Hazir h = hazir[i];
            UrunRafi r = null;
            int n = acik && el != null ? UrunRafi.Yakin(el.position, 0.14f, out r) : -1;
            if (h.urun != null)
            {
                float d = el != null ? h.urun.Uzaklik(el.position) : 99f;
                bool dahaYakin = n >= 0 && r.Uzaklik(n, el.position) < d - 0.02f;
                if (acik && d < 0.22f && !dahaYakin) continue;
                h.raf.GeriKoy(h.no);
                Destroy(h.urun.gameObject);
                h.urun = null;
            }
            if (n < 0) continue;
            h.raf = r;
            h.no = n;
            h.urun = r.Al(n);
            OyuncuEli.Titret(el, 0.15f, 0.02f);
        }
    }
}
