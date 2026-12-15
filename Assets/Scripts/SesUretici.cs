using UnityEngine;

/// <summary>
/// Oyundaki sesleri kodla üretir (ses dosyası gerekmez).
/// Her ses ilk istendiğinde bir kez oluşturulur ve saklanır.
/// </summary>
public static class SesUretici
{
    const int Ornekleme = 22050;

    static AudioClip gurleme, ates, duduk, vurma, basari, hata, dogru, matkap, siren, bildirim, oksuruk, cam, telefonTus, telefonCalma;

    /// Derin deprem gürlemesi (döngü için)
    public static AudioClip Gurleme { get { return gurleme != null ? gurleme : (gurleme = GurlemeOlustur()); } }
    /// Çıtırdayan ateş (döngü için)
    public static AudioClip Ates { get { return ates != null ? ates : (ates = AtesOlustur()); } }
    public static AudioClip Duduk { get { return duduk != null ? duduk : (duduk = DudukOlustur()); } }
    public static AudioClip Vurma { get { return vurma != null ? vurma : (vurma = VurmaOlustur()); } }
    public static AudioClip Basari { get { return basari != null ? basari : (basari = NotalarOlustur("basari", new float[] { 523f, 659f, 784f, 1047f }, 0.13f)); } }
    public static AudioClip Hata { get { return hata != null ? hata : (hata = NotalarOlustur("hata", new float[] { 220f, 175f }, 0.22f)); } }
    public static AudioClip Dogru { get { return dogru != null ? dogru : (dogru = NotalarOlustur("dogru", new float[] { 784f, 1047f }, 0.09f)); } }
    public static AudioClip Bildirim { get { return bildirim != null ? bildirim : (bildirim = NotalarOlustur("bildirim", new float[] { 659f }, 0.12f)); } }
    /// Kurtarma ekibinin matkap/kırıcı sesi (döngü için)
    public static AudioClip Matkap { get { return matkap != null ? matkap : (matkap = MatkapOlustur()); } }
    /// Uzaktan gelen siren (döngü için)
    public static AudioClip Siren { get { return siren != null ? siren : (siren = SirenOlustur()); } }

    public static AudioClip Oksuruk { get { return oksuruk != null ? oksuruk : (oksuruk = OksurukOlustur()); } }
    public static AudioClip Cam { get { return cam != null ? cam : (cam = CamOlustur()); } }
    public static AudioClip TelefonTus { get { return telefonTus != null ? telefonTus : (telefonTus = NotalarOlustur("tus", new float[] { 941f }, 0.08f)); } }
    public static AudioClip TelefonCalma { get { return telefonCalma != null ? telefonCalma : (telefonCalma = CalmaOlustur()); } }

    /// Kısa bir sesi verilen konumda çalar (ses kaynağı kendiliğinden yok olur).
    public static void Cal(AudioClip ses, Vector3 konum, float siddet = 0.8f)
    {
        if (ses != null) AudioSource.PlayClipAtPoint(ses, konum, siddet);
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
        return k;
    }

    // ---------------- üretim ----------------
    static AudioClip Olustur(string ad, float[] veri)
    {
        AudioClip c = AudioClip.Create(ad, veri.Length, 1, Ornekleme, false);
        c.SetData(veri, 0);
        return c;
    }

    static AudioClip GurlemeOlustur()
    {
        int n = Ornekleme * 3;
        float[] v = new float[n];
        System.Random r = new System.Random(7);
        float kahverengi = 0f, yavas = 0f;
        for (int i = 0; i < n; i++)
        {
            float beyaz = (float)(r.NextDouble() * 2.0 - 1.0);
            kahverengi = Mathf.Clamp(kahverengi + beyaz * 0.02f, -1f, 1f) * 0.998f;
            yavas += (kahverengi - yavas) * 0.02f;
            float t = (float)i / Ornekleme;
            float salinim = 0.65f + 0.35f * Mathf.Sin(t * 2.1f * Mathf.PI);
            v[i] = yavas * 3.2f * salinim;
        }
        Kenarlari(v, 0.15f);
        return Olustur("gurleme", v);
    }

    static AudioClip AtesOlustur()
    {
        int n = Ornekleme * 2;
        float[] v = new float[n];
        System.Random r = new System.Random(11);
        float dusuk = 0f;
        for (int i = 0; i < n; i++)
        {
            float beyaz = (float)(r.NextDouble() * 2.0 - 1.0);
            dusuk += (beyaz - dusuk) * 0.08f;
            float citirti = 0f;
            if (r.NextDouble() < 0.0015) citirti = (float)(r.NextDouble() * 0.9);
            v[i] = dusuk * 0.5f + citirti;
        }
        // çıtırtıların sönümü
        for (int i = 1; i < n; i++) if (Mathf.Abs(v[i]) < Mathf.Abs(v[i - 1]) * 0.93f && Mathf.Abs(v[i - 1]) > 0.3f) v[i] += v[i - 1] * 0.9f;
        Kenarlari(v, 0.05f);
        return Olustur("ates", v);
    }

    static AudioClip DudukOlustur()
    {
        int n = (int)(Ornekleme * 0.6f);
        float[] v = new float[n];
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / Ornekleme;
            float titresim = 1f + 0.03f * Mathf.Sin(t * 2f * Mathf.PI * 30f);
            v[i] = 0.5f * Mathf.Sin(2f * Mathf.PI * 2900f * t * titresim);
        }
        Kenarlari(v, 0.03f);
        return Olustur("duduk", v);
    }

    static AudioClip VurmaOlustur()
    {
        int n = (int)(Ornekleme * 0.45f);
        float[] v = new float[n];
        System.Random r = new System.Random(3);
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / Ornekleme;
            float sonum = Mathf.Exp(-t * 14f);
            float metal = Mathf.Sin(2f * Mathf.PI * 410f * t) + 0.6f * Mathf.Sin(2f * Mathf.PI * 1130f * t) + 0.3f * Mathf.Sin(2f * Mathf.PI * 2370f * t);
            float darbe = i < 300 ? (float)(r.NextDouble() * 2.0 - 1.0) : 0f;
            v[i] = (metal * 0.35f + darbe * 0.6f) * sonum;
        }
        return Olustur("vurma", v);
    }

    static AudioClip NotalarOlustur(string ad, float[] frekanslar, float notaSuresi)
    {
        int notaUzunlugu = (int)(Ornekleme * notaSuresi);
        float[] v = new float[notaUzunlugu * frekanslar.Length + Ornekleme / 5];
        for (int k = 0; k < frekanslar.Length; k++)
        {
            for (int i = 0; i < notaUzunlugu * 2 && k * notaUzunlugu + i < v.Length; i++)
            {
                float t = (float)i / Ornekleme;
                float zarf = Mathf.Exp(-t * 9f) * Mathf.Clamp01(i / 200f);
                v[k * notaUzunlugu + i] += 0.35f * zarf * Mathf.Sin(2f * Mathf.PI * frekanslar[k] * t);
            }
        }
        return Olustur(ad, v);
    }

    static AudioClip MatkapOlustur()
    {
        int n = Ornekleme * 2;
        float[] v = new float[n];
        System.Random r = new System.Random(5);
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / Ornekleme;
            float vurus = Mathf.Pow(Mathf.Abs(Mathf.Sin(t * Mathf.PI * 14f)), 6f);
            float beyaz = (float)(r.NextDouble() * 2.0 - 1.0);
            v[i] = (beyaz * 0.35f + Mathf.Sin(2f * Mathf.PI * 95f * t) * 0.3f) * (0.3f + 0.7f * vurus);
        }
        Kenarlari(v, 0.05f);
        return Olustur("matkap", v);
    }

    static AudioClip SirenOlustur()
    {
        int n = Ornekleme * 4;
        float[] v = new float[n];
        float faz = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / Ornekleme;
            float frekans = 700f + 350f * Mathf.Sin(t * Mathf.PI * 0.5f);
            faz += 2f * Mathf.PI * frekans / Ornekleme;
            v[i] = 0.18f * Mathf.Sin(faz);
        }
        return Olustur("siren", v);
    }

    static AudioClip OksurukOlustur()
    {
        int n = (int)(Ornekleme * 0.9f);
        float[] v = new float[n];
        System.Random r = new System.Random(21);
        float dusuk = 0f;
        float[] baslar = { 0f, 0.38f };
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / Ornekleme;
            float zarf = 0f;
            for (int k = 0; k < baslar.Length; k++)
            {
                float d = t - baslar[k];
                if (d >= 0f) zarf += Mathf.Exp(-d * 9f) * Mathf.Clamp01(d * 200f);
            }
            float beyaz = (float)(r.NextDouble() * 2.0 - 1.0);
            dusuk += (beyaz - dusuk) * 0.25f;
            v[i] = (dusuk * 0.8f + 0.25f * Mathf.Sin(2f * Mathf.PI * 160f * t)) * zarf * 0.7f;
        }
        return Olustur("oksuruk", v);
    }

    static AudioClip CamOlustur()
    {
        int n = (int)(Ornekleme * 0.35f);
        float[] v = new float[n];
        System.Random r = new System.Random(9);
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / Ornekleme;
            float citirti = r.NextDouble() < 0.02 ? (float)(r.NextDouble() * 2.0 - 1.0) : 0f;
            float cinlama = Mathf.Sin(2f * Mathf.PI * 3200f * t) * 0.15f + Mathf.Sin(2f * Mathf.PI * 4700f * t) * 0.1f;
            v[i] = (citirti * 0.9f + cinlama) * Mathf.Exp(-t * 12f);
        }
        return Olustur("cam", v);
    }

    static AudioClip CalmaOlustur()
    {
        int n = (int)(Ornekleme * 1.2f);
        float[] v = new float[n];
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / Ornekleme;
            float acik = t < 0.9f ? 1f : 0f;
            v[i] = acik * 0.2f * (Mathf.Sin(2f * Mathf.PI * 425f * t));
        }
        Kenarlari(v, 0.02f);
        return Olustur("calma", v);
    }

    /// Döngüde tıkırtı olmasın diye başı ve sonu yumuşatır.
    static void Kenarlari(float[] v, float saniye)
    {
        int k = Mathf.Min(v.Length / 2, (int)(Ornekleme * saniye));
        for (int i = 0; i < k; i++)
        {
            float o = (float)i / k;
            v[i] *= o;
            v[v.Length - 1 - i] *= o;
        }
    }
}
