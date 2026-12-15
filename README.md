# ARTÇI: Deprem ve Sonrası

**Sanal Gerçeklik Dersi · Grup 6**
Yunis Teymurlu · Sabri Duruk · Batouchan Rıza
Bursa Uludağ Üniversitesi · Bilgisayar Mühendisliği

ARTÇI, deprem anında ve özellikle **deprem sonrasında** doğru davranışları öğreten, level'lı bir VR eğitim oyunudur. Unity 6 + XR Interaction Toolkit ile Meta Quest için geliştiriliyor; gözlük olmadan klavye-fare ile de oynanabiliyor.

> Bu dosya ekibin (ve ekip üyelerinin kullandığı yardımcı araçların) projeyi hızlıca anlaması için yazıldı. Projeye yeni bir şey eklemeden önce **"5. Nasıl çalışır?"** ve **"10. Kurallar"** bölümlerini mutlaka okuyun.

---

## İçindekiler
1. [Repodaki dosyalar](#1-repodaki-dosyalar)
2. [Oyun ne anlatıyor?](#2-oyun-ne-anlatıyor)
3. [Teknik ortam](#3-teknik-ortam)
4. [Kurulum (ilk çalıştırma)](#4-kurulum-ilk-çalıştırma)
5. [Nasıl çalışır? (çok önemli)](#5-nasıl-çalışır-çok-önemli)
6. [Scriptler (Assets/Scripts)](#6-scriptler-assetsscripts)
7. [Sahne kurucu (Assets/Editor)](#7-sahne-kurucu-assetseditor)
8. [Level'ların ayrıntılı akışı](#8-levelların-ayrıntılı-akışı)
9. [Kontroller](#9-kontroller)
10. [Kurallar](#10-kurallar)
11. [Tarifler: yeni bir şey nasıl eklenir?](#11-tarifler-yeni-bir-şey-nasıl-eklenir)
12. [Gerçekçi modellere geçiş planı](#12-gerçekçi-modellere-geçiş-planı)
13. [Projenin şu anki durumu](#13-projenin-şu-anki-durumu)
14. [Git ile ortak çalışma](#14-git-ile-ortak-çalışma)
15. [Yardımcı araç kullananlar için teknik notlar](#15-yardımcı-araç-kullananlar-için-teknik-notlar)

---

## 1. Repodaki dosyalar

| Dosya | Ne? |
|---|---|
| `ARTCI_Oyun_Kodlari.zip` | Oyunun bütün kodu: `Assets/Scripts` (oyun mantığı), `Assets/Editor` (sahneleri kuran araç), `BENIOKU.md`, `.gitignore` |
| `ARTCI_Proje_Calismasi_Grup6 1.pdf` | 16 sayfalık **Proje Çalışması raporu** (özet, senaryo, akış diyagramı, özellikler, VR etkileşimleri, görev dağılımı, 8–12. hafta planı). Oyun bu rapora göre yapılıyor. |
| `DOC-20261215-WA0003.pdf` | 1 sayfalık **proje özeti** (teslim edilen hali) |
| `DOC-20261114-WA0000.pdf` | Hocanın **ödev yönergesi** (raporda istenenler) |
| `README.md` | Bu dosya |
| `.gitignore` | Unity için hazır yoksayma listesi |

> Yakında zip yerine Unity projesinin kendisi (Assets, Packages, ProjectSettings) repoya konacak; o zaman herkes repoyu klonlayıp doğrudan Unity'de açabilecek.

---

## 2. Oyun ne anlatıyor?

Deprem eğitimleri genelde "çök-kapan-tutun" ile biter. Ama kayıpların çoğu **sarsıntıdan sonra** olur: yangın, duman, elektrik kesintisi, artçılar, yardım bekleyen komşular, enkaz altında geçen saatler. ARTÇI oyuncuyu bu zincirleme tehlikelerin içine koyar. Her level farklı bir beceriyi ölçer.

| Level | Mekân | Ölçülen beceri | Kısaca |
|---|---|---|---|
| **Alıştırma** | Ana menünün yanındaki park | Kontrolleri öğrenme | Işınlan → feneri tut ve yak → masanın altına eğil → butona bas |
| **1 – Okul** | Sınıf, koridor, bahçe | Gözlem | Deprem öncesi tehlikeli eşyaları bul (tuzaklar var) → sarsıntıda öğretmen masasının altına gir → koridordan çıkıp toplanma alanına git → 2 soru |
| **2 – Ev** | Salon, mutfak, giriş | Karar sırası | Sarsıntı → masa altı. Sonra yerde cam kırıkları ve mutfakta yangın (yeri her oyunda farklı: tava, fırın ya da devrilen yağ şişesi): **ayakkabını giy → ocağı kapat → söndürücüyle söndür** → dışarı, toplanma alanı → 2 soru |
| **3 – Apartman (gece)** | Yatak odası, dumanlı koridor, merdiven, sokak | Kurtarma | Sarsıntı → masa altı. Elektrik gider: **feneri al**, dumanda **eğil** (dik yürürsen ekran kararır, öksürürsün), **asansörü kullanma**, tekerlekli sandalyedeki **komşunu** yanına al, **artçı sarsıntıda çök**, merdivenden in → toplanma alanı → hasar tespiti sorusu → **sanal telefonla 112'yi ara** ve bilgileri doğru sırayla ver |
| **Final – Enkaz altı** | Yıkıntı boşluğu | Hayatta kalma | Yürüyemezsin, enerjin azalır. Kurtarma ekibi "SESSİZLİK!" deyince **düdüğü ağzına götürüp çal** ya da **demir çubukla boruya vur**. 3 işaret duyulunca kurtarılırsın. Bağırmak enerji götürür. Bezle ağzını kapatırsan tozdan korunursun. |

**Ortak sistemler:** hasar alınca ekranın kızarması, can-süre-puan, 1–3 yıldız, kilitli level'lar, Kolay/Normal/Zor, rastgele başlangıç noktası ve rastgele deprem şiddeti/süresi, kumanda titreşimi, kodla üretilen sesler ve **Deprem Karnesi** (her level'daki doğru/yanlış kararlar, sarsıntıya tepki süresi ve her hata için AFAD önerisi).

**Mide bulantısı kuralı:** Kamera ve oyuncu **asla** sarsılmaz. Sarsıntı; devrilen eşyalar, titreyen ışıklar, gürleme sesi ve kumanda titreşimiyle hissettirilir.

---

## 3. Teknik ortam

| Şey | Sürüm / not |
|---|---|
| Unity | **6.6 (6000.6.5f1)**, VR şablonu |
| Render | Universal Render Pipeline (URP) |
| XR | XR Interaction Toolkit **3.6.1** + **Starter Assets** örneği, OpenXR, XR Plug-in Management, XR Hands |
| Girdi | Input System (yeni) |
| Hedef cihaz | Meta Quest; ayrıca Windows'ta masaüstü modu |
| Proje yolu (Yunis'te) | `C:\UnityProjeler\ARTCI` |

Starter Assets kurulu değilse: **Window → Package Manager → XR Interaction Toolkit → Samples → Starter Assets → Import**.

---

## 4. Kurulum (ilk çalıştırma)

1. Unity 6.6 ile **VR şablonundan** bir proje açın (ya da Yunis'in projesini kullanın).
2. Zip'i açın. `Assets/Scripts` ve `Assets/Editor` klasörlerini projenin `Assets` klasörüne kopyalayın. "Üzerine yazılsın mı?" diye sorarsa **Evet** deyin.
3. Unity'nin derlemesini bekleyin. Alttaki Console'da kırmızı hata olmamalı.
4. Üst menüde **ARTCI → 1 - Tum Sahneleri Kur (Menu + 4 Level)** seçin. 1–2 dakika sürer.
5. Açılan `AnaMenu` sahnesinde **Play**'e basın.
   - Gözlük takılı değilse oyun ~1,5 saniye sonra kendiliğinden **masaüstü moduna** geçer.
   - Test ederken bütün level'ları açmak için: **ARTCI → 3 - Tum Level'lari Ac**.

### ARTCI menüsü
| Menü | Ne yapar? |
|---|---|
| **1 - Tum Sahneleri Kur** | 5 sahneyi sıfırdan kurar, `Assets/Scenes`'e kaydeder, Build Settings'i ayarlar (AnaMenu ilk sırada) |
| **Tek Sahne Kur → …** | Yalnızca seçilen sahneyi yeniden kurar |
| **2 - Masaustu Test Modunu Ac-Kapat** | VR ↔ klavye-fare (bütün sahneler için kaydedilir) |
| **3 - Tum Level'lari Ac** | Kilitleri açar (test) |
| **4 - Ilerlemeyi Sifirla** | Yıldız, puan ve karneyi siler |
| **5 - Scene Gorunumunu …** | Scene panelini ekran görüntüsü için güzel bir açıya getirir |
| **6 - Model ve Doku Durumu** | Hangi gerçekçi modellerin ve dokuların projede bulunduğunu, hangilerinin eksik olduğunu listeler |

---

## 5. Nasıl çalışır? (çok önemli)

### 5.1 Sahneler kodla kuruluyor
Sahneler elle değil, `Assets/Editor` içindeki **sahne kurucu** ile oluşturuluyor. Kurucu duvarları, mobilyaları, ışıkları, bölgeleri, oyuncuyu, panelleri ve bütün script bağlantılarını tek seferde yapıyor.

**Sonuç:** Bir sahneyi **"Tek Sahne Kur" ile yeniden kurarsanız o sahnede elle yaptığınız her değişiklik silinir.**
- Kalıcı değişiklikler **kurucu koduna** yazılmalı (önerilen yol).
- Ya da sahne bir kez kurulduktan sonra elle düzenlenip **bir daha kurulmamalı.** Bunu yaparsanız ekibe haber verin.

### 5.2 Her sahnede aynı iskelet var
```
--- ISIKLAR ---
--- OYUNCU ---            (OyuncuSecici)
    XR Origin (VR Oyuncusu)     ← Starter Assets'in VR oyuncusu
    MasaustuTestOyuncusu        ← CharacterController + kamera + MasaustuTestKontrol
--- (mekâna özel gruplar: BINA, SALON, MUTFAK, KORIDOR, MERDIVEN, ENKAZ ...) ---
--- BOLGELER ---          (Bolge, HasarBolgesi)
--- OYUN SISTEMLERI ---
    OyuncuDurumu, DepremYoneticisi, OyunYoneticisi
    HUD_Gosterge, SonucPaneli, [SoruPaneli], Gorev_*, Baslangic_*
```

### 5.3 Bir level'ın akışı (OyunYoneticisi)
```
Hazirlik ──(süre biter / G tuşu)──► Deprem ──(sarsıntı biter)──► Tahliye ──(toplanma alanı)──► [Soru] ──► Basarili
                                     │                              │
                                     └── dışarı kaçtı / can bitti ──┴── can bitti / süre bitti ──► Basarisiz
```
- **Hazirlik:** Level 1'de tehlike avı (45 sn), diğerlerinde kısa bir giriş.
- **Deprem:** `DepremYoneticisi` eşyalara kuvvet uygular, asılı eşyaları düşürür, ışıkları titretir, kumandaları titreştirir. Oyuncu **güvenli bölgede** (masa altı) değilse can kaybeder. Güvenli bölgedeyse hasar %80 azalır.
- **Tahliye:** Deprem bitince `tahliyedeAcilacaklar` (cam/duman bölgeleri), `tahliyedeBaslayacaklar` (yangın), `tahliyedeGorunecekler` / `tahliyedeGizlenecekler` devreye girer. Görevler sırayla yapılır.
- **Toplanma alanı:** Zorunlu görevler bitmeden ve komşu yanında değilken level bitmez. Bitince varsa sorular gelir.
- **Bitiş:** Yıldız hesaplanır, sonraki level açılır, sonuç paneli (Sonraki / Tekrar / Menü) oyuncunun önünde açılır.
- **Final:** `depremVar = false`. Level doğrudan Tahliye aşamasında başlar, süre sınırı yoktur. Akışı `EnkazYoneticisi` yönetir.

### 5.4 Yıldızlar
- **1 yıldız:** level başarılı
- **2 yıldız:** can ≥ %40 ve hata ≤ 3
- **3 yıldız:** can ≥ %70, hata ≤ 1 ve (Level 1'de) tehlikelerin en az %80'i bulunmuş

### 5.5 VR ve masaüstü aynı nesneleri kullanıyor
Her etkileşimli nesnenin bir **"seçilince ne olacak"** metodu var. İki taraf aynı metodu çağırıyor:
- **VR:** Kurucu nesneye `XR Simple Interactable` (seçilebilir) ya da `XR Grab Interactable` (tutulabilir) ekliyor ve olaylarını bu metoda bağlıyor.
- **Masaüstü:** `MasaustuTestKontrol` ekranın ortasından ışın atıyor, sol tıkta aynı metodu çağırıyor.

Böylece oyun mantığı tek yerde duruyor.

---

## 6. Scriptler (Assets/Scripts)

| Script | Görevi |
|---|---|
| `OyunYoneticisi` | Level akışı, süreler, kazanma/kaybetme, görev sırası, yıldız, kayıt, sahne geçişleri. Diğer scriptler `OyunYoneticisi.Ornek` üzerinden çağırır. |
| `DepremYoneticisi` | Sarsıntı: rastgele şiddet ve süre, Rigidbody'lere kuvvet, düşen eşyalar, titreyen ışıklar, gürleme sesi, kumanda titreşimi, oyuncuya hasar. `ArtciBaslat()` ile kısa ve zayıf artçı (artçıda çömelmek de korur). |
| `OyuncuDurumu` | Can (finalde "enerji"), puan, güvenli bölgede mi, ayakkabı giyili mi, kafa/ayak konumu, kafa yüksekliği |
| `OyuncuSecici` | VR ya da masaüstü oyuncusunu açar. Gözlük yoksa masaüstüne geçer. `Isinla()` ve `HareketiAyarla()` (enkazda yürümeyi kapatır). |
| `MasaustuTestKontrol` | Klavye-fare kontrolü, nişan ve ipucu yazısı, alet alma/kullanma |
| `Bolge` | Görünmez kutu. Oyuncunun **kafası** girince haber verir. Türleri: `GuvenliBolge`, `CikisKoridoru` (sarsıntıda yasak), `ToplanmaAlani` |
| `HasarBolgesi` | Deprem sonrası açılan tehlike: `CamKirigi` (ayakkabısız basınca) ve `Duman` (kafa 1,25 m'nin üstündeyse) |
| `TehlikeNesnesi` | Level 1'deki tehlike ve tuzak eşyalar (seçilince yeşil/kırmızı, ±puan) |
| `EtkilesimNesnesi` | **Genel seçilebilir nesne:** butonlar, ocak düğmesi, ayakkabı, komşu, düdük, boru, bez... Seçilince `secildiginde` olayı çalışır. |
| `Gorev` | Sıra numaralı görev (ör. 1-Ayakkabı, 2-Ocak, 3-Yangın). Sıra atlanırsa ceza. `zorunlu` ise yapılmadan level bitmez. |
| `ElAleti` | Tutulan aletler: **söndürücü** (ilk tetik pimi çeker, sonra sıkar, menzil 4 m), **fener** (açılır/kapanır, pili biter), **düdük** (ağza götürüp tetik), **demir çubuk** (boruya çarptırınca ya da yakınken tetiğe basınca vurur) |
| `Yangin` | Büyüyen ateş ve duman, yakındaki oyuncuyu yakar. **Ocak açıkken sönmez.** Sönünce görevi tamamlar. Ev level'ında 3 aday yerden biri rastgele tutuşur. |
| `Komsu` | Tekerlekli sandalyedeki komşu. Oyuncunun yürüdüğü izi takip eder, geride kalırsa yakına ışınlanır. |
| `CezaNesnesi` | Yanlış hareket cezası (ör. asansör butonu): puan düşer, uyarı çıkar, karneye yazılır |
| `EnkazYoneticisi` | Final: gürültü ↔ sessizlik döngüsü, enerji kaybı, düdük/boru/bağırma, 3 işarette kurtarılma |
| `SoruPaneli` | Toplanma alanındaki 3 seçenekli sorular |
| `SonucPaneli` | Level sonu paneli: başlık, yıldız, puan, Sonraki / Tekrar / Menü |
| `HudGosterge` | Oyuncunun önünde süzülen 3B yazı: can, süre, puan, görev listesi, uyarılar |
| `AnaMenuYoneticisi` | Level butonları (kilit + yıldız), zorluk, mod, karne, sıfırlama, çıkış |
| `PanelYerlesimi` | Paneli oyuncunun önüne koyma, buton rengi/yazısı değiştirme |
| `Ilerleme` | Kayıtlar (PlayerPrefs): açık level, yıldız, en iyi puan, zorluk, mod. Sahne adları burada tanımlı. |
| `Karne` | Deprem Karnesi kayıtları (JSON olarak PlayerPrefs'te) ve metne çevirme |
| `SesUretici` | Bütün sesler kodla üretiliyor: gürleme, ateş, düdük, vurma, matkap, siren, öksürük, cam çıtırtısı, telefon, başarı/hata. Ses dosyası gerekmiyor. |
| `EkranEfekti` | Gözün önündeki saydam perde: dumanda dik yürürken ekran kararır ve öksürük sesi gelir; hasar alınca ekran kızarır |
| `TelefonPaneli` | 112 araması: tuş takımıyla numarayı çevir, sonra görevliye adres → olay → yaralı → hatta kal sırasıyla bilgi ver |
| `AlistirmaYoneticisi` | Ana menüdeki 4 adımlı alıştırma (ışınlanma, tutma, eğilme, seçme) |
| `Vurulabilir` | Demir çubukla vurulabilen yüzey (enkazdaki boru) |

### Zorluk etkisi (`Ilerleme`)
| | Kolay | Normal | Zor |
|---|---|---|---|
| Deprem şiddeti | ×0,8 | ×1 | ×1,2 |
| Alınan hasar | ×0,6 | ×1 | ×1,4 |
| Verilen süre | ×1,3 | ×1 | ×0,75 |

### Kayıt anahtarları (PlayerPrefs)
`artci_acik_level`, `artci_yildiz_N`, `artci_puan_N`, `artci_zorluk`, `artci_masaustu`, `artci_karne`

---

## 7. Sahne kurucu (Assets/Editor)

Hepsi aynı sınıfın parçaları: `public static partial class ArtciSahneKurucu`

| Dosya | İçinde |
|---|---|
| `ArtciSahneKurucu.cs` | ARTCI menüleri, sahneleri sırayla kurma, Build Settings |
| `ArtciSahneKurucu_Modeller.cs` | **Gerçekçi model ve doku sistemi** (`ModelUygula`, `DokuUygula`, `Agac`) ve ARTCI > 6 menüsü |
| `ArtciSahneKurucu_Yardimci.cs` | **Ortak araçlar:** materyaller (`Assets/Materials/M_*.mat`), `Kutu/Silindir/Kure/Parca`, `Yazi/YerelYazi`, ışıklar, bölgeler, `Etkilesim`, `Bagla`, `GorevEkle`, `Buton`, `PanelArka`, `YanginKur`, `SondurucuKur`, `FenerKur`, `DudukKur`, `CubukKur`, `TelefonPaneliKur`, ekran perdesi materyali, parçacık efektleri, oyuncu ve sistem kurulumu (`SistemleriKur`), sonuç/soru panelleri, **VR bağlantıları** |
| `ArtciSahneKurucu_Okul.cs` | Level 1 (sınıf 9×7 m, koridor, bahçe, 14 tehlike + 4 tuzak) |
| `ArtciSahneKurucu_Ev.cs` | Level 2 + duvar yardımcıları (`DuvarX`, `DuvarZ`, `TavanYap`, `SaglamMasa`, `BasitSandalye`, `CamKiriklari`) |
| `ArtciSahneKurucu_Apartman.cs` | Level 3 (1. kat y = 3 m, koridor, asansör, komşu, merdiven rampası, sokak) |
| `ArtciSahneKurucu_Enkaz.cs` | Final (3×3 m yıkıntı boşluğu, düdük, boru, bez, bağır butonu, toz) |
| `ArtciSahneKurucu_Menu.cs` | Ana menü (park, panel, karne paneli, nasıl oynanır, grup paneli) ve **alıştırma alanı** |

**Ölçü birimi:** 1 Unity birimi = 1 metre. Bütün konumlar dünya koordinatıdır.

---

## 8. Level'ların ayrıntılı akışı

### Level 1 – Okul
- **Başlangıç:** sınıfın arkasında rastgele 3 noktadan biri
- **Hazırlık (45 sn):** tehlikeleri seç. Gerçek tehlike +100, tuzak −50.
  - **Tehlikeler (14):** sabitlenmemiş dolap, dolap üstü koliler (2), raftaki kutular (3), pencere camları (3), tavan lambaları (4), projeksiyon
  - **Tuzaklar (4):** sabit kitaplık, sırt çantası, çöp kutusu, saksı
- **Deprem:** öğretmen masasının altı = güvenli bölge. Koridora çıkmak = başarısız.
- **Tahliye (60 sn):** bahçedeki toplanma alanına git.
- **Sorular:** çanta için içeri dönülür mü? Artçıda açık alanda ne yapılır?

### Level 2 – Ev
- **Hazırlık (10 sn):** akşam, yemek ocakta
- **Deprem:** yemek masası ya da çalışma masasının altı güvenli. Kapının dışına çıkmak = başarısız.
- **Tahliye (150 sn):** pencere camı kırılır, yerde cam kırıkları çıkar (basınca çıtırtı sesi), mutfakta yangın başlar. Yangının yeri rastgele: **tava**, **fırın** ya da **devrilen yağ şişesi**.
  1. **Ayakkabını giy** (yemek masasının yanında): giymeden cama basınca can gider
  2. **Ocağı kapat** (tezgahın önündeki düğme): kapatmadan söndürmeye çalışınca ateş geri alevlenir
  3. **Yangını söndür** (söndürücü giriş koridorunda): ilk tetik pimi çeker, sonra basılı tut
  - Sıra atlanırsa: −50 puan + karne kaydı
- **Sorular:** büyüyen yangında ne yapılır? Söndürücü nereye sıkılır?

### Level 3 – Apartman (gece)
- **Hazırlık (8 sn):** gece yarısı, abajur açık
- **Deprem:** çalışma masasının altı güvenli. Merdivene gitmek = başarısız.
- **Tahliye (180 sn):** abajur ve koridor lambası söner, koridor dumanla dolar.
  1. **El fenerini al** (komodinin üstünde)
  2. **Komşuna yardım et** (koridorda, "Yardım edin!" yazısı) → seni takip eder
  - **Asansör butonu:** −100 puan + karne kaydı
  - **Duman:** kafa 1,25 m'nin üstündeyse can gider → eğil / C tuşu
  - **Duman:** dik yürürsen ekran kararır ve öksürürsün.
  - **Artçı sarsıntı:** tahliyenin 20–40. saniyesi arasında 6 sn'lik artçı gelir. Olduğun yerde **çök** (C), başını koru. Korunursan +100, korunmazsan can kaybı ve karne kaydı.
  - Merdivenden (rampa) in, sokaktaki toplanma alanına git. Komşu yanında olmalı.
- **Soru:** X çatlaklı binaya girilir mi? Artçıda nerede beklenir?
- **112 telefonu:** tuş takımında 1-1-2 → ARA. Sonra görevlinin sorularına sırayla cevap ver: **adres → ne oldu → yaralı durumu → kapatana kadar hatta kal**. Yanlış numara −20, yanlış sıra −30, "hemen kapatırım" −40.

### Final – Enkaz altı
- Yürüme kapalı. Enerji saniyede 0,55 azalır, bez kullanılmazsa +0,5 daha.
- **Döngü:** 5–10 sn matkap gürültüsü → 6 sn **SESSİZLİK**
- **Düdük:** al, **ağzına götür** (VR), tetiğe bas. Masaüstünde E ile al, F ile çal.
- **Demir çubuk:** al, **boruya çarptır** (VR) ya da boruya yakınken tetiğe bas. Masaüstünde E ile al, boruya bakıp F.
- **Sessizlikte** düdük ya da boru: +150 puan, 3 işarette kurtarılırsın.
- **Gürültüde** işaret vermek: −3 enerji. **Bağırmak:** −20 enerji ve −50 puan.

---

## 9. Kontroller

**VR (Starter Assets varsayılanı)**
- Yan tuş (kavrama / grip): **seç** ve **tut**
- Tetik: tuttuğun aleti **kullan** (söndürücüyü sık, feneri aç)
- Sol çubuk: yürü · Sağ çubuk: ışınlan / dön
- Çömelmek ve eğilmek için gerçekten eğil

**Masaüstü**
`WASD` yürü · `Sağ tık` basılı tutup bak · `Sol tık` seç · `E` aleti al · `F` kullan (basılı tut) · `Q` bırak · `C` / `Ctrl` eğil · `G` depremi hemen başlat · `R` yeniden başlat · `Esc` ana menü

---

## 10. Kurallar

1. **Bütün isimler Türkçe:** script, değişken, metot, GameObject ve yorumlar (ör. `OyunYoneticisi`, `kalanSure`, `Tutustur()`). Dosya ve sınıf adlarında Türkçe karakter yok (`Yangin.cs`); oyunda görünen yazılarda Türkçe karakter var ("YANGIN SÖNDÜRÜCÜ").
2. **Grup belgelerinde isim sırası:** Yunis Teymurlu, Sabri Duruk, Batouchan Rıza.
3. **Kamera asla sarsılmaz** (mide bulantısı).
4. **Her yeni etkileşim hem VR'da hem masaüstünde çalışmalı** (bkz. 5.5).
5. **Sahneye kalıcı değişiklik = kurucu koduna yaz** (bkz. 5.1).
6. **Oyun metinleri AFAD önerilerine dayanmalı.** Yanlış davranış için karneye bir AFAD önerisi cümlesi yazılır.
7. **Quest performansı:** az ışık, parçacık sayısı sınırlı, modellerde 1K–2K doku.

---

## 11. Tarifler: yeni bir şey nasıl eklenir?

### Seçilebilir bir nesne (ör. "kapıyı kapat")
Kurucu kodunda:
```csharp
GameObject kapi = Kutu("Kapi", new Vector3(...), new Vector3(0.9f, 2.1f, 0.05f), "Ahsap_Koyu", grup);
EtkilesimNesnesi e = Etkilesim(kapi, "Kapıyı kapat", true /*sadece tahliyede*/, true /*bir kez*/);
Bagla(e, birGorev.Tamamla);           // bir görevi tamamla
Bagla(e, birScript.BirMetot);         // ya da herhangi bir public void metodu çağır
```
VR bağlantısı otomatik yapılır (`etkilesimler` listesine girdiği için). Nesnenin **tetik olmayan** bir Collider'ı olmalı, çünkü VR ışını tetik collider'ları görmez.

### Yeni görev
```csharp
Gorev g = GorevEkle(k.sistem, "Kapıyı kapat", 4 /*sıra*/, false /*zorunlu mu*/, 100 /*puan*/,
    "Karnede doğru yapılınca yazacak cümle", "AFAD önerisi (yapılmazsa / sıra yanlışsa)");
oyun.gorevler = new Gorev[] { ..., g };
```

### Ceza veren nesne
`CezaNesnesi` ekle, `puanCezasi` / `uyari` / `karneOlayi` / `afadOnerisi` doldur, `Bagla(e, ceza.Uygula)`.

### Deprem sonrası tehlike bölgesi
```csharp
HasarBolgesi h = HasarBolgesiYap("Hasar_X", HasarTuru.CamKirigi, merkez, boyut, 8f, gBolge);
h.gorsel = ...;  // deprem bitince görünecek nesne
oyun.tahliyedeAcilacaklar = new HasarBolgesi[] { ..., h };
```

### Depremde sarsılan / düşen eşya
`Fizik(nesne, kutle, true)` → sarsılır, kayar, devrilir.
`Fizik(nesne, kutle, false)` → deprem başlayana kadar asılı kalır, sonra düşer.
Level'ın sonunda `DepremiBagla(k)` çağrılmalı.

### Soru ekleme
```csharp
oyun.soruPaneli = SoruPaneliKur(k.sistem,
    Soru("Soru metni", "Seçenek A", "Seçenek B", "Seçenek C", 1 /*doğru: 0,1,2*/, "Açıklama / AFAD önerisi"));
```

### Oyun içinden mesaj ve karne
```csharp
OyunYoneticisi.Ornek.Uyar("Ekranda 4 sn görünen uyarı");
OyunYoneticisi.Ornek.DogruYap("Karneye doğru karar");
OyunYoneticisi.Ornek.HataYap("Karneye hata", "AFAD önerisi");
OyunYoneticisi.Ornek.Ceza(50, "uyarı", "karne olayı", "AFAD önerisi");
```

---

## 12. Gerçekçi modellere geçiş planı

Hocanın geri bildirimi: **modeller low-poly olmasın, daha gerçekçi olsun.** Oyun mantığı aynen kalacak, sadece görüntü değişecek.

**Sistem hazır:** `Assets/Models` klasörünün içine (alt klasör serbest, öneri: `Assets/Models/ARTCI/`) aşağıdaki isimlerle bir **prefab ya da FBX** koyun ve **ARTCI → 1** ile sahneleri yeniden kurun. Kurucu modeli bulur, **gerçek ölçüsünü koruyarak** (1 birim = 1 m) kutunun yerine koyar, tabanını yere oturtur ve kutuyu gizler. Yalnızca birimi yanlış gelen (2,5 kattan fazla büyük ya da küçük) modeller kutuya sığdırılır ve Console'a uyarı yazılır. Çarpışma kutuları ve oyun scriptleri kutuda kaldığı için **oyun mantığı hiç değişmez**. Model yoksa kutu görünür kalır, oyun bozulmaz.

**ARTCI → 6 - Model ve Doku Durumu** hangi modellerin bulunduğunu ve hangilerinin eksik olduğunu gösterir.

**Hazır gelen modeller:** `Assets/Models/ARTCI/` içindedir. `Kaynak/` (OBJ, gerçek ölçüde), `Dokular_Model/` ve `modeller.json` elle değiştirilmez; **ARTCI → 7 - Model Prefablarini Hazirla** bunlardan `Malzemeler/` (URP/Lit) ve `Prefablar/` klasörlerini üretir. `Prefablar/` içinde elle yapılan değişiklikler bu menüde silinir. 3000 üçgenden büyük modellerde Unity'nin Mesh LOD özelliği açıktır (uzakta sadeleşir).

### Modellerin hazırlanma kuralları
- **Kaynaklar:** Poly Haven (ücretsiz, gerçekçi), Sketchfab (ücretsiz ve indirilebilir olanlar), Unity Asset Store (ücretsiz paketler), Mixamo (karakter ve animasyon)
- Mümkünse **FBX** indirin, doku çözünürlüğü **1K ya da 2K** olsun (4K Quest'i yorar)
- Dosya adı **tam olarak** yuva adı olmalı (`Model_Sandalye.fbx` ya da `Model_Sandalye.prefab`). Prefab varsa FBX'e göre önceliklidir; materyalleri prefab'da düzeltip kaydetmek en temizi.
- Ölçek **gerçek boyut** (1 birim = 1 m). Prefab'ın merkezi **tabanın ortasında**, ön yüzü **+Z** yönüne baksın.
- Söndürücünün hortum ucu ve fenerin ışığı **+Z** yönüne baksın (tutulunca ileri sıksın / aydınlatsın)
- Materyaller **URP/Lit** olmalı. Pembe görünürse: **Edit → Rendering → Materials → Convert…**
- İndirdiğiniz modelin lisansını `Assets/Models/ARTCI/KAYNAKLAR.txt` dosyasına yazın (ad + site + lisans)

### Model yuvaları (prefab adları)
| Level | Prefab adları |
|---|---|
| Okul | `Model_OgrenciSirasi`, `Model_Sandalye`, `Model_OgretmenMasasi`, `Model_Dolap`, `Model_Kitaplik`, `Model_YaziTahtasi`, `Model_TavanLambasi`, `Model_Projeksiyon`, `Model_SirtCantasi`, `Model_CopKutusu`, `Model_Saksi`, `Model_Agac`, `Model_AlcakKitaplik`, `Model_Koli`, `Model_DuvarSaati`, `Model_YanginAlarmi`, `Model_OfisKapisi`, `Model_OkulDolabi`, `Model_AcilLamba`, `Model_YanginSondurucu` |
| Ev | `Model_YemekMasasi`, `Model_CalismaMasasi`, `Model_Koltuk`, `Model_Televizyon`, `Model_Buzdolabi`, `Model_MutfakTezgahi`, `Model_MutfakDolabi_Dar`, `Model_MutfakDolabi_Genis`, `Model_Tava`, `Model_Ayakkabi`, `Model_Avize`, `Model_YanginSondurucu`, `Model_EvSandalyesi`, `Model_TvUnitesi`, `Model_MasaLambasi`, `Model_Telefon`, `Model_Kapi_Kanat`, `Model_Kapi_Kasa`, `Model_AcilLamba`, `VFX_Fire_01_Medium` |
| Apartman | `Model_Yatak`, `Model_Komodin`, `Model_Gardirop`, `Model_ElFeneri`, `Model_TekerlekliSandalye`, `Model_YasliKadin`, `Model_Araba`, `Model_Araba2`, `Model_SokakLambasi`, `Model_Asansor`, `Model_Kapi_Kanat`, `Model_Kapi_Kasa`, `Model_AcilLamba`, `Model_Telefon` |
| Enkaz | `Model_Duduk`, `Model_Boru`, `Model_Moloz`, `Model_Levye`, `Model_BetonParca_1`, `Model_BetonParca_2`, `Model_BetonParca_3` |

### Dokular (duvar, zemin)
`Assets/Models/ARTCI/Dokular/` içine (Poly Haven → Textures, 1K, jpg/png):

| Doku adı | Nerede kullanılır |
|---|---|
| `Doku_Parke` | Sınıf, salon ve 1. kat zemini |
| `Doku_Fayans` | Koridor ve mutfak zemini |
| `Doku_DuvarFayansi` | Mutfak duvarı |
| `Doku_Siva` | İç duvarlar ve bina cepheleri |
| `Doku_Beton` | Merdiven, enkaz |
| `Doku_Cim` | Bahçe ve park |
| `Doku_Asfalt` | Sokak |
| `Doku_Kaldirim` | Yürüme yolları |
| `Doku_Ahsap` | Ahşap mobilyalar (kutu hâlindekiler) |
| `Doku_Hali` | Halılar |

Renk haritasını `Doku_Parke.jpg`, normal haritasını `Doku_Parke_Normal.jpg` diye adlandırın (normal harita isteğe bağlı, kurucu türünü kendisi ayarlar). `Doku_Parke_Maske.png` de isteğe bağlıdır: R = metal, G = gölge (AO), A = parlaklık. Dokular duvar ve zeminlere **gerçek ölçüde döşenir**, gerilmez.

---

## 13. Projenin şu anki durumu

**Çalıştığı görülenler (Unity'de denendi):** Level 1'in ilk sürümü kuruldu. Hazırlık, tehlike seçimi, deprem (eşyalar devriliyor), can kaybı, güvenli bölge ve HUD Play modunda çalıştı.

**Unity'de kuruldu:** 5 sahnenin hepsi hatasız kuruldu (VR bağlantıları tam), ana menü Play modunda açıldı.

**Yazıldı, uçtan uca oynanarak denenmesi gerekenler:** Level 2, Level 3, Final, alıştırma, artçı sarsıntı, 112 telefonu, ekran efektleri, düdük ve demir çubuk, model ve doku sistemi.

### Kalan işler (raporla tam uyum için)
- [x] Model ve doku yuvası sistemi (kod tarafı hazır)
- [x] Gerçekçi modelleri ve dokuları indirip `Assets/Models` içine koymak (bölüm 12)
- [x] Level 3'te artçı sarsıntı
- [x] Level 2'de yangının yerinin rastgele olması
- [x] Dumanda ekranın kararması ve öksürük sesi, hasarda ekranın kızarması
- [x] 112'nin sanal telefonla aranması
- [x] Ana menüde alıştırma bölümü
- [x] Düdüğü ağza götürme, demir çubukla boruya vurma
- [ ] Bütün level'ları masaüstü modunda baştan sona oynayıp hataları düzeltmek
- [ ] Quest build ve gözlükte uçtan uca test
- [ ] Teslimde istenirse: tanıtım videosu / sunum

---

## 14. Git ile ortak çalışma

- `.gitignore` Unity için hazır. `Library/`, `Temp/`, `Logs/`, `UserSettings/` repoya **girmez**.
- Unity'de **Edit → Project Settings → Editor → Version Control: Visible Meta Files** ve **Asset Serialization: Force Text** açık olmalı.
- `.meta` dosyaları **mutlaka** repoya girmeli. Silinirse bağlantılar kopar.
- **Aynı sahneyi iki kişi aynı anda değiştirmesin.** Sahne dosyaları birleşmez. Herkes kendi level'ında çalışsın; sahneyi kurucuyla yeniden kurmak en temiz yol.
- Çalışmaya başlamadan önce **Pull**, bitirince **Commit + Push**. Commit mesajları Türkçe ve kısa olsun ("Ev: söndürücü menzili düzeltildi").
- GitHub'da tek dosya en fazla **100 MB** olabilir. Büyük model veya dokular için Git LFS gerekir. Önce dosyayı küçültmeyi deneyin (1K–2K doku).

---

## 15. Yardımcı araç kullananlar için teknik notlar

Bu bölüm, projeyi bir yardımcı araca (kod asistanı vb.) anlatırken işe yarar. Bu README'yi ve ilgili `.cs` dosyalarını birlikte verin.

- **Unity 6.6 / URP / XRI 3.6.1.** XRI 3.x isim alanları: `UnityEngine.XR.Interaction.Toolkit.Interactables.XRSimpleInteractable`, `...Interactables.XRGrabInteractable`, `...Locomotion.Teleportation.TeleportationArea`.
- Kurucu XRI tiplerine **yansıma (reflection)** ile ulaşır (`Type.GetType("..., Unity.XR.Interaction.Toolkit")`). Böylece paket olmasa da proje derlenir. Olaylar `UnityEventTools.AddVoidPersistentListener` ile kalıcı bağlanır: `selectEntered`, `selectExited`, `activated`, `deactivated`.
- Işınlanma alanları **etkileşim katmanı 31**'i ("Teleport") kullanır.
- Tutulan aletlerde `farAttachMode = Near` ayarlanır (uzaktan tutulunca ele gelsin).
- VR ışını **tetik (trigger) collider'ları yok sayar.** Seçilebilir her şeyin normal bir collider'ı olmalı. `Bolge` ve `HasarBolgesi` bilerek tetiktir.
- Bölge kontrolü fizik tetikleyicisiyle değil, **her karede kafa konumunun kutu içinde olup olmadığına bakılarak** yapılır (ışınlanınca da doğru çalışsın diye).
- Panellerde Unity UI (Canvas / EventSystem) **yok**. Butonlar küp + `TextMesh` + `EtkilesimNesnesi`. TextMesh, kendi +Z yönüne bakan kişiye okunur; paneller `Quaternion.LookRotation(oyuncuBakisi)` ile döndürülür.
- Kaçınılacaklar: `FindObjectOfType` (Unity 6'da eskidi), `Rigidbody.velocity` (yerine `linearVelocity`), kamerayı sarsmak.
- `Random` → `UnityEngine.Random`. Tekrarlanabilir rastgelelik gerekirse `System.Random(tohum)` kullanılır.
- Yeni sahne eklenirse `Ilerleme.SahneAdlari`, `Ilerleme.LevelBasliklari` ve `ArtciSahneKurucu.SahneKur` içindeki `switch` güncellenmeli.
