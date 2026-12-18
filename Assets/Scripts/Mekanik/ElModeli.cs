using UnityEngine;

public enum ElPozu { Serbest, Uzanma, Kavrama, BasKoruma }

/// <summary>
/// Eklemli 3B el ve kol. Kök noktası avuç içinin ortasıdır: +Z parmakların yönü, +Y elin sırtı.
/// Parmaklar dört poz arasında yumuşak geçer; ön kol ve üst kol, omuza doğru uzanacak biçimde hesaplanır.
/// Prefab ArtciElUretici tarafından projedeki insan modelinden üretilir.
/// </summary>
public class ElModeli : MonoBehaviour
{
    public bool sag = true;
    public SkinnedMeshRenderer ag;
    public Transform ustKol, onKol, el;
    [Tooltip("Baş, işaret, orta, yüzük, serçe; her biri üç eklem.")]
    public Transform[] parmak = new Transform[15];
    public Quaternion[] duz = new Quaternion[15];
    [Tooltip("Eklemin kapanma ekseni (kendi yerelinde).")]
    public Vector3[] kapanma = new Vector3[15];
    public Vector3[] acilma = new Vector3[5];
    [Tooltip("Kemiğin, Z'si kol boyunca Y'si el sırtına bakan çerçeveye göre dönüşü.")]
    public Quaternion ustCerceve = Quaternion.identity, onCerceve = Quaternion.identity;
    public float ustBoy = 0.28f, onBoy = 0.25f;

    // Derece: eklem 1, 2, 3 ve yana açılma
    static readonly Vector4[][] Pozlar =
    {
        new[] { new Vector4(6, 8, 8, 0), new Vector4(14, 20, 12, 1), new Vector4(20, 24, 14, 0), new Vector4(24, 27, 15, -1), new Vector4(27, 28, 16, -3) },
        new[] { new Vector4(-8, 2, 2, 4), new Vector4(2, 8, 5, 4), new Vector4(3, 9, 6, 1), new Vector4(4, 10, 6, -2), new Vector4(5, 11, 7, -7) },
        new[] { new Vector4(26, 26, 24, 0), new Vector4(52, 60, 34, 0), new Vector4(56, 64, 36, 0), new Vector4(58, 66, 36, 0), new Vector4(60, 66, 36, 0) },
        new[] { new Vector4(-6, 4, 4, 2), new Vector4(8, 10, 6, 3), new Vector4(8, 10, 6, 0), new Vector4(9, 11, 6, -2), new Vector4(11, 12, 7, -6) }
    };

    readonly Vector4[] simdi = new Vector4[5];
    bool basladi;

    /// poz: hedef poz. sikma: kavramada parmakların ne kadar kapanacağı. isaret: tetiği çeken işaret parmağı (0-1).
    public void Poz(ElPozu poz, float sikma, float isaret, float dt)
    {
        Vector4[] h = Pozlar[(int)poz];
        float o = basladi ? 1f - Mathf.Exp(-13f * dt) : 1f;
        basladi = true;
        for (int f = 0; f < 5; f++)
        {
            Vector4 a = h[f];
            if (poz == ElPozu.Kavrama) a = new Vector4(a.x * sikma, a.y * sikma, a.z * sikma, a.w);
            if (f == 1 && isaret > 0f) a += new Vector4(6f, 16f, 10f, 0f) * isaret;
            simdi[f] = Vector4.Lerp(simdi[f], a, o);
            for (int j = 0; j < 3; j++)
            {
                int i = f * 3 + j;
                if (parmak[i] == null) continue;
                Quaternion q = Quaternion.AngleAxis(simdi[f][j], kapanma[i]);
                if (j == 0) q = Quaternion.AngleAxis(simdi[f].w, acilma[f]) * q;
                parmak[i].localRotation = duz[i] * q;
            }
        }
    }

    /// Kolu omuzdan bileğe uzatır. Üst kol gizlenecekse (VR) omuz null verilir; dirsek noktası kullanılır.
    public void Kol(Vector3 omuz, Vector3 dirsekYonu, bool ustGorunur)
    {
        Vector3 w = el.position;
        Vector3 e;
        if (ustGorunur)
        {
            Vector3 d = w - omuz;
            float u = d.magnitude, en = (ustBoy + onBoy) * 0.995f;
            if (u > en) { omuz = w - d / u * en; d = w - omuz; u = en; }
            float a = (ustBoy * ustBoy - onBoy * onBoy + u * u) / (2f * Mathf.Max(0.01f, u));
            float y = Mathf.Sqrt(Mathf.Max(0f, ustBoy * ustBoy - a * a));
            Vector3 n = d / Mathf.Max(0.001f, u);
            e = omuz + n * a + Vector3.ProjectOnPlane(dirsekYonu, n).normalized * y;
        }
        else
        {
            // VR: ön kol hem omuza hem elin baktığı yöne yakın durur; bilek en fazla yarı yarıya bükülür.
            Vector3 t = (w - omuz).normalized, f = transform.forward;
            if (Vector3.Dot(f, t) < 0f) f = Vector3.ProjectOnPlane(f, t);
            Vector3 yon = t + f.normalized;
            if (yon.sqrMagnitude < 1e-4f) yon = t;
            e = w - yon.normalized * onBoy;
        }

        Vector3 on = (w - e).normalized;
        onKol.position = e;
        // Ön kolun dönüşü elin sırtını izler: bilekte burulma (kırık kol görüntüsü) olmaz.
        Vector3 sirt = Vector3.ProjectOnPlane(transform.up, on);
        if (sirt.sqrMagnitude < 1e-4f) sirt = Vector3.ProjectOnPlane(Vector3.up, on);
        onKol.rotation = Quaternion.LookRotation(on, sirt) * onCerceve;
        if (ustGorunur)
        {
            Vector3 us = (e - omuz).normalized;
            ustKol.position = e - us * ustBoy;
            ustKol.rotation = Quaternion.LookRotation(us, Vector3.Cross(us, Vector3.Cross(on, us)).sqrMagnitude > 0.001f ? Vector3.up : transform.up) * ustCerceve;
            ustKol.localScale = Vector3.one;
        }
        else
        {
            // Üst kol dirsekte toplanır: kolun ucu kapalı görünür.
            ustKol.position = e;
            ustKol.rotation = onKol.rotation;
            ustKol.localScale = Vector3.one * 0.001f;
        }
    }
}
