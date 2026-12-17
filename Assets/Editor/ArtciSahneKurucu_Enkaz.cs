// =====================================================================
//  ARTÇI — FİNAL: ENKAZ
//  Yıkılan binanın altında küçük bir boşluk. Gücünü koru, sessizlikte ses ver,
//  yandaki kazazedeyi sakinleştir; ekip enkazı açar ve seni çıkarır.
// =====================================================================

using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

public static partial class ArtciSahneKurucu
{
    const float Cukur = 0.46f;           // ekibin açıklığın önünde kazdığı çukurun derinliği
    const float EnkazOturma = -0.62f;    // oyuncu yerde oturur: gerçek zemin gözden bu kadar aşağıda

    static void EnkazSahnesiniKur()
    {
        KatAyarla(0f, 3f);
        yuzeyler.Clear();
        if (!AssetDatabase.IsValidFolder("Assets/Scenes/Veri")) AssetDatabase.CreateFolder("Assets/Scenes", "Veri");
        disbukeyler.Clear();
        ArtciYapi.DosyaBaslat("Assets/Scenes/Veri/Enkaz_Aglar.asset");
        Transform gBosluk = Grup("--- BOSLUK ---"), gEnkaz = Grup("--- ENKAZ ---"), gDis = Grup("--- DIS CEVRE ---"), gEsya = Grup("--- ESYALAR ---");
        Transform gKisi = Grup("--- KISILER ---"), gEfekt = Grup("--- EFEKTLER ---"), gIsik = Grup("--- ISIKLAR ---");

        Kurulum k = SistemleriKur(4, new Vector3(0f, EnkazOturma + 0.01f, -0.25f), 0f);
        OyunYoneticisi oyun = k.oyun;
        oyun.depremVar = false;
        oyun.tahliyeSuresi = 0f;
        oyun.canEtiketi = "GÜÇ";
        k.hud.uzaklik = 0.85f;
        oyun.tahliyeMesaji = "Enkaz altındasın, ama yaralı değilsin. Sakin ol. Ekip \"SESSİZLİK\" deyince ses ver.";
        oyun.canBitinceMesaji = "Gücün tükendi. Bağırma, ağzını kapat; yalnız sessizlikte düdükle ya da vurarak ses ver.";

        GameObject so = new GameObject("EnkazYoneticisi");
        so.transform.SetParent(k.sistem, false);
        EnkazYoneticisi e = so.AddComponent<EnkazYoneticisi>();
        e.gBez = GorevEkle(k.sistem, "Ağzını ve burnunu bezle kapat", 1, false, "Tozdan korunmak için ağzını kapattın", "Enkaz altında tozu solumamak için ağzını ve burnunu bir bezle kapat.");
        e.gKomsu = GorevEkle(k.sistem, "Duvarın arkasındakine vurarak cevap ver", 1, false, "Yandaki kazazedeyi sakinleştirdin", "Yakınında başka biri varsa duvara vurarak haberleşin; bağırmadan, sırayla ses verin.");
        e.gIsaret = GorevEkle(k.sistem, "Sessizlikte üç kez ses ver", 1, false, "Ekip yerini buldu", "Ekip sessizlik isteyince düdük çal ya da boruya, duvara düzenli vur.");
        oyun.gorevler = new[] { e.gBez, e.gKomsu, e.gIsaret };

        // Vurunca yerinden kalkan toz (kendiliğinden çıkmaz)
        e.vuruTozu = BulutSistemi("VuruTozu", gEfekt, Vector3.zero, BulutMat("EnkazTozu", new Color(0.62f, 0.57f, 0.50f, 1f)), 0.7f, 1.6f, 0.05f, 0.2f, 0.05f, 0.14f, 2.4f, 0f, 0.28f, 80);
        inceKirik = true;
        EnkazBosluk(e, gBosluk);
        EnkazEsya(e, gEsya);
        inceKirik = false;
        EnkazDisi(gEnkaz);
        EnkazCevre(e, gDis);

        // ---------------- Kişiler ----------------
        e.itfaiyeci = InsanKoy("Fire_Male_01", "Kurtarma ekibi", new Vector3(0.20f, -Cukur, 2.06f), 180f, gKisi);
        e.kurtarmaci = e.itfaiyeci.gameObject.AddComponent<KurtarmaciBeden>();
        e.kurtarmaciYeri = Bos("KurtarmaciYeri", gKisi, new Vector3(0.20f, -Cukur, 2.06f), Quaternion.Euler(0f, 180f, 0f));
        e.itfaiyeci2 = InsanKoy("Fire_Female_03", "Kurtarma ekibi", new Vector3(-3.4f, 0f, 5.2f), 160f, gKisi);
        e.saglikci = InsanKoy("Medical_Female_03", "Sağlık görevlisi", new Vector3(3.2f, 0f, 9.2f), 200f, gKisi);
        e.komsu = InsanKoy("Female_Adult_14", "Nurten", new Vector3(1.9f, 0f, 9.4f), 200f, gKisi);
        InsanKoy("Male_Adult_04", "", new Vector3(-4.6f, 0f, 14.4f), 180f, gKisi);
        InsanKoy("Female_Adult_01", "", new Vector3(-3.8f, 0f, 14.8f), 185f, gKisi);
        InsanKoy("Male_Adult_16", "", new Vector3(5.2f, 0f, 14.6f), 170f, gKisi);
        // Görünmeyen ses sahipleri: konuşma balonu duvarın önünde belirsin
        e.ekipSesi = InsanKoy("Fire_Male_01", "Dışarıdaki ses", new Vector3(0.12f, -1.06f, 0.92f), 180f, gKisi);
        e.komsuSesi = InsanKoy("Female_Adult_14", "Duvarın arkası", new Vector3(-0.66f, -1.22f, 0.12f), 90f, gKisi);
        foreach (Insan i in new[] { e.ekipSesi, e.komsuSesi, e.itfaiyeci }) Object.DestroyImmediate(i.GetComponent<CapsuleCollider>());

        e.disariNoktasi = Bos("DisariNoktasi", gDis, new Vector3(0.6f, 0.02f, 7.3f), Quaternion.Euler(0f, 12f, 0f));
        e.kurtarmaSesNoktasi = Bos("EkipSesNoktasi", gDis, new Vector3(0.3f, 1.2f, 2.6f), Quaternion.identity);
        GameObject el = new GameObject("UzatilanEl");
        el.transform.SetParent(gKisi, false);
        el.transform.position = new Vector3(0.08f, 0.50f, 0.42f);
        BoxCollider eb = el.AddComponent<BoxCollider>();
        eb.size = new Vector3(0.6f, 0.7f, 0.5f);
        EtkilesimNesnesi ee = Etkilesim(el, "İtfaiyecinin elini tut", false, true);
        Bagla(ee, e.ElTut);
        etkilesimler.Remove(ee);        // VR'da seçilmez; aşağıdaki tutamakla gerçekten kavranır
        e.elNoktasi = el;
        Transform et = Bos("ElTutamagi", el.transform, Vector3.zero, Quaternion.identity);
        e.elTutamagi = TutamakYap(et.gameObject, Vector3.zero, new Vector3(0.22f, 0.22f, 0.24f));
        e.elTutamagi.enFazlaMesafe = 0.20f;

        // ---------------- Toz ----------------
        Material tm = BulutMat("EnkazTozu", new Color(0.62f, 0.57f, 0.50f, 1f));
        e.tozEfekti = BulutSistemi("Toz", gEfekt, new Vector3(0.05f, 1.0f, 0.35f), tm, 3f, 5f, 0.03f, 0.12f, 0.07f, 0.18f, 2.2f, 5f, 0.08f, 40);
        e.tozEfekti.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        e.artciTozu = BulutSistemi("ArtciTozu", gEfekt, new Vector3(0f, 1.0f, 0.3f), tm, 2f, 4f, 0.2f, 0.5f, 0.08f, 0.22f, 2.6f, 26f, 0.20f, 120);
        e.artciTozu.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        var am = e.artciTozu.main; am.loop = false; am.duration = 4f;
        foreach (ParticleSystem p in new[] { e.tozEfekti, e.artciTozu }) { var sh = p.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(0.9f, 0.9f, 0.05f); }
        // Işık huzmesinde asılı toz zerreleri
        ParticleSystem ze = BulutSistemi("Zerreler", gEfekt, new Vector3(0.22f, 0.62f, 0.22f), tm, 5f, 9f, 0.004f, 0.02f, 0.003f, 0.008f, 1.1f, 9f, 0.75f, 90);
        var zs = ze.shape; zs.shapeType = ParticleSystemShapeType.Box; zs.scale = new Vector3(0.5f, 0.5f, 0.35f);
        var zm = ze.main; zm.playOnAwake = true; zm.prewarm = true;
        DepremiBagla(k);
        EllerKur(k.sistem);

        // ---------------- Işık ----------------
        GunduzIsigi(gIsik, 196f);
        Light dolgu = IcIsik("DolguIsigi", new Vector3(0.20f, 0.78f, 0.15f), gIsik, new Color(0.80f, 0.78f, 0.74f), 2.2f, 0.34f, false);
        dolgu.lightmapBakeType = LightmapBakeType.Mixed;
        Light huzme = IcIsik("Huzme", new Vector3(0.63f, EnkazTavan(0.63f, 0.2f) - 0.035f, 0.2f), gIsik, new Color(1f, 0.90f, 0.74f), 3f, 4.2f, false);
        huzme.type = LightType.Spot;
        huzme.transform.LookAt(new Vector3(-0.12f, 0.0f, 0.26f));
        huzme.spotAngle = 30f; huzme.innerSpotAngle = 10f;
        huzme.lightmapBakeType = LightmapBakeType.Realtime;
        huzme.shadows = LightShadows.Soft;
        Light kl = IcIsik("KurtarmaIsigi", new Vector3(0.26f, 0.62f, 1.22f), gIsik, new Color(1f, 0.95f, 0.86f), 2.4f, 0.55f, false);
        kl.lightmapBakeType = LightmapBakeType.Realtime; kl.shadows = LightShadows.None;
        e.kurtarmaIsigi = kl;
        Light fe = IcIsik("ItfaiyeciFeneri", new Vector3(0.34f, 0.70f, 1.75f), gIsik, new Color(0.95f, 0.98f, 1f), 5f, 2.6f, false);
        fe.type = LightType.Spot;
        fe.transform.LookAt(new Vector3(0f, 0.45f, 0f));
        fe.spotAngle = 48f; fe.innerSpotAngle = 20f;
        fe.lightmapBakeType = LightmapBakeType.Realtime; fe.shadows = LightShadows.Soft;
        e.fener = fe;
        e.kurtarmaci.fener = fe;       // bareti izler
        YansimaKur("Yansima_Bosluk", new Vector3(-0.75f, 0f, -0.75f), new Vector3(0.8f, 1.3f, 1.1f), 1f, gIsik);
        SondaHacmi(gIsik, "SondaHacmi_Bosluk", new Vector3(0f, 0.8f, 0.1f), new Vector3(3f, 2f, 3.2f), 0, 0);
        SondaHacmi(gIsik, "SondaHacmi_On", new Vector3(0f, 2f, 8f), new Vector3(20f, 5f, 14f), 1, 2);
        SondaHacmi(gIsik, "SondaHacmi_Dis", new Vector3(0f, 9f, 5f), new Vector3(110f, 20f, 90f), 2, 3);
        PozlamaHacmi("Pozlama_Bosluk", new Vector3(-1.5f, -0.8f, -1.3f), new Vector3(1.5f, 1.8f, 1.3f), 1.05f, 0.8f, gIsik);
        IsikHaritasiAyari();
    }

    // ---------------------------------------------------------------- Kırık beton
    static float Gur(Vector3 p, float f, int t)
    {
        return (Mathf.PerlinNoise(p.x * f + 13.1f * t + 50f, p.y * f + 7.7f + 50f) + Mathf.PerlinNoise(p.y * f + 3.3f * t + 50f, p.z * f + 19.2f + 50f) + Mathf.PerlinNoise(p.z * f + 5.9f * t + 50f, p.x * f + 31.4f + 50f)) / 1.5f - 1f;
    }

    /// Kenarları kırılmış, yüzeyi pürüzlü beton/duvar parçası. ust: üst yüzün (varsa) kaplaması.
    /// Boşluğun içindeki (yakından görülen) parçalar daha ince bölünür.
    static bool inceKirik;

    static void KirikBeton(ArtciYapi y, Material m, Material ust, Vector3 c, Vector3 b, Quaternion q, int tohum, float kirik = 0.10f)
    {
        Vector3 h = b * 0.5f;
        float enk = Mathf.Min(b.x, Mathf.Min(b.y, b.z)), eb = Mathf.Max(b.x, Mathf.Max(b.y, b.z));
        bool kucuk = eb < 0.42f && enk > eb * 0.3f;
        System.Func<Vector3, Vector3> nokta = u =>
        {
            Vector3 p = Vector3.Scale(u, h);
            if (inceKirik && kucuk)
            {
                // Küçük moloz: köşeleri yenmiş, düzensiz taş parçası
                Vector3 g0 = u * 1.3f + Vector3.one * (tohum % 97) * 0.37f;
                Vector3 yuvar = Vector3.Scale(u.normalized * 1.18f, h);
                p = Vector3.Lerp(p, yuvar, 0.42f + 0.25f * Gur(g0, 0.8f, 3));
                return c + q * (p * (1f + 0.34f * Gur(g0, 0.9f, 1) + 0.16f * Gur(g0, 2.3f, 5) + 0.07f * Gur(g0, 5.1f, 8)));
            }
            // Kenara yaklaştıkça kırık derinleşir; büyük yüzeyler düz kalır.
            int enc = h.x <= h.y && h.x <= h.z ? 0 : h.y <= h.z ? 1 : 2;
            for (int a = 0; a < 3; a++)
            {
                if (a == enc) { p[a] += Gur(p, 5f, tohum + a) * enk * 0.06f; continue; }
                float yakin = Mathf.Clamp01((Mathf.Abs(u[a]) - 0.5f) * 2f);
                p[a] += (Gur(p, 3.1f, tohum + a * 3) * 0.9f + Gur(p, 9f, tohum + a * 5) * 0.45f) * Mathf.Min(kirik * 1.6f, h[a] * 0.5f) * yakin;
            }
            int kose = 0;
            for (int a = 0; a < 3; a++) if (Mathf.Abs(u[a]) > 0.99f) kose++;
            if (kose > 1) p *= 1f - 0.05f * kose * Mathf.Clamp01(0.5f + Gur(p, 4f, tohum + 9));
            return c + q * p;
        };
        for (int eks = 0; eks < 3; eks++)
        {
            int a = (eks + 1) % 3, d = (eks + 2) % 3;
            int na = Mathf.Clamp(Mathf.RoundToInt(b[a] / 0.16f), 2, 9), nd = Mathf.Clamp(Mathf.RoundToInt(b[d] / 0.16f), 2, 9);
            if (inceKirik)
            {
                if (kucuk) na = nd = eb < 0.06f ? 3 : eb < 0.16f ? 4 : 6;
                else { na = Mathf.Clamp(Mathf.RoundToInt(b[a] / 0.07f), 2, 24); nd = Mathf.Clamp(Mathf.RoundToInt(b[d] / 0.07f), 2, 24); }
            }
            for (int s = -1; s <= 1; s += 2)
                for (int i = 0; i < na; i++)
                    for (int j = 0; j < nd; j++)
                    {
                        Vector3[] v = new Vector3[4];
                        for (int w = 0; w < 4; w++)
                        {
                            Vector3 u = Vector3.zero;
                            u[eks] = s; u[a] = -1f + 2f * (i + (w == 1 || w == 2 ? 1 : 0)) / na; u[d] = -1f + 2f * (j + (w >= 2 ? 1 : 0)) / nd;
                            v[w] = nokta(u);
                        }
                        Vector3 yon = Vector3.zero; yon[eks] = s;
                        Vector3 n = Vector3.Cross(v[1] - v[0], v[2] - v[0]).normalized;
                        if (Vector3.Dot(n, q * yon) < 0f) n = -n;
                        y.Dortgen(ust != null && eks == 1 && s == 1 ? ust : m, v[0], v[1], v[2], v[3], n);
                    }
        }
    }

    static Material PasliDemir() { return Yuzey("PasliDemir", "Doku_Stucco", 0.5f, new Color(0.30f, 0.16f, 0.09f), 1f, 0.5f); }

    /// Betondan çıkan bükülmüş inşaat demirleri.
    static void Filizler(ArtciYapi y, Vector3 c, Quaternion q, Vector3 b, int adet, int tohum)
    {
        System.Random r = new System.Random(tohum);
        for (int i = 0; i < adet; i++)
        {
            float s = r.NextDouble() < 0.5 ? -1f : 1f, z = Mathf.Lerp(-0.45f, 0.45f, (i + 0.5f) / adet) * b.z, u = 0.18f + (float)r.NextDouble() * 0.45f;
            Vector3 p0 = new Vector3(s * (b.x * 0.5f - 0.08f), 0f, z), p1 = p0 + new Vector3(s * (0.10f + u * 0.5f), ((float)r.NextDouble() - 0.5f) * 0.1f, 0f), p2 = p1 + new Vector3(s * u * 0.4f, -u * (0.2f + (float)r.NextDouble() * 0.7f), ((float)r.NextDouble() - 0.5f) * u);
            y.Boru(PasliDemir(), 0.0065f, 6, ArtciYapi.Yuvarla(0.06f, c + q * p0, c + q * p1, c + q * p2));
        }
    }

    // ---------------------------------------------------------------- Boşluk
    /// Çöken döşemenin alt yüzü: oyuncunun başının hemen üstünde, ayak ucuna ve sola doğru alçalır.
    static float EnkazTavan(float x, float z) { return 1.33f - 0.55f * (z + 0.25f) + 0.26f * x; }
    static readonly Quaternion TavanEgimi = Quaternion.FromToRotation(Vector3.up, new Vector3(-0.26f, 1f, 0.55f).normalized);

    static void EnkazBosluk(EnkazYoneticisi e, Transform g)
    {
        Material tozlu = Yuzey("EnkazTozluBeton", "Doku_KirikBeton", 0.6f, new Color(0.50f, 0.485f, 0.46f), 1.2f, 0.35f), moloz = Yuzey("EnkazMoloz", "Doku_KirikBeton", 0.75f, new Color(0.40f, 0.385f, 0.36f), 1.4f, 0.25f);
        Material boya = Yuzey("EnkazBoyali", "Doku_Beton", 1.7f, new Color(0.50f, 0.58f, 0.50f), 1.2f, 0.4f), parke = Yuzey("EnkazParke", "Doku_Laminat", 1.4f, new Color(0.50f, 0.42f, 0.33f), 1f, 0.4f), tugla = Yuzey("EnkazTugla", "Doku_KirikBeton", 0.45f, new Color(0.36f, 0.215f, 0.16f), 1.2f, 0.3f);
        Material ahsap = Yuzey("EnkazAhsap", "Doku_Laminat", 1.1f, new Color(0.36f, 0.25f, 0.16f), 1f, 0.45f);

        // Dış kabuk: boşluğu saran, ışık sızdırmayan moloz yüzeyi. Önde, sağa yakın dar bir açıklık kalır.
        Vector3 orta = new Vector3(0.03f, 0.5f, 0.16f);
        System.Func<float, float, Vector3> kab = (aci, v) =>
        {
            float s = Mathf.Sin(aci), c = Mathf.Cos(aci);
            float r = 1f / Mathf.Pow(Mathf.Pow(Mathf.Abs(s) / 0.74f, 4f) + Mathf.Pow(Mathf.Abs(c) / 0.92f, 4f), 0.25f);
            float dar = v < 0.62f ? 1f : Mathf.Cos((v - 0.62f) / 0.38f * Mathf.PI * 0.5f);
            float x = orta.x + s * r * dar, z = orta.z + c * r * dar, ust = Mathf.Max(0.52f, EnkazTavan(x, z) + 0.10f);
            Vector3 p = new Vector3(x, v < 0.62f ? v / 0.62f * ust : ust, z);
            float g0 = Mathf.Max(-0.02f, Gur(p, 1.9f, 4) * 0.08f + Gur(p, 5f, 7) * 0.05f + Gur(p, 13f, 11) * 0.025f);
            return p + new Vector3(s * dar, v > 0.55f ? 0.8f : 0f, c * dar) * (g0 * Mathf.Clamp01(v * 8f));
        };
        ArtciYapi kb = new ArtciYapi("Kabuk", g, true);
        const float A0 = -8f * Mathf.Deg2Rad, A1 = 30f * Mathf.Deg2Rad;       // açıklık
        System.Action<float, float, float, float, int, int, bool> izg = (v0, v1, a0, a1, nv, na, kapali) =>
        {
            Vector3[,] p = new Vector3[nv + 1, kapali ? na : na + 1];
            for (int i = 0; i <= nv; i++)
                for (int j = 0; j < p.GetLength(1); j++) p[i, j] = kab(Mathf.Lerp(a0, a1, j / (float)na), Mathf.Lerp(v0, v1, i / (float)nv));
            Vector3 n = Vector3.Cross(p[1, 0] - p[0, 0], p[0, 1] - p[0, 0]), ic = orta - p[0, 0];
            kb.Izgara(moloz, p, kapali, Vector2.one, Vector3.Dot(n, ic) < 0f);
        };
        izg(0f, 0.60f, A1, 2f * Mathf.PI + A0, 20, 110, false);
        izg(0.60f, 1f, 0f, 2f * Mathf.PI, 16, 128, true);
        izg(0f, 0.12f, A0, A1, 3, 16, false);
        kb.Dortgen(tozlu, new Vector3(-1.0f, 0f, -0.95f), new Vector3(1.0f, 0f, -0.95f), new Vector3(1.0f, 0f, 1.25f), new Vector3(-1.0f, 0f, 1.25f), Vector3.up);
        kb.Bitir();

        // Çöken döşeme: ayrı nesne, artçıda birkaç santim iner.
        Vector3 dm = new Vector3(0.06f, EnkazTavan(0.06f, 0.14f), 0.14f) + TavanEgimi * Vector3.up * 0.085f;
        Transform tk = Bos("CokenDoseme", g, dm, TavanEgimi);
        ArtciYapi dk = new ArtciYapi("Doseme", tk, true);
        KirikBeton(dk, Yuzey("EnkazDosemeAlti", "Doku_DosemeAlti", 1.3f, new Color(0.50f, 0.487f, 0.46f), 0.75f, 0.5f), null, Vector3.zero, new Vector3(1.42f, 0.15f, 1.98f), Quaternion.identity, 3, 0.07f);
        // Sıvası dökülmüş yerden görünen donatı
        for (int i = 0; i < 6; i++) dk.Boru(PasliDemir(), 0.006f, 6, new Vector3(-0.52f + i * 0.13f, -0.079f, 0.34f), new Vector3(-0.51f + i * 0.13f, -0.084f, 0.62f), new Vector3(-0.50f + i * 0.13f, -0.079f, 0.96f));
        for (int i = 0; i < 3; i++) dk.Boru(PasliDemir(), 0.005f, 6, new Vector3(-0.58f, -0.090f, 0.42f + i * 0.17f), new Vector3(0.22f, -0.090f, 0.43f + i * 0.17f));
        Filizler(dk, Vector3.zero, Quaternion.identity, new Vector3(1.42f, 0.15f, 1.98f), 7, 3);
        dk.Bitir();
        GameObjectUtility.SetStaticEditorFlags(dk.kok, StaticEditorFlags.ContributeGI | StaticEditorFlags.ReflectionProbeStatic);   // hareket eder: toplu çizime girmez
        e.tavan = tk;

        // Görünen parçalar
        ArtciYapi y = new ArtciYapi("BoslukParcalari", g, false);
        System.Action<Material, Material, Vector3, Vector3, Vector3, int, int> kp = (m, ust, c, b, aci, t, demir) =>
        {
            Quaternion q = Quaternion.Euler(aci);
            KirikBeton(y, m, ust, c, b, q, t, 0.06f);
            if (demir > 0) Filizler(y, c, q, b, demir, t);
        };
        kp(boya, null, new Vector3(-0.70f, 0.50f, 0.02f), new Vector3(0.12f, 1.02f, 1.0f), new Vector3(0f, 2f, -5f), 11, 0);          // solda boyalı ara duvar: arkasında komşu var
        kp(tozlu, null, new Vector3(0.76f, 0.40f, 0.52f), new Vector3(0.24f, 1.05f, 0.24f), new Vector3(24f, 14f, 9f), 8, 5);         // sağda kırılmış kolon
        kp(tozlu, parke, new Vector3(0.02f, 0.62f, -0.82f), new Vector3(1.35f, 0.13f, 1.25f), new Vector3(74f, 5f, 4f), 17, 4);       // arkada dik duran parkeli döşeme
        kp(tugla, null, new Vector3(-0.50f, 0.09f, -0.52f), new Vector3(0.30f, 0.18f, 0.18f), new Vector3(8f, 35f, 12f), 12, 0);
        kp(tugla, null, new Vector3(0.47f, 0.08f, -0.56f), new Vector3(0.28f, 0.16f, 0.17f), new Vector3(-6f, -25f, 4f), 14, 0);
        kp(tozlu, null, new Vector3(0.50f, 0.10f, 0.48f), new Vector3(0.30f, 0.20f, 0.26f), new Vector3(0f, 20f, 3f), 21, 2);         // düdüğün durduğu blok
        kp(tozlu, null, new Vector3(0.24f, 0.05f, 1.00f), new Vector3(0.62f, 0.18f, 0.30f), new Vector3(-4f, 6f, 3f), 24, 2);         // açıklığın eşiği

        // Ezilmiş masa: döşemenin sol ön köşesini tutuyor
        float tx = -0.36f, tz = 0.62f;
        KirikBeton(y, ahsap, ahsap, new Vector3(tx, EnkazTavan(tx, tz) - 0.03f, tz), new Vector3(0.66f, 0.030f, 0.62f), TavanEgimi * Quaternion.Euler(3f, 8f, 0f), 61, 0.012f);
        foreach (float ax in new[] { -0.62f, -0.10f })
            foreach (float az in new[] { 0.38f, 0.86f })
            {
                if (ax > -0.3f && az < 0.5f) continue;       // dördüncü ayak kopmuş: açıklığın önü kapanmasın
                float ust = EnkazTavan(ax, az) - 0.05f;
                y.Boru(Duz("MasaAyagi", new Color(0.10f, 0.10f, 0.11f), 0.5f), 0.016f, 10, ArtciYapi.Yuvarla(0.05f, new Vector3(ax, ust, az), new Vector3(ax + 0.07f * Mathf.Sign(ax + 0.3f), ust * 0.5f, az - 0.05f), new Vector3(ax + 0.01f, 0.01f, az + 0.02f)));
            }
        // Devrilmiş dolap: sağ arkada, kapağı açılmış
        KirikBeton(y, ahsap, null, new Vector3(0.70f, 0.30f, -0.34f), new Vector3(0.26f, 0.58f, 0.80f), Quaternion.Euler(0f, -4f, 7f), 63, 0.010f);
        KirikBeton(y, ahsap, null, new Vector3(0.53f, 0.17f, -0.30f), new Vector3(0.020f, 0.32f, 0.44f), Quaternion.Euler(0f, -12f, 24f), 64, 0.008f);

        System.Random r = new System.Random(31);
        for (int i = 0; i < 150; i++)
        {
            float a = (float)r.NextDouble() * Mathf.PI * 2f, d = 0.40f + (float)r.NextDouble() * 0.36f, s = 0.016f + (float)(r.NextDouble() * r.NextDouble()) * 0.075f;
            float px = Mathf.Sin(a) * d * 0.95f, pz = Mathf.Cos(a) * d * 1.15f + 0.12f;
            KirikBeton(y, i % 6 == 0 ? tugla : tozlu, null, new Vector3(px, s * 0.35f, pz), new Vector3(s * 1.5f, s, s * 1.2f),
                Quaternion.Euler((float)r.NextDouble() * 50f, (float)r.NextDouble() * 360f, (float)r.NextDouble() * 50f), 40 + i, s * 0.4f);
        }
        // Duvarlara sıkışmış molozlar
        for (int i = 0; i < 230; i++)
        {
            float a = (float)r.NextDouble() * Mathf.PI * 2f, v = 0.03f + (float)r.NextDouble() * 0.60f, s = 0.07f + (float)(r.NextDouble() * r.NextDouble()) * 0.20f, son = a * Mathf.Rad2Deg;
            if (son > 180f) son -= 360f;
            if (son > -16f && son < 38f && v > 0.08f) continue;
            Vector3 p = kab(a, v);
            p += new Vector3(p.x - orta.x, 0f, p.z - orta.z).normalized * s * 0.22f;
            KirikBeton(y, i % 9 == 0 ? tugla : tozlu, null, p, new Vector3(s * (1.1f + (float)r.NextDouble() * 0.9f), s * 0.75f, s), Quaternion.Euler((float)r.NextDouble() * 80f, (float)r.NextDouble() * 360f, (float)r.NextDouble() * 80f), 700 + i, s * 0.3f);
        }
        // Tavandan sarkan kablolar
        System.Func<float, float, float, Vector3> tv = (x, z, asagi) => new Vector3(x, EnkazTavan(x, z) - asagi, z);
        y.Boru(Duz("Kablo", new Color(0.06f, 0.06f, 0.07f), 0.4f), 0.004f, 6, ArtciYapi.Yuvarla(0.06f, tv(-0.46f, 0.10f, -0.02f), tv(-0.43f, 0.13f, 0.22f), tv(-0.51f, 0.20f, 0.34f), tv(-0.46f, 0.23f, 0.43f)));
        y.Boru(Duz("KabloMavi", new Color(0.06f, 0.14f, 0.34f), 0.4f), 0.003f, 6, ArtciYapi.Yuvarla(0.06f, tv(-0.44f, 0.08f, -0.02f), tv(-0.47f, 0.10f, 0.16f), tv(-0.40f, 0.18f, 0.27f)));
        y.Bitir(true);

        // Evden kalanlar: kol mesafesinde, devrilmiş
        GameObject yas = EkModel("Yastiklar", "Model_Yastiklar", new Vector3(-0.30f, 0.02f, -0.50f), 25f, g);
        if (yas != null) yas.transform.localScale = new Vector3(0.75f, 0.5f, 0.75f);
        EkModel("Kitaplar", "Model_Kitaplar", new Vector3(0.30f, 0.0f, -0.44f), 35f, g);
        GameObject sa = EkModel("CalarSaat", "Model_CalarSaat", new Vector3(0.44f, 0.05f, 0.12f), 200f, g);
        if (sa != null) sa.transform.rotation = Quaternion.Euler(80f, 20f, 0f);

        // Işık sızan çatlak: döşemenin sağ kenarı ile duvar arası
        Material isik = Duz("CatlakIsigi", new Color(1f, 0.95f, 0.86f), 0f);
        Parlat(isik, new Color(1f, 0.90f, 0.74f) * 2.6f);
        ArtciYapi ck = new ArtciYapi("Catlaklar", g, false);
        for (int i = 0; i < 9; i++)
        {
            if (i == 4) continue;
            float bx = 0.655f, z0 = 0.02f + i * 0.045f, z1 = z0 + 0.047f, k0 = 0.002f + 0.008f * Mathf.PerlinNoise(i * 0.8f, 3f), k1 = 0.002f + 0.008f * Mathf.PerlinNoise((i + 1) * 0.8f, 3f);
            ck.Dortgen(isik, new Vector3(bx, EnkazTavan(bx, z0) - 0.02f - k0, z0), new Vector3(bx, EnkazTavan(bx, z1) - 0.02f - k1, z1), new Vector3(bx + 0.01f, EnkazTavan(bx, z1) - 0.02f + k1, z1), new Vector3(bx + 0.01f, EnkazTavan(bx, z0) - 0.02f + k0, z0), new Vector3(-1f, -0.4f, 0f).normalized);
        }
        ck.Bitir(true, false);

        // Çarpışma: eşyalar durur, oyuncu ortada oturur
        ArtciYapi cp = new ArtciYapi("BoslukCarpisma", g, false);
        cp.Carpisma(new Vector3(0f, EnkazOturma - 0.05f, -0.25f), new Vector3(0.7f, 0.1f, 0.7f));
        cp.Carpisma(new Vector3(0f, -0.05f, 0.75f), new Vector3(2f, 0.1f, 1.4f));
        cp.Carpisma(new Vector3(0f, -0.05f, -0.95f), new Vector3(2f, 0.1f, 0.8f));
        foreach (float x in new[] { -0.75f, 0.75f }) cp.Carpisma(new Vector3(x, -0.05f, -0.2f), new Vector3(0.9f, 0.1f, 0.9f));
        cp.Carpisma(new Vector3(0.50f, 0.10f, 0.48f), new Vector3(0.30f, 0.20f, 0.26f));
        foreach (float x in new[] { -0.80f, 0.82f }) cp.Carpisma(new Vector3(x, 0.7f, 0f), new Vector3(0.2f, 1.6f, 2.4f));
        cp.Carpisma(new Vector3(0f, 0.7f, -0.88f), new Vector3(2f, 1.6f, 0.2f));
        cp.Bitir();

        // Artçıda tavandan dökülen çakıllar
        e.cakillar = new Rigidbody[14];
        for (int i = 0; i < e.cakillar.Length; i++)
        {
            float s = 0.018f + (float)r.NextDouble() * 0.03f, x = -0.40f + 0.82f * (float)r.NextDouble(), z = 0.02f + 0.6f * (float)r.NextDouble();
            Transform t = Bos("Cakil_" + i, g, new Vector3(x, EnkazTavan(x, z) - 0.06f, z), Quaternion.Euler(i * 40f, i * 73f, 0f));
            ArtciYapi cy = new ArtciYapi("Ag", t, false);
            KirikBeton(cy, i % 4 == 0 ? tugla : tozlu, null, Vector3.zero, new Vector3(s * 1.4f, s, s * 1.1f), Quaternion.identity, 900 + i, s * 0.3f);
            cy.Bitir(true);
            t.gameObject.AddComponent<BoxCollider>().size = new Vector3(s * 1.3f, s * 0.9f, s);
            Rigidbody rb = t.gameObject.AddComponent<Rigidbody>();
            rb.mass = 0.05f;
            rb.isKinematic = true;
            t.gameObject.SetActive(false);
            e.cakillar[i] = rb;
        }

        // Açıklığı kapatan taşlar: itfaiyeci üstten başlayarak teker teker, iki eliyle çeker. x, y, genişlik, yükseklik, derinlik
        float[,] tv2 = {
            { 0.20f, 0.665f, 0.25f, 0.17f, 0.22f }, { -0.03f, 0.655f, 0.25f, 0.19f, 0.21f }, { 0.42f, 0.650f, 0.24f, 0.20f, 0.22f },
            { 0.35f, 0.480f, 0.31f, 0.21f, 0.23f }, { 0.04f, 0.485f, 0.33f, 0.20f, 0.22f }, { 0.20f, 0.310f, 0.24f, 0.21f, 0.23f }, { -0.03f, 0.315f, 0.24f, 0.20f, 0.21f }, { 0.42f, 0.305f, 0.24f, 0.21f, 0.22f } };
        // Yana bırakılan yerler: solunda ve sağında iki küçük yığın
        Vector3[] yb = { new Vector3(-0.34f, 0.08f - Cukur, 1.66f), new Vector3(-0.37f, 0.09f - Cukur, 1.90f), new Vector3(0.75f, 0.09f - Cukur, 1.66f), new Vector3(0.79f, 0.10f - Cukur, 1.91f), new Vector3(-0.35f, 0.27f - Cukur, 1.75f), new Vector3(0.74f, 0.28f - Cukur, 1.76f), new Vector3(-0.60f, 0.10f - Cukur, 1.74f), new Vector3(0.99f, 0.10f - Cukur, 1.76f) };
        int nt = tv2.GetLength(0);
        e.taslar = new Transform[nt]; e.tasBoyu = new Vector3[nt]; e.tasYeri = yb;
        for (int i = 0; i < nt; i++)
        {
            Vector3 b0 = new Vector3(tv2[i, 2], tv2[i, 3], tv2[i, 4]);
            Transform t = Bos("AciklikTasi_" + (i + 1), g, new Vector3(tv2[i, 0], tv2[i, 1], 1.14f + (i % 3) * 0.02f), Quaternion.Euler((i * 37 % 11) - 5f, (i * 53 % 17) - 8f, (i * 29 % 9) - 4f));
            ArtciYapi ky = new ArtciYapi("Ag", t, false);
            KirikBeton(ky, i % 4 == 1 ? tugla : tozlu, null, Vector3.zero, b0 * 1.16f, Quaternion.identity, 70 + i * 3, 0.05f);
            if (i % 3 == 0) Filizler(ky, Vector3.zero, Quaternion.identity, b0 * 0.9f, 1, 90 + i);
            ky.Bitir(true);
            e.taslar[i] = t; e.tasBoyu[i] = b0;
        }
        // Yerinde kalan eşik: en alttaki iki parça
        ArtciYapi es = new ArtciYapi("AciklikEsigi", g, false);
        KirikBeton(es, tozlu, null, new Vector3(0.06f, 0.13f, 1.16f), new Vector3(0.36f, 0.20f, 0.26f), Quaternion.Euler(0f, -6f, 3f), 131, 0.05f);
        KirikBeton(es, tugla, null, new Vector3(0.38f, 0.12f, 1.17f), new Vector3(0.36f, 0.19f, 0.26f), Quaternion.Euler(2f, 7f, -3f), 134, 0.05f);
        es.Carpisma(new Vector3(0.22f, 0.10f, 1.12f), new Vector3(0.8f, 0.22f, 0.34f));
        es.Bitir();
        // Taşlar oynarken dökülen küçük parçalar
        e.kirintilar = new Rigidbody[24];
        for (int i = 0; i < e.kirintilar.Length; i++)
        {
            float s = 0.014f + 0.020f * (float)r.NextDouble();
            Transform t = Bos("Kirinti_" + i, g, new Vector3(0.2f, 0.4f, 1.1f), Quaternion.Euler(i * 40f, i * 73f, 0f));
            ArtciYapi cy = new ArtciYapi("Ag", t, false);
            KirikBeton(cy, i % 4 == 0 ? tugla : tozlu, null, Vector3.zero, new Vector3(s * 1.4f, s, s * 1.1f), Quaternion.identity, 1000 + i, s * 0.3f);
            cy.Bitir(true);
            t.gameObject.AddComponent<BoxCollider>().size = new Vector3(s * 1.3f, s * 0.9f, s);
            Rigidbody rb = t.gameObject.AddComponent<Rigidbody>();
            rb.mass = 0.05f; rb.isKinematic = true;
            t.gameObject.SetActive(false);
            e.kirintilar[i] = rb;
        }

        // Açıklıktan dışarı uzanan dar geçit
        ArtciYapi tn = new ArtciYapi("Tunel", g, false);
        KirikBeton(tn, tozlu, null, new Vector3(0.22f, 1.30f, 1.66f), new Vector3(2.7f, 0.56f, 1.15f), Quaternion.Euler(-8f, 2f, -3f), 101);
        KirikBeton(tn, tozlu, null, new Vector3(-1.14f, 0.50f, 1.66f), new Vector3(0.80f, 1.35f, 1.0f), Quaternion.Euler(0f, 6f, 3f), 103);
        KirikBeton(tn, tozlu, null, new Vector3(1.56f, 0.50f, 1.66f), new Vector3(0.80f, 1.35f, 1.0f), Quaternion.Euler(0f, -5f, -4f), 105);
        // Kazılmış çukur: toprak zemin ve moloz kenarlar
        tn.Dortgen(moloz, new Vector3(-0.95f, -Cukur, 1.2f), new Vector3(1.35f, -Cukur, 1.2f), new Vector3(1.35f, -Cukur, 2.95f), new Vector3(-0.95f, -Cukur, 2.95f), Vector3.up);
        KirikBeton(tn, tozlu, null, new Vector3(0.22f, -0.26f, 1.22f), new Vector3(2.2f, 0.52f, 0.16f), Quaternion.Euler(4f, 0f, 0f), 107);
        KirikBeton(tn, moloz, null, new Vector3(-0.88f, -0.25f, 2.1f), new Vector3(0.22f, 0.50f, 1.8f), Quaternion.Euler(0f, 0f, 6f), 111);
        KirikBeton(tn, moloz, null, new Vector3(1.28f, -0.25f, 2.1f), new Vector3(0.22f, 0.50f, 1.8f), Quaternion.Euler(0f, 0f, -6f), 113);
        KirikBeton(tn, moloz, null, new Vector3(0.2f, -0.25f, 2.90f), new Vector3(2.3f, 0.50f, 0.22f), Quaternion.Euler(-10f, 0f, 0f), 117);
        tn.Bitir();
    }

    // ---------------------------------------------------------------- Kullanılabilir eşyalar
    static void EnkazEsya(EnkazYoneticisi e, Transform g)
    {
        ElAleti dd = DudukKur(new Vector3(0.48f, 0.23f, 0.44f), 215f, g);
        dd.transform.Find("TutmaNoktasi").localRotation = Quaternion.Euler(40f, 0f, 0f);     // VR: kumandanın kavrama ekseni boyunca, ağızlık başparmak yanında

        // Kalorifer borusu: sağ duvar boyunca, bükülmüş
        Material br = Yuzey("KaloriferBorusu", "Doku_Siva", 0.5f, new Color(0.52f, 0.49f, 0.43f), 0.6f, 0.5f);
        Transform bk = Bos("KaloriferBorusu", g, new Vector3(0.58f, 0.72f, 0f), Quaternion.identity);
        ArtciYapi y = new ArtciYapi("Boru", bk, false);
        y.Boru(br, 0.022f, 14, ArtciYapi.Yuvarla(0.07f, new Vector3(0.02f, 0.55f, 0.24f), new Vector3(0.00f, 0.02f, 0.22f), new Vector3(0.03f, -0.04f, -0.66f)));
        foreach (float z in new[] { 0.02f, -0.45f }) y.Boru(Celik(), 0.029f, 14, new Vector3(0.008f, 0.005f, z), new Vector3(0.009f, 0.003f, z + 0.032f));
        y.Bitir(true);
        BoxCollider bc = bk.gameObject.AddComponent<BoxCollider>();
        bc.center = new Vector3(0.01f, 0f, -0.20f); bc.size = new Vector3(0.13f, 0.20f, 0.90f);
        bk.gameObject.AddComponent<Vurulabilir>().toz = e.vuruTozu;

        // Komşunun arkasında olduğu duvar: elle vurulur
        Transform dv = Bos("KomsuDuvari", g, new Vector3(-0.62f, 0.62f, 0.02f), Quaternion.identity);
        e.komsuDuvari = dv.gameObject.AddComponent<DarbeYuzeyi>();
        e.komsuDuvari.boyut = new Vector3(0.14f, 0.80f, 0.90f);
        e.komsuDuvari.toz = e.vuruTozu;

        // İnşaat demiri parçası: gerçek bir filiz parçası
        ElAleti c = CubukKur(new Vector3(0.05f, 0.04f, 0.34f), new Vector3(0f, 62f, 0f), g);
        c.ad = "Demir çubuk";
        c.transform.Find("TutmaNoktasi").localRotation = Quaternion.Euler(40f, 0f, 0f);
        foreach (Renderer r in c.GetComponentsInChildren<Renderer>()) r.enabled = false;
        ArtciYapi dy = new ArtciYapi("InsaatDemiri", c.transform, false);
        dy.Boru(PasliDemir(), 0.011f, 10, ArtciYapi.Yuvarla(0.04f, new Vector3(0f, 0f, -0.20f), new Vector3(0f, 0f, 0.30f), new Vector3(0.02f, 0.015f, 0.39f)));
        for (int i = 0; i < 24; i++) { float z = -0.19f + i * 0.0205f; dy.Boru(PasliDemir(), 0.0125f, 10, new Vector3(0f, 0f, z), new Vector3(0f, 0.001f, z + 0.005f)); }
        dy.Bitir(true);

        // Bez: buruşuk pamuklu kumaş
        Transform bt = Bos("Bez", g, new Vector3(-0.30f, 0.015f, 0.36f), Quaternion.Euler(0f, 24f, 0f));
        ArtciYapi by = new ArtciYapi("BezAgi", bt, false);
        Material km = Yuzey("BezKumas", "Doku_Keten", 0.35f, new Color(0.45f, 0.58f, 0.68f), 1f, 0.4f);
        Vector3[,] p = new Vector3[15, 19];
        for (int i = 0; i < 15; i++)
            for (int j = 0; j < 19; j++)
            {
                float u = i / 14f - 0.5f, v = j / 18f - 0.5f;
                float h = 0.012f + 0.045f * Mathf.PerlinNoise(u * 7f + 3f, v * 5f + 9f) * (1f - 1.6f * Mathf.Max(Mathf.Abs(u), Mathf.Abs(v)));
                p[i, j] = new Vector3(v * 0.34f + 0.02f * Mathf.Sin(u * 9f), h, u * 0.24f + 0.015f * Mathf.Sin(v * 8f));
            }
        by.Izgara(km, p, false, Vector2.one * 3f, false);
        by.Izgara(km, p, false, Vector2.one * 3f, true);
        by.Bitir(true);
        BoxCollider bz = bt.gameObject.AddComponent<BoxCollider>();
        bz.center = new Vector3(0f, 0.03f, 0f); bz.size = new Vector3(0.36f, 0.08f, 0.26f);
        Rigidbody br2 = bt.gameObject.AddComponent<Rigidbody>();
        br2.mass = 0.1f; br2.linearDamping = 2f;
        AgizBezi ab = bt.gameObject.AddComponent<AgizBezi>();
        ab.ad = "Bezle ağzını ve burnunu kapat:"; ab.kisaAd = "Bez"; ab.gorev = e.gBez;
        Tutulur(bt.gameObject, null, bz);

        // Elle alınabilen şeyler: boruya taşla da vurulabilir.
        Material ts = Yuzey("EnkazTozluBeton", "Doku_KirikBeton", 0.6f, new Color(0.50f, 0.485f, 0.46f), 1.2f, 0.35f);
        Vector3[] ty = { new Vector3(0.28f, 0.07f, 0.26f), new Vector3(-0.22f, 0.07f, 0.60f), new Vector3(0.36f, 0.07f, 0.02f), new Vector3(-0.38f, 0.08f, 0.12f) };
        for (int i = 0; i < ty.Length; i++)
        {
            Vector3 tb = new Vector3(0.10f + i * 0.012f, 0.07f + (i % 2) * 0.015f, 0.085f);
            Transform tt = Bos("Tas_" + i, g, ty[i], Quaternion.Euler(0f, i * 70f, 0f));
            ArtciYapi ta = new ArtciYapi("Ag", tt, false);
            KirikBeton(ta, ts, null, Vector3.zero, tb, Quaternion.identity, 1300 + i * 7, 0.02f);
            ta.Bitir(true);
            tt.gameObject.AddComponent<BoxCollider>().size = tb * 0.9f;
            Rigidbody tr = tt.gameObject.AddComponent<Rigidbody>();
            tr.mass = 1.3f; tr.interpolation = RigidbodyInterpolation.Interpolate;
            ElleTasinir(tt.gameObject, "Taş parçasını", "Taş");
        }
    }

    // ---------------------------------------------------------------- Yığının dışı
    static void EnkazDisi(Transform g)
    {
        Material moloz = Yuzey("EnkazMoloz", "Doku_KirikBeton", 0.75f, new Color(0.40f, 0.385f, 0.36f), 1.4f, 0.25f), tozlu = Yuzey("EnkazTozluBeton", "Doku_KirikBeton", 0.6f, new Color(0.50f, 0.485f, 0.46f), 1.2f, 0.35f);
        Material boya = Yuzey("EnkazBoyali", "Doku_Beton", 1.7f, new Color(0.50f, 0.58f, 0.50f), 1.2f, 0.4f), parke = Yuzey("EnkazParke", "Doku_Laminat", 1.4f, new Color(0.50f, 0.42f, 0.33f), 1f, 0.4f), tugla = Yuzey("EnkazTugla", "Doku_KirikBeton", 0.45f, new Color(0.36f, 0.215f, 0.16f), 1.2f, 0.3f);
        Material cephe = Cephe("Enkaz", new Color(0.66f, 0.55f, 0.42f)), fayans = Yuzey("EnkazFayans", "Doku_DuvarFayansi", 1.2f, new Color(0.62f, 0.64f, 0.62f), 1f, 0.6f);

        // Yığın: gürültülü tepe
        System.Func<float, float, float> h = (x, z) =>
        {
            float dx = x / 9.2f, dz = (z + 4.6f) / 7.4f, d = Mathf.Clamp01(1f - dx * dx - dz * dz);
            Vector3 p = new Vector3(x, 0f, z);
            return Mathf.Sqrt(d) * 3.1f + (Gur(p, 0.55f, 2) * 0.9f + Gur(p, 1.6f, 5) * 0.45f + Gur(p, 3.7f, 8) * 0.22f) * Mathf.Clamp01(d * 4f) - 0.12f;
        };
        const int NX = 110, NZ = 82;
        Vector3[,] t = new Vector3[NZ, NX];
        for (int i = 0; i < NZ; i++)
            for (int j = 0; j < NX; j++)
            {
                float x = Mathf.Lerp(-9.6f, 9.6f, j / (NX - 1f)), z = Mathf.Lerp(2.05f, -12.4f, i / (NZ - 1f)), yy = Mathf.Max(-0.12f, h(x, z));
                bool ac = Mathf.Abs(x - 0.05f) < 1.35f;
                // Boşluğun üstü yeterince kalın; açıklığın önü boş kalır.
                if (ac && z > -1.6f) yy = Mathf.Max(yy, 1.72f);
                if (i == 0) { if (ac) yy = 1.50f; else { yy = -0.12f; z += 0.45f; } }
                t[i, j] = new Vector3(x, yy, z);
            }
        Vector3 n = Vector3.Cross(t[40, 20] - t[39, 20], t[39, 21] - t[39, 20]);
        ArtciYapi y = new ArtciYapi("Yigin", g, true);
        y.Izgara(moloz, t, false, Vector2.one, n.y < 0f);
        y.Bitir();
        GunesPerdesi(g, new Vector3(0f, 1.62f, 0.1f), new Vector3(2.9f, 0.1f, 3.1f));
        foreach (float x in new[] { -1.42f, 1.48f }) GunesPerdesi(g, new Vector3(x, 0.8f, 0.2f), new Vector3(0.1f, 1.6f, 3.2f));
        GunesPerdesi(g, new Vector3(0f, 0.8f, -1.35f), new Vector3(2.9f, 1.6f, 0.1f));
        foreach (float x in new[] { -0.98f, 1.06f }) GunesPerdesi(g, new Vector3(x, 0.75f, 1.45f), new Vector3(0.85f, 1.5f, 0.1f));

        // Katlanmış döşemeler ve kırık duvarlar
        ArtciYapi b = new ArtciYapi("Dosemeler", g, false);
        object[][] ds =
        {
            new object[] { tozlu, parke, new Vector3(-3.6f, 2.5f, -3.0f), new Vector3(4.6f, 0.20f, 3.6f), new Vector3(14f, 12f, 16f), 6 },
            new object[] { tozlu, fayans, new Vector3(3.7f, 2.4f, -2.6f), new Vector3(4.4f, 0.20f, 3.4f), new Vector3(18f, -14f, -15f), 6 },
            new object[] { tozlu, parke, new Vector3(0.5f, 3.35f, -5.0f), new Vector3(5.6f, 0.20f, 4.0f), new Vector3(12f, 5f, 4f), 7 },
            new object[] { tozlu, null, new Vector3(-0.8f, 3.9f, -6.4f), new Vector3(4.8f, 0.20f, 3.6f), new Vector3(-6f, -10f, -8f), 6 },
            new object[] { cephe, null, new Vector3(-2.9f, 1.3f, 1.6f), new Vector3(2.5f, 2.2f, 0.22f), new Vector3(-28f, 14f, 8f), 0 },
            new object[] { cephe, null, new Vector3(3.2f, 1.2f, 1.7f), new Vector3(2.7f, 2.0f, 0.22f), new Vector3(-32f, -12f, -6f), 0 },
            new object[] { boya, null, new Vector3(6.0f, 1.2f, -0.6f), new Vector3(2.6f, 2.2f, 0.16f), new Vector3(-20f, -35f, 14f), 0 },
            new object[] { boya, null, new Vector3(-6.2f, 1.3f, -0.8f), new Vector3(2.4f, 2.4f, 0.16f), new Vector3(-24f, 38f, -10f), 0 },
            new object[] { tozlu, null, new Vector3(-5.0f, 1.0f, 1.0f), new Vector3(0.35f, 2.6f, 0.35f), new Vector3(50f, 20f, 10f), 0 },
            new object[] { tozlu, null, new Vector3(5.2f, 0.8f, 1.2f), new Vector3(0.32f, 2.9f, 0.32f), new Vector3(64f, -40f, 10f), 0 },
            new object[] { tozlu, null, new Vector3(1.9f, 2.0f, 0.6f), new Vector3(2.4f, 0.3f, 0.3f), new Vector3(0f, 25f, -18f), 4 },
            new object[] { tozlu, null, new Vector3(-1.9f, 1.9f, 0.9f), new Vector3(2.0f, 0.3f, 0.3f), new Vector3(6f, -30f, 22f), 4 }
        };
        for (int i = 0; i < ds.Length; i++)
        {
            Vector3 c = (Vector3)ds[i][2], s = (Vector3)ds[i][3];
            Quaternion q = Quaternion.Euler((Vector3)ds[i][4]);
            KirikBeton(b, (Material)ds[i][0], (Material)ds[i][1], c, s, q, 200 + i * 7, 0.16f);
            if ((int)ds[i][5] > 0) Filizler(b, c, q, s, (int)ds[i][5], 300 + i);
        }
        b.Bitir();

        ArtciYapi m = new ArtciYapi("Molozlar", g, false);
        System.Random r = new System.Random(77);
        Material[] ms = { tozlu, tozlu, tugla, boya, tozlu, cephe, tugla };
        for (int i = 0; i < 950; i++)
        {
            float x = Mathf.Lerp(-10.5f, 10.5f, (float)r.NextDouble()), z = Mathf.Lerp(-9f, 4.2f, (float)r.NextDouble()), s = 0.12f + (float)(r.NextDouble() * r.NextDouble() * r.NextDouble()) * 1.1f;
            if (Mathf.Abs(x - 0.05f) < 1.0f && z > 1.1f) continue;
            float yy = Mathf.Max(0f, h(x, Mathf.Min(z, 2f)));
            if (z > 2.7f) { yy = 0f; s *= 0.5f; }
            else if (z > 1.2f) yy = Mathf.Max(0f, h(x, 1.4f)) * Mathf.Clamp01((2.8f - z) / 1.5f);
            if (Mathf.Abs(x - 0.05f) < 1.5f && z > -1.6f) yy = Mathf.Max(yy, 1.70f);
            KirikBeton(m, ms[r.Next(ms.Length)], null, new Vector3(x, yy + s * 0.2f, z), new Vector3(s * (1f + (float)r.NextDouble()), s * 0.7f, s), Quaternion.Euler((float)r.NextDouble() * 60f, (float)r.NextDouble() * 360f, (float)r.NextDouble() * 60f), 500 + i, s * 0.25f);
        }
        m.Bitir();
        // Açıklığın iki yanına yığılan parçalar
        ArtciYapi oy = new ArtciYapi("OnYigin", g, false);
        for (int i = 0; i < 150; i++)
        {
            float yn = i % 2 == 0 ? -1f : 1f, u = (float)r.NextDouble(), w = (float)r.NextDouble(), s = 0.14f + (float)(r.NextDouble() * r.NextDouble()) * 0.42f;
            float x = 0.05f + yn * (0.95f + s * 0.6f + u * 2.6f), z = 1.75f + w * 1.3f, yy = (1f - w) * (1.55f - u * 0.5f) * (0.75f + 0.25f * (float)r.NextDouble());
            KirikBeton(oy, ms[r.Next(ms.Length)], null, new Vector3(x, yy + s * 0.2f, z), new Vector3(s * (1.1f + (float)r.NextDouble()), s * 0.75f, s), Quaternion.Euler((float)r.NextDouble() * 70f, (float)r.NextDouble() * 360f, (float)r.NextDouble() * 70f), 1600 + i, s * 0.28f);
        }
        oy.Bitir();
        // Evlerden kalan eşyalar
        foreach (object[] o in new[]
        {
            new object[] { "Model_Koltuk", new Vector3(-4.2f, 2.42f, -2.2f), new Vector3(16f, 20f, 15f) }, new object[] { "Model_Yatak", new Vector3(4.2f, 2.22f, -2.8f), new Vector3(17f, -16f, -15f) },
            new object[] { "Model_EvSandalyesi", new Vector3(3.6f, 0.35f, 3.2f), new Vector3(75f, 30f, 10f) }, new object[] { "Model_Buzdolabi", new Vector3(-4.6f, 0.32f, 3.6f), new Vector3(84f, 60f, 0f) }
        })
        {
            GameObject x = EkModel("Esya", (string)o[0], (Vector3)o[1], 0f, g);
            if (x != null) x.transform.rotation = Quaternion.Euler((Vector3)o[2]);
        }
        ArtciYapi cp = new ArtciYapi("YiginCarpisma", g, false);
        cp.Carpisma(new Vector3(0f, 1.5f, 2.6f), new Vector3(21f, 3f, 1.0f));
        cp.Bitir();
        Object.DestroyImmediate(cp.kok);     // oyuncu dışarıda yürümez
    }

    // ---------------------------------------------------------------- Dış çevre
    static void EnkazCevre(EnkazYoneticisi e, Transform g)
    {
        Material asf = Yuzey("OkulAsfalt", "Doku_Asfalt", 3f, new Color(0.78f, 0.78f, 0.78f), 1f, 0.6f), tas = Yuzey("OkulTas", "Doku_Kaldirim", 1.8f, new Color(0.80f, 0.80f, 0.80f), 1f, 0.7f), cim = Yuzey("Cimen", "Doku_Cim", 2.2f, new Color(0.62f, 0.66f, 0.55f), 1f, 0.5f);
        ZeminYap("Zemin_Enkaz", tas, -14f, 14f, 2.85f, 11.5f, -0.02f, g);
        ZeminYap("Zemin_Sol", tas, -14f, -0.85f, 1.6f, 2.85f, -0.02f, g);       // ortada ekibin kazdığı çukur
        ZeminYap("Zemin_Sag", tas, 1.25f, 14f, 1.6f, 2.85f, -0.02f, g);
        ZeminYap("Yol", asf, -60f, 60f, 11.5f, 19.5f, -0.06f, g, false);
        ZeminYap("KarsiKaldirim", tas, -60f, 60f, 19.5f, 22f, -0.01f, g, false);
        ZeminYap("Cimen_Sol", cim, -60f, -14f, -40f, 11.5f, -0.05f, g, false);
        ZeminYap("Cimen_Sag", cim, 14f, 60f, -40f, 11.5f, -0.05f, g, false);
        ZeminYap("Cimen_Arka", cim, -14f, 14f, -40f, 1.1f, -0.2f, g, false);
        ZeminYap("Cimen_On", cim, -60f, 60f, 22f, 60f, -0.05f, g, false);

        // Güvenlik şeridi
        ArtciYapi y = new ArtciYapi("GuvenlikSeridi", g, false);
        Material kir = Duz("ZincirKirmizi", new Color(0.72f, 0.08f, 0.06f), 0.4f), bey = Duz("ZincirBeyaz", new Color(0.85f, 0.85f, 0.83f), 0.4f), siy = Duz("Teker", new Color(0.06f, 0.06f, 0.065f), 0.4f);
        float[] dx = { -9f, -6f, -3f, 0f, 3f, 6f, 9f };
        for (int i = 0; i < dx.Length; i++)
        {
            y.Boru(kir, 0.02f, 10, new Vector3(dx[i], 0.03f, 13.4f), new Vector3(dx[i], 1.02f, 13.4f));
            y.Torna(siy, new Vector3(dx[i], -0.06f, 13.4f), 18, 1f, new Vector2(0.17f, 0f), new Vector2(0.17f, 0.04f), new Vector2(0.05f, 0.08f), new Vector2(0f, 0.08f));
            if (i == dx.Length - 1) continue;
            for (int q = 0; q < 12; q++)
            {
                float u0 = q / 12f, u1 = (q + 1) / 12f;
                Vector3 a = new Vector3(Mathf.Lerp(dx[i], dx[i + 1], u0), 0.98f - 0.28f * u0 * (1f - u0), 13.4f), b = new Vector3(Mathf.Lerp(dx[i], dx[i + 1], u1), 0.98f - 0.28f * u1 * (1f - u1), 13.4f);
                foreach (Vector3 n in new[] { Vector3.back, Vector3.forward }) y.Dortgen(q % 2 == 0 ? kir : bey, a, b, b + Vector3.down * 0.07f, a + Vector3.down * 0.07f, n);
            }
        }
        y.Bitir();

        // Sedye, ilk yardım çadırı
        ArtciYapi c = new ArtciYapi("SaglikNoktasi", g, false);
        Material bez = Duz("CadirBeyaz", new Color(0.62f, 0.62f, 0.60f), 0.15f), trn = Duz("CadirTuruncu", new Color(0.80f, 0.30f, 0.05f), 0.15f), mtl = Duz("AluminyumAcik", new Color(0.70f, 0.71f, 0.72f), 0.6f, 0.9f);
        Vector3 o = new Vector3(6.6f, 0f, 8.6f);
        const float EN = 2.1f, BOY = 2.2f, YAN = 2.0f, TEPE = 2.8f;
        Vector3[] u2 = { new Vector3(-EN, 0f, 0f), new Vector3(-EN, YAN, 0f), new Vector3(0f, TEPE, 0f), new Vector3(EN, YAN, 0f), new Vector3(EN, 0f, 0f) };
        for (int i = 0; i < 4; i++)
        {
            Vector3 a0 = o + u2[i] + Vector3.back * BOY, a1 = o + u2[i + 1] + Vector3.back * BOY, b1 = o + u2[i + 1] + Vector3.forward * BOY, b0 = o + u2[i] + Vector3.forward * BOY, nn = Vector3.Cross(a1 - a0, b0 - a0).normalized;
            c.Dortgen(i == 0 || i == 3 ? bez : trn, a0, a1, b1, b0, nn); c.Dortgen(i == 0 || i == 3 ? bez : trn, a0, a1, b1, b0, -nn);
        }
        foreach (float s in new[] { -1f, 1f })
        {
            for (int i = 0; i < 4; i++) c.Boru(mtl, 0.02f, 8, o + u2[i] + Vector3.forward * BOY * s, o + u2[i + 1] + Vector3.forward * BOY * s);
            Vector3 w = Vector3.forward * BOY * s;
            if (s > 0f) foreach (Vector3 n in new[] { Vector3.back, Vector3.forward }) { c.Dortgen(bez, o + u2[0] + w, o + u2[1] + w, o + u2[3] + w, o + u2[4] + w, n); c.Dortgen(bez, o + u2[1] + w, o + u2[2] + w, o + u2[2] + w, o + u2[3] + w, n); }
        }
        c.Kutu(kir, o + new Vector3(-EN - 0.012f, 1.15f, -0.12f), o + new Vector3(-EN - 0.006f, 1.75f, 0.12f));
        c.Kutu(kir, o + new Vector3(-EN - 0.0125f, 1.33f, -0.30f), o + new Vector3(-EN - 0.006f, 1.57f, 0.30f));
        // Sedye
        Vector3 sd = new Vector3(2.6f, 0f, 7.0f);
        c.Kutu(Duz("SedyeMinder", new Color(0.75f, 0.32f, 0.06f), 0.35f), sd + new Vector3(-0.28f, 0.56f, -0.95f), sd + new Vector3(0.28f, 0.64f, 0.95f), 0.03f);
        c.Kutu(bez, sd + new Vector3(-0.22f, 0.64f, 0.55f), sd + new Vector3(0.22f, 0.72f, 0.88f), 0.03f);
        foreach (float x in new[] { -0.30f, 0.30f })
        {
            c.Boru(mtl, 0.016f, 8, sd + new Vector3(x, 0.55f, -1.05f), sd + new Vector3(x, 0.55f, 1.05f));
            c.Boru(mtl, 0.014f, 8, sd + new Vector3(x, 0.55f, -0.75f), sd + new Vector3(x, 0.08f, 0.65f));
            c.Boru(mtl, 0.014f, 8, sd + new Vector3(x, 0.55f, 0.75f), sd + new Vector3(x, 0.08f, -0.65f));
            foreach (float z in new[] { -0.65f, 0.65f }) c.Boru(siy, 0.07f, 14, sd + new Vector3(x - 0.015f, 0.07f, z), sd + new Vector3(x + 0.015f, 0.07f, z));
        }
        // Aydınlatma direği ve jeneratör
        Vector3 l = new Vector3(-5.6f, 0f, 6.4f);
        foreach (float a in new[] { 0f, 120f, 240f }) c.Boru(mtl, 0.018f, 8, l + Vector3.up * 0.9f, l + Quaternion.Euler(0f, a, 0f) * new Vector3(0f, 0f, 0.6f));
        c.Boru(mtl, 0.022f, 10, l + Vector3.up * 0.7f, l + Vector3.up * 2.7f);
        foreach (float x in new[] { -0.32f, 0.32f }) c.Kutu(Duz("ProjektorSari", new Color(0.82f, 0.55f, 0.04f), 0.4f), l + new Vector3(x - 0.2f, 2.6f, -0.1f), l + new Vector3(x + 0.2f, 2.9f, 0.05f), 0.02f);
        c.Kutu(kir, l + new Vector3(-1.3f, 0.06f, 0.2f), l + new Vector3(-0.5f, 0.62f, 0.75f), 0.05f);
        c.Boru(siy, 0.012f, 6, ArtciYapi.Yuvarla(0.2f, l + new Vector3(-0.5f, 0.25f, 0.4f), l + new Vector3(-0.2f, 0.01f, 0.4f), l + new Vector3(0f, 0.01f, 0.1f), l + new Vector3(0f, 0.9f, 0f)));
        c.Bitir();
        Yazi("CadirYazi", "SAĞLIK", new Vector3(4.48f, 1.95f, 8.6f), 90f, 0.03f, new Color(0.70f, 0.07f, 0.06f), g);

        string[] ar = { "Model_Araba", "Model_OrtuluAraba", "Model_Araba2" };
        for (int i = 0; i < 3; i++) EkModel("Arac_" + i, ar[i], new Vector3(-16f + i * 15f, -0.06f, 18.2f), 90f, g);
        for (int i = -2; i <= 2; i++) EkModel("SokakLambasi_" + i, "Model_SokakLambasi", new Vector3(i * 13f, 0f, 20.2f), 180f, g);
        Vector3[] agac = { new Vector3(-13f, 0f, 7f), new Vector3(13.5f, 0f, 3f), new Vector3(-17f, 0f, -6f), new Vector3(18f, 0f, -8f), new Vector3(-9f, 0f, 24f), new Vector3(8f, 0f, 24.5f), new Vector3(24f, 0f, 24f) };
        for (int i = 0; i < agac.Length; i++) EkModel("Agac_" + i, AgacModeli(i), agac[i], i * 67f, g).transform.localScale = Vector3.one * (0.80f + (i * 37 % 10) * 0.035f);
        Color[] r = { new Color(0.94f, 0.87f, 0.74f), new Color(0.93f, 0.93f, 0.91f), new Color(0.84f, 0.62f, 0.42f), new Color(0.62f, 0.70f, 0.78f), new Color(0.88f, 0.78f, 0.60f) };
        float[,] kb = { { -24f, 34f, 180f, 5f }, { -7f, 35f, 180f, 4f }, { 11f, 34f, 180f, 5f }, { 29f, 35f, 180f, 6f }, { -28f, -2f, 90f, 4f }, { 30f, -2f, -90f, 5f }, { -10f, -26f, 0f, 5f }, { 10f, -27f, 0f, 4f } };
        for (int i = 0; i < kb.GetLength(0); i++) KomsuBina("Komsu_" + i, new Vector3(kb[i, 0], 0f, kb[i, 1]), kb[i, 2], 15f, 11f, (int)kb[i, 3], Cephe("K" + i % 5, r[i % 5]), 60 + i, g);
    }
}
