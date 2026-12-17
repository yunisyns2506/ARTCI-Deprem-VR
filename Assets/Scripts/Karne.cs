using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

/// <summary>
/// "Deprem Karnesi": oyuncunun her level'da verdiği doğru ve yanlış kararları,
/// tepki süresini ve AFAD'ın o durum için önerdiği doğru davranışı saklar.
/// Kayıtlar cihazda tutulur; bir level yeniden oynanınca o level'ın kayıtları yenilenir.
/// </summary>
public static class Karne
{
    [Serializable]
    public class Kayit
    {
        public int level;
        public bool dogru;
        public string olay;
        public string afadOnerisi;
    }

    [Serializable]
    class KayitListesi
    {
        public List<Kayit> kayitlar = new List<Kayit>();
        public List<float> tepkiSureleri = new List<float>();   // index = level, -1 = ölçülmedi
    }

    const string Anahtar = "artci_karne";
    static KayitListesi veri;

    static KayitListesi Veri
    {
        get
        {
            if (veri != null) return veri;
            string json = PlayerPrefs.GetString(Anahtar, "");
            if (!string.IsNullOrEmpty(json))
            {
                try { veri = JsonUtility.FromJson<KayitListesi>(json); }
                catch (Exception) { veri = null; }
            }
            if (veri == null) veri = new KayitListesi();
            while (veri.tepkiSureleri.Count <= Ilerleme.LevelSayisi) veri.tepkiSureleri.Add(-1f);
            return veri;
        }
    }

    static void Kaydet()
    {
        PlayerPrefs.SetString(Anahtar, JsonUtility.ToJson(Veri));
        PlayerPrefs.Save();
    }

    /// Level başlarken çağrılır: o level'ın eski kayıtları silinir.
    public static void LevelBasla(int level)
    {
        Veri.kayitlar.RemoveAll(k => k.level == level);
        Veri.tepkiSureleri[level] = -1f;
        Kaydet();
    }

    /// Aynı olay aynı level'da yalnızca bir kez kaydedilir.
    public static void Ekle(int level, bool dogru, string olay, string afadOnerisi)
    {
        for (int i = 0; i < Veri.kayitlar.Count; i++)
        {
            Kayit k = Veri.kayitlar[i];
            if (k.level == level && k.olay == olay) return;
        }
        Veri.kayitlar.Add(new Kayit { level = level, dogru = dogru, olay = olay, afadOnerisi = afadOnerisi });
        Kaydet();
    }

    /// Sonuç panelindeki kısa özet: doğru yapılanlar ve geliştirilmesi gereken konular.
    public static string SonucOzeti(int level, int enFazlaDogru, int enFazlaEksik)
    {
        StringBuilder d = new StringBuilder(), y = new StringBuilder();
        int dogru = 0, yanlis = 0;
        for (int i = Veri.kayitlar.Count - 1; i >= 0; i--)      // en son kararlar önce
        {
            Kayit k = Veri.kayitlar[i];
            if (k.level != level || k.dogru && k.olay.StartsWith("Soru: ")) continue;
            if (k.dogru ? ++dogru > enFazlaDogru : ++yanlis > enFazlaEksik) continue;
            string m = k.olay.StartsWith("Yapılmadı: ") ? k.olay.Substring(11) : k.olay;
            m = m.Replace("Soruyu yanlış cevapladın: ", "Yanlış yanıt: ");
            if (m.Length > 58) m = m.Substring(0, m.LastIndexOf(' ', 56)) + "…";     // sözcük ortasından kesme
            (k.dogru ? d : y).Append("\n").Append(m);
        }
        string s = "\n<size=88%>";
        if (dogru > 0) s += "\n<color=#66D984>Doğru yaptıkların</color>" + d + "\n";
        if (yanlis > 0) s += "\n<color=#FFB238>Bir dahaki sefere dikkat et</color>" + y;
        return s + "</size>";
    }

    public static void TepkiSuresiKaydet(int level, float saniye)
    {
        Veri.tepkiSureleri[level] = saniye;
        Kaydet();
    }

    public static bool BosMu
    {
        get { return Veri.kayitlar.Count == 0; }
    }

    public static void HepsiniSil()
    {
        veri = new KayitListesi();
        while (veri.tepkiSureleri.Count <= Ilerleme.LevelSayisi) veri.tepkiSureleri.Add(-1f);
        Kaydet();
    }

    /// Karneyi okunabilir bir metne çevirir (3B panelde gösterilir).
    public static string MetinOlustur(int satirUzunlugu)
    {
        StringBuilder sb = new StringBuilder();
        for (int level = 1; level <= Ilerleme.LevelSayisi; level++)
        {
            bool baslikYazildi = false;
            float tepki = Veri.tepkiSureleri[level];
            for (int i = 0; i < Veri.kayitlar.Count; i++)
            {
                Kayit k = Veri.kayitlar[i];
                if (k.level != level) continue;
                if (!baslikYazildi)
                {
                    sb.Append('\n').Append(Ilerleme.LevelBasliklari[level].ToUpper());
                    if (tepki >= 0f) sb.Append("   (tepki süresi: ").Append(tepki.ToString("0.0")).Append(" sn)");
                    sb.Append('\n');
                    baslikYazildi = true;
                }
                sb.Append(k.dogru ? "+ " : "- ").Append(SatirlaraBol(k.olay, satirUzunlugu, "  ")).Append('\n');
                if (!k.dogru && !string.IsNullOrEmpty(k.afadOnerisi))
                    sb.Append("  AFAD: ").Append(SatirlaraBol(k.afadOnerisi, satirUzunlugu - 8, "        ")).Append('\n');
            }
        }
        if (Veri.kayitlar.Count == 0) sb.Append("\nHenüz kayıt yok. Bir bölümü tamamlayınca kararların burada görünür.");
        return sb.ToString();
    }

    /// Uzun bir cümleyi kelime kelime alt satırlara böler.
    public static string SatirlaraBol(string metin, int enFazla, string girinti = "")
    {
        if (string.IsNullOrEmpty(metin)) return "";
        string[] kelimeler = metin.Split(' ');
        StringBuilder sonuc = new StringBuilder();
        int satir = 0;
        for (int i = 0; i < kelimeler.Length; i++)
        {
            string k = kelimeler[i];
            if (satir > 0 && satir + k.Length + 1 > enFazla)
            {
                sonuc.Append('\n').Append(girinti);
                satir = 0;
            }
            else if (satir > 0)
            {
                sonuc.Append(' ');
                satir++;
            }
            sonuc.Append(k);
            satir += k.Length;
        }
        return sonuc.ToString();
    }
}
