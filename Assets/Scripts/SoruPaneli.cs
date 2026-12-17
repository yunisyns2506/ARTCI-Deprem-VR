using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Toplanma alanında sorulan çoktan seçmeli sorular (hasar tespiti, 112, geri dönmeme vb.).
/// Her sorunun 3 seçeneği vardır. Butonlar Cevapla(0/1/2) çağırır (sahne kurucu bağlar).
/// Cevaptan sonra seçilen ve doğru cevap kalır, altında açıklama durur; DEVAM'a basılınca geçilir.
/// </summary>
public class SoruPaneli : MonoBehaviour
{
    [Serializable]
    public class Soru
    {
        [TextArea] public string metin;
        public string[] secenekler = new string[3];
        public int dogruCevap;
        [TextArea] public string aciklama;
    }

    public List<Soru> sorular = new List<Soru>();

    [Header("Panel parçaları")]
    public GameObject icerik;
    public TMPro.TextMeshPro soruYazisi;
    public TMPro.TextMeshPro geriBildirim;
    public EtkilesimNesnesi[] butonlar = new EtkilesimNesnesi[3];
    public float uzaklik = 1.35f;

    [Header("Durum (otomatik)")]
    public int siradaki;

    const float UstSatir = 0.09f, SatirAra = 0.17f, DevamYeri = -0.51f;
    static readonly Color DevamRengi = new Color(0.90f, 0.49f, 0.13f);

    int devam = -1;          // cevaptan sonra DEVAM olan buton
    float cevapAni;
    bool cevaplandi;

    public bool SoruVar
    {
        get { return sorular != null && sorular.Count > 0; }
    }

    void Awake()
    {
        if (icerik != null) icerik.SetActive(false);
    }

    public void Baslat()
    {
        siradaki = 0;
        PanelYerlesimi.OnuneGetir(transform, uzaklik, -0.05f);
        if (icerik != null) icerik.SetActive(true);
        Goster();
    }

    void Goster()
    {
        cevaplandi = false;
        devam = -1;
        Soru s = sorular[siradaki];
        if (soruYazisi != null)
            soruYazisi.text = "<size=68%><color=#FFB238>SORU " + (siradaki + 1) + " / " + sorular.Count + "</color></size>\n" + Karne.SatirlaraBol(s.metin, 40);
        if (geriBildirim != null) geriBildirim.text = "";
        for (int i = 0; i < butonlar.Length; i++)
        {
            if (butonlar[i] == null) continue;
            bool var = s.secenekler != null && i < s.secenekler.Length && !string.IsNullOrEmpty(s.secenekler[i]);
            butonlar[i].gameObject.SetActive(var);
            Yerlestir(butonlar[i], UstSatir - i * SatirAra);
            if (var)
            {
                TMPro.TextMeshPro tm = butonlar[i].GetComponentInChildren<TMPro.TextMeshPro>(true);
                if (tm != null) tm.text = Karne.SatirlaraBol(s.secenekler[i], 46);
                Renderer r = butonlar[i].GetComponent<Renderer>();
                if (r != null) r.material.color = butonlar[i].butonRengi;
            }
        }
    }

    static void Yerlestir(EtkilesimNesnesi b, float y)
    {
        Vector3 k = b.transform.localPosition;
        b.transform.localPosition = new Vector3(k.x, y, k.z);
    }

    static void Boya(EtkilesimNesnesi b, Color renk)
    {
        Renderer r = b.GetComponent<Renderer>();
        if (r != null) r.material.color = renk;
    }

    public void Cevapla(int secim)
    {
        if (siradaki >= sorular.Count) return;
        if (cevaplandi)
        {
            if (secim == devam && Time.time - cevapAni > 0.6f) Devam();
            return;
        }
        cevaplandi = true;
        cevapAni = Time.time;
        Soru s = sorular[siradaki];
        bool dogru = secim == s.dogruCevap;

        OyunYoneticisi oyun = OyunYoneticisi.Ornek;
        if (oyun != null)
        {
            if (dogru) oyun.DogruYap("Soru: " + s.metin);
            else oyun.HataYap("Soruyu yanlış cevapladın: " + s.metin, s.aciklama);
        }
        SesUretici.Cal(dogru ? SesUretici.Dogru : SesUretici.Hata, transform.position, 0.6f);

        // Önce seçilen (yanlışsa kırmızı), altında doğru cevap (yeşil); boşta kalan butonlardan biri DEVAM olur.
        float y = UstSatir;
        if (!dogru)
        {
            Yerlestir(butonlar[secim], y);
            Boya(butonlar[secim], new Color(0.66f, 0.20f, 0.17f));
            y -= SatirAra;
        }
        Yerlestir(butonlar[s.dogruCevap], y);
        Boya(butonlar[s.dogruCevap], new Color(0.17f, 0.50f, 0.28f));
        for (int i = 0; i < butonlar.Length; i++)
        {
            if (butonlar[i] == null || i == secim || i == s.dogruCevap) continue;
            butonlar[i].gameObject.SetActive(devam < 0);
            if (devam >= 0) continue;
            devam = i;
            Yerlestir(butonlar[i], DevamYeri);
            PanelYerlesimi.ButonAyarla(butonlar[i], siradaki + 1 < sorular.Count ? "DEVAM" : "BİTİR", true);
            Boya(butonlar[i], DevamRengi);
        }

        if (geriBildirim != null)
        {
            // Açıklama, son cevabın altı ile DEVAM arasındaki boşluğun ortasında durur.
            geriBildirim.transform.localPosition = new Vector3(0f, (y + DevamYeri) * 0.5f, 0f);
            geriBildirim.text = (dogru ? "<color=#66D984>Doğru.</color>\n" : "<color=#FF7A66>Yanlış.</color>  <color=#66D984>Doğru cevap yeşil.</color>\n")
                + Karne.SatirlaraBol(s.aciklama, dogru ? 44 : 50);
            geriBildirim.transform.localScale = Vector3.one * (dogru ? 1.2f : 1.08f);
        }
    }

    void Devam()
    {
        siradaki++;
        if (siradaki < sorular.Count) { Goster(); return; }
        if (icerik != null) icerik.SetActive(false);
        if (OyunYoneticisi.Ornek != null) OyunYoneticisi.Ornek.SorularBitti();
    }
}
