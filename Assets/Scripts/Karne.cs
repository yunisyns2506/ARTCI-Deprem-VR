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

    /// Sonuç panelindeki kısa özet: doğru/eksik sayısı ve geliştirilmesi gereken ilk birkaç konu.
    public static string SonucOzeti(int level, int enFazla)
    {
        int dogru = 0, yanlis = 0;
        StringBuilder s = new StringBuilder();
        for (int i = 0; i < Veri.kayitlar.Count; i++)
        {
            Kayit k = Veri.kayitlar[i];
            if (k.level != level) continue;
            if (k.dogru) { dogru++; continue; }
            if (++yanlis > enFazla) continue;
            string m = k.olay.StartsWith("Yapılmadı: ") ? k.olay.Substring(11) : k.olay;
            if (m.Length > 58) m = m.Substring(0, 57).TrimEnd() + "…";
            s.Append("\n").Append(m);
        }
        if (yanlis > enFazla) s.Append("\n<color=#9FB0C4>ve ").Append(yanlis - enFazla).Append(" konu daha</color>");
        string bas = "\n\n<color=#66D984>" + dogru + " doğru karar</color>     <color=#FF9A7A>" + yanlis + " eksik</color>";
        return yanlis == 0 ? bas : bas + "\n<size=88%><color=#FFB238>Bir dahaki sefere</color>" + s + "</size>";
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
        int dogru = 0, yanlis = 0;
        for (int i = 0; i < Veri.kayitlar.Count; i++)
        {
            if (Veri.kayitlar[i].dogru) dogru++; else yanlis++;
        }
        sb.Append("Doğru karar: ").Append(dogru).Append("    Hata: ").Append(yanlis).Append('\n');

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
        if (Veri.kayitlar.Count == 0) sb.Append("\nHenüz kayıt yok. Bir level oynayınca burada görünecek.");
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
