using UnityEngine;

/// <summary>
/// Deprem/afet çantasına konulacak fiziksel eşya (su, fener, ilaç, konserve, düdük).
/// VR'da elle tutulup açık çantanın içine bırakılır; masaüstünde E ile alınıp çantaya konur.
/// </summary>
public class CantaEsyasi : MonoBehaviour
{
    public string esyaAdi = "Su Şişesi";
    public bool cantayaKondu;

    public static CantaEsyasi MasaustundeTutulan;

    Rigidbody govde;

    void Awake()
    {
        govde = GetComponent<Rigidbody>();
    }

    public void MasaustundeAl(Transform elNoktasi)
    {
        if (cantayaKondu) return;
        if (MasaustundeTutulan != null && MasaustundeTutulan != this) MasaustundeTutulan.MasaustundeBirak();
        if (LDemirAparati.MasaustundeTutulan != null) LDemirAparati.MasaustundeTutulan.MasaustundeBirak();
        if (ElAleti.MasaustundeTutulan != null) ElAleti.MasaustundeTutulan.MasaustundeBirak();

        MasaustundeTutulan = this;
        if (govde != null) govde.isKinematic = true;
        Collider[] c = GetComponentsInChildren<Collider>();
        for (int i = 0; i < c.Length; i++) c[i].enabled = false;
        transform.SetParent(elNoktasi, false);
        transform.localPosition = new Vector3(0f, -0.06f, 0.05f);
        transform.localRotation = Quaternion.identity;
        if (OyunYoneticisi.Ornek != null)
            OyunYoneticisi.Ornek.Uyar(esyaAdi + " elinde! Antredeki kırmızı Afet Çantasına götürüp bırak (F / Sol tık).");
    }

    public void MasaustundeBirak()
    {
        if (MasaustundeTutulan == this) MasaustundeTutulan = null;
        transform.SetParent(null, true);
        Collider[] c = GetComponentsInChildren<Collider>();
        for (int i = 0; i < c.Length; i++) c[i].enabled = true;
        if (govde != null) govde.isKinematic = false;
    }

    public void CantayaKoy()
    {
        cantayaKondu = true;
        if (MasaustundeTutulan == this) MasaustundeTutulan = null;
        gameObject.SetActive(false);
    }
}
