// =====================================================================
//  ARTÇI: Deprem ve Sonrası  —  Sahne kurucu (menüler)
// =====================================================================
//  Üst menü > ARTCI
//    1 - Tum Sahneleri Kur      : Ana Menü + 4 level'ı kurar, Build Settings'i ayarlar
//    Tek Sahne Kur > ...        : yalnızca seçilen sahneyi yeniden kurar
//    2 - Masaustu Test Modu     : VR gözlük <-> klavye-fare
//    3 - Tum Level'lari Ac      : test için bütün level kilitlerini açar
//    4 - Ilerlemeyi Sifirla     : yıldızları, puanları ve karneyi siler
//    5 - Scene Gorunumunu Ayarla: ekran görüntüsü için Scene panelini hazırlar
//
//  Bu dosyalar yalnızca Unity editöründe çalışır; oyunun içine girmez.
//  Kurulan sahnelerdeki her şey sonradan elle değiştirilebilir.
// =====================================================================

using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static partial class ArtciSahneKurucu
{
    static string SahneYolu(int index)
    {
        return "Assets/Scenes/" + Ilerleme.SahneAdlari[index] + ".unity";
    }

    // =================================================================
    //  MENÜ 1: Bütün sahneleri kur
    // =================================================================
    [MenuItem("ARTCI/1 - Tum Sahneleri Kur (Menu + 4 Level)", false, 1)]
    public static void HepsiniKur()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        List<string> rapor = new List<string>();
        try
        {
            for (int i = 0; i <= Ilerleme.LevelSayisi; i++)
            {
                EditorUtility.DisplayProgressBar("ARTÇI", Ilerleme.LevelBasliklari[i] + " kuruluyor...", (float)i / (Ilerleme.LevelSayisi + 1));
                rapor.Add(SahneKur(i));
            }
        }
        finally
        {
            EditorUtility.ClearProgressBar();
        }

        BuildAyarlariniYap();
        EditorSceneManager.OpenScene(SahneYolu(0), OpenSceneMode.Single);
        SahneGorunumunuAyarla();

        EditorUtility.DisplayDialog("ARTÇI", "Bütün sahneler kuruldu ve Build Settings ayarlandı.\n\n"
            + string.Join("\n", rapor.ToArray())
            + "\n\nAna Menü sahnesi açıldı. Play'e basıp deneyebilirsiniz.\n"
            + "Gözlük yoksa oyun kendiliğinden masaüstü moduna geçer.", "Tamam");
    }

    [MenuItem("ARTCI/Tek Sahne Kur/0 - Ana Menu", false, 20)]
    public static void KurMenu() { TekKur(0); }
    [MenuItem("ARTCI/Tek Sahne Kur/1 - Level 1 Okul", false, 21)]
    public static void KurOkul() { TekKur(1); }
    [MenuItem("ARTCI/Tek Sahne Kur/2 - Level 2 Ev", false, 22)]
    public static void KurEv() { TekKur(2); }
    [MenuItem("ARTCI/Tek Sahne Kur/3 - Level 3 Apartman", false, 23)]
    public static void KurApartman() { TekKur(3); }
    [MenuItem("ARTCI/Tek Sahne Kur/4 - Final Enkaz", false, 24)]
    public static void KurEnkaz() { TekKur(4); }

    static void TekKur(int index)
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        string sonuc = SahneKur(index);
        BuildAyarlariniYap();
        SahneGorunumunuAyarla();
        EditorUtility.DisplayDialog("ARTÇI", sonuc, "Tamam");
    }

    static string SahneKur(int index)
    {
        SahneBaslat();
        Scene sahne = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        switch (index)
        {
            case 0: MenuSahnesiniKur(); break;
            case 1: OkulSahnesiniKur(); break;
            case 2: EvSahnesiniKur(); break;
            case 3: ApartmanSahnesiniKur(); break;
            default: EnkazSahnesiniKur(); break;
        }

        int baglanan = VrBaglantilariniYap();
        EditorSceneManager.SaveScene(sahne, SahneYolu(index));
        AssetDatabase.SaveAssets();
        Selection.activeGameObject = null;

        string vr = vrVar ? "VR " + baglanan + "/" + vrBaglanacakSayisi : "VR paketi yok";
        return Ilerleme.LevelBasliklari[index] + ": kuruldu (" + vr + ", model " + kullanilanModelSayisi + ", dokulu yüzey " + dokuluYuzey + ")";
    }

    /// Build Settings: Ana Menü ilk sırada, ardından level'lar.
    static void BuildAyarlariniYap()
    {
        List<EditorBuildSettingsScene> liste = new List<EditorBuildSettingsScene>();
        for (int i = 0; i < Ilerleme.SahneAdlari.Length; i++)
        {
            string yol = SahneYolu(i);
            if (File.Exists(yol)) liste.Add(new EditorBuildSettingsScene(yol, true));
        }
        EditorBuildSettings.scenes = liste.ToArray();
    }

    // =================================================================
    //  MENÜ 2: VR oyuncusu <-> masaüstü test oyuncusu
    // =================================================================
    [MenuItem("ARTCI/2 - Masaustu Test Modunu Ac-Kapat", false, 2)]
    public static void MasaustuModu()
    {
        Ilerleme.MasaustuModu = !Ilerleme.MasaustuModu;
        bool masaustu = Ilerleme.MasaustuModu;

        // Açık sahnede de görünür olarak değiştir (Scene panelinde karışıklık olmasın).
        GameObject grup = GameObject.Find(OyuncuGrubu);
        if (grup != null)
        {
            Transform vr = grup.transform.Find(VrOyuncuAdi);
            Transform m = grup.transform.Find(MasaustuOyuncuAdi);
            if (m != null) m.gameObject.SetActive(masaustu || vr == null);
            if (vr != null) vr.gameObject.SetActive(!masaustu);
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        }

        EditorUtility.DisplayDialog("ARTÇI",
            masaustu
                ? "Masaüstü test modu AÇIK (bütün sahnelerde).\n\nW A S D: yürü\nSağ tık basılı: etrafa bak\nSol tık: seç / butona bas\nE: aleti al   F: kullan   Q: bırak\nC: çömel / eğil\nG: depremi hemen başlat\nR: yeniden başlat   Esc: ana menü"
                : "VR modu AÇIK. Gözlük takılı değilse oyun yine de otomatik olarak masaüstü moduna geçer.",
            "Tamam");
    }

    [MenuItem("ARTCI/3 - Tum Level'lari Ac (test icin)", false, 3)]
    public static void HepsiniAc()
    {
        Ilerleme.LevelAc(Ilerleme.LevelSayisi);
        PlayerPrefs.SetInt("artci_acik_level", Ilerleme.LevelSayisi);
        PlayerPrefs.Save();
        EditorUtility.DisplayDialog("ARTÇI", "Bütün level'lar açıldı.", "Tamam");
    }

    [MenuItem("ARTCI/4 - Ilerlemeyi Sifirla", false, 4)]
    public static void IlerlemeyiSifirla()
    {
        if (!EditorUtility.DisplayDialog("ARTÇI", "Yıldızlar, puanlar ve Deprem Karnesi silinsin mi?", "Sil", "Vazgeç")) return;
        Ilerleme.Sifirla();
    }

    // =================================================================
    //  MENÜ 5: Scene panelini ekran görüntüsü açısına getir
    // =================================================================
    [MenuItem("ARTCI/5 - Scene Gorunumunu Ekran Goruntusu Acisina Getir", false, 5)]
    public static void SahneGorunumunuAyarla()
    {
        SceneView gorunum = SceneView.lastActiveSceneView;
        if (gorunum == null) return;
        string ad = SceneManager.GetActiveScene().name;
        if (ad == "Level1_Okul") gorunum.LookAt(new Vector3(1.6f, 0.8f, -1.2f), Quaternion.Euler(42f, -38f, 0f), 10.5f);
        else if (ad == "Level2_Ev") gorunum.LookAt(new Vector3(0f, 0.8f, 0f), Quaternion.Euler(50f, -30f, 0f), 11f);
        else if (ad == "Level3_Apartman") gorunum.LookAt(new Vector3(1f, 3f, 1f), Quaternion.Euler(45f, -35f, 0f), 14f);
        else if (ad == "Level4_Enkaz") gorunum.LookAt(new Vector3(0f, 0.8f, 0f), Quaternion.Euler(35f, -30f, 0f), 4.5f);
        else gorunum.LookAt(new Vector3(0f, 1.5f, 2.5f), Quaternion.Euler(10f, 0f, 0f), 5f);
        gorunum.Repaint();
    }
}
