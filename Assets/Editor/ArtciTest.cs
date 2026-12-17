using System.Collections.Generic;
using System.Globalization;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.LowLevel;

/// <summary>
/// Geliştirme aracı: oyun modundayken gerçek klavye/fare olayları göndererek bölümü oynar. Oyuna girmez.
/// Komutlar: hedef x z (oraya yürür, 12 sn sınır) | git x y z | bak x y z | nesne Ad | bas E | birak E | tus E | sol 1.5 | sag | bekle 2 | yuru W 1.2 | cek dosya
/// </summary>
public static class ArtciTest
{
    static readonly Queue<string> sira = new Queue<string>();
    static readonly HashSet<Key> tuslar = new HashSet<Key>();
    static string su;
    /// Görüntülerin yazıldığı yer (sürüm takibine girmez).
    static string Klasor { get { System.IO.Directory.CreateDirectory("Logs/Cekim"); return "Logs/Cekim/"; } }
    static float bitis;
    static bool sol, sag;
    static int bakSayac;
    static Vector3 hedef;
    public static string gunluk = "";
    public static bool Calisiyor { get { return su != null || sira.Count > 0; } }

    public static void Oyna(params string[] komutlar)
    {
        foreach (string k in komutlar) sira.Enqueue(k);
        sira.Enqueue("dur");          // bitince zaman durur; inceleme sürerken oyun ilerlemesin
        Time.timeScale = 1f;
        InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        InputSystem.onBeforeUpdate -= Uygula;
        InputSystem.onBeforeUpdate += Uygula;
        EditorApplication.update -= Adim;
        EditorApplication.update += Adim;
    }

    public static void Temizle() { sira.Clear(); su = null; tuslar.Clear(); sol = sag = false; Gonder(Vector2.zero); EditorApplication.update -= Adim; }

    static float S(string s) { return float.Parse(s, CultureInfo.InvariantCulture); }

    static void Gonder(Vector2 delta)
    {
        if (Keyboard.current == null || Mouse.current == null) return;
        Key[] d = new Key[tuslar.Count];
        tuslar.CopyTo(d);
        klavye = new KeyboardState(d);
        MouseState m = new MouseState { delta = delta };
        if (sol) m = m.WithButton(MouseButton.Left);
        if (sag) m = m.WithButton(MouseButton.Right);
        fare = m;
        bekleyen = true;
    }

    static KeyboardState klavye;
    static MouseState fare;
    static bool bekleyen;

    /// Editör arka plandayken kuyruktaki olayları yutuyor; durum doğrudan oyun güncellemesine yazılır.
    static void Uygula()
    {
        if (!bekleyen || !EditorApplication.isPlaying || InputState.currentUpdateType == InputUpdateType.Editor) return;
        bekleyen = false;
        InputState.Change(Keyboard.current, klavye);
        InputState.Change(Mouse.current, fare);
    }

    static int sonKare;

    static void Adim()
    {
        if (!EditorApplication.isPlaying) { Temizle(); return; }
        if (Time.frameCount == sonKare) return;
        sonKare = Time.frameCount;
        Vector2 delta = Vector2.zero;
        if (su == null)
        {
            if (sira.Count == 0) { Gonder(delta); EditorApplication.update -= Adim; return; }
            su = sira.Dequeue();
            Baslat(su.Split(' '));
        }
        Transform kam = Camera.main != null ? Camera.main.transform : null;
        string[] a = su.Split(' ');
        if (a[0] == "hedef" && kam != null)
        {
            Vector3 y = new Vector3(S(a[1]), 0f, S(a[2])) - kam.position;
            y.y = 0f;
            float dy = Mathf.DeltaAngle(kam.parent.eulerAngles.y, Mathf.Atan2(y.x, y.z) * Mathf.Rad2Deg), dp = Mathf.DeltaAngle(kam.localEulerAngles.x, 4f);
            delta = new Vector2(Mathf.Clamp(dy, -12f, 12f), -Mathf.Clamp(dp, -12f, 12f)) / 0.09f * 0.6f;
            if (Mathf.Abs(dy) < 20f) tuslar.Add(Key.W); else tuslar.Remove(Key.W);
            if (y.magnitude < 0.22f) bitis = 0f;
            else if (Time.time >= bitis) gunluk += "\nVARAMADI " + su + " -> " + kam.position.ToString("F2");
        }
        if ((a[0] == "bak" || a[0] == "nesne") && kam != null)
        {
            if (a[0] == "nesne") hedef = NesneYeri(a[1]);
            Vector3 y = hedef - kam.position;
            float yaw = Mathf.Atan2(y.x, y.z) * Mathf.Rad2Deg, pitch = -Mathf.Asin(y.normalized.y) * Mathf.Rad2Deg;
            float dy = Mathf.DeltaAngle(kam.parent.eulerAngles.y, yaw), dp = Mathf.DeltaAngle(kam.localEulerAngles.x, pitch);
            delta = new Vector2(Mathf.Clamp(dy, -12f, 12f), -Mathf.Clamp(dp, -12f, 12f)) / 0.09f * 0.6f;
            bakSayac++;
            if ((Mathf.Abs(dy) < 0.15f && Mathf.Abs(dp) < 0.15f) || bakSayac > 240) bitis = 0f;
        }
        Gonder(delta);
        if (Time.time >= bitis || a[0] == "dur") { Bitir(a); su = null; }
    }

    /// yan dosya px py pz tx ty tz: başka bir açıdan görüntü alır.
    static void YandanCek(string ad, Vector3 p, Vector3 t)
    {
        GameObject g = new GameObject("TestKamerasi");
        Camera c = g.AddComponent<Camera>();
        c.fieldOfView = 55f; c.nearClipPlane = 0.03f;
        g.transform.position = p; g.transform.LookAt(t);
        RenderTexture rt = RenderTexture.GetTemporary(960, 600, 24);
        c.targetTexture = rt;
        c.Render();
        RenderTexture e = RenderTexture.active;
        RenderTexture.active = rt;
        Texture2D d = new Texture2D(960, 600, TextureFormat.RGB24, false);
        d.ReadPixels(new Rect(0, 0, 960, 600), 0, 0);
        RenderTexture.active = e;
        System.IO.File.WriteAllBytes(Klasor + ad + ".png", d.EncodeToPNG());
        c.targetTexture = null;
        RenderTexture.ReleaseTemporary(rt);
        Object.Destroy(g); Object.Destroy(d);
    }

    static Vector3 NesneYeri(string ad)
    {
        GameObject g = GameObject.Find(ad);
        if (g == null) { gunluk += "\nYOK: " + ad; bakSayac = 999; return hedef; }
        Collider c = g.GetComponent<Collider>();
        return c != null ? c.bounds.center : g.transform.position;
    }

    static void Baslat(string[] a)
    {
        bitis = Time.time + 0.06f;
        bakSayac = 0;
        if (a[0] == "hedef") bitis = Time.time + 12f;
        else if (a[0] == "bekle") bitis = Time.time + S(a[1]);
        else if (a[0] == "git")
        {
            Transform k = Camera.main.transform;
            OyuncuSecici.Isinla(new Vector3(S(a[1]), S(a[2]), S(a[3])), k.eulerAngles.y);
            bitis = Time.time + 0.15f;
        }
        else if (a[0] == "bak") { hedef = new Vector3(S(a[1]), S(a[2]), S(a[3])); bitis = float.MaxValue; }
        else if (a[0] == "nesne") bitis = float.MaxValue;
        else if (a[0] == "tus" || a[0] == "bas") tuslar.Add((Key)System.Enum.Parse(typeof(Key), a[1]));
        else if (a[0] == "birak") tuslar.Remove((Key)System.Enum.Parse(typeof(Key), a[1]));
        else if (a[0] == "yuru") { tuslar.Add((Key)System.Enum.Parse(typeof(Key), a[1])); bitis = Time.time + S(a[2]); }
        else if (a[0] == "sol") { sol = true; bitis = Time.time + (a.Length > 1 ? S(a[1]) : 0.08f); }
        else if (a[0] == "gorevler") { foreach (Gorev g in Object.FindObjectsByType<Gorev>(FindObjectsInactive.Exclude)) if (g.baslik.IndexOf("oplanma", System.StringComparison.Ordinal) < 0) g.Tamamla(); }
        else if (a[0] == "dur") Time.timeScale = 0f;
        else if (a[0] == "sag") { sag = true; bitis = Time.time + (a.Length > 1 ? S(a[1]) : 0.08f); }
        else if (a[0] == "sagbas") sag = true;
        else if (a[0] == "sagbirak") sag = false;
        else if (a[0] == "yan") YandanCek(a[1], new Vector3(S(a[2]), S(a[3]), S(a[4])), new Vector3(S(a[5]), S(a[6]), S(a[7])));
        else if (a[0] == "cek")
        {
            ScreenCapture.CaptureScreenshot(Klasor + a[1] + ".png");
            bitis = Time.time + 0.15f;
        }
        else if (a[0] == "not") gunluk += "\n" + a[1] + " ipucu='" + MasaustuTestKontrol.Ipucu + "' elde=" + (ElNesnesi.Eldeki != null ? ElNesnesi.Eldeki.ad : "-")
            + " konum=" + Camera.main.transform.position.ToString("F2") + " asama=" + OyunYoneticisi.Ornek.asama + " uyari=" + OyunYoneticisi.Ornek.uyari;
    }

    static void Bitir(string[] a)
    {
        if (a[0] == "hedef") tuslar.Remove(Key.W);
        else if (a[0] == "tus" || a[0] == "yuru") tuslar.Remove((Key)System.Enum.Parse(typeof(Key), a[1]));
        else if (a[0] == "sol") sol = false;
        else if (a[0] == "sag") sag = false;
    }
}
