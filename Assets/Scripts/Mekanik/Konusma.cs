using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Konuşan kişinin başının üstünde beliren, oyuncuya dönen okunaklı balon.</summary>
[DefaultExecutionOrder(250)]
public class Konusma : MonoBehaviour
{
    static readonly Color Zemin = new Color(0.05f, 0.07f, 0.10f, 0.82f);
    Canvas tuval;
    CanvasGroup grup;
    RectTransform kart;
    TextMeshProUGUI yazi;
    Insan kisi;
    float sure;

    public bool Gorunuyor { get { return sure > 0f; } }

    public void Goster(Insan k, string metin, float s)
    {
        kisi = k;
        if (tuval == null) Kur();
        yazi.text = string.IsNullOrEmpty(k.ad) ? metin : "<size=70%><color=#FFB238>" + k.ad + "</color></size>\n" + metin;
        Vector2 b = yazi.GetPreferredValues(yazi.text, 460f, 400f);
        kart.sizeDelta = new Vector2(Mathf.Min(460f, b.x) + 44f, b.y + 26f);
        sure = s > 0f ? s : Mathf.Clamp(1.6f + metin.Length * 0.07f, 2.5f, 7f);
        tuval.gameObject.SetActive(true);
    }

    void Kur()
    {
        GameObject g = new GameObject("Balon", typeof(RectTransform));
        g.transform.SetParent(transform, false);
        tuval = g.AddComponent<Canvas>();
        tuval.renderMode = RenderMode.WorldSpace;
        tuval.sortingOrder = 20;
        grup = g.AddComponent<CanvasGroup>();
        grup.alpha = 0f;
        GameObject a = new GameObject("Kart", typeof(RectTransform));
        a.transform.SetParent(g.transform, false);
        Image i = a.AddComponent<Image>();
        i.sprite = HudGosterge.Yuvarlak;
        i.type = Image.Type.Sliced;
        i.color = Zemin;
        kart = i.rectTransform;
        kart.pivot = new Vector2(0.5f, 0f);
        GameObject y = new GameObject("Yazi", typeof(RectTransform));
        y.transform.SetParent(a.transform, false);
        yazi = y.AddComponent<TextMeshProUGUI>();
        if (HudGosterge.Yazi != null) yazi.font = HudGosterge.Yazi;
        yazi.fontSize = 34f;
        yazi.alignment = TextAlignmentOptions.Center;
        yazi.lineSpacing = -8f;
        RectTransform r = yazi.rectTransform;
        r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
        r.offsetMin = new Vector2(20f, 8f); r.offsetMax = new Vector2(-20f, -8f);
    }

    /// Duvarın arkasındaki sesler: balon molozun önünde çizilir.
    public void HepUstte()
    {
        if (tuval == null) Kur();
        Image i = kart.GetComponent<Image>();
        Material m = new Material(i.material);
        m.SetInt("unity_GUIZTestMode", (int)UnityEngine.Rendering.CompareFunction.Always);
        i.material = m;
        yazi.fontMaterial.SetInt("unity_GUIZTestMode", (int)UnityEngine.Rendering.CompareFunction.Always);
        tuval.gameObject.SetActive(false);
    }

    void LateUpdate()
    {
        if (tuval == null || !tuval.gameObject.activeSelf) return;
        sure -= Time.deltaTime;
        grup.alpha = Mathf.MoveTowards(grup.alpha, sure > 0f ? 1f : 0f, Time.deltaTime * 6f);
        if (sure <= 0f && grup.alpha <= 0f) { tuval.gameObject.SetActive(false); return; }
        OyuncuDurumu o = OyuncuDurumu.Ornek;
        if (o == null || o.kafa == null) return;
        Transform t = tuval.transform;
        t.position = kisi.BasKonumu + Vector3.up * 0.37f;
        Vector3 f = t.position - o.kafa.position;
        float u = f.magnitude;
        if (u > 0.01f) t.rotation = Quaternion.LookRotation(f);
        float olcek = Mathf.Clamp(u, 1.2f, 9f) * 0.00075f / Mathf.Max(0.01f, transform.lossyScale.x);   // uzakta da okunur
        t.localScale = Vector3.one * olcek;
    }
}
