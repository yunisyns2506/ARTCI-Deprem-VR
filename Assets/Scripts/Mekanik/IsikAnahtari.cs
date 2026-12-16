using System.Collections.Generic;
using UnityEngine;

/// <summary>Duvardaki ışık anahtarı: basınca odanın lambaları yanar, söner. Ana şalter inikken çalışmaz.</summary>
public class IsikAnahtari : MonoBehaviour
{
    static readonly List<IsikAnahtari> hepsi = new List<IsikAnahtari>();
    static bool elektrik = true;

    public Light[] lambalar = new Light[0];
    [Tooltip("Lambaların opal camları (yanınca parlar).")]
    public Renderer[] camlar = new Renderer[0];
    [Tooltip("Basılan tuş.")]
    public Transform tus;
    public bool acik;

    Material[] parlayan;
    EtkilesimNesnesi dugme;

    void OnEnable() { hepsi.Add(this); }
    void OnDisable() { hepsi.Remove(this); }

    void Awake()
    {
        elektrik = true;
        dugme = GetComponent<EtkilesimNesnesi>();
        List<Material> l = new List<Material>();
        for (int i = 0; i < camlar.Length; i++)
        {
            if (camlar[i] == null) continue;
            Material[] m = camlar[i].materials;
            for (int k = 0; k < m.Length; k++)
                if (m[k].HasProperty("_EmissionColor") && m[k].GetColor("_EmissionColor").maxColorComponent > 0.01f) l.Add(m[k]);
        }
        parlayan = l.ToArray();
        Uygula();
    }

    public void Bas()
    {
        acik = !acik;
        SesUretici.Cal(SesUretici.Tik, transform.position, 0.5f);
        Uygula();
    }

    void Uygula()
    {
        bool yan = acik && elektrik;
        for (int i = 0; i < lambalar.Length; i++) if (lambalar[i] != null) lambalar[i].enabled = yan;
        for (int i = 0; i < parlayan.Length; i++)
            if (yan) parlayan[i].EnableKeyword("_EMISSION"); else parlayan[i].DisableKeyword("_EMISSION");
        if (tus != null) tus.localRotation = Quaternion.Euler(acik ? 5f : -5f, 0f, 0f);
        if (dugme != null) dugme.ipucu = acik ? "Işığı kapat" : "Işığı aç";
    }

    /// Ana şalter.
    public static void ElektrikAyarla(bool var)
    {
        elektrik = var;
        for (int i = 0; i < hepsi.Count; i++) hepsi[i].Uygula();
    }
}
