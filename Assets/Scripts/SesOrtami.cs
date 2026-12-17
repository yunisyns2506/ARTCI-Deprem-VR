using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Oyuncunun bulunduğu yerin yankısı, uzaktaki şehir/siren sesi ve oyuncunun ayak sesleri.
/// Sahneye elle eklenmez; her sahne açılışında kendiliğinden kurulur.
/// </summary>
public class SesOrtami : MonoBehaviour
{
    AudioReverbZone bolge;
    AudioSource siren;
    Vector3 son;
    float yol, denetim;
    bool disarida, enkaz;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Basla()
    {
        SceneManager.sceneLoaded -= Kur;
        SceneManager.sceneLoaded += Kur;
        Kur(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }

    static void Kur(Scene s, LoadSceneMode m)
    {
        if (FindAnyObjectByType<OyunYoneticisi>() == null || FindAnyObjectByType<SesOrtami>() != null) return;
        SesOrtami o = new GameObject("SesOrtami").AddComponent<SesOrtami>();
        o.enkaz = s.name.Contains("Enkaz");
        o.bolge = o.gameObject.AddComponent<AudioReverbZone>();
        o.bolge.minDistance = 60f;
        o.bolge.maxDistance = 61f;
        o.Yanki(s.name);
        if (!o.enkaz) o.siren = SesUretici.DonguKaynagi(o.gameObject, SesUretici.Siren, 0f, false);
    }

    AudioReverbPreset ic = AudioReverbPreset.Livingroom;
    void Yanki(string sahne)
    {
        if (sahne.Contains("Okul")) ic = AudioReverbPreset.Room;
        else if (sahne.Contains("Market")) ic = AudioReverbPreset.Stoneroom;
        else if (enkaz) ic = AudioReverbPreset.Bathroom;
        bolge.reverbPreset = ic;
    }

    void Update()
    {
        OyuncuDurumu o = OyuncuDurumu.Ornek;
        if (o == null || o.kafa == null || Time.deltaTime <= 0f) return;
        transform.position = o.KafaKonumu;
        denetim -= Time.deltaTime;
        if (denetim <= 0f)
        {
            denetim = 0.4f;
            bool d = !Physics.Raycast(o.KafaKonumu, Vector3.up, 12f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && (!enkaz || o.AyakKonumu.y > -0.2f);
            if (d != disarida) { disarida = d; bolge.reverbPreset = d ? AudioReverbPreset.Plain : ic; }
        }
        OyunYoneticisi oyun = OyunYoneticisi.Ornek;
        if (siren != null)
        {
            // Depremden sonra uzaktan siren duyulur; içeride duvarlar boğar.
            float h = oyun != null && oyun.asama == OyunAsamasi.Tahliye ? (disarida ? 0.16f : 0.045f) : 0f;
            siren.volume = Mathf.MoveTowards(siren.volume, h, Time.deltaTime * 0.03f);
            if (siren.volume > 0.001f && !siren.isPlaying) siren.Play();
        }
        // Ayak sesi: kafa değil, gövdenin yatay hareketi; ışınlanma sayılmaz.
        Vector3 a = o.AyakKonumu, f = a - son;
        son = a;
        f.y = 0f;
        float u = f.magnitude;
        if (enkaz || u > 0.5f || u / Time.deltaTime < 0.35f) return;
        yol += u;
        if (yol < 0.72f) return;
        yol = 0f;
        SesUretici.Cal(SesUretici.Adim(a), a, o.KafaYuksekligi < 1f ? 0.12f : 0.3f);
    }
}
