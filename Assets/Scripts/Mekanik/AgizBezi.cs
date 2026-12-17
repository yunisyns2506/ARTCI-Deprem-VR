using UnityEngine;

/// <summary>
/// Tozdan korunmak için ağza kapatılan bez. VR: bezi tutup ağzına götürürsün. Masaüstü: E ile alınca el yüzüne götürür.
/// </summary>
public class AgizBezi : ElNesnesi
{
    public Gorev gorev;
    float sure, alindi;
    bool takildi;

    protected override void Alindi()
    {
        sure = 0f;
        alindi = Time.time;
        SesUretici.Cal(SesUretici.Kumas, transform.position, 0.5f);
        if (!masaustunde && OyunYoneticisi.Ornek != null && !takildi) OyunYoneticisi.Ornek.Uyar("Bezi ağzına ve burnuna götür.");
    }

    protected override void MasaustuDurus(out Vector3 konum, out Quaternion aci)
    {
        float a = Mathf.SmoothStep(0f, 1f, (Time.time - alindi - 0.35f) / 0.55f);
        konum = Vector3.Lerp(new Vector3(0.14f, -0.24f, 0.42f), new Vector3(0.02f, -0.15f, 0.20f), a);
        aci = Quaternion.Slerp(Quaternion.Euler(-20f, 0f, 8f), Quaternion.Euler(-78f, 0f, 0f), a);
    }

    protected override void Update()
    {
        base.Update();
        OyuncuDurumu o = OyuncuDurumu.Ornek;
        if (takildi || !Elde || o == null || o.kafa == null) return;
        Vector3 agiz = o.kafa.position + o.kafa.forward * 0.09f - o.kafa.up * 0.09f;
        bool yakin = masaustunde ? Time.time - alindi > 0.9f : Vector3.Distance(transform.position, agiz) < 0.19f;
        sure = yakin ? sure + Time.deltaTime : 0f;
        if (sure > 0.4f) Tak();
    }

    void Tak()
    {
        takildi = true;
        Titret(0.35f, 0.15f);
        SesUretici.Cal(SesUretici.Kumas, transform.position, 0.8f, 0.9f);
        EldenBirak();
        if (gorev != null) gorev.Tamamla();
        gameObject.SetActive(false);
    }
}
