using UnityEngine;

/// <summary>
/// Oyuncunun ilerlemesini ve ayarlarını cihazda saklar (PlayerPrefs).
/// Açılan level'lar, her level'ın yıldızı ve puanı, zorluk seviyesi ve oyun modu (VR / masaüstü).
/// </summary>
public static class Ilerleme
{
    public const int LevelSayisi = 4;

    public static readonly string[] SahneAdlari =
        { "AnaMenu", "Level1_Okul", "Level2_Ev", "Level3_Apartman", "Level4_Enkaz" };

    public static readonly string[] LevelBasliklari =
        { "Ana Menü", "Level 1 – Okul", "Level 2 – Ev", "Level 3 – Apartman", "Final – Enkaz Altı" };

    /// Menü açıldığında karne panelinin gösterilmesi istenirse true yapılır.
    public static bool MenudeKarneGoster;

    // ---------------- Level kilidi ----------------
    public static int AcikLevel
    {
        get { return Mathf.Clamp(PlayerPrefs.GetInt("artci_acik_level", 1), 1, LevelSayisi); }
    }

    public static bool LevelAcikMi(int level)
    {
        return level >= 1 && level <= AcikLevel;
    }

    public static void LevelAc(int level)
    {
        if (level > AcikLevel && level <= LevelSayisi)
        {
            PlayerPrefs.SetInt("artci_acik_level", level);
            PlayerPrefs.Save();
        }
    }

    // ---------------- Yıldız ve puan ----------------
    public static int Yildiz(int level) { return PlayerPrefs.GetInt("artci_yildiz_" + level, 0); }
    public static int EnIyiPuan(int level) { return PlayerPrefs.GetInt("artci_puan_" + level, 0); }

    /// Level sonucunu kaydeder. Yeni rekor ise true döner.
    public static bool SonucKaydet(int level, int yildiz, int puan)
    {
        if (yildiz > Yildiz(level)) PlayerPrefs.SetInt("artci_yildiz_" + level, yildiz);
        bool rekor = puan > EnIyiPuan(level);
        if (rekor) PlayerPrefs.SetInt("artci_puan_" + level, puan);
        PlayerPrefs.Save();
        return rekor;
    }

    // ---------------- Zorluk ----------------
    // 0 = Kolay, 1 = Normal, 2 = Zor
    public static int Zorluk
    {
        get { return Mathf.Clamp(PlayerPrefs.GetInt("artci_zorluk", 1), 0, 2); }
        set { PlayerPrefs.SetInt("artci_zorluk", Mathf.Clamp(value, 0, 2)); PlayerPrefs.Save(); }
    }

    public static string ZorlukAdi
    {
        get { return Zorluk == 0 ? "Kolay" : (Zorluk == 2 ? "Zor" : "Normal"); }
    }

    /// Deprem şiddeti çarpanı
    public static float SiddetCarpani { get { return Zorluk == 0 ? 0.8f : (Zorluk == 2 ? 1.2f : 1f); } }
    /// Oyuncunun aldığı hasar çarpanı
    public static float HasarCarpani { get { return Zorluk == 0 ? 0.6f : (Zorluk == 2 ? 1.4f : 1f); } }
    /// Verilen sürelerin çarpanı (kolayda daha uzun süre)
    public static float SureCarpani { get { return Zorluk == 0 ? 1.3f : (Zorluk == 2 ? 0.75f : 1f); } }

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
            PlayerPrefs.DeleteKey("artci_yildiz_" + i);
            PlayerPrefs.DeleteKey("artci_puan_" + i);
        }
        PlayerPrefs.Save();
        Karne.HepsiniSil();
    }
}
