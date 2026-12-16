using UnityEngine;

/// <summary>
/// İki ucu bağlı esnek hortum. Sabit boylu, sarkan bir eğridir; üstüne tüp ağı örülür.
/// Başlangıç ve bitişte hortum, bağlantı parçalarının yönünde çıkar; bu yüzden kırılmış görünmez.
/// </summary>
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
[DefaultExecutionOrder(200)]
public class Hortum : MonoBehaviour
{
    [Tooltip("Hortumun çıktığı yer (+Z çıkış yönü).")]
    public Transform bas;
    [Tooltip("Hortumun lüleye girdiği yer (+Z, lüleden hortuma doğru).")]
    public Transform son;
    public float uzunluk = 0.62f;
    public float yaricap = 0.0105f;

    const int Nokta = 14, Kenar = 10, Ara = 3;

    Vector3 p0, p1, p2, p3, e0, e3;
    Quaternion q0, q3;
    Vector3[] koseler, normaller;
    Mesh ag;

    void OnEnable() { Kur(); e0 = Vector3.one * 1e6f; }

    void Kur()
    {
        if (ag != null) return;

        int halka = (Nokta - 1) * Ara + 1;
        koseler = new Vector3[halka * (Kenar + 1)];
        normaller = new Vector3[koseler.Length];
        Vector2[] uv = new Vector2[koseler.Length];
        int[] u = new int[(halka - 1) * Kenar * 6];
        int t = 0;
        for (int i = 0; i < halka; i++)
            for (int k = 0; k <= Kenar; k++)
            {
                uv[i * (Kenar + 1) + k] = new Vector2(k / (float)Kenar, i * uzunluk / halka * 12f);
                if (i == halka - 1 || k == Kenar) continue;
                int a = i * (Kenar + 1) + k, b = a + Kenar + 1;
                u[t++] = a; u[t++] = a + 1; u[t++] = b;
                u[t++] = a + 1; u[t++] = b + 1; u[t++] = b;
            }
        ag = new Mesh();
        ag.name = "Hortum";
        ag.MarkDynamic();
        ag.vertices = koseler;
        ag.normals = normaller;
        ag.uv = uv;
        ag.triangles = u;
        GetComponent<MeshFilter>().sharedMesh = ag;
    }

    void LateUpdate()
    {
        if (bas == null || son == null) return;
        // Uçlar gövdeye göre kıpırdamadıysa eğri de aynıdır.
        Vector3 a = transform.InverseTransformPoint(bas.position), b = transform.InverseTransformPoint(son.position);
        Quaternion qa = Quaternion.Inverse(transform.rotation) * bas.rotation, qb = Quaternion.Inverse(transform.rotation) * son.rotation;
        if ((a - e0).sqrMagnitude < 1e-9f && (b - e3).sqrMagnitude < 1e-9f && Quaternion.Angle(qa, q0) < 0.02f && Quaternion.Angle(qb, q3) < 0.02f) return;
        e0 = a; e3 = b; q0 = qa; q3 = qb;
        Coz();
        Orme();
    }

    /// Hortumun boyu değişmez: uçlardaki kavis, eğrinin uzunluğu tam hortum boyu olacak kadar açılır.
    /// Fizik benzetimi yoktur; bu yüzden titremez, dalgalanmaz.
    void Coz()
    {
        float az = 0.02f, cok = uzunluk * 1.6f;
        for (int i = 0; i < 16; i++)
        {
            float orta = (az + cok) * 0.5f;
            Kavis(orta);
            if (Boy() > uzunluk) cok = orta; else az = orta;
        }
        Kavis(az);
    }

    void Kavis(float h)
    {
        Vector3 sarkma = Vector3.down * (h * 0.12f);
        p0 = bas.position;
        p3 = son.position;
        p1 = p0 + bas.forward * h + sarkma;
        p2 = p3 + son.forward * h + sarkma;
    }

    float Boy()
    {
        float b = 0f;
        Vector3 o = p0;
        for (int i = 1; i <= 16; i++) { Vector3 n = Nok(i / 16f); b += Vector3.Distance(o, n); o = n; }
        return b;
    }

    Vector3 Nok(float t)
    {
        float s = 1f - t;
        return s * s * s * p0 + 3f * s * s * t * p1 + 3f * s * t * t * p2 + t * t * t * p3;
    }

    Vector3 Egri(float t) { return Nok(Mathf.Clamp01(t / (Nokta - 1f))); }

    void Orme()
    {
        int halka = (Nokta - 1) * Ara + 1;
        Vector3 yan = bas.right;
        for (int i = 0; i < halka; i++)
        {
            float t = i / (float)Ara;
            Vector3 m = Egri(t);
            Vector3 yon = (Egri(t + 0.1f) - Egri(t - 0.1f)).normalized;
            if (yon.sqrMagnitude < 0.5f) yon = bas.forward;
            yan = Vector3.ProjectOnPlane(yan, yon).normalized;      // halkalar burulmasın
            if (yan.sqrMagnitude < 0.5f) yan = Vector3.Cross(yon, Vector3.up).normalized;
            Vector3 ust = Vector3.Cross(yon, yan);
            for (int k = 0; k <= Kenar; k++)
            {
                float aci = k * Mathf.PI * 2f / Kenar;
                Vector3 n = yan * Mathf.Cos(aci) + ust * Mathf.Sin(aci);
                int ix = i * (Kenar + 1) + k;
                koseler[ix] = transform.InverseTransformPoint(m + n * yaricap);
                normaller[ix] = transform.InverseTransformDirection(n);
            }
        }
        ag.vertices = koseler;
        ag.normals = normaller;
        ag.RecalculateBounds();
    }

    void OnDestroy() { if (ag != null) Destroy(ag); }
}
