using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Yüksek mobilya (kitaplık, gardırop, vitrin, televizyon). Depremde gerçek fizikle sallanır.
/// Bütün L demirleri sıkılmışsa yerinden oynamaz; yarım sıkılmışsa bağlantı koparsa devrilir.
/// </summary>
public class DevrilenMobilya : MonoBehaviour
{
    public static readonly List<DevrilenMobilya> Hepsi = new List<DevrilenMobilya>();

    public string ad = "Kitaplık";
    public Rigidbody govde;
    public MobilyaSabitleme[] noktalar = new MobilyaSabitleme[0];
    [Tooltip("Dünya yönü: mobilya duvardan bu yöne devrilir.")]
    public Vector3 devrilmeYonu = Vector3.forward;
    public bool devrildi;

    Quaternion aci0;
    FixedJoint bag;
    bool carpti;

    public float Saglamlik
    {
        get
        {
            if (noktalar.Length == 0) return 0f;
            float t = 0f;
            for (int i = 0; i < noktalar.Length; i++) t += noktalar[i].Saglamlik;
            return t / noktalar.Length;
        }
    }

    public bool Sabit { get { return Saglamlik > 0.99f; } }

    void OnEnable() { Hepsi.Add(this); }
    void OnDisable() { Hepsi.Remove(this); }

    void Awake()
    {
        aci0 = transform.rotation;
        if (govde == null) govde = GetComponent<Rigidbody>();
        govde.isKinematic = true;             // depreme kadar yerinde dursun
    }

    public void DurumBildir()
    {
        OyunYoneticisi oyun = OyunYoneticisi.Ornek;
        if (oyun == null) return;
        if (!Sabit) { oyun.Uyar(ad + ": bu taraf tamam, öbür köşeyi de sabitle."); return; }
        oyun.Uyar(ad + " artık duvara sabit.");
        if (OyuncuDurumu.Ornek != null) OyuncuDurumu.Ornek.PuanEkle(150);
        SesUretici.Cal(SesUretici.Dogru, transform.position, 0.5f);
    }

    /// Deprem başlarken çağrılır.
    public void DepremBasladi()
    {
        float s = Saglamlik;
        if (s > 0.99f) return;
        govde.isKinematic = false;
        govde.WakeUp();
        if (s > 0.2f)
        {
            bag = gameObject.AddComponent<FixedJoint>();
            bag.breakForce = govde.mass * 14f * s;
            bag.breakTorque = govde.mass * 9f * s;
        }
    }

    /// Deprem ivmesi (DepremYoneticisi her fizik adımında verir).
    public void Sars(Vector3 ivme)
    {
        if (govde == null || govde.isKinematic) return;
        // Zemin kayınca yük üst tarafta kalır: kuvvet ağırlık merkezinin üstünden biner.
        Vector3 ust = govde.worldCenterOfMass + transform.up * 0.35f;
        Vector3 f = ivme + devrilmeYonu * (Mathf.Abs(Vector3.Dot(ivme, devrilmeYonu)) * 0.35f);
        govde.AddForceAtPosition(f * govde.mass, ust, ForceMode.Force);
        if (!devrildi && Quaternion.Angle(aci0, transform.rotation) > 40f) devrildi = true;
    }

    void OnCollisionEnter(Collision c)
    {
        if (carpti || !devrildi && Quaternion.Angle(aci0, transform.rotation) < 25f) return;
        if (c.relativeVelocity.magnitude < 1.2f) return;
        carpti = true;
        SesUretici.Cal(SesUretici.Gumbur, c.GetContact(0).point, 1f);
    }
}
