using UnityEngine;

/// <summary>
/// Fiziksel L-demir sabitleme aparatı. VR'da elle tutulur (veya masaüstünde E ile alınır)
/// ve yüksek dolapların üstündeki yeşil sabitleme yuvasına yaklaştırılıp takılır.
/// </summary>
public class LDemirAparati : MonoBehaviour
{
    public string ad = "L-Demir Sabitleme Aparatı";
    public bool kullanildi;

    public static LDemirAparati MasaustundeTutulan;

    Rigidbody govde;

    void Awake()
    {
        govde = GetComponent<Rigidbody>();
    }

    public void MasaustundeAl(Transform elNoktasi)
    {
        if (kullanildi) return;
        if (MasaustundeTutulan != null && MasaustundeTutulan != this) MasaustundeTutulan.MasaustundeBirak();
        if (CantaEsyasi.MasaustundeTutulan != null) CantaEsyasi.MasaustundeTutulan.MasaustundeBirak();
        if (ElAleti.MasaustundeTutulan != null) ElAleti.MasaustundeTutulan.MasaustundeBirak();

        MasaustundeTutulan = this;
        if (govde != null) govde.isKinematic = true;
        Collider[] c = GetComponentsInChildren<Collider>();
        for (int i = 0; i < c.Length; i++) c[i].enabled = false;
        transform.SetParent(elNoktasi, false);
        transform.localPosition = new Vector3(0f, -0.05f, 0.08f);
        transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
        if (OyunYoneticisi.Ornek != null)
            OyunYoneticisi.Ornek.Uyar("L-demir elinde! Yüksek dolabın üstündeki yeşil sabitleme yuvasına yaklaşıp tak (F / Sol tık).");
    }

    public void MasaustundeBirak()
    {
        if (MasaustundeTutulan == this) MasaustundeTutulan = null;
        transform.SetParent(null, true);
        Collider[] c = GetComponentsInChildren<Collider>();
        for (int i = 0; i < c.Length; i++) c[i].enabled = true;
        if (govde != null) govde.isKinematic = false;
    }

    public void Tuket()
    {
        kullanildi = true;
        if (MasaustundeTutulan == this) MasaustundeTutulan = null;
        gameObject.SetActive(false);
    }
}
