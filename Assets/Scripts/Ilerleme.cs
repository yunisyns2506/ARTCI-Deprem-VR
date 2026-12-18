using UnityEngine;

/// <summary>
/// Oyuncunun ilerlemesini ve ayarlarını cihazda saklar (PlayerPrefs).
/// Açılan bölümler ve kullanım modu (VR / masaüstü).
/// </summary>
public static class Ilerleme
{
    public const int LevelSayisi = 4;

    public static readonly string[] SahneAdlari =
        { "AnaMenu", "Level1_Okul", "Level2_Ev", "Level3_Market", "Level4_Enkaz" };

    public static readonly string[] LevelBasliklari =
        { "Ana Menü", "Bölüm 1 – Okul", "Bölüm 2 – Ev", "Bölüm 3 – Market", "Bölüm 4 – Enkaz Altı" };

    /// Menü açıldığında karne panelinin gösterilmesi istenirse true yapılır.
    public static bool MenudeKarneGoster;

    // ---------------- Level kilidi ----------------
    public static int AcikLevel
    {
        get { return Mathf.Clamp(PlayerPrefs.GetInt("artci_acik_level", 1), 1, LevelSayisi); }
    }

    public static bool LevelAcikMi(int level)
    {
        return level >= 1 && level <= LevelSayisi;      // kilit yok: her bölüm her zaman seçilebilir
    }

    public static void LevelAc(int level)
    {
        if (level > AcikLevel && level <= LevelSayisi)
        {
            PlayerPrefs.SetInt("artci_acik_level", level);
            PlayerPrefs.Save();
        }
    }

    // ---------------- Oyun modu ----------------
    /// true = klavye-fare ile masaüstü test modu, false = VR gözlük
    public static bool MasaustuModu
    {
        get { return PlayerPrefs.GetInt("artci_masaustu", 0) == 1; }
        set { PlayerPrefs.SetInt("artci_masaustu", value ? 1 : 0); PlayerPrefs.Save(); }
    }

    /// Bütün ilerlemeyi siler (ayarlar korunur).
    public static void Sifirla()
    {
        PlayerPrefs.DeleteKey("artci_acik_level");
        for (int i = 1; i <= LevelSayisi; i++)
        {
            PlayerPrefs.DeleteKey("artci_yildiz_" + i);      // eski sürümden kalan kayıtlar
            PlayerPrefs.DeleteKey("artci_puan_" + i);
        }
        PlayerPrefs.Save();
        Karne.HepsiniSil();
    }
}
