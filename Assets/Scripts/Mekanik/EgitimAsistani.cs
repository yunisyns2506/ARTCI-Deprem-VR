using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Türkçe konuşan eğitim asistanı. Replikler sıraya girer; acil olan konuşmayı keser.
/// Ses kaydı ile alt yazı birlikte yürür: uzun replik cümle cümle gösterilir.
/// </summary>
public class EgitimAsistani : MonoBehaviour
{
    public static EgitimAsistani Ornek;

    [Serializable]
    public class Replik
    {
        public string ad;
        public AudioClip ses;
        [TextArea] public string metin;
    }

    public Replik[] replikler = new Replik[0];
    [Range(0f, 1f)] public float sesDuzeyi = 1f;
    [Tooltip("İki replik arasındaki boşluk (saniye).")]
    public float ara = 0.5f;

    readonly Queue<Replik> sira = new Queue<Replik>();
    readonly List<string> cumleler = new List<string>();
    AudioSource kaynak;
    Replik simdiki;
    float gecen, sure, bosluk, kapanis = -1f;

    /// O an ekranda durması gereken cümle (susuyorsa boş).
    public string AltYazi { get; private set; }
    public bool Konusuyor { get { return simdiki != null; } }
    /// Söylenen son repliğin adı (denetim için).
    public string Son { get; private set; }

    void Awake()
    {
        Ornek = this;
        AltYazi = "";
        kaynak = gameObject.AddComponent<AudioSource>();
        kaynak.playOnAwake = false;
        kaynak.spatialBlend = 0f;
        kaynak.bypassReverbZones = true;
        kaynak.priority = 0;
    }

    void OnDestroy() { if (Ornek == this) Ornek = null; }

    /// acil: sıradakileri siler, konuşmayı keser. Aynı replik sırada ya da söyleniyorsa yinelenmez.
    public static void De(string ad, bool acil = false) { if (Ornek != null) Ornek.Soyle(ad, acil); }

    public void Soyle(string ad, bool acil = false)
    {
        Replik r = Array.Find(replikler, q => q.ad == ad);
        if (r == null) { Debug.LogWarning("Replik yok: " + ad); return; }
        if (r == simdiki || sira.Contains(r)) return;
        if (acil)
        {
            sira.Clear();
            if (simdiki != null && kapanis < 0f) kapanis = 0.12f;
            bosluk = 0f;
        }
        sira.Enqueue(r);
    }

    public void Sus()
    {
        sira.Clear();
        if (simdiki != null) kapanis = 0.12f;
    }

    void Basla(Replik r)
    {
        simdiki = r;
        Son = r.ad;
        gecen = 0f;
        kapanis = -1f;
        sure = r.ses != null ? r.ses.length : 1.2f + r.metin.Length * 0.065f;
        kaynak.clip = r.ses;
        kaynak.volume = sesDuzeyi;
        if (r.ses != null) kaynak.Play();
        Bol(r.metin);
    }

    /// Alt yazıyı cümlelere böler; çok kısa cümleler bir sonrakiyle birleşir.
    void Bol(string m)
    {
        cumleler.Clear();
        int bas = 0;
        for (int i = 0; i < m.Length; i++)
        {
            bool son = i == m.Length - 1;
            bool nokta = (m[i] == '.' || m[i] == '!' || m[i] == ':' || m[i] == ';' || m[i] == '?') && (son || m[i + 1] == ' ');
            if (!son && !nokta) continue;
            if (!son && i - bas < 18) continue;
            cumleler.Add(m.Substring(bas, i - bas + 1).Trim());
            bas = i + 1;
        }
    }

    void Update()
    {
        if (simdiki == null)
        {
            bosluk -= Time.deltaTime;
            if (bosluk <= 0f && sira.Count > 0) Basla(sira.Dequeue());
            return;
        }
        if (kapanis >= 0f)
        {
            kapanis -= Time.deltaTime;
            kaynak.volume = sesDuzeyi * Mathf.Clamp01(kapanis / 0.12f);
            if (kapanis <= 0f) { kaynak.Stop(); Bitti(0f); }
            return;
        }
        gecen += Time.deltaTime;
        if (gecen >= sure) { Bitti(ara); return; }

        int toplam = 0;
        for (int i = 0; i < cumleler.Count; i++) toplam += cumleler[i].Length;
        float yer = gecen / sure * toplam;
        for (int i = 0; i < cumleler.Count; i++)
        {
            yer -= cumleler[i].Length;
            if (yer <= 0f || i == cumleler.Count - 1) { AltYazi = cumleler[i]; break; }
        }
    }

    void Bitti(float sus)
    {
        simdiki = null;
        AltYazi = "";
        kapanis = -1f;
        bosluk = sus;
    }
}
