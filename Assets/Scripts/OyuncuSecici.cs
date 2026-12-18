using System.Collections;
using UnityEngine;
using UnityEngine.XR;
using UnityEngine.XR.Interaction.Toolkit.Interactors.Casters;
using UnityEngine.XR.Management;

/// <summary>
/// Sahnede iki oyuncu vardır: VR oyuncusu (gözlük) ve masaüstü test oyuncusu (klavye-fare).
/// Oyun başlarken ayara göre (Ana Menü > Mod) bunlardan birini açar, diğerini kapatır.
/// VR seçili ama gözlük takılı değilse otomatik olarak masaüstü moduna geçer.
/// </summary>
public class OyuncuSecici : MonoBehaviour
{
    public static OyuncuSecici Ornek;

    public GameObject vrOyuncusu;
    public GameObject masaustuOyuncusu;
    public OyuncuDurumu oyuncuDurumu;
    [Tooltip("VR seçiliyken gözlük bulunamazsa masaüstü moduna geç.")]
    public bool gozlukYoksaMasaustu = true;

    [Header("Durum (otomatik)")]
    public bool masaustuAcik;

    void Awake()
    {
        Ornek = this;
        MasaustuTestKontrol.hareketKilitli = false;   // her sahne serbest başlar
        // Pim, hortum ucu, kapı kolu, vana gibi parçalar tetik çarpıştırıcıdır; elin yakın taraması onları da görmeli.
        if (vrOyuncusu != null)
            foreach (SphereInteractionCaster c in vrOyuncusu.GetComponentsInChildren<SphereInteractionCaster>(true)) c.physicsTriggerInteraction = QueryTriggerInteraction.Collide;
        bool masaustu = Ilerleme.MasaustuModu || vrOyuncusu == null || (gozlukYoksaMasaustu && !VrCalisiyor);
        ModuAyarla(masaustu);
        if (vrOyuncusu != null) VrDuzenle(vrOyuncusu);
        if (GetComponent<KontrolIpucu>() == null) gameObject.AddComponent<KontrolIpucu>();
        if (GetComponent<DinamikCozunurluk>() == null) gameObject.AddComponent<DinamikCozunurluk>();   // VR'da 72 FPS'i korur
        if (GetComponent<UzakCizim>() == null) gameObject.AddComponent<UzakCizim>();   // küçük/uzak eşyayı çizmez
    }

    /// Hazır XR düzeneğinin ayarlarını sunuma uygun hale getirir.
    static void VrDuzenle(GameObject v)
    {
        // Zıplama alçak ve tek seferlik (hazır düzenekte 1,25 m ve havada ikinci zıplama vardı).
        foreach (UnityEngine.XR.Interaction.Toolkit.Locomotion.Jump.JumpProvider j in v.GetComponentsInChildren<UnityEngine.XR.Interaction.Toolkit.Locomotion.Jump.JumpProvider>(true))
        {
            j.jumpHeight = 0.3f;
            j.unlimitedInAirJumps = false;
            j.inAirJumpCount = 0;
        }
        // Taşınan eşyalar bir basışla tutulur, ikinci basışla bırakılır; elde tutulan eşya oyuncuyu kaldırmaz.
        foreach (UnityEngine.XR.Interaction.Toolkit.Interactors.NearFarInteractor n in v.GetComponentsInChildren<UnityEngine.XR.Interaction.Toolkit.Interactors.NearFarInteractor>(true))
            if (n.GetComponent<TutmaModu>() == null) n.gameObject.AddComponent<TutmaModu>();
        // Yakın tutma, "Ignore Raycast" katmanındaki tutamakları da görsün: acil çıkış kolu, sandalyeye oturma,
        // birinin elinden tutma (EylemNoktasi, Oturak). Hazır düzenekte yalnız varsayılan katmana bakıyordu.
        foreach (SphereInteractionCaster c in v.GetComponentsInChildren<SphereInteractionCaster>(true))
            c.physicsLayerMask |= 1 << 2;
    }

    /// OpenXR açılabildi mi? (Quest Link / SteamVR kapalıysa açılmaz; beklemeden masaüstüne geçilir.)
    static bool VrCalisiyor
    {
        get
        {
            XRGeneralSettings g = XRGeneralSettings.Instance;
            return g != null && g.Manager != null && g.Manager.activeLoader != null;
        }
    }

    IEnumerator Start()
    {
        if (masaustuAcik || !gozlukYoksaMasaustu) yield break;
        yield return new WaitForSeconds(1.5f);
        if (!XRSettings.isDeviceActive && masaustuOyuncusu != null)
        {
            Vector3 konum = vrOyuncusu.transform.position;
            float aci = vrOyuncusu.transform.eulerAngles.y;
            ModuAyarla(true);
            Isinla(konum, aci);
            Debug.Log("ARTCI: VR gözlük bulunamadı, masaüstü test moduna geçildi.");
        }
    }

    void ModuAyarla(bool masaustu)
    {
        masaustuAcik = masaustu;
        if (vrOyuncusu != null) vrOyuncusu.SetActive(!masaustu);
        if (masaustuOyuncusu != null) masaustuOyuncusu.SetActive(masaustu);

        GameObject aktif = masaustu ? masaustuOyuncusu : vrOyuncusu;
        if (oyuncuDurumu != null && aktif != null)
        {
            oyuncuDurumu.govde = aktif.transform;
            Camera kamera = aktif.GetComponentInChildren<Camera>(true);
            if (kamera != null) oyuncuDurumu.kafa = kamera.transform;
        }
    }

    public GameObject AktifOyuncu
    {
        get { return masaustuAcik ? masaustuOyuncusu : vrOyuncusu; }
    }

    /// Aktif oyuncuyu verilen noktaya taşır ve verilen yöne çevirir.
    public static void Isinla(Vector3 konum, float yAcisi)
    {
        if (Ornek == null || Ornek.AktifOyuncu == null) return;
        Transform t = Ornek.AktifOyuncu.transform;
        CharacterController cc = t.GetComponent<CharacterController>();
        bool ccAcikti = cc != null && cc.enabled;
        if (ccAcikti) cc.enabled = false;
        t.position = konum;
        t.rotation = Quaternion.Euler(0f, yAcisi, 0f);
        if (ccAcikti) cc.enabled = true;
    }

    /// Oyuncunun yürümesini/ışınlanmasını kapatır ya da açar (enkaz altında sıkışma).
    public static void HareketiAyarla(bool acik)
    {
        MasaustuTestKontrol.hareketKilitli = !acik;
        if (Ornek == null || Ornek.vrOyuncusu == null) return;
        Behaviour[] parcalar = Ornek.vrOyuncusu.GetComponentsInChildren<Behaviour>(true);
        for (int i = 0; i < parcalar.Length; i++)
        {
            if (parcalar[i] == null) continue;
            string ad = parcalar[i].GetType().Name;
            if (ad.Contains("MoveProvider") || ad.Contains("TeleportationProvider") || ad.Contains("ClimbProvider"))
                parcalar[i].enabled = acik;
        }
    }
}
