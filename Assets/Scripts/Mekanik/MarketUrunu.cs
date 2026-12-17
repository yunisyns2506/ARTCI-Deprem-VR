using System.Collections;
using UnityEngine;

/// <summary>
/// Raftan alınmış tek ürün. Elde tutulur, yere düşer, sepete konur; sepet ters dönünce dökülür.
/// </summary>
public class MarketUrunu : ElNesnesi
{
    public int tur;
    public Vector3 olcu;
    public bool Sepette { get { return sepet != null; } }

    Sepet sepet;
    Collider kutu;
    Collider[] komsu;
    float sonSes;

    Collider Kutu { get { return kutu != null ? kutu : (kutu = GetComponent<Collider>()); } }
    public Vector3 Merkez { get { return transform.TransformPoint(new Vector3(0f, olcu.y * 0.5f, 0f)); } }

    public float Uzaklik(Vector3 p) { return Vector3.Distance(p, Kutu.ClosestPoint(p)); }

    void Ses(float guc)
    {
        bool teneke = !UrunDeposu.Ornek.kutuMu[tur] && olcu.y < 0.14f;
        SesUretici.Cal(teneke ? SesUretici.MetalKucuk : SesUretici.Tok, transform.position, guc, teneke ? 0.8f : olcu.y > 0.24f ? 1.05f : 1.4f);
    }

    public void AlmaSesi() { SesUretici.Cal(SesUretici.Kumas, transform.position, 0.35f, 1.3f); }

    /// VR: el ürünü raftan çekti. Rafın çarpışma kutusu ürünü itmesin.
    public void RaftanCikti()
    {
        komsu = Physics.OverlapBox(Merkez, olcu * 0.5f + Vector3.one * 0.02f, transform.rotation, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        foreach (Collider c in komsu) if (c != Kutu) Physics.IgnoreCollision(Kutu, c, true);
        AlmaSesi();
        StartCoroutine(RaftanUzaklas());
    }

    IEnumerator RaftanUzaklas()
    {
        while (komsu != null)
        {
            yield return new WaitForSeconds(0.15f);
            if (!Kutu.enabled) { komsu = null; yield break; }
            bool icinde = false;
            foreach (Collider c in komsu) if (c != null && c != Kutu && c.bounds.Intersects(Kutu.bounds)) icinde = true;
            if (icinde) continue;
            foreach (Collider c in komsu) if (c != null && c != Kutu) Physics.IgnoreCollision(Kutu, c, false);
            komsu = null;
        }
    }

    protected override void Birakildi()
    {
        // VR'da sepetin içinde bırakılan ürün sepete yerleşir.
        if (!Sepette && Sepet.Ornek != null && Sepet.Ornek.IcindeMi(Merkez)) StartCoroutine(SepeteBirak());
    }

    IEnumerator SepeteBirak()
    {
        yield return null;       // tutma bileşeni gövdeyi bıraksın
        if (!Elde && !Sepette) Sepet.Ornek.Koy(this, false);
    }

    /// Sepetteki yerine gider. yay: masaüstünde kol yayı çizerek.
    public void SepeteGir(Sepet s, Vector3 yer, Quaternion aci, bool yay)
    {
        StopAllCoroutines();
        sepet = s;
        komsu = null;
        if (!govde.isKinematic) { govde.linearVelocity = Vector3.zero; govde.angularVelocity = Vector3.zero; }
        govde.isKinematic = true;
        govde.interpolation = RigidbodyInterpolation.None;
        Kutu.enabled = false;
        if (tutma != null) tutma.enabled = false;
        transform.SetParent(s.transform, true);
        StartCoroutine(Yerles(yer, aci, yay));
    }

    IEnumerator Yerles(Vector3 yer, Quaternion aci, bool yay)
    {
        Vector3 ilk = transform.position;
        Quaternion ia = transform.localRotation;
        Transform kafa = OyuncuDurumu.Ornek != null ? OyuncuDurumu.Ornek.kafa : null;
        Vector3 cekilen = ilk + Vector3.up * 0.06f;
        if (kafa != null) cekilen += Vector3.ProjectOnPlane(kafa.position - ilk, Vector3.up).normalized * 0.28f;
        for (float t = 0f; t < 1f;)
        {
            t = Mathf.Min(1f, t + Time.deltaTime / (yay ? 0.5f : 0.14f));
            float u = Mathf.SmoothStep(0f, 1f, t);
            Vector3 son = transform.parent.TransformPoint(yer);
            if (yay)
            {
                // Önce raftan kendine çek, sonra sepetin ağzından içeri indir.
                Vector3 ust = transform.parent.TransformPoint(yer + Vector3.up * 0.28f);
                Vector3 a = Vector3.Lerp(ilk, cekilen, u), b = Vector3.Lerp(cekilen, ust, u), c = Vector3.Lerp(ust, son, u);
                transform.position = Vector3.Lerp(Vector3.Lerp(a, b, u), Vector3.Lerp(b, c, u), u);
            }
            else transform.position = Vector3.Lerp(ilk, son, u);
            transform.localRotation = Quaternion.Slerp(ia, aci, u);
            yield return null;
        }
        transform.localPosition = yer;
        transform.localRotation = aci;
        Ses(0.45f);
        sepet.Titret(0.35f, 0.05f);
    }

    /// Ters dönen sepetten dökülür.
    public void Dokul(Vector3 hiz)
    {
        StopAllCoroutines();
        sepet = null;
        transform.SetParent(null, true);
        Kutu.enabled = true;
        if (tutma != null) tutma.enabled = true;
        govde.isKinematic = false;
        govde.interpolation = RigidbodyInterpolation.Interpolate;
        govde.linearVelocity = hiz + new Vector3(Random.Range(-0.4f, 0.4f), 0f, Random.Range(-0.4f, 0.4f));
        govde.angularVelocity = Random.insideUnitSphere * 3f;
    }

    void OnCollisionEnter(Collision c)
    {
        if (Elde || Sepette || c.relativeVelocity.magnitude < 0.8f || Time.time - sonSes < 0.15f) return;
        sonSes = Time.time;
        Ses(Mathf.Clamp01(c.relativeVelocity.magnitude * 0.14f));
    }
}
