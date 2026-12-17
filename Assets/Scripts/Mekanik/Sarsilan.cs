using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Devrilmeyen ağır eşya (koltuk, berjer, masa, yatak, komodin, saksı) ve asılı perde.
/// Sarsıntıda yerinde kayar ve bir yana yatıp kalkar; birkaç santimden fazla sürüklenmez,
/// böylece kapının önünü kapatmaz ve altına saklanılan masa oyuncunun üstünden kaçmaz.
/// </summary>
public class Sarsilan : MonoBehaviour
{
    public static readonly List<Sarsilan> Hepsi = new List<Sarsilan>();

    [Tooltip("En fazla kaç metre kayar.")]
    public float kayma = 0.05f;
    [Tooltip("En fazla kaç derece yatar.")]
    public float egilme = 1.5f;
    [Tooltip("Perde gibi üstten asılı: kaymaz, odanın içine doğru salınır.")]
    public bool asili;
    public Vector3 icYon = Vector3.forward;
    [Tooltip("Dünya ölçüsünde yarı boyut ve dayanma noktası (tabanın ya da askının ortası).")]
    public Vector3 yari = Vector3.one * 0.4f;
    public Vector3 dayanak;

    Vector3 konum0, ivme, yer, hiz, kalan;
    Quaternion aci0;
    Rigidbody govde;
    float yay, sonum;
    bool aktif;

    void OnEnable() { Hepsi.Add(this); }
    void OnDisable() { Hepsi.Remove(this); }

    void Awake()
    {
        konum0 = transform.position;
        aci0 = transform.rotation;
        govde = GetComponent<Rigidbody>();
        float w = asili ? 2.6f : Random.Range(6f, 9f);      // her eşya kendi ritminde sallanır
        yay = w * w;
        sonum = w * (asili ? 0.25f : 0.5f);
    }

    /// Deprem ivmesi (DepremYoneticisi her fizik adımında verir).
    public void Sars(Vector3 i) { ivme = i; aktif = true; }

    void FixedUpdate()
    {
        if (!aktif) return;
        float dt = Time.fixedDeltaTime;
        hiz += (ivme * 0.35f - (yer - kalan) * yay - hiz * sonum) * dt;
        yer += hiz * dt;
        if (!asili) kalan = Vector3.ClampMagnitude(kalan + (yer - kalan) * (ivme.sqrMagnitude > 1f ? 0.5f * dt : 0f), kayma * 0.6f);
        bool durdu = ivme == Vector3.zero && hiz.sqrMagnitude < 1e-5f && (yer - kalan).sqrMagnitude < 1e-6f;
        ivme = Vector3.zero;
        if (durdu) { aktif = false; hiz = Vector3.zero; }

        if (asili)
        {
            Vector3 yan = Vector3.Cross(Vector3.up, icYon);
            float ic = Mathf.Abs(Yumusat(Vector3.Dot(yer, icYon), 0.2f)) / 0.2f, ya = Yumusat(Vector3.Dot(yer, yan), 0.2f) / 0.2f;
            Uygula(Quaternion.AngleAxis(-ic * egilme, yan) * Quaternion.AngleAxis(ya * egilme * 0.6f, icYon), Vector3.zero);
            return;
        }
        Vector3 d = yer - kalan;
        float u = d.magnitude;
        Vector3 yon = u > 1e-5f ? d / u : Vector3.forward;
        float oran = Yumusat(u, kayma) / kayma;
        float a = oran * egilme;
        // Bir kenarının üstüne yatar: öbür kenar kalkar, hiçbir köşe yere gömülmez.
        float kalk = Mathf.Sin(a * Mathf.Deg2Rad) * (Mathf.Abs(yon.x) * yari.x + Mathf.Abs(yon.z) * yari.z);
        Uygula(Quaternion.AngleAxis(a, Vector3.Cross(Vector3.up, yon)), kalan + yon * (oran * kayma) + Vector3.up * kalk);
    }

    static float Yumusat(float x, float sinir) { return sinir * x / (sinir + Mathf.Abs(x)); }

    void Uygula(Quaternion don, Vector3 ote)
    {
        Vector3 p = dayanak + ote + don * (konum0 - dayanak);
        Quaternion q = don * aci0;
        if (govde != null) { govde.MovePosition(p); govde.MoveRotation(q); }
        else transform.SetPositionAndRotation(p, q);
    }
}
