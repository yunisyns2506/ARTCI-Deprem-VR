using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Odanın tavanında biriken duman. Yangın sürdükçe kalınlaşıp aşağı iner; kafası dumanın içinde
/// kalan oyuncu zehirlenir, eğilince temiz havaya çıkar. Pencere açılırsa boşalır.
/// Kutunun boyutu odanın içidir.
/// </summary>
[RequireComponent(typeof(BoxCollider))]
public class DumanKatmani : MonoBehaviour
{
    static readonly List<DumanKatmani> Hepsi = new List<DumanKatmani>();

    public ParticleSystem gorsel;
    public float enKalin = 1.45f;
    public float dolmaHizi = 0.010f;
    public float bosalmaHizi = 0.010f;
    public float saniyedeHasar = 7f;
    public bool havalandiriliyor;

    [Header("Durum (otomatik)")]
    public float kaynakGucu;
    public float kalinlik;

    BoxCollider kutu;
    float oran;
    bool uyarildi;

    /// Oyuncunun kafası şu an dumanın içinde mi?
    public static bool OyuncuDumanda { get; private set; }

    void OnEnable() { Hepsi.Add(this); }
    void OnDisable() { Hepsi.Remove(this); if (Hepsi.Count == 0) OyuncuDumanda = false; }

    void Awake()
    {
        kutu = GetComponent<BoxCollider>();
        kutu.isTrigger = true;
        if (gorsel != null)
        {
            oran = gorsel.emission.rateOverTimeMultiplier;
            gorsel.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
    }

    public void Havalandir() { havalandiriliyor = true; }

    void Update()
    {
        kalinlik += kaynakGucu * dolmaHizi * Time.deltaTime;
        kalinlik -= bosalmaHizi * (havalandiriliyor ? 6f : 1f) * Time.deltaTime;
        kalinlik = Mathf.Clamp(kalinlik, 0f, enKalin);

        Bounds b = kutu.bounds;
        if (gorsel != null)
        {
            bool var = kalinlik > 0.06f;
            if (var && !gorsel.isEmitting) gorsel.Play();
            else if (!var && gorsel.isEmitting) gorsel.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            if (var)
            {
                var s = gorsel.shape;
                s.scale = new Vector3(b.size.x * 0.9f, Mathf.Max(0.05f, kalinlik * 0.8f), b.size.z * 0.9f);
                gorsel.transform.position = new Vector3(b.center.x, b.max.y - kalinlik * 0.5f, b.center.z);
                var y = gorsel.emission;
                y.rateOverTimeMultiplier = oran * Mathf.Clamp(kalinlik / 0.6f, 0.2f, 1f);
            }
        }

        bool dumanda = false;
        for (int i = 0; i < Hepsi.Count; i++) if (Hepsi[i].KafaIcinde()) dumanda = true;
        OyuncuDumanda = dumanda;

        OyunYoneticisi oyun = OyunYoneticisi.Ornek;
        if (!KafaIcinde() || (oyun != null && !oyun.OyunSuruyor)) return;
        OyuncuDurumu.Ornek.HasarAl(saniyedeHasar * Time.deltaTime);
        if (uyarildi || oyun == null) return;
        uyarildi = true;
        oyun.Uyar("Duman tavanda birikiyor. Eğil, temiz hava yere yakın!");
    }

    bool KafaIcinde()
    {
        OyuncuDurumu o = OyuncuDurumu.Ornek;
        if (o == null || kutu == null || kalinlik < 0.25f) return false;
        Bounds b = kutu.bounds;
        Vector3 k = o.KafaKonumu;
        return b.Contains(k) && k.y > b.max.y - kalinlik;
    }
}
