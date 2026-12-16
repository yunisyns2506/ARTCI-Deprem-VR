// =====================================================================
//  ARTÇI — Gerçekçi model ve doku sistemi
//
//  MODELLER: Assets/Models klasörünün herhangi bir yerine "Model_XXX" adında
//  bir prefab (ya da FBX) koyun. Sahne kurulurken kurucu o modeli bulur,
//  GERÇEK ÖLÇÜSÜYLE (1 birim = 1 m) yer tutucunun yerine koyar, tabanını yere
//  oturtur ve kutuyu gizler. Model 2,5 kattan fazla büyük/küçükse (yanlış birimle
//  gelmişse) kutuya sığdırılır ve Console'a uyarı yazılır.
//  Kutunun çarpışma kutuları ve oyun scriptleri yerinde kalır; yani oyun
//  mantığı hiç değişmez. Model yoksa kutu görünür kalır.
//
//  DOKULAR: Assets/Models klasörüne "Doku_Parke", "Doku_Siva" gibi adlarla
//  doku (resim) koyun; varsa "Doku_Parke_Normal" adlı normal haritası da
//  eklenir. Duvar ve zeminler gerçek ölçüye göre döşenir (gerilmez).
//
//  Model listesi ve kurallar: README.md > 12. bölüm
// =====================================================================

using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

public static partial class ArtciSahneKurucu
{
    const string ModelKlasoru = "Assets/Models";
    static int kullanilanModelSayisi;
    static readonly HashSet<string> eksikModeller = new HashSet<string>();

    // ---------------- Model bulma ----------------
    static GameObject ModelBul(string ad)
    {
        if (!AssetDatabase.IsValidFolder(ModelKlasoru)) return null;
        string[] bulunanlar = AssetDatabase.FindAssets(ad, new[] { ModelKlasoru });
        GameObject secilen = null;
        for (int i = 0; i < bulunanlar.Length; i++)
        {
            string yol = AssetDatabase.GUIDToAssetPath(bulunanlar[i]);
            if (Path.GetFileNameWithoutExtension(yol) != ad) continue;
            GameObject g = AssetDatabase.LoadAssetAtPath<GameObject>(yol);
            if (g == null) continue;
            // Prefab, FBX'ten önce gelsin (prefab'da materyaller ayarlanmış olur).
            if (secilen == null || yol.EndsWith(".prefab")) secilen = g;
        }
        return secilen;
    }

    /// Bir nesnenin görünen parçalarının dünya sınır kutusu (yazılar ve efektler hariç).
    static bool GorunenSinirlar(GameObject kok, out Bounds sinir, List<Renderer> liste)
    {
        sinir = new Bounds();
        bool var = false;
        Renderer[] hepsi = kok.GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < hepsi.Length; i++)
        {
            Renderer r = hepsi[i];
            if (!(r is MeshRenderer) && !(r is SkinnedMeshRenderer)) continue;
            if (r.GetComponent<TMPro.TextMeshPro>() != null) continue;
            if (!r.enabled) continue;
            if (liste != null) liste.Add(r);
            if (!var) { sinir = r.bounds; var = true; }
            else sinir.Encapsulate(r.bounds);
        }
        return var;
    }

    /// Yer tutucu kutunun yerine (varsa) gerçekçi modeli, gerçek ölçüsüyle koyar.
    /// yon: modelin ön yüzü (+Z) kaç derece dönsün.
    /// tekKutu: true ise eski çarpışma kutuları silinir, yerine modele tam oturan tek kutu konur.
    /// Model yoksa hiçbir şey değişmez.
    static bool ModelUygula(GameObject kok, string ad, float yon = 0f, bool tekKutu = false)
    {
        if (kok == null) return false;
        GameObject prefab = ModelBul(ad);
        if (prefab == null) { eksikModeller.Add(ad); return false; }

        List<Renderer> eskiler = new List<Renderer>();
        Bounds hedef;
        if (!GorunenSinirlar(kok, out hedef, eskiler)) return false;

        GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        if (model == null) return false;
        model.name = ad;
        model.transform.position = kok.transform.position;
        model.transform.rotation = kok.transform.rotation * Quaternion.Euler(0f, yon, 0f);

        Bounds m;
        if (!GorunenSinirlar(model, out m, null) || m.size.sqrMagnitude < 1e-8f)
        {
            Object.DestroyImmediate(model);
            return false;
        }

        // Ölçü korunur; yalnızca birimi yanlış (cm, inç...) gelen modeller kutuya sığdırılır.
        float oran = m.size.magnitude / Mathf.Max(0.001f, hedef.size.magnitude);
        if (oran > 2.5f || oran < 0.4f)
        {
            float sx = hedef.size.x / Mathf.Max(0.001f, m.size.x);
            float sy = hedef.size.y / Mathf.Max(0.001f, m.size.y);
            float sz = hedef.size.z / Mathf.Max(0.001f, m.size.z);
            model.transform.localScale *= Mathf.Min(sx, Mathf.Min(sy, sz));
            Debug.LogWarning("ARTCI: " + ad + " gerçek ölçüde değil (" + m.size + " m), kutuya sığdırıldı.");
        }

        // Tabanı kutunun tabanına, modelin merkezi (pivotu) kutunun ortasına.
        GorunenSinirlar(model, out m, null);
        Vector3 yer = model.transform.position;
        model.transform.position = new Vector3(hedef.center.x, yer.y + hedef.min.y - m.min.y, hedef.center.z);

        ModelFiziginiSil(model);
        model.transform.SetParent(kok.transform, true);
        for (int i = 0; i < eskiler.Count; i++) eskiler[i].enabled = false;
        if (tekKutu) TekKutuYap(kok, model);
        kullanilanModelSayisi++;
        return true;
    }

    /// Modelin kendi fizik parçalarını kaldırır: çarpışma ve fizik kurucudan gelir.
    static void ModelFiziginiSil(GameObject model)
    {
        Collider[] c = model.GetComponentsInChildren<Collider>(true);
        for (int i = 0; i < c.Length; i++) Object.DestroyImmediate(c[i]);
        Rigidbody[] rb = model.GetComponentsInChildren<Rigidbody>(true);
        for (int i = 0; i < rb.Length; i++) Object.DestroyImmediate(rb[i]);
    }

    /// Kökün bütün çarpışma kutularını siler, modele oturan tek bir kutu koyar.
    static void TekKutuYap(GameObject kok, GameObject model)
    {
        Collider[] eski = kok.GetComponentsInChildren<Collider>(true);
        for (int i = 0; i < eski.Length; i++) Object.DestroyImmediate(eski[i]);
        Renderer[] r = model.GetComponentsInChildren<Renderer>();
        Bounds yerel = new Bounds();
        bool ilk = true;
        for (int i = 0; i < r.Length; i++)
        {
            Bounds b = r[i].localBounds;
            for (int k = 0; k < 8; k++)
            {
                Vector3 kose = b.center + Vector3.Scale(b.extents, new Vector3((k & 1) * 2 - 1, (k & 2) - 1, (k & 4) / 2 - 1));
                Vector3 p = kok.transform.InverseTransformPoint(r[i].transform.TransformPoint(kose));
                if (ilk) { yerel = new Bounds(p, Vector3.zero); ilk = false; }
                else yerel.Encapsulate(p);
            }
        }
        BoxCollider kutu = kok.AddComponent<BoxCollider>();
        kutu.center = yerel.center;
        kutu.size = yerel.size;
    }

    /// Yer tutucusu olmayan ek model: pivotu verilen noktaya gelir. Model yoksa null döner.
    /// Üç ayrı ağaç sırayla kullanılır; yan yana duranlar birbirinin aynısı olmasın.
    static string AgacModeli(int i) { int t = (i * 2 + i / 3) % 3; return t == 0 ? "Model_Agac" : "Model_Agac" + (t + 1); }

    static GameObject EkModel(string ad, string modelAdi, Vector3 konum, float yAci, Transform grup)
    {
        GameObject prefab = ModelBul(modelAdi);
        if (prefab == null) { eksikModeller.Add(modelAdi); return null; }
        GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        model.name = ad;
        model.transform.position = konum;
        model.transform.rotation = Quaternion.Euler(0f, yAci, 0f);
        ModelFiziginiSil(model);
        if (grup != null) model.transform.SetParent(grup, true);
        kullanilanModelSayisi++;
        foreach (Transform t in model.GetComponentsInChildren<Transform>()) GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.ReflectionProbeStatic);
        return model;
    }

    /// Kapı: kasa + açık duran kanat (X boyunca uzanan duvarda). konum: boşluğun alt ortası.
    /// menteseYonu: -1 sol, +1 sağ. aci: kanadın dönüşü (90 = +Z'ye, -90 = -Z'ye açılır). Model yoksa false döner.
    static bool KapiKur(string ad, Vector3 konum, float menteseYonu, float aci, Transform grup)
    {
        if (ModelBul("Model_Kapi_Kanat") == null || ModelBul("Model_Kapi_Kasa") == null) return false;
        EkModel(ad + "_Kasa", "Model_Kapi_Kasa", konum, 0f, grup);
        GameObject kanat = EkModel(ad + "_Kanat", "Model_Kapi_Kanat", konum + new Vector3(menteseYonu * 0.425f, 0f, 0f), aci, grup);
        kanat.AddComponent<BoxCollider>();      // ağın sınırlarına oturur
        return true;
    }

    // ---------------- Dokular ----------------
    /// Materyal adı -> (doku adı, dokunun gerçek hayatta kapladığı metre)
    static readonly Dictionary<string, KeyValuePair<string, float>> dokuEslesme = new Dictionary<string, KeyValuePair<string, float>>
    {
        { "Zemin_Parke",  new KeyValuePair<string, float>("Doku_Parke", 3.4f) },
        { "Zemin_Fayans", new KeyValuePair<string, float>("Doku_Fayans", 1.9f) },
        { "Zemin_Karo",   new KeyValuePair<string, float>("Doku_Fayans", 1.9f) },
        { "Duvar",        new KeyValuePair<string, float>("Doku_Siva", 2f) },
        { "Duvar_Ev",     new KeyValuePair<string, float>("Doku_Siva", 2f) },
        { "Duvar_Mutfak", new KeyValuePair<string, float>("Doku_DuvarFayansi", 0.75f) },
        { "Dis_Cephe",    new KeyValuePair<string, float>("Doku_Siva", 2f) },
        { "Dis_Cephe_Okul", new KeyValuePair<string, float>("Doku_Siva", 2.5f) },
        { "Dis_Cephe_Krem", new KeyValuePair<string, float>("Doku_Siva", 2.5f) },
        { "Dis_Cephe_Gri",  new KeyValuePair<string, float>("Doku_Siva", 2.5f) },
        { "Beton",        new KeyValuePair<string, float>("Doku_Beton", 3f) },
        { "Enkaz_Beton",  new KeyValuePair<string, float>("Doku_Beton", 3f) },
        { "Cim",          new KeyValuePair<string, float>("Doku_Cim", 2f) },
        { "Asfalt",       new KeyValuePair<string, float>("Doku_Asfalt", 3f) },
        { "Yol_Tasi",     new KeyValuePair<string, float>("Doku_Kaldirim", 1.8f) },
        { "Ahsap_Acik",   new KeyValuePair<string, float>("Doku_Ahsap", 1.8f) },
        { "Ahsap_Koyu",   new KeyValuePair<string, float>("Doku_Ahsap", 1.8f) },
        { "Hali",         new KeyValuePair<string, float>("Doku_Hali", 0.6f) },
    };

    static readonly Dictionary<string, Texture2D> dokuOnbellek = new Dictionary<string, Texture2D>();
    static readonly Dictionary<string, Material> dokuluMatOnbellek = new Dictionary<string, Material>();
    static int dokuluYuzey;

    static Texture2D DokuBul(string ad, bool normal)
    {
        string anahtar = ad + (normal ? "_Normal" : "");
        Texture2D t;
        if (dokuOnbellek.TryGetValue(anahtar, out t)) return t;
        t = null;
        if (AssetDatabase.IsValidFolder(ModelKlasoru))
        {
            string[] bulunanlar = AssetDatabase.FindAssets(anahtar + " t:Texture2D", new[] { ModelKlasoru });
            for (int i = 0; i < bulunanlar.Length; i++)
            {
                string yol = AssetDatabase.GUIDToAssetPath(bulunanlar[i]);
                if (Path.GetFileNameWithoutExtension(yol) != anahtar) continue;
                if (normal)
                {
                    TextureImporter ti = AssetImporter.GetAtPath(yol) as TextureImporter;
                    if (ti != null && ti.textureType != TextureImporterType.NormalMap)
                    {
                        ti.textureType = TextureImporterType.NormalMap;
                        ti.SaveAndReimport();
                    }
                }
                t = AssetDatabase.LoadAssetAtPath<Texture2D>(yol);
                if (t != null) break;
            }
        }
        dokuOnbellek[anahtar] = t;
        return t;
    }

    /// Kutuya, varsa gerçek ölçüde döşenmiş dokulu materyal verir.
    static void DokuUygula(Renderer r, string materyal, Vector3 boyut)
    {
        KeyValuePair<string, float> esleme;
        if (r == null || !dokuEslesme.TryGetValue(materyal, out esleme)) return;
        Texture2D doku = DokuBul(esleme.Key, false);
        if (doku == null) return;

        // Unity küpünün büyük yüzü hangi iki eksende? En ince eksen dışarıda kalır.
        float u, v;
        if (boyut.y <= boyut.x && boyut.y <= boyut.z) { u = boyut.x; v = boyut.z; }      // zemin / tavan
        else if (boyut.z <= boyut.x) { u = boyut.x; v = boyut.y; }                        // X boyunca duvar
        else { u = boyut.z; v = boyut.y; }                                                // Z boyunca duvar
        float tu = Mathf.Max(0.1f, Mathf.Round(u / esleme.Value * 10f) / 10f);
        float tv = Mathf.Max(0.1f, Mathf.Round(v / esleme.Value * 10f) / 10f);

        string ad = "M_" + materyal + "_D_" + tu.ToString("0.#").Replace(',', '.') + "x" + tv.ToString("0.#").Replace(',', '.');
        Material m;
        if (!dokuluMatOnbellek.TryGetValue(ad, out m))
        {
            if (!AssetDatabase.IsValidFolder("Assets/Materials/Dokulu")) AssetDatabase.CreateFolder("Assets/Materials", "Dokulu");
            string yol = "Assets/Materials/Dokulu/" + ad + ".mat";
            m = AssetDatabase.LoadAssetAtPath<Material>(yol);
            if (m == null)
            {
                m = new Material(mat[materyal]);
                Color c = mat[materyal].color;
                m.color = Color.Lerp(c, Color.white, 0.75f);
                if (m.HasProperty("_BaseMap")) { m.SetTexture("_BaseMap", doku); m.SetTextureScale("_BaseMap", new Vector2(tu, tv)); }
                if (m.HasProperty("_MainTex")) { m.SetTexture("_MainTex", doku); m.SetTextureScale("_MainTex", new Vector2(tu, tv)); }
                Texture2D normal = DokuBul(esleme.Key, true);
                if (normal != null && m.HasProperty("_BumpMap"))
                {
                    m.SetTexture("_BumpMap", normal);
                    m.EnableKeyword("_NORMALMAP");
                }
                Texture2D maske = DokuBul(esleme.Key + "_Maske", false);
                if (maske != null && m.HasProperty("_MetallicGlossMap")) MaskeUygula(m, maske);
                AssetDatabase.CreateAsset(m, yol);
            }
            dokuluMatOnbellek[ad] = m;
        }
        r.sharedMaterial = m;
        dokuluYuzey++;
    }

    static void ModelSayaclariniSifirla()
    {
        kullanilanModelSayisi = 0;
        dokuluYuzey = 0;
        eksikModeller.Clear();
        dokuOnbellek.Clear();
        dokuluMatOnbellek.Clear();
    }

    // ---------------- Menü: hangi modeller ve dokular projede var? ----------------
    static readonly string[] ModelListesi =
    {
        "Model_OgrenciSirasi", "Model_Sandalye", "Model_OgretmenMasasi", "Model_Dolap", "Model_Kitaplik",
        "Model_YaziTahtasi", "Model_TavanLambasi", "Model_Projeksiyon", "Model_SirtCantasi", "Model_CopKutusu",
        "Model_Saksi", "Model_Agac", "Model_YemekMasasi", "Model_CalismaMasasi", "Model_Koltuk",
        "Model_Televizyon", "Model_Buzdolabi", "Model_MutfakTezgahi", "Model_Tava", "Model_Ayakkabi",
        "Model_Avize", "Model_YanginSondurucu", "Model_Yatak", "Model_Komodin", "Model_Gardirop",
        "Model_ElFeneri", "Model_TekerlekliSandalye", "Model_YasliKadin", "Model_Araba", "Model_SokakLambasi",
        "Model_Duduk", "Model_Boru", "Model_Moloz",
        "Model_EvSandalyesi", "Model_AlcakKitaplik", "Model_TvUnitesi", "Model_Koli", "Model_MasaLambasi",
        "Model_DuvarSaati", "Model_YanginAlarmi", "Model_Levye",
        "Model_OfisKapisi", "Model_Kapi_Kanat", "Model_Kapi_Kasa", "Model_OkulDolabi", "Model_AcilLamba",
        "Model_Asansor", "Model_Araba2", "Model_Telefon", "Model_MutfakDolabi_Dar", "Model_MutfakDolabi_Genis",
        "Model_BetonParca_1", "Model_BetonParca_2", "Model_BetonParca_3", "VFX_Fire_01_Medium"
    };

    static readonly string[] DokuListesi =
    {
        "Doku_Parke", "Doku_Fayans", "Doku_Siva", "Doku_Beton", "Doku_Cim", "Doku_Asfalt",
        "Doku_Kaldirim", "Doku_Ahsap", "Doku_Hali", "Doku_DuvarFayansi"
    };

    [MenuItem("ARTCI/6 - Model ve Doku Durumu", false, 6)]
    public static void ModelDurumu()
    {
        dokuOnbellek.Clear();
        System.Text.StringBuilder var = new System.Text.StringBuilder();
        System.Text.StringBuilder yok = new System.Text.StringBuilder();
        int modelVar = 0, dokuVar = 0;
        for (int i = 0; i < ModelListesi.Length; i++)
        {
            if (ModelBul(ModelListesi[i]) != null) { modelVar++; var.Append(ModelListesi[i]).Append(", "); }
            else yok.Append(ModelListesi[i]).Append(", ");
        }
        for (int i = 0; i < DokuListesi.Length; i++)
        {
            if (DokuBul(DokuListesi[i], false) != null) { dokuVar++; var.Append(DokuListesi[i]).Append(", "); }
            else yok.Append(DokuListesi[i]).Append(", ");
        }
        string mesaj = "Model: " + modelVar + " / " + ModelListesi.Length + "    Doku: " + dokuVar + " / " + DokuListesi.Length
            + "\n\nVAR:\n" + (var.Length > 0 ? var.ToString().TrimEnd(',', ' ') : "-")
            + "\n\nEKSİK:\n" + (yok.Length > 0 ? yok.ToString().TrimEnd(',', ' ') : "-")
            + "\n\nModel ya da doku ekledikten sonra ARTCI > 1 ile sahneleri yeniden kurun.";
        Debug.Log("ARTCI model durumu:\n" + mesaj);
        EditorUtility.DisplayDialog("ARTÇI – Model ve Doku Durumu", mesaj, "Tamam");
    }

    // ---------------- Ortak: ağaç ----------------
    static GameObject Agac(string ad, Vector3 konum, Transform grup)
    {
        GameObject a = new GameObject(ad);
        a.transform.position = konum;
        a.transform.SetParent(grup, true);
        GameObject govde = Silindir("Govde", Vector3.zero, 0.3f, 2.2f, "Agac_Govde", a.transform);
        govde.transform.localPosition = new Vector3(0f, 1.1f, 0f);
        GameObject tac = Kure("Yapraklar", Vector3.zero, 2.4f, "Agac_Yaprak", a.transform);
        tac.transform.localPosition = new Vector3(0f, 3.1f, 0f);
        ModelUygula(a, "Model_Agac");
        return a;
    }
}
