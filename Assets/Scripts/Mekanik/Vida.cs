using UnityEngine;

/// <summary>Matkapla sıkılan vida. Yerel +Z vidanın girdiği yöndür; başı -Z tarafındadır.</summary>
public class Vida : MonoBehaviour
{
    public Transform govde;
    [Tooltip("Sıkılmadan önce ne kadar dışarıda durur (metre).")]
    public float disarida = 0.026f;
    [Range(0f, 1f)] public float ilerleme;

    public bool Sikildi { get { return ilerleme >= 1f; } }
    /// Matkap ucunun oturacağı yer.
    public Vector3 Bas { get { return govde.position - transform.forward * 0.004f; } }

    void Awake() { Guncelle(); }

    /// Matkap döndükçe çağrılır; vida tam girdiği karede true döner.
    public bool Cevir(float miktar)
    {
        if (Sikildi) return false;
        ilerleme = Mathf.Min(1f, ilerleme + miktar);
        govde.Rotate(0f, 0f, miktar * 2400f, Space.Self);
        Guncelle();
        return Sikildi;
    }

    void Guncelle()
    {
        if (govde != null) govde.localPosition = Vector3.back * (disarida * (1f - ilerleme));
    }
}
