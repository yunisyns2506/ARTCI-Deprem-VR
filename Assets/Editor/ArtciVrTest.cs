using System.Collections.Generic;
using System.Globalization;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Readers;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

/// <summary>
/// Geliştirme aracı: gözlük olmadan VR oyuncusunu dener. Kumandaları sahnede gezdirir, tutma ve tetik düğmelerine basar. Oyuna girmez.
/// Komutlar: kafa x y z bx by bz | el sol|sag x y z sure [bx by bz] | nesne sol|sag Ad sure | agiz sol|sag sure | tut sol|sag 0|1 | tetik sol|sag 0|1 | bekle s | cek ad | not etiket | dur
/// </summary>
public static class ArtciVrTest
{
    public static string gunluk = "";
    static Transform kafa;
    static readonly Transform[] el = new Transform[2];
    static readonly NearFarInteractor[] tutucu = new NearFarInteractor[2];

    static readonly string[] kapat = { "XRInputModalityManager", "GravityProvider", "TrackedPoseDriver", "VrGovdeTakip", "XRInteractionGroup" };

    public static void Kur()
    {
        OyuncuSecici sec = OyuncuSecici.Ornek;
        GameObject v = sec.vrOyuncusu;
        foreach (MonoBehaviour m in v.GetComponentsInChildren<MonoBehaviour>(true)) if (m != null && System.Array.IndexOf(kapat, m.GetType().Name) >= 0) m.enabled = false;
        sec.masaustuOyuncusu.SetActive(false);
        v.SetActive(true);
        sec.masaustuAcik = false;
        kafa = v.GetComponentInChildren<Camera>(true).transform;
        sec.oyuncuDurumu.govde = v.transform;
        sec.oyuncuDurumu.kafa = kafa;
        foreach (Transform t in v.GetComponentsInChildren<Transform>(true))
        {
            if (t.name == "Left Controller") el[0] = t;
            if (t.name == "Right Controller") el[1] = t;
        }
        for (int i = 0; i < 2; i++)
        {
            el[i].gameObject.SetActive(true);
            tutucu[i] = el[i].GetComponentInChildren<NearFarInteractor>(true);
            tutucu[i].selectInput.inputSourceMode = XRInputButtonReader.InputSourceMode.ManualValue;
            tutucu[i].activateInput.inputSourceMode = XRInputButtonReader.InputSourceMode.ManualValue;
        }
        gunluk = "";
    }

    static float S(string s) { return float.Parse(s, CultureInfo.InvariantCulture); }
    static int E(string s) { return s == "sol" ? 0 : 1; }
    static Vector3 V(string[] a, int i) { return new Vector3(S(a[i]), S(a[i + 1]), S(a[i + 2])); }

    static async Task Git(int i, Vector3 yer, Quaternion aci, float sure)
    {
        Vector3 p0 = el[i].position;
        Quaternion q0 = el[i].rotation;
        for (float t = 0f; t < 1f;)
        {
            t = Mathf.Min(1f, t + Time.deltaTime / Mathf.Max(0.01f, sure));
            float a = Mathf.SmoothStep(0f, 1f, t);
            el[i].SetPositionAndRotation(Vector3.Lerp(p0, yer, a), Quaternion.Slerp(q0, aci, a));
            await Awaitable.NextFrameAsync();
            if (!Application.isPlaying) return;
        }
    }

    public static async void Oyna(params string[] komutlar)
    {
        Time.timeScale = 1f;
        foreach (string k in komutlar)
        {
            if (!Application.isPlaying) return;
            string[] a = k.Split(' ');
            int i = a.Length > 1 ? E(a[1]) : 0;
            if (a[0] == "kafa") kafa.SetPositionAndRotation(V(a, 1), Quaternion.LookRotation(V(a, 4) - V(a, 1)));
            else if (a[0] == "el") await Git(i, V(a, 2), a.Length > 6 ? Quaternion.LookRotation(V(a, 6) - V(a, 2)) : el[i].rotation, S(a[5]));
            else if (a[0] == "nesne")
            {
                GameObject g = GameObject.Find(a[2]);
                if (g == null) { gunluk += "\nYOK " + a[2]; continue; }
                Transform tn = g.transform.Find("TutmaNoktasi");
                Collider c = g.GetComponentInChildren<Collider>();
                Vector3 h = tn != null ? tn.position : c != null ? c.bounds.center : g.transform.position;
                await Git(i, h + (kafa.position - h).normalized * 0.03f, Quaternion.LookRotation(h - kafa.position), S(a[3]));
            }
            else if (a[0] == "agiz") await Git(i, kafa.position + kafa.forward * 0.11f - kafa.up * 0.10f, kafa.rotation * Quaternion.Euler(-20f, 0f, 0f), S(a[2]));
            else if (a[0] == "tut")
            {
                bool bas = a[2] == "1";
                if (bas && tutucu[i].selectInput.ReadIsPerformed())
                {
                    tutucu[i].selectInput.QueueManualState(false, 0f);
                    await Awaitable.NextFrameAsync();
                }
                tutucu[i].selectInput.QueueManualState(bas, S(a[2]));
            }
            else if (a[0] == "tetik") tutucu[i].activateInput.QueueManualState(a[2] == "1", S(a[2]));
            else if (a[0] == "bekle") await Awaitable.WaitForSecondsAsync(S(a[1]));
            else if (a[0] == "cek")
            {
                System.IO.Directory.CreateDirectory("Logs/Cekim");
                ScreenCapture.CaptureScreenshot("Logs/Cekim/" + a[1] + ".png");
                await Awaitable.NextFrameAsync();
                await Awaitable.NextFrameAsync();
            }
            else if (a[0] == "not")
            {
                string t = "";
                for (int j = 0; j < 2; j++)
                {
                    ElAleti al = ElAleti.VrTutulan(el[j]);
                    ElNesnesi ne = ElNesnesi.VrTutulan(el[j]);
                    t += (j == 0 ? " sol=" : " sag=") + (al != null ? al.ad : ne != null ? ne.ad : "-");
                }
                string g = "";
                foreach (Gorev x in Object.FindObjectsByType<Gorev>(FindObjectsInactive.Include)) if (x.tamamlandi) g += x.baslik + "; ";
                gunluk += "\n" + a[1] + t + " uyari='" + OyunYoneticisi.Ornek.uyari + "' biten=" + g;
            }
        }
        Time.timeScale = 0f;
    }
}
