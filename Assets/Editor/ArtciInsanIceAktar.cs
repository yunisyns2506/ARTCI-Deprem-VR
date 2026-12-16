// =====================================================================
//  ARTÇI — Rocketbox insan modelleri ve hareketleri: içe aktarma + prefab
//  Klasör: Assets/Models/ARTCI/Insan/<Ad>/<Ad>.fbx ve Hareket/*.fbx
// =====================================================================

using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

public class ArtciInsanIceAktar : AssetPostprocessor
{
    public const string Kok = "Assets/Models/ARTCI/Insan/";

    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith(Kok)) return;
        TextureImporter t = (TextureImporter)assetImporter;
        bool normal = assetPath.Contains("_normal");
        t.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
        t.mipmapEnabled = true;
        t.streamingMipmaps = true;
        t.anisoLevel = 4;
        t.maxTextureSize = normal ? 1024 : 2048;
        t.textureCompression = TextureImporterCompression.CompressedHQ;
        t.alphaIsTransparency = assetPath.Contains("opacity");
    }

    void OnPreprocessModel()
    {
        if (!assetPath.StartsWith(Kok)) return;
        ModelImporter m = (ModelImporter)assetImporter;
        bool hareket = assetPath.Contains("/Hareket/");
        m.animationType = ModelImporterAnimationType.Human;
        m.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        m.importBlendShapes = false;
        m.importCameras = m.importLights = false;
        m.importAnimation = hareket;
        m.materialImportMode = hareket ? ModelImporterMaterialImportMode.None : ModelImporterMaterialImportMode.ImportStandard;
        m.isReadable = false;
        m.optimizeGameObjects = false;
        if (hareket) m.animationCompression = ModelImporterAnimationCompression.Optimal;
    }

    void OnPreprocessAnimation()
    {
        if (!assetPath.StartsWith(Kok)) return;
        ModelImporter m = (ModelImporter)assetImporter;
        string ad = Path.GetFileNameWithoutExtension(assetPath);
        bool tek = ad.EndsWith("_in") || ad.EndsWith("_out") || ad.Contains("stand_up");
        ModelImporterClipAnimation[] c = m.defaultClipAnimations;
        for (int i = 0; i < c.Length; i++)
        {
            c[i].name = ad;
            c[i].loopTime = !tek;
            c[i].loopPose = !tek;
            c[i].lockRootRotation = true;
            c[i].keepOriginalOrientation = true;
            c[i].lockRootHeightY = true;
            c[i].keepOriginalPositionY = true;
            c[i].lockRootPositionXZ = false;
            c[i].keepOriginalPositionXZ = true;
        }
        m.clipAnimations = c;
    }

    // ------------------------------------------------------------------
    static Texture2D Doku(string klasor, string son)
    {
        foreach (string f in Directory.GetFiles(klasor))
            if (!f.EndsWith(".meta") && Path.GetFileNameWithoutExtension(f).EndsWith(son)) return AssetDatabase.LoadAssetAtPath<Texture2D>(f.Replace('\\', '/'));
        return null;
    }

    static Material Malzeme(string yol, Texture2D renk, Texture2D normal, bool sac, float parlaklik)
    {
        Material m = AssetDatabase.LoadAssetAtPath<Material>(yol);
        bool yeni = m == null;
        if (yeni) m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        m.SetTexture("_BaseMap", renk);
        m.SetColor("_BaseColor", Color.white);
        if (normal != null) { m.SetTexture("_BumpMap", normal); m.EnableKeyword("_NORMALMAP"); }
        m.SetFloat("_Smoothness", parlaklik);
        m.SetFloat("_Metallic", 0f);
        if (sac)
        {
            // Saç ve kirpik: alfa kesmeli, çift yüzlü
            m.SetFloat("_AlphaClip", 1f);
            m.SetFloat("_Cutoff", 0.35f);
            m.EnableKeyword("_ALPHATEST_ON");
            m.SetFloat("_AlphaToMask", 1f);
            m.SetFloat("_Cull", 0f);
            m.renderQueue = 2450;
            // Saç kartları gökyüzünü yansıtmasın: yansıma rengi siyah
            m.SetFloat("_WorkflowMode", 0f);
            m.EnableKeyword("_SPECULAR_SETUP");
            m.SetColor("_SpecColor", Color.black);
            m.SetFloat("_Smoothness", 0f);
        }
        m.enableInstancing = true;
        if (yeni) AssetDatabase.CreateAsset(m, yol); else EditorUtility.SetDirty(m);
        return m;
    }

    /// Bütün insanlardan oyunda kullanılacak prefabları ve ortak hareket denetleyicisini üretir.
    public static string Hazirla()
    {
        string rapor = "";
        AnimatorController ac = Denetleyici(ref rapor);
        if (!AssetDatabase.IsValidFolder("Assets/Models/ARTCI/Insan/Prefab")) AssetDatabase.CreateFolder("Assets/Models/ARTCI/Insan", "Prefab");
        foreach (string d in Directory.GetDirectories(Kok))
        {
            string ad = Path.GetFileName(d);
            string fbx = Kok + ad + "/" + ad + ".fbx";
            GameObject kaynak = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
            if (kaynak == null) continue;
            string k = Kok + ad;
            Material govde = Malzeme(k + "/M_" + ad + "_Govde.mat", Doku(k, "body_color"), Doku(k, "body_normal"), false, 0.22f);
            Material bas = Malzeme(k + "/M_" + ad + "_Bas.mat", Doku(k, "head_color"), Doku(k, "head_normal"), false, 0.32f);
            Texture2D op = Doku(k, "opacity_color");
            Material sac = op != null ? Malzeme(k + "/M_" + ad + "_Sac.mat", op, null, true, 0.25f) : bas;
            GameObject o = (GameObject)PrefabUtility.InstantiatePrefab(kaynak);
            int ucgen = 0;
            foreach (SkinnedMeshRenderer r in o.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                Material[] m = r.sharedMaterials;
                for (int i = 0; i < m.Length; i++)
                {
                    string n = m[i] != null ? m[i].name.ToLowerInvariant() : "";
                    m[i] = n.Contains("opacity") ? sac : n.Contains("head") ? bas : govde;
                }
                r.sharedMaterials = m;
                r.updateWhenOffscreen = false;
                r.quality = SkinQuality.Bone2;
                r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.BlendProbes;
                for (int i = 0; i < r.sharedMesh.subMeshCount; i++) ucgen += (int)r.sharedMesh.GetIndexCount(i) / 3;
                r.sharedMesh.RecalculateBounds();
            }
            Animator a = o.GetComponent<Animator>();
            if (a == null) a = o.AddComponent<Animator>();
            a.runtimeAnimatorController = ac;
            a.applyRootMotion = false;
            a.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
            rapor += "\n" + ad + " ucgen=" + ucgen + " insan=" + (a.avatar != null && a.avatar.isHuman && a.avatar.isValid);
            PrefabUtility.SaveAsPrefabAsset(o, Kok + "Prefab/" + ad + ".prefab");
            Object.DestroyImmediate(o);
        }
        AssetDatabase.SaveAssets();
        return rapor;
    }

    static AnimatorController Denetleyici(ref string rapor)
    {
        const string yol = Kok + "Insan.controller";
        AssetDatabase.DeleteAsset(yol);
        AnimatorController ac = AnimatorController.CreateAnimatorControllerAtPath(yol);
        AnimatorControllerLayer[] l = ac.layers;
        l[0].iKPass = true;
        ac.layers = l;
        AnimatorStateMachine sm = ac.layers[0].stateMachine;
        foreach (string f in Directory.GetFiles(Kok + "Hareket", "*.fbx"))
        {
            foreach (Object x in AssetDatabase.LoadAllAssetsAtPath(f.Replace('\\', '/')))
            {
                AnimationClip c = x as AnimationClip;
                if (c == null || c.name.StartsWith("__")) continue;
                AnimatorState s = sm.AddState(c.name);
                s.motion = c;
                s.iKOnFeet = false;
                rapor += "\n" + c.name + " " + c.length.ToString("0.0") + "sn hiz=" + c.averageSpeed.magnitude.ToString("0.00");
                if (c.name == "m_idle_neutral_01") sm.defaultState = s;
            }
        }
        return ac;
    }
}
