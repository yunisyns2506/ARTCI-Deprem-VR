using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Akülü vidalama. Ucu vidanın başına dik oturtulup tetik sıkılınca vida döner ve girer.
/// Eğri tutulursa uç kayar; tetik ne kadar sıkılırsa o kadar hızlı döner.
/// </summary>
public class AkuluMatkap : ElNesnesi
{
    [Tooltip("Vida ucu (+Z ileri).")]
    public Transform uc;
    [Tooltip("Dönen parça.")]
    public Transform mandren;

    public float yakalama = 0.045f;
    public float vidaSuresi = 1.1f;

    Vida hedef;
    AudioSource ses;
    float hiz, titresim, uyari;
    public Vida Hedef { get { return hedef; } }

    protected override void Alindi() { kullanimIpucu = "Vidaya bak   [Sol tık] basılı tut   [Q] bırak"; }

    protected override void Update()
    {
        hedef = masaustunde ? BakilanVida() : YakinVida();
        base.Update();
        if (uyari > 0f) uyari -= Time.deltaTime;

        hiz = Mathf.MoveTowards(hiz, Elde ? Tetik : 0f, Time.deltaTime * 5f);
        if (mandren != null) mandren.Rotate(0f, 0f, hiz * 2600f * Time.deltaTime, Space.Self);

        bool calisiyor = false;
        if (hiz > 0.1f && hedef != null && Vector3.Distance(uc.position, hedef.Bas) < yakalama)
        {
            float dik = Vector3.Dot(uc.forward, hedef.transform.forward);
            if (dik > 0.82f)
            {
                calisiyor = true;
                if (hedef.Cevir(hiz * Time.deltaTime / vidaSuresi))
                {
                    Titret(1f, 0.12f);
                    SesUretici.Cal(SesUretici.MetalKucuk, uc.position, 0.9f);
                    MobilyaSabitleme s = hedef.GetComponentInParent<MobilyaSabitleme>();
                    if (s != null) s.VidaSikildi();
                }
            }
            else if (uyari <= 0f && OyunYoneticisi.Ornek != null)
            {
                uyari = 5f;
                OyunYoneticisi.Ornek.Uyar("Uç kayıyor. Matkabı vidaya dik tut.");
            }
        }
        Ses(calisiyor);
        titresim -= Time.deltaTime;
        if (hiz > 0.08f && titresim <= 0f)
        {
            titresim = 0.05f;
            Titret((calisiyor ? 0.65f : 0.22f) * hiz, 0.06f);
        }
    }

    void Ses(bool yuk)
    {
        if (ses == null)
        {
            if (hiz < 0.02f) return;
            ses = SesUretici.DonguKaynagi(gameObject, SesUretici.MatkapMotoru, 0f, true);
            ses.Play();
        }
        ses.volume = Mathf.Clamp01(hiz * 1.6f) * 0.5f;
        ses.pitch = Mathf.Lerp(0.45f, yuk ? 0.95f : 1.25f, hiz);
    }

    Vida YakinVida()
    {
        Vida en = null;
        float k = 0.12f;
        List<MobilyaSabitleme> l = MobilyaSabitleme.Hepsi;
        for (int i = 0; i < l.Count; i++)
        {
            if (!l[i].DemirTakili) continue;
            for (int j = 0; j < l[i].vidalar.Length; j++)
            {
                Vida v = l[i].vidalar[j];
                if (v.Sikildi) continue;
                float d = Vector3.Distance(uc.position, v.Bas);
                if (d < k) { k = d; en = v; }
            }
        }
        return en;
    }

    Vida BakilanVida()
    {
        // Sıkarken hedef değişmesin.
        if (hedef != null && !hedef.Sikildi && Tetik > 0.1f) return hedef;
        Vida en = null;
        float k = 0.985f;
        List<MobilyaSabitleme> l = MobilyaSabitleme.Hepsi;
        for (int i = 0; i < l.Count; i++)
        {
            if (!l[i].DemirTakili || (l[i].transform.position - kamera.position).sqrMagnitude > 4.5f || !l[i].Goruluyor(kamera.position)) continue;
            for (int j = 0; j < l[i].vidalar.Length; j++)
            {
                Vida v = l[i].vidalar[j];
                Vector3 y = v.Bas - kamera.position;
                if (v.Sikildi || y.magnitude > 1.9f) continue;
                float n = Vector3.Dot(y.normalized, kamera.forward);
                if (n > k) { k = n; en = v; }
            }
        }
        return en;
    }

    protected override void MasaustuDurus(out Vector3 konum, out Quaternion aci)
    {
        base.MasaustuDurus(out konum, out aci);
        // Sol tık aynı anda L demiri yerleştiriyorsa matkap yerinde kalır.
        if (hedef == null || Tetik < 0.05f) return;
        // Uç vidanın başına oturur.
        Quaternion d = Quaternion.LookRotation(hedef.transform.forward, Vector3.up) * Quaternion.Inverse(Quaternion.Inverse(transform.rotation) * uc.rotation);
        Vector3 yerelUc = transform.InverseTransformPoint(uc.position);
        konum = kamera.InverseTransformPoint(hedef.Bas - d * yerelUc);
        aci = Quaternion.Inverse(kamera.rotation) * d;
    }
}
