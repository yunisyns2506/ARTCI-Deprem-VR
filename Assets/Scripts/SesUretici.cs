using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Oyundaki bütün sesler. Kayıtlar Resources/Sesler klasöründedir (kaynakları: KAYNAKLAR.txt).
/// Aynı olayın birkaç kaydı vardır; özellikler her istendiğinde bir öncekinden farklı bir kayıt verir.
/// </summary>
public static class SesUretici
{
    class Takim { public AudioClip[] klipler; public int son = -1; }
    static readonly Dictionary<string, Takim> takimlar = new Dictionary<string, Takim>();

    /// Adı verilen takımdan (ör. "tok": tok_1, tok_2...) rastgele bir kayıt.
    public static AudioClip Sec(string ad)
    {
        Takim t;
        if (!takimlar.TryGetValue(ad, out t) || t.klipler.Length == 0 || t.klipler[0] == null)
        {
            t = new Takim();
            List<AudioClip> l = new List<AudioClip>();
            AudioClip c = Resources.Load<AudioClip>("Sesler/" + ad);
            if (c != null) l.Add(c);
            for (int i = 1; (c = Resources.Load<AudioClip>("Sesler/" + ad + "_" + i)) != null; i++) l.Add(c);
            if (l.Count == 0) { Debug.LogWarning("Ses bulunamadı: " + ad); l.Add(null); }
            t.klipler = l.ToArray();
            takimlar[ad] = t;
        }
        int n = t.klipler.Length, s = n < 2 ? 0 : Random.Range(0, n - 1);
        if (n > 1 && s >= t.son && t.son >= 0) s++;
        t.son = s;
        return t.klipler[s];
    }

    // ---------------- döngüler ----------------
    /// Deprem: yer gürlemesi, eşya takırtısı
    public static AudioClip Gurleme { get { return Sec("gurleme"); } }
    public static AudioClip Ates { get { return Sec("ates"); } }
    /// Kurtarma ekibinin kırıcısı
    public static AudioClip Matkap { get { return Sec("kirici"); } }
    /// Uzaktan gelen siren ve yol uğultusu
    public static AudioClip Siren { get { return Sec("siren"); } }
    /// Söndürücüden basınçla çıkan toz
    public static AudioClip Puskurme { get { return Sec("puskurme"); } }
    /// Kaçan gaz
    public static AudioClip Tislama { get { return Sec("tislama"); } }
    /// Akülü matkap
    public static AudioClip MatkapMotoru { get { return Sec("matkapmotoru"); } }
    public static AudioClip Kalabalik { get { return Sec("kalabalik"); } }

    // ---------------- tek sesler ----------------
    public static AudioClip Duduk { get { return Sec("duduk"); } }
    /// Boruya demirle vurma
    public static AudioClip Vurma { get { return Sec("boru"); } }
    /// Duvara yumrukla vurma
    public static AudioClip Duvar { get { return Sec("duvar"); } }
    /// Küçük metal parça: pim, vida
    public static AudioClip MetalKucuk { get { return Sec("metalkucuk"); } }
    /// Anahtar, mandal
    public static AudioClip Tik { get { return Sec("tik"); } }
    /// Tahta / plastik eşyanın düşmesi
    public static AudioClip Tok { get { return Sec("tok"); } }
    /// Ağır mobilyanın devrilmesi
    public static AudioClip Gumbur { get { return Sec("gumbur"); } }
    public static AudioClip Tas { get { return Sec("tas"); } }
    /// Çöken beton ve moloz
    public static AudioClip Gocuk { get { return Sec("gocuk"); } }
    /// Yük altındaki ahşap ve metalin gıcırtısı
    public static AudioClip Gicirti { get { return Sec("gicirti"); } }
    public static AudioClip Cam { get { return Sec("cam"); } }
    public static AudioClip CamPatlama { get { return Sec("campatlama"); } }
    public static AudioClip Tabak { get { return Sec("tabak"); } }
    public static AudioClip KapiAc { get { return Sec("kapiac"); } }
    public static AudioClip KapiKapat { get { return Sec("kapikapat"); } }
    public static AudioClip DolapAc { get { return Sec("dolapac"); } }
    public static AudioClip DolapKapat { get { return Sec("dolapkapat"); } }
    public static AudioClip Cekmece { get { return Sec("cekmece"); } }
    public static AudioClip Surtme { get { return Sec("surtme"); } }
    public static AudioClip Oksuruk { get { return Sec("oksuruk"); } }
    public static AudioClip Ciglik { get { return Sec("ciglik"); } }
    /// Basılan zemine göre ayak sesi: parke, sert zemin (fayans, mozaik, beton) ya da toprak/moloz.
    public static AudioClip Adim(Vector3 ayak)
    {
        RaycastHit c;
        if (Physics.Raycast(ayak + Vector3.up * 0.5f, Vector3.down, out c, 1.2f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            Renderer r = c.collider.GetComponentInParent<Renderer>();
            string m = r != null && r.sharedMaterial != null ? r.sharedMaterial.name : "";
            if (m.Contains("Laminat") || m.Contains("Parke")) return Sec("adimahsap");
            if (m.Contains("Cim") || m.Contains("Moloz") || m.Contains("Enkaz")) return Sec("adim");
        }
        return Sec("adimsert");
    }
    public static AudioClip Kumas { get { return Sec("kumas"); } }

    // ---------------- arayüz ----------------
    public static AudioClip Basari { get { return Sec("ui_basari"); } }
    public static AudioClip Hata { get { return Sec("ui_hata"); } }
    public static AudioClip Dogru { get { return Sec("ui_dogru"); } }
    public static AudioClip Bildirim { get { return Sec("ui_bildirim"); } }

    static AudioClip telefonTus, telefonCalma;
    /// Telefonun kendi tonları zaten yapaydır: tuş (çift ton) ve çevir sesi (450 Hz)
    public static AudioClip TelefonTus { get { return telefonTus != null ? telefonTus : (telefonTus = Ton("tus", 0.14f, 0.14f, 941f, 1336f)); } }
    public static AudioClip TelefonCalma { get { return telefonCalma != null ? telefonCalma : (telefonCalma = Ton("calma", 2.2f, 2f, 450f, 450f)); } }

    static AudioClip Ton(string ad, float sure, float acik, float f1, float f2)
    {
        const int R = 22050;
        float[] v = new float[(int)(R * sure)];
        for (int i = 0; i < v.Length; i++)
        {
            float t = (float)i / R, z = Mathf.Clamp01(t / 0.004f) * Mathf.Clamp01((acik - t) / 0.006f);
            v[i] = 0.14f * z * (Mathf.Sin(2f * Mathf.PI * f1 * t) + Mathf.Sin(2f * Mathf.PI * f2 * t));
        }
        AudioClip c = AudioClip.Create(ad, v.Length, 1, R, false);
        c.SetData(v, 0);
        return c;
    }

    // ---------------- çalma ----------------
    static readonly List<AudioSource> havuz = new List<AudioSource>();
    static Transform kok;

    /// Kısa bir sesi verilen yerde çalar. Her çalışta tonu biraz değişir; arayüz sesleri ortamdan bağımsızdır.
    public static AudioSource Cal(AudioClip ses, Vector3 konum, float siddet = 0.8f, float ton = 1f)
    {
        if (ses == null || !Application.isPlaying) return null;
        AudioSource k = null;
        for (int i = havuz.Count - 1; i >= 0; i--)
        {
            if (havuz[i] == null) { havuz.RemoveAt(i); continue; }
            if (!havuz[i].isPlaying && k == null) k = havuz[i];
        }
        if (k == null)
        {
            if (havuz.Count >= 28) return null;       // aynı anda yüzlerce çarpma VR'ı yormasın
            if (kok == null) kok = new GameObject("Sesler").transform;
            GameObject g = new GameObject("Ses");
            g.transform.SetParent(kok, false);
            k = g.AddComponent<AudioSource>();
            k.playOnAwake = false;
            k.dopplerLevel = 0f;
            havuz.Add(k);
        }
        bool arayuz = ses.name.StartsWith("ui_");
        k.transform.position = konum;
        k.clip = ses;
        k.volume = Mathf.Clamp01(siddet) * (arayuz ? 0.55f : 1f);
        k.pitch = arayuz ? 1f : ton * Random.Range(0.94f, 1.06f);
        k.spatialBlend = arayuz ? 0f : 1f;
        k.bypassReverbZones = arayuz;
        k.minDistance = 1.2f;
        k.maxDistance = 45f;
        k.rolloffMode = AudioRolloffMode.Logarithmic;
        k.Play();
        return k;
    }

    /// Bir nesneye döngüde çalan ses kaynağı ekler.
    public static AudioSource DonguKaynagi(GameObject nesne, AudioClip ses, float siddet, bool uzamsal)
    {
        AudioSource k = nesne.AddComponent<AudioSource>();
        k.clip = ses;
        k.loop = true;
        k.volume = siddet;
        k.playOnAwake = false;
        k.spatialBlend = uzamsal ? 1f : 0f;
        k.minDistance = 1.5f;
        k.maxDistance = 25f;
        k.dopplerLevel = 0f;
        if (ses != null) k.timeSamples = Random.Range(0, ses.samples);
        return k;
    }

    /// Duvarın, molozun arkasından geliyormuş gibi boğuklaştırır (kesim: Hz).
    public static AudioLowPassFilter Bogukla(AudioSource k, float kesim)
    {
        AudioLowPassFilter f = k.GetComponent<AudioLowPassFilter>();
        if (f == null) f = k.gameObject.AddComponent<AudioLowPassFilter>();
        f.cutoffFrequency = kesim;
        return f;
    }
}
