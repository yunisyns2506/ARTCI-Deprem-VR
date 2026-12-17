using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR;

/// <summary>
/// Oyuncunun birine seslenmesi. Yalnızca sözün işe yaradığı birkaç anda çıkar ("Çök!", "Sırayla!").
/// Seslenince yakındakiler irkilip oyuncuya döner, kısa bir an sonra sözü dinler.
/// Masaüstünde F; VR'da elini ağzının yanına götür (ya da sol kumandanın X düğmesi).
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
        public bool elKaldir;          // sözle değil, el kaldırarak cevap verilir
    }

    readonly List<Istek> istekler = new List<Istek>();
    bool basiliydi, soyleniyor;
    float kalkik, agizda;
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
        OyunYoneticisi oyun = OyunYoneticisi.Ornek;
        OyuncuDurumu o = OyuncuDurumu.Ornek;
        su = null;
        if (oyun == null || o == null || !oyun.OyunSuruyor || soyleniyor) { VrGoster(o); return; }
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
        if (su != null && (string.IsNullOrEmpty(MasaustuTestKontrol.Ipucu) || (o.guvenliBolgede && !su.elKaldir)))
        {
            string s = su.elKaldir ? "[E] basılı tut: elini kaldır" : "[F] Seslen: “" + su.soz + "”";
            MasaustuTestKontrol.Ipucu = string.IsNullOrEmpty(MasaustuTestKontrol.Ipucu) ? s : MasaustuTestKontrol.Ipucu + "\n" + s;
        }
        VrGoster(o);

        kalkik = su != null && su.elKaldir && OyuncuEli.Kalkik ? kalkik + Time.deltaTime : 0f;
        if (su != null && su.elKaldir)
        {
            OyuncuEli.uzanma = Mathf.MoveTowards(OyuncuEli.uzanma, kalkik > 0f ? 1f : 0f, Time.deltaTime * 6f);
            MasaustuTestKontrol.IpucuOrani = Mathf.Clamp01(kalkik / 0.5f);
            if (kalkik > 0.5f) { kalkik = 0f; OyuncuEli.IkisiniTitret(0.4f, 0.1f); oyun.Uyar("Sen: “" + su.soz + "”"); su.yap(); }
            return;
        }

        bool x = false;
        InputDevices.GetDeviceAtXRNode(XRNode.LeftHand).TryGetFeatureValue(UnityEngine.XR.CommonUsages.primaryButton, out x);
        bool bas = (Keyboard.current != null && Keyboard.current.fKey.wasPressedThisFrame) || (x && !basiliydi);
        basiliydi = x;
        // VR: el ağzın yanında kısa bir an durunca seslenilir; yeniden seslenmek için el indirilir.
        agizda = !OyuncuEli.AgizYaninda ? 0f : agizda < 0f || su == null ? -1f : agizda + Time.deltaTime;
        if (agizda > 0.25f) { agizda = -1f; bas = true; }
        if (bas && su != null) StartCoroutine(Seslen(su, o, oyun));
    }

    IEnumerator Seslen(Istek k, OyuncuDurumu o, OyunYoneticisi oyun)
    {
        soyleniyor = true;
        oyun.Uyar("Sen: “" + k.soz + "”");
        OyuncuEli.IkisiniTitret(0.35f, 0.12f);
        // Ses dalga dalga yayılır: yakındaki önce, uzaktaki biraz sonra döner.
        List<Insan> duyan = new List<Insan>();
        foreach (Insan i in Insan.Hepsi)
        {
            Vector3 f = i.transform.position - k.hedef.position, g = i.transform.position - o.KafaKonumu;
            f.y = g.y = 0f;
            if (Mathf.Abs(i.transform.position.y - o.AyakKonumu.y) < 1.5f && (f.magnitude < 3f || g.magnitude < 4f)) duyan.Add(i);
        }
        duyan.Sort((a, b) => (a.transform.position - o.KafaKonumu).sqrMagnitude.CompareTo((b.transform.position - o.KafaKonumu).sqrMagnitude));
        float t = 0f;
        int n = 0;
        while (t < 0.55f)
        {
            t += Time.deltaTime;
            while (n < duyan.Count && t > 0.12f + n * 0.05f) duyan[n++].Duy(o.kafa);
            yield return null;
        }
        if (k.uygun == null || k.uygun()) k.yap();
        yield return new WaitForSeconds(0.6f);
        soyleniyor = false;
    }

    void VrGoster(OyuncuDurumu o)
    {
        bool goster = su != null && o != null && o.kafa != null && OyuncuSecici.Ornek != null && !OyuncuSecici.Ornek.masaustuAcik;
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
        vrYazi.text = su.elKaldir ? "Elini kaldır" : "<color=#FFB238>Elini ağzına götür</color>  “" + su.soz + "”";
        vrYazi.transform.position = o.kafa.position + o.YatayBakis * 1.1f + Vector3.down * 0.42f;
        vrYazi.transform.rotation = Quaternion.LookRotation(vrYazi.transform.position - o.kafa.position);
    }
}
