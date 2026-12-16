using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Toplanma alanında sorulan çoktan seçmeli sorular (hasar tespiti, 112, geri dönmeme vb.).
/// Her sorunun 3 seçeneği vardır. Butonlar Cevapla(0/1/2) çağırır (sahne kurucu bağlar).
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
    public int dogruPuan = 100;

    [Header("Panel parçaları")]
    public GameObject icerik;
    public TMPro.TextMeshPro soruYazisi;
    public TMPro.TextMeshPro geriBildirim;
    public EtkilesimNesnesi[] butonlar = new EtkilesimNesnesi[3];
    public float uzaklik = 1.35f;

    [Header("Durum (otomatik)")]
    public int siradaki;
    public int dogruSayisi;

    float bekleme;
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
        dogruSayisi = 0;
        PanelYerlesimi.OnuneGetir(transform, uzaklik, -0.05f);
        if (icerik != null) icerik.SetActive(true);
        Goster();
    }

    void Goster()
    {
        cevaplandi = false;
        Soru s = sorular[siradaki];
        if (soruYazisi != null)
            soruYazisi.text = "<size=68%><color=#FFB238>SORU " + (siradaki + 1) + " / " + sorular.Count + "</color></size>\n" + Karne.SatirlaraBol(s.metin, 40);
        if (geriBildirim != null) geriBildirim.text = "";
        for (int i = 0; i < butonlar.Length; i++)
        {
            if (butonlar[i] == null) continue;
            bool var = s.secenekler != null && i < s.secenekler.Length && !string.IsNullOrEmpty(s.secenekler[i]);
            butonlar[i].gameObject.SetActive(var);
            if (var)
            {
                TMPro.TextMeshPro tm = butonlar[i].GetComponentInChildren<TMPro.TextMeshPro>(true);
                if (tm != null) tm.text = Karne.SatirlaraBol(s.secenekler[i], 46);
                Renderer r = butonlar[i].GetComponent<Renderer>();
                if (r != null) r.material.color = butonlar[i].butonRengi;
            }
        }
    }

    public void Cevapla(int secim)
    {
        if (cevaplandi || siradaki >= sorular.Count) return;
        cevaplandi = true;
        Soru s = sorular[siradaki];
        bool dogru = secim == s.dogruCevap;

        OyunYoneticisi oyun = OyunYoneticisi.Ornek;
        OyuncuDurumu oyuncu = OyuncuDurumu.Ornek;
        if (dogru)
        {
            dogruSayisi++;
            if (oyuncu != null) oyuncu.PuanEkle(dogruPuan);
            if (oyun != null) oyun.DogruYap("Soru: " + s.metin);
            SesUretici.Cal(SesUretici.Dogru, transform.position, 0.6f);
        }
        else
        {
            if (oyun != null) oyun.HataYap("Soruyu yanlış cevapladın: " + s.metin, s.aciklama);
            SesUretici.Cal(SesUretici.Hata, transform.position, 0.6f);
        }

        for (int i = 0; i < butonlar.Length; i++)
        {
            if (butonlar[i] == null) continue;
            Renderer r = butonlar[i].GetComponent<Renderer>();
            if (r == null) continue;
            if (i == s.dogruCevap) r.material.color = new Color(0.17f, 0.50f, 0.28f);
            else if (i == secim) r.material.color = new Color(0.66f, 0.20f, 0.17f);
        }
        if (geriBildirim != null)
            geriBildirim.text = (dogru ? "<color=#66D984>Doğru.</color>\n" : "<color=#FF7A66>Yanlış.</color>\n") + Karne.SatirlaraBol(s.aciklama, 56);
        bekleme = Mathf.Clamp(2.5f + s.aciklama.Length * 0.045f, 4f, 9f);
    }

    void Update()
    {
        if (!cevaplandi || bekleme <= 0f) return;
        bekleme -= Time.deltaTime;
        if (bekleme > 0f) return;

        siradaki++;
        if (siradaki < sorular.Count)
        {
            Goster();
        }
        else
        {
            if (icerik != null) icerik.SetActive(false);
            if (OyunYoneticisi.Ornek != null) OyunYoneticisi.Ornek.SorularBitti(dogruSayisi, sorular.Count);
        }
    }
}
