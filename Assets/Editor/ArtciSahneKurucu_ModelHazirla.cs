// =====================================================================
//  ARTÇI — İndirilen modellerden hazır prefab üretir
//
//  Assets/Models/ARTCI/modeller.json   : model ve malzeme listesi
//  Assets/Models/ARTCI/Kaynak/K_XXX.obj: gerçek ölçüde (1 birim = 1 m) model
//  Assets/Models/ARTCI/Dokular_Model   : modellerin dokuları
//     _Renk   : renk          _Normal : normal haritası (OpenGL)
//     _Maske  : R = metal, G = gölge (AO), A = parlaklık
//
//  Menü "ARTCI > 7 - Model Prefablarini Hazirla" bunlardan URP/Lit malzemeler
//  (Malzemeler klasörü) ve "Model_XXX" prefab'ları (Prefablar klasörü) yapar.
// =====================================================================

using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

public static partial class ArtciSahneKurucu
{
    const string ArtciModelKlasoru = "Assets/Models/ARTCI";

    [Serializable]
    class ModelMalzemesi
    {
        public string ad, renk, normal, maske, mod, isima;
        public float r, g, b, a, metal, puruz, em_r, em_g, em_b;
        public bool ciftYuz;
    }

    [Serializable]
    class ModelKaydi
    {
        public string ad, obj;
        public int ucgen;
        public ModelMalzemesi[] malzemeler;
    }

    [Serializable]
    class ModelKayitlari
    {
        public ModelKaydi[] modeller;
    }

    [MenuItem("ARTCI/7 - Model Prefablarini Hazirla", false, 7)]
    public static void ModelleriHazirlaMenu()
    {
        string sonuc = ModelleriHazirla();
        EditorUtility.DisplayDialog("ARTÇI", sonuc, "Tamam");
    }

    /// Pencere açmadan hazırlar (komut satırı ve araçlar için).
    public static string ModelleriSessizHazirla() { return ModelleriHazirla(); }
    /// Yalnız adı verilen modelleri yeniden hazırlar.
    public static string ModelHazirla(params string[] adlar)
    {
        DokulariAyarla();
        string s = "";
        foreach (ModelKaydi k in JsonUtility.FromJson<ModelKayitlari>(File.ReadAllText(ArtciModelKlasoru + "/modeller.json")).modeller)
            if (Array.IndexOf(adlar, k.ad) >= 0) s += k.ad + ":" + PrefabHazirla(k) + " ";
        AssetDatabase.SaveAssets();
        return s;
    }
    public static string SessizKur(int index) { string s = SahneKur(index); BuildAyarlariniYap(); return s; }

    static string ModelleriHazirla()
    {
        string liste = ArtciModelKlasoru + "/modeller.json";
        if (!File.Exists(liste)) return "modeller.json bulunamadı.";
        ModelKayitlari kayit = JsonUtility.FromJson<ModelKayitlari>(File.ReadAllText(liste));
        string[] klasorler = { "Malzemeler", "Prefablar" };
        for (int i = 0; i < klasorler.Length; i++)
            if (!AssetDatabase.IsValidFolder(ArtciModelKlasoru + "/" + klasorler[i]))
                AssetDatabase.CreateFolder(ArtciModelKlasoru, klasorler[i]);

        DokulariAyarla();

        int hazir = 0;
        for (int i = 0; i < kayit.modeller.Length; i++)
        {
            try
            {
                if (PrefabHazirla(kayit.modeller[i])) hazir++;
            }
            catch (Exception e)
            {
                Debug.LogError("ARTCI: " + kayit.modeller[i].ad + " hazırlanamadı: " + e.Message);
            }
        }
        AssetDatabase.SaveAssets();
        return hazir + " / " + kayit.modeller.Length + " model prefab'ı hazırlandı.";
    }

    /// Normal haritalarının türünü ve maskelerin renk uzayını (doğrusal) ayarlar.
    static void DokulariAyarla()
    {
        string[] bulunan = AssetDatabase.FindAssets("t:Texture2D", new[] { ArtciModelKlasoru });
        for (int i = 0; i < bulunan.Length; i++)
        {
            string yol = AssetDatabase.GUIDToAssetPath(bulunan[i]);
            TextureImporter ti = AssetImporter.GetAtPath(yol) as TextureImporter;
            if (ti == null) continue;
            string ad = Path.GetFileNameWithoutExtension(yol);
            bool degisti = false;
            if (ad.EndsWith("_Normal") && ti.textureType != TextureImporterType.NormalMap)
            {
                ti.textureType = TextureImporterType.NormalMap;
                degisti = true;
            }
            if (ad.EndsWith("_Maske") && ti.sRGBTexture) { ti.sRGBTexture = false; degisti = true; }
            if (ti.anisoLevel < 4) { ti.anisoLevel = 4; degisti = true; }
            if (yol.EndsWith("_Renk.png") && !ti.mipMapsPreserveCoverage)
            {
                ti.alphaIsTransparency = true;
                ti.mipMapsPreserveCoverage = true;   // yapraklar uzaktan seyrelmesin
                degisti = true;
            }
            if (degisti) ti.SaveAndReimport();
        }
    }

    static bool PrefabHazirla(ModelKaydi k)
    {
        string yol = ArtciModelKlasoru + "/Kaynak/" + k.obj;
        ModelImporter mi = AssetImporter.GetAtPath(yol) as ModelImporter;
        if (mi == null) { Debug.LogError("ARTCI: model dosyası yok: " + yol); return false; }
        bool lod = k.ucgen > 3000;
        if (mi.materialImportMode != ModelImporterMaterialImportMode.ImportViaMaterialDescription || mi.generateMeshLods != lod)
        {
            mi.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;   // alt ağlar ayrı kalsın
            mi.importNormals = ModelImporterNormals.Import;
            mi.importTangents = ModelImporterTangents.CalculateMikk;
            mi.importAnimation = false;
            mi.isReadable = false;
            mi.generateMeshLods = lod;          // uzaktaki model kendiliğinden sadeleşsin
            mi.SaveAndReimport();
        }

        Mesh ag = null;
        Object[] parcalar = AssetDatabase.LoadAllAssetsAtPath(yol);
        int agSayisi = 0;
        for (int i = 0; i < parcalar.Length; i++)
            if (parcalar[i] is Mesh) { ag = (Mesh)parcalar[i]; agSayisi++; }
        if (ag == null || agSayisi != 1 || ag.subMeshCount != k.malzemeler.Length)
        {
            Debug.LogError("ARTCI: " + k.ad + " beklenen yapıda değil (ağ " + agSayisi + ", alt ağ " + (ag != null ? ag.subMeshCount : 0)
                + ", malzeme " + k.malzemeler.Length + ")");
            return false;
        }

        Material[] m = new Material[k.malzemeler.Length];
        // Alt ağların sırası dosyadan farklı olabilir: malzemeler adlarıyla eşleştirilir.
        Material[] sira = AssetDatabase.LoadAssetAtPath<GameObject>(yol).GetComponentInChildren<MeshRenderer>().sharedMaterials;
        for (int i = 0; i < k.malzemeler.Length; i++)
        {
            Material hazir = ModelMalzemesiYap(k.malzemeler[i]);
            for (int j = 0; j < sira.Length; j++)
                if (sira[j] != null && (sira.Length == 1 || sira[j].name == k.malzemeler[i].ad)) m[j] = hazir;
        }
        for (int i = 0; i < m.Length; i++)
            if (m[i] == null) { Debug.LogError("ARTCI: " + k.ad + " malzemesi eşleşmedi."); return false; }

        GameObject g = new GameObject("Model_" + k.ad);
        g.AddComponent<MeshFilter>().sharedMesh = ag;
        g.AddComponent<MeshRenderer>().sharedMaterials = m;
        PrefabUtility.SaveAsPrefabAsset(g, ArtciModelKlasoru + "/Prefablar/Model_" + k.ad + ".prefab");
        Object.DestroyImmediate(g);
        return true;
    }

    static Texture2D ModelDokusu(string ad)
    {
        if (string.IsNullOrEmpty(ad)) return null;
        Texture2D t = AssetDatabase.LoadAssetAtPath<Texture2D>(ArtciModelKlasoru + "/Dokular_Model/" + ad);
        if (t == null) Debug.LogError("ARTCI: doku yok: " + ad);
        return t;
    }

    static Material ModelMalzemesiYap(ModelMalzemesi k)
    {
        string yol = ArtciModelKlasoru + "/Malzemeler/MM_" + k.ad + ".mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(yol);
        bool yeni = m == null;
        if (yeni) m = new Material(Shader.Find("Universal Render Pipeline/Lit"));

        m.SetColor("_BaseColor", new Color(k.r, k.g, k.b, k.a));
        m.SetTexture("_BaseMap", ModelDokusu(k.renk));
        Texture2D normal = ModelDokusu(k.normal);
        m.SetTexture("_BumpMap", normal);
        AnahtarAyarla(m, "_NORMALMAP", normal != null);
        Texture2D maske = ModelDokusu(k.maske);
        MaskeUygula(m, maske);
        if (maske == null)
        {
            m.SetFloat("_Metallic", k.metal);
            m.SetFloat("_Smoothness", 1f - k.puruz);
        }
        if (k.ciftYuz) m.SetFloat("_Cull", (float)CullMode.Off);
        if (k.mod == "kesik")
        {
            m.SetFloat("_AlphaClip", 1f);
            m.SetFloat("_Cutoff", 0.4f);
            m.EnableKeyword("_ALPHATEST_ON");
            m.SetOverrideTag("RenderType", "TransparentCutout");
            m.renderQueue = (int)RenderQueue.AlphaTest;
        }
        else if (k.mod == "seffaf") SeffafYap(m, k.a);
        Color isik = new Color(k.em_r, k.em_g, k.em_b);
        if (m.HasProperty("_EmissionMap")) m.SetTexture("_EmissionMap", ModelDokusu(k.isima));
        if (isik.maxColorComponent > 0f) Parlat(m, isik);
        m.enableInstancing = true;

        if (yeni) AssetDatabase.CreateAsset(m, yol);
        else EditorUtility.SetDirty(m);
        return m;
    }

    static void AnahtarAyarla(Material m, string ad, bool acik)
    {
        if (acik) m.EnableKeyword(ad); else m.DisableKeyword(ad);
    }

    /// Maske: R = metal, G = AO, A = parlaklık (hem metal hem AO yuvasına aynı doku verilir).
    static void MaskeUygula(Material m, Texture2D maske)
    {
        m.SetTexture("_MetallicGlossMap", maske);
        m.SetTexture("_OcclusionMap", maske);
        AnahtarAyarla(m, "_METALLICSPECGLOSSMAP", maske != null);
        AnahtarAyarla(m, "_OCCLUSIONMAP", maske != null);
        if (maske != null) m.SetFloat("_Smoothness", 1f);
    }

    // =================================================================
    //  Pencere açmadan her şeyi kur (komut satırı: -executeMethod)
    // =================================================================
    public static void TopluKur()
    {
        Debug.Log("ARTCI-RAPOR " + ModelleriHazirla());
        for (int i = 0; i <= Ilerleme.LevelSayisi; i++)
        {
            Debug.Log("ARTCI-RAPOR " + SahneKur(i));
            if (eksikModeller.Count > 0)
            {
                string[] eksik = new string[eksikModeller.Count];
                eksikModeller.CopyTo(eksik);
                Debug.Log("ARTCI-RAPOR   modeli olmayan: " + string.Join(", ", eksik));
            }
        }
        BuildAyarlariniYap();
        AssetDatabase.SaveAssets();
        Debug.Log("ARTCI-RAPOR bitti");
    }
}
