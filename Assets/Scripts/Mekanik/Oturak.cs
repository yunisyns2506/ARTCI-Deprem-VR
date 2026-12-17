using System.Collections;
using UnityEngine;

/// <summary>
/// Oyuncunun oturabildiği sandalye. Oturunca göz oturma yüksekliğine iner, sandalye masaya yaklaşır;
/// kalkınca sandalye geri itilir. VR'da arkalık tutulunca oturulur, yürüyünce ya da arkalığı yeniden tutunca kalkılır.
/// </summary>
public class Oturak : MonoBehaviour
{
    public static Oturak Oturulan;
    /// Sahnedeki oyuncu sandalyesi.
    public static Oturak Yakindaki;
    [Tooltip("Oturunca gözün yerden yüksekliği (metre).")]
    public float gozYuksekligi = 1.17f;
    [Tooltip("Kalkınca sandalyenin geri itildiği mesafe.")]
    public float itme = 0.6f;
    public event System.Action Oturdu;
    public event System.Action Kalkti;

    VrTutamak tutamak;
    Rigidbody govde;
    Transform vrOfset;
    float vrIndirme, gecis;
    Vector3 oturmaYeri, kafa0;
    bool tasiniyor;
    Vector3 ilkKonum;                    // sıranın önündeki yeri
    Quaternion ilkAci;
    CharacterController yuruyus;          // otururken kapalı: kapsül sandalyeyle çakışıp oyuncuyu yukarı itmesin

    public bool Dolu { get { return Oturulan == this; } }
    public bool Uygun { get { return !tasiniyor; } }

    void Awake()
    {
        Oturulan = null;
        Yakindaki = this;
        govde = GetComponent<Rigidbody>();
        // Oyuncunun sandalyesi kayar ama devrilmez: kalkınca her zaman yeniden oturulabilir.
        govde.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
        ilkKonum = transform.position;
        ilkAci = transform.rotation;
        GameObject g = new GameObject("OturTutamagi");
        g.SetActive(false);
        g.transform.SetParent(transform, false);
        g.transform.localPosition = new Vector3(0f, 0.85f, -0.22f);
        g.layer = 2;
        BoxCollider b = g.AddComponent<BoxCollider>();
        b.isTrigger = true;
        b.size = new Vector3(0.5f, 0.35f, 0.16f);
        tutamak = g.AddComponent<VrTutamak>();
        tutamak.colliders.Clear();
        tutamak.colliders.Add(b);
        g.SetActive(true);
        tutamak.Tutuldu += () => { if (Dolu) Kalk(); else Otur(); };
    }

    public void Otur()
    {
        if (Dolu || !Uygun) return;
        Oturulan = this;
        govde.isKinematic = true;
        // Sandalye nereye itilmiş olursa olsun sırasının önüne çekilip öyle oturulur.
        transform.SetPositionAndRotation(ilkKonum, ilkAci);
        govde.position = ilkKonum;
        govde.rotation = ilkAci;
        Vector3 ileri = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
        oturmaYeri = transform.position + ileri * 0.02f;
        OyuncuDurumu o = OyuncuDurumu.Ornek;
        bool masaustu = OyuncuSecici.Ornek.masaustuAcik;
        Transform t = OyuncuSecici.Ornek.AktifOyuncu.transform;
        if (masaustu)
        {
            yuruyus = t.GetComponent<CharacterController>();
            if (yuruyus != null) yuruyus.enabled = false;
            OyuncuSecici.Isinla(oturmaYeri + Vector3.up * 0.01f, Quaternion.LookRotation(ileri).eulerAngles.y);
        }
        else
        {
            vrOfset = o.kafa.parent;
            vrIndirme = Mathf.Max(0f, o.KafaYuksekligi - gozYuksekligi);
            vrOfset.localPosition += Vector3.down * vrIndirme;
            Vector3 f = oturmaYeri - o.KafaKonumu;
            f.y = 0f;
            t.position += f;
            kafa0 = o.kafa.localPosition;
        }
        SesUretici.Cal(SesUretici.Surtme, transform.position, 0.5f);
        SesUretici.Cal(SesUretici.Kumas, transform.position + Vector3.up * 0.5f, 0.4f);
        if (Oturdu != null) Oturdu();
    }

    public void Kalk()
    {
        if (!Dolu) return;
        Oturulan = null;
        if (vrOfset != null) { vrOfset.localPosition += Vector3.up * vrIndirme; vrOfset = null; }
        SesUretici.Cal(SesUretici.Surtme, transform.position, 0.7f);
        StartCoroutine(GeriIt());
        if (Kalkti != null) Kalkti();
    }

    IEnumerator GeriIt()
    {
        tasiniyor = true;
        Vector3 ileri = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized, a = transform.position, b = a - ileri * itme;
        for (float t = 0f; t < 1f;) { t = Mathf.Min(1f, t + Time.deltaTime / 0.35f); transform.position = Vector3.Lerp(a, b, Mathf.SmoothStep(0f, 1f, t)); yield return null; }
        govde.isKinematic = false;
        tasiniyor = false;
        if (yuruyus != null) { yuruyus.enabled = true; yuruyus = null; }
    }

    void Update()
    {
        if (!Dolu || vrOfset == null) return;
        // VR: kumandayla yürünürse ya da oyuncu gerçekten öne eğilip çökerse kalkılır.
        OyuncuDurumu o = OyuncuDurumu.Ornek;
        Vector3 f = o.KafaKonumu - oturmaYeri;
        f.y = 0f;
        if (f.magnitude > 0.55f || o.kafa.localPosition.y < kafa0.y - 0.35f) Kalk();
    }

    void OnDestroy() { if (Dolu) Oturulan = null; }
}
