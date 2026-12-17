using UnityEngine;

/// <summary>
/// Elde tutulan çubukla vurulan yüzey (enkazdaki su borusu). Vuruşun gücü önemlidir: hafif dokunuş duyulmaz.
/// Her vuruşta boru titrer, üstündeki toz kalkar ve sesi vuruşun gücüne göre çıkar.
/// </summary>
public class Vurulabilir : MonoBehaviour
{
    public ParticleSystem toz;
    Vector3 ilk;
    float titreme;

    void Awake() { ilk = transform.localPosition; }

    public void Vuruldu(float guc, Vector3 yer)
    {
        guc = Mathf.Clamp01(guc);
        titreme = 0.004f * (0.4f + guc);
        SesUretici.Cal(SesUretici.Vurma, yer, 0.25f + 0.75f * guc);
        DarbeYuzeyi.TozSac(toz, yer, Vector3.left, (int)(3 + guc * 10));
        MasaustuTestKontrol.Sarsil(0.012f * guc);
        OyuncuEli.Titret(OyuncuEli.Yakin(yer), 0.3f + 0.7f * guc, 0.10f);
        if (EnkazYoneticisi.Ornek != null) EnkazYoneticisi.Ornek.BoruyaVur(guc);
    }

    float bekle;

    /// Elde tutulan taş gibi sert bir eşya çarpınca.
    void OnCollisionEnter(Collision c)
    {
        ElNesnesi n = c.rigidbody != null ? c.rigidbody.GetComponent<ElNesnesi>() : null;
        float v = c.relativeVelocity.magnitude;
        if (n == null || !n.Elde || bekle > 0f || v < 0.6f) return;
        bekle = 0.35f;
        n.Titret(0.7f, 0.08f);
        Vuruldu(v / 2.4f, c.GetContact(0).point);
    }

    /// VR: boş elle de vurulur, ama sesi demirle vurmaktan zayıftır.
    void BosEl()
    {
        if (OyuncuSecici.Ornek == null || OyuncuSecici.Ornek.masaustuAcik) return;
        Transform el = OyuncuEli.Yakin(transform.position);
        if (el == null || ElAleti.VrTutulan(el) != null || ElNesnesi.VrTutulan(el) != null) return;
        float v = OyuncuEli.Hiz(el);
        Collider k = kutu != null ? kutu : kutu = GetComponent<Collider>();
        if (v < 1f || (k.ClosestPoint(el.position) - el.position).sqrMagnitude > 0.0049f) return;
        bekle = 0.35f;
        Vuruldu(Mathf.Min(0.55f, v / 3.5f), el.position);
    }

    Collider kutu;

    void Update()
    {
        if (bekle > 0f) bekle -= Time.deltaTime; else BosEl();
        if (titreme <= 0f) return;
        titreme = titreme < 0.0002f ? 0f : titreme * Mathf.Exp(-7f * Time.deltaTime);
        transform.localPosition = ilk + new Vector3(Mathf.Sin(Time.time * 190f), Mathf.Cos(Time.time * 170f), 0f) * titreme;
    }
}
