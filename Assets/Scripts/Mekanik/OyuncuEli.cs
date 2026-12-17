using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR;

/// <summary>
/// Oyuncunun ellerine ortak erişim. VR'da kumandalar, masaüstünde kameranın önünde duran sanal el.
/// </summary>
public static class OyuncuEli
{
    static Transform sanal, sol, sag;
    static Transform kafa;
    static Vector3 eskiSol, eskiSag;
    static float hizSol, hizSag;
    static int kare = -1;
    /// Masaüstünde el ne kadar ileri uzanmış (0-1).
    public static float uzanma;

    static bool Masaustu { get { return OyuncuSecici.Ornek == null || OyuncuSecici.Ornek.masaustuAcik; } }

    static void Guncelle()
    {
        OyuncuDurumu o = OyuncuDurumu.Ornek;
        if (o == null || o.kafa == null) return;
        if (kafa != o.kafa || (!Masaustu && sag == null))
        {
            kafa = o.kafa;
            sol = sag = null;
            if (!Masaustu && kafa.parent != null)
                foreach (Transform t in kafa.parent)
                {
                    if (t.name.Contains("Left") && sol == null) sol = t;
                    else if (t.name.Contains("Right") && sag == null) sag = t;
                }
        }
        if (Masaustu)
        {
            if (sanal == null) sanal = new GameObject("SanalEl").transform;
            Vector3 b = o.YatayBakis, yan = Vector3.Cross(Vector3.up, b);
            sanal.position = o.KafaKonumu + b * Mathf.Lerp(0.16f, 0.5f, uzanma) + yan * 0.24f + Vector3.down * Mathf.Lerp(0.72f, 0.42f, uzanma);
            sanal.rotation = Quaternion.LookRotation(b);
            return;
        }
        if (kare == Time.frameCount || Time.deltaTime <= 0f) return;
        kare = Time.frameCount;
        if (sol != null) { hizSol = Mathf.Lerp(hizSol, (sol.position - eskiSol).magnitude / Time.deltaTime, 0.6f); eskiSol = sol.position; }
        if (sag != null) { hizSag = Mathf.Lerp(hizSag, (sag.position - eskiSag).magnitude / Time.deltaTime, 0.6f); eskiSag = sag.position; }
    }

    /// Verilen yere en yakın el.
    public static Transform Yakin(Vector3 p)
    {
        Guncelle();
        if (Masaustu) return sanal;
        if (sol == null || sag == null) return sag != null ? sag : sol;
        return (sol.position - p).sqrMagnitude < (sag.position - p).sqrMagnitude ? sol : sag;
    }

    /// VR kumandaları (masaüstünde boş).
    public static Transform Sol { get { Guncelle(); return Masaustu ? null : sol; } }
    public static Transform Sag { get { Guncelle(); return Masaustu ? null : sag; } }

    public static float Hiz(Transform el) { Guncelle(); return el == null ? 0f : el == sol ? hizSol : el == sag ? hizSag : 0f; }

    public static void Titret(Transform el, float guc, float sure)
    {
        if (Masaustu || el == null) return;
        UnityEngine.XR.InputDevice d = InputDevices.GetDeviceAtXRNode(el == sol ? XRNode.LeftHand : XRNode.RightHand);
        if (d.isValid) d.SendHapticImpulse(0u, Mathf.Clamp01(guc), sure);
    }

    public static void IkisiniTitret(float guc, float sure) { Guncelle(); Titret(sol, guc, sure); Titret(sag, guc, sure); }

    /// VR: bir el ağzın yanına götürülmüş mü (seslenme hareketi)?
    public static bool AgizYaninda
    {
        get
        {
            Guncelle();
            OyuncuDurumu o = OyuncuDurumu.Ornek;
            if (Masaustu || o == null || o.kafa == null) return false;
            Vector3 agiz = o.kafa.position + o.kafa.forward * 0.11f - o.kafa.up * 0.09f;
            return (sol != null && (sol.position - agiz).sqrMagnitude < 0.0256f) || (sag != null && (sag.position - agiz).sqrMagnitude < 0.0256f);
        }
    }

    /// Elini başının üstüne kaldırmış mı? Masaüstünde E tuşu.
    public static bool Kalkik
    {
        get
        {
            Guncelle();
            OyuncuDurumu o = OyuncuDurumu.Ornek;
            if (o == null || o.kafa == null) return false;
            if (Masaustu) return Keyboard.current != null && Keyboard.current.eKey.isPressed;
            float y = o.KafaKonumu.y + 0.08f;
            return (sol != null && sol.position.y > y) || (sag != null && sag.position.y > y);
        }
    }
}
