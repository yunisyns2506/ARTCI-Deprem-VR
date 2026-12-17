using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>
/// Elle tutulup sürdürülen iş: rafı kaldırmak, birinin elinden tutmak. Tuşa basınca bitmez; iş, tuttukça ilerler,
/// bırakınca geriler. VR'da nokta gerçekten kavranır, masaüstünde bakıp E basılı tutulur.
/// </summary>
public class EylemNoktasi : MonoBehaviour
{
    static readonly List<EylemNoktasi> hepsi = new List<EylemNoktasi>();

    public string ipucu;
    public float sure = 1.5f;
    public float uzaklik = 2.1f;
    [Tooltip("Bırakınca geri gider mi?")]
    public bool geriler = true;
    public Func<bool> uygun;
    public Action<float> ilerledi;
    public Action bitti;
    public Action basladi;
    [Tooltip("İlerleme bu oranı geçemez (yardım gelene kadar).")]
    public float sinir = 1f;

    public float oran;
    public bool Tutuluyor { get { return (tutamak != null && tutamak.Tutuluyor) || Time.frameCount - masaustuKare <= 1; } }
    /// Tutan el (masaüstünde sanal el).
    public Transform El { get { return tutamak != null && tutamak.Tutuluyor ? tutamak.El : OyuncuEli.Yakin(transform.position); } }

    VrTutamak tutamak;
    int masaustuKare = -10;
    float titret;
    bool tutuyordu, tamam;
    TextMeshPro yazi;

    public static EylemNoktasi Yap(string ad, Transform ebeveyn, Vector3 konum, Vector3 boyut, string ipucu, float sure)
    {
        GameObject g = new GameObject(ad);
        g.SetActive(false);
        g.transform.SetParent(ebeveyn, true);
        g.transform.position = konum;
        g.layer = 2;                       // masaüstü ışınını kesmez; yakınlığa göre bulunur
        BoxCollider b = g.AddComponent<BoxCollider>();
        b.isTrigger = true;
        b.size = boyut;
        EylemNoktasi n = g.AddComponent<EylemNoktasi>();
        n.tutamak = g.AddComponent<VrTutamak>();
        n.tutamak.colliders.Clear();
        n.tutamak.colliders.Add(b);
        n.tutamak.enFazlaMesafe = 0.16f;
        n.ipucu = ipucu;
        n.sure = sure;
        g.SetActive(true);
        return n;
    }

    void OnEnable() { hepsi.Add(this); }
    void OnDisable() { hepsi.Remove(this); if (yazi != null) yazi.gameObject.SetActive(false); }

    public bool Uygun { get { return !tamam && (uygun == null || uygun()); } }

    /// Masaüstünde bakılan nokta.
    public static EylemNoktasi Bakilan(Transform kamera)
    {
        EylemNoktasi en = null;
        float iyi = 24f;
        for (int i = 0; i < hepsi.Count; i++)
        {
            EylemNoktasi n = hepsi[i];
            Vector3 f = n.transform.position - kamera.position;
            // Başlanan iş, karşıdaki kişi kıpırdayınca kesilmesin.
            if (Time.frameCount - n.masaustuKare <= 2 && n.Uygun && f.magnitude < n.uzaklik + 0.6f) return n;
            if (f.magnitude > n.uzaklik || !n.Uygun) continue;
            float a = Vector3.Angle(kamera.forward, f);
            if (a < iyi) { iyi = a; en = n; }
        }
        return en;
    }

    public void MasaustuTut() { masaustuKare = Time.frameCount; }

    void Update()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f) return;
        bool u = Uygun, t = u && Tutuluyor;
        if (t && !tutuyordu && basladi != null) basladi();
        tutuyordu = t;
        float eski = oran;
        if (t) oran = Mathf.Min(Mathf.Max(oran, sinir), oran + dt / sure);
        else if (geriler && !tamam) oran = Mathf.Max(0f, oran - dt / sure * 1.6f);
        OyuncuEli.uzanma = Mathf.MoveTowards(OyuncuEli.uzanma, t ? 1f : 0f, dt * 3f);
        if (t)
        {
            titret -= dt;
            if (titret <= 0f) { titret = 0.09f; if (tutamak.Tutuluyor) tutamak.Titret(0.12f + 0.45f * oran, 0.06f); }
        }
        if (!Mathf.Approximately(eski, oran) && ilerledi != null) ilerledi(oran);
        if (!tamam && oran >= 1f)
        {
            tamam = true;
            if (tutamak.Tutuluyor) tutamak.Titret(0.9f, 0.15f);
            if (bitti != null) bitti();
        }
        VrYazisi(u && !t);
    }

    /// VR'da tutulacak yerin yanında küçük yazı.
    void VrYazisi(bool goster)
    {
        OyuncuDurumu o = OyuncuDurumu.Ornek;
        goster = goster && o != null && o.kafa != null && OyuncuSecici.Ornek != null && !OyuncuSecici.Ornek.masaustuAcik && (o.KafaKonumu - transform.position).magnitude < uzaklik + 0.4f;
        if (!goster) { if (yazi != null) yazi.gameObject.SetActive(false); return; }
        if (yazi == null)
        {
            GameObject g = new GameObject("EylemYazisi");
            yazi = g.AddComponent<TextMeshPro>();
            if (HudGosterge.Yazi != null) yazi.font = HudGosterge.Yazi;
            yazi.alignment = TextAlignmentOptions.Center;
            yazi.fontSize = 0.5f;
            yazi.rectTransform.sizeDelta = new Vector2(1f, 0.2f);
            yazi.text = "<color=#FFB238>Tut</color>  " + ipucu;
        }
        yazi.gameObject.SetActive(true);
        yazi.transform.position = transform.position + Vector3.up * 0.16f;
        yazi.transform.rotation = Quaternion.LookRotation(yazi.transform.position - o.kafa.position);
    }

    void OnDestroy() { if (yazi != null) Destroy(yazi.gameObject); }
}
