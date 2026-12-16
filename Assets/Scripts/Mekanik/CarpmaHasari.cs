using UnityEngine;

/// <summary>Düşen ağır eşya oyuncuya çarparsa can azaltır. Sesini de çıkarır.</summary>
public class CarpmaHasari : MonoBehaviour
{
    public float carpan = 1f;
    float bekle;

    void OnCollisionEnter(Collision c)
    {
        float hiz = c.relativeVelocity.magnitude;
        if (Time.time < bekle || hiz < 1.4f || Time.timeSinceLevelLoad < 2f) return;
        bekle = Time.time + 0.35f;
        Rigidbody r = GetComponent<Rigidbody>();
        float kutle = r != null ? r.mass : 1f;
        if (c.collider is CharacterController)
        {
            OyuncuDurumu o = OyuncuDurumu.Ornek;
            if (o == null) return;
            bool korunuyor = o.guvenliBolgede;
            o.HasarAl(Mathf.Clamp(hiz * Mathf.Sqrt(kutle) * 1.6f, 0f, 35f) * carpan * (korunuyor ? 0.15f : 1f));
            return;
        }
        SesUretici.Cal(kutle > 12f ? SesUretici.Gumbur : SesUretici.Tok, c.GetContact(0).point, Mathf.Clamp01(hiz * 0.16f));
    }
}
