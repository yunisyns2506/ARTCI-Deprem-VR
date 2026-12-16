using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR;

/// <summary>
/// Oyuncunun tek tuşla seslenmesi. Ne diyeceği duruma göre değişir ("Çök!", "Durun, merdivene!").
/// Masaüstünde F, VR'da sol kumandanın X düğmesi.
/// </summary>
[DefaultExecutionOrder(60)]
public class Seslenme : MonoBehaviour
{
    public static Seslenme Ornek;

    public class Istek
    {
        public string soz;
        public Transform hedef;
        public float uzaklik;
        public System.Func<bool> uygun;
        public System.Action yap;
    }

    readonly List<Istek> istekler = new List<Istek>();
    bool basiliydi;
    float bekle;
    Istek su;
    TMPro.TextMeshPro vrYazi;

    void Awake() { Ornek = this; }

    public Istek Ekle(string soz, Transform hedef, float uzaklik, System.Func<bool> uygun, System.Action yap)
    {
        Istek i = new Istek { soz = soz, hedef = hedef, uzaklik = uzaklik, uygun = uygun, yap = yap };
        istekler.Add(i);
        return i;
    }

    public void Sil(Istek i) { istekler.Remove(i); }

    void Update()
    {
        bekle -= Time.deltaTime;
        OyunYoneticisi oyun = OyunYoneticisi.Ornek;
        OyuncuDurumu o = OyuncuDurumu.Ornek;
        su = null;
        if (oyun == null || o == null || !oyun.OyunSuruyor) { VrGoster(o); return; }
        float en = float.MaxValue;
        for (int i = 0; i < istekler.Count; i++)
        {
            Istek s = istekler[i];
            Vector3 f = s.hedef.position - o.KafaKonumu;
            f.y *= 0.5f;
            // Bakılan kişi öne geçer.
            float u = f.magnitude, p = u + Vector3.Angle(o.YatayBakis, new Vector3(f.x, 0f, f.z)) * 0.03f;
            if (u > s.uzaklik || p >= en || (s.uygun != null && !s.uygun())) continue;
            en = p; su = s;
        }
        if (su != null && string.IsNullOrEmpty(MasaustuTestKontrol.Ipucu)) MasaustuTestKontrol.Ipucu = "[F] Seslen: “" + su.soz + "”";
        VrGoster(o);

        bool x = false;
        InputDevices.GetDeviceAtXRNode(XRNode.LeftHand).TryGetFeatureValue(UnityEngine.XR.CommonUsages.primaryButton, out x);
        bool bas = (Keyboard.current != null && Keyboard.current.fKey.wasPressedThisFrame) || (x && !basiliydi);
        basiliydi = x;
        if (!bas || su == null || bekle > 0f) return;
        bekle = 0.6f;
        oyun.Uyar("Sen: “" + su.soz + "”");
        Istek k = su;
        k.yap();
    }

    void VrGoster(OyuncuDurumu o)
    {
        MasaustuTestKontrol m = o != null && o.govde != null ? o.govde.GetComponent<MasaustuTestKontrol>() : null;
        bool goster = su != null && m == null && o != null && o.kafa != null;
        if (!goster) { if (vrYazi != null) vrYazi.gameObject.SetActive(false); return; }
        if (vrYazi == null)
        {
            GameObject g = new GameObject("VrSeslenme");
            g.transform.SetParent(transform, false);
            vrYazi = g.AddComponent<TMPro.TextMeshPro>();
            if (HudGosterge.Yazi != null) vrYazi.font = HudGosterge.Yazi;
            vrYazi.alignment = TMPro.TextAlignmentOptions.Center;
            vrYazi.fontSize = 0.55f;
            vrYazi.rectTransform.sizeDelta = new Vector2(1.2f, 0.3f);
        }
        vrYazi.gameObject.SetActive(true);
        vrYazi.text = "<color=#FFB238>X</color>  “" + su.soz + "”";
        vrYazi.transform.position = o.kafa.position + o.YatayBakis * 1.1f + Vector3.down * 0.42f;
        vrYazi.transform.rotation = Quaternion.LookRotation(vrYazi.transform.position - o.kafa.position);
    }
}
