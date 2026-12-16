using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>Geliştirme aracı: sahneden dosyaya görüntü alır (görsel denetim için). Oyuna girmez.</summary>
public static class ArtciEkran
{
    public static string Cek(Vector3 konum, Vector3 aci, string dosya, int en = 1280, int boy = 720, float fov = 70f)
    {
        GameObject g = new GameObject("GeciciKamera");
        g.hideFlags = HideFlags.HideAndDontSave;
        Camera c = g.AddComponent<Camera>();
        g.transform.position = konum;
        g.transform.rotation = Quaternion.Euler(aci);
        c.fieldOfView = fov;
        c.nearClipPlane = 0.03f;
        c.farClipPlane = 300f;
        c.allowHDR = true;
        UniversalAdditionalCameraData u = g.AddComponent<UniversalAdditionalCameraData>();
        u.renderPostProcessing = true;
        u.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        string s = Kaydet(c, dosya, en, boy);
        Object.DestroyImmediate(g);
        return s;
    }

    /// "ad:x,y,z,egim,donus" listesini çeker.
    public static void Gez(string klasor, params string[] liste)
    {
        foreach (string l in liste)
        {
            string[] a = l.Split(':'), n = a[1].Split(',');
            float[] f = new float[n.Length];
            for (int i = 0; i < f.Length; i++) f[i] = float.Parse(n[i], System.Globalization.CultureInfo.InvariantCulture);
            Cek(new Vector3(f[0], f[1], f[2]), new Vector3(f[3], f[4], 0f), klasor + "/" + a[0] + ".jpg", 1280, 720, f.Length > 5 ? f[5] : 70f);
        }
    }

    public static string Kaydet(Camera c, string dosya, int en, int boy)
    {
        RenderTexture rt = new RenderTexture(en, boy, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        rt.antiAliasing = 4;
        RenderTexture eski = c.targetTexture;
        c.targetTexture = rt;
        c.Render();
        c.targetTexture = eski;
        RenderTexture.active = rt;
        Texture2D t = new Texture2D(en, boy, TextureFormat.RGB24, false);
        t.ReadPixels(new Rect(0, 0, en, boy), 0, 0);
        t.Apply();
        RenderTexture.active = null;
        Directory.CreateDirectory(Path.GetDirectoryName(dosya));
        File.WriteAllBytes(dosya, t.EncodeToJPG(88));
        Object.DestroyImmediate(t);
        rt.Release();
        Object.DestroyImmediate(rt);
        return dosya;
    }

    /// Modelleri ızgaraya dizip +Z tarafından (ön yüz) çeker.
    public static string ModelSayfasi(string[] adlar, string dosya, int sutun = 6)
    {
        EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = Color.gray;
        Light l = Object.FindAnyObjectByType<Light>();
        l.transform.rotation = Quaternion.Euler(40f, 200f, 0f);
        int satir = (adlar.Length + sutun - 1) / sutun;
        for (int i = 0; i < adlar.Length; i++)
        {
            GameObject p = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/ARTCI/Prefablar/Model_" + adlar[i] + ".prefab");
            if (p == null) continue;
            GameObject g = Object.Instantiate(p);
            Bounds b = g.GetComponent<Renderer>().bounds;
            float o = 0.8f / Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
            GameObject k = new GameObject(adlar[i]);
            g.transform.SetParent(k.transform, false);
            g.transform.localScale = Vector3.one * o;
            g.transform.localPosition = -b.center * o;
            k.transform.position = new Vector3(-(i % sutun), -(i / sutun), 0f);
            k.transform.rotation = Quaternion.Euler(0f, 0f, 0f);
        }
        GameObject kg = new GameObject("K");
        Camera c = kg.AddComponent<Camera>();
        c.orthographic = true;
        c.orthographicSize = satir * 0.5f;
        c.clearFlags = CameraClearFlags.SolidColor;
        c.backgroundColor = new Color(0.5f, 0.55f, 0.6f);
        kg.transform.rotation = Quaternion.Euler(14f, 196f, 0f);
        kg.transform.position = new Vector3(-(sutun - 1) * 0.5f, -(satir - 1) * 0.5f, 0f) - kg.transform.forward * 12f;
        return Kaydet(c, dosya, sutun * 220, satir * 220);
    }
}
