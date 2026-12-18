# Proje Durumu ve Yapılan Değişiklikler (`feat/gercekci-modeller-ve-kurgu`)

Bu dalda **ARTÇI: Deprem ve Sonrası** VR projesi; gerçekçi 3B modeller, fizik tabanlı VR/masaüstü etkileşim mekanikleri, yenilenen çok katlı mimari ve bölümler, pişirilmiş (baked) URP ışıklandırma ve güncel oynanış test düzeltmeleriyle güncellendi.

---

## 1. Modeller, Prosedürel Mimari ve Görsel Varlıklar
- **89 prefab model** (`Assets/Models/ARTCI/Prefablar/`) ve **67 PBR doku** (`Assets/Models/ARTCI/Dokular/` + HDR gökyüzü `Assets/Models/ARTCI/Gokyuzu/`) projeye entegre edildi (`KAYNAKLAR.txt` güncel).
- **`ArtciYapi.cs` prosedürel geometri ve doğrama sistemi** eklendi; her sahnenin birleştirilmiş mimari/mobilya ağları `Assets/Scenes/Veri/*_Aglar.asset` dosyalarına kaydedildi (`Market_Aglar.asset` >100 MB olduğu için Git LFS ile takip ediliyor).
- **Ağaçlar** dışarıdan düşük kaliteli model yerine proje içinde üretilen gövde/yaprak geometrisine geçirildi.
- **Özel ateş ve duman sistemi:** `Vefects_Ates` + özel `Assets/Shaders/Alev.shader`, `AtesAlani.cs`, `AtesHucresi.cs` ve `DumanKatmani.cs` ile yayılan yangın ve tavan duman katmanı eklendi.

## 2. Yeni Fiziksel Mekanikler (`Assets/Scripts/Mekanik/` — 29 script)
- **Afet çantası görevi kaldırıldı**; odak fiziksel deprem öncesi/sırası/sonrası mekaniklerine taşındı.
- **Akülü matkap + L-demir + vida ile mobilya sabitleme:** `AkuluMatkap.cs`, `LDemir.cs`, `Vida.cs`, `MobilyaSabitleme.cs` ile fiziksel sabitleme döngüsü kuruldu.
- **Gerçekçi yangın söndürücü (`Sondurucu.cs`, `Hortum.cs`):** Gövde, pim, kol ve hortum/lüle parçalı; pim çekilip doğru açı ve mesafeden sıkılmadıkça yangın sönmüyor.
- **Menteşeli / kayar fiziksel nesneler (`DonerKol.cs`, `VrTutamak.cs`, `ElNesnesi.cs`, `Tutunma.cs`):** Açılır mutfak dolapları, çekmeceler, kapılar, gaz vanası, sigorta şalteri ve ışık anahtarları (`IsikAnahtari.cs`).
- **Deprem hasarı ve çevresel tehlikeler:** `DevrilenMobilya.cs`, `DevrilenRaf.cs`, `KirilanCam.cs`, `CarpmaHasari.cs`, `GazKacagi.cs`, `DepremEfektleri.cs`.
- **İnsan karakterleri ve yönlendirme:** `Insan.cs`, `Konusma.cs`, `YolAgi.cs`, `KolYonlendirici.cs`, `Seslenme.cs` + bölüm senaryoları (`OkulSenaryosu.cs`, `EvSenaryosu.cs`, `MarketSenaryosu.cs`).
- **Masa altı / Çök-Kapan-Tutun (`VrGovdeTakip.cs`, `MasaustuTestKontrol.cs`):** Başlık/çömelme yüksekliğine göre dinamik kapsül alçalması ve yakın fiziksel tutma (`YakinTutmaFiltresi.cs`).

## 3. Yenilenen Bölümler ve Mimari
- **Ana Menü (`AnaMenu.unity`):** Çok katlı apartmanlarla çevrili mahalle parkı ve başlangıç ekranı.
- **Level 1 – Okul (`Level1_Okul.unity` — `ArtciSahneKurucu_OkulYeni.cs`):** Eşya sabitleme kaldırıldı; sınıfta diğer insanlar ve deprem anında karmaşa içinde doğru karar verme kurgusuna geçildi.
- **Level 2 – Ev (`Level2_Ev.unity` — `ArtciSahneKurucu_EvYeni.cs`, `_EvMimari.cs`, `_EvEsya.cs`, `_Tasima.cs`, `_Dograma.cs`):** 5 katlı Türk apartmanında detaylı 2+1 daire, açılır mutfak dolap/çekmeceleri, gaz/ocak/yangın/şalter, akülü matkapla mobilya sabitleme, kırılan camlar, devrilen eşyalar, merdiven kovası ve toplanma alanı. *(Oynanış testinde en çok beğenilen bölüm.)*
- **Level 3 – Market (`Level3_Market.unity` — `ArtciSahneKurucu_Market.cs`, `_MarketUrun.cs`):** Ev'e çok benzeyen eski `Level3_Apartman` kaldırılıp yerine devrilen reyon rafları, sepet ve ürünlerle yeni market bölümü eklendi.
- **Final – Enkaz (`Level4_Enkaz.unity` — `ArtciSahneKurucu_Enkaz.cs`):** Enkaz bölümü güncellendi.

## 4. Işıklandırma, Bake ve VR / OpenXR
- **Pişirilmiş ışıklandırma (`IsikHaritasi.lighting`):** Progressive GPU Lightmapper, Adaptive Probe Volumes (`*_SondaSeti.asset`), sahne başına `Lightmap` ve `ReflectionProbe` setleri, yerel göz uyumu pozlama hacimleri (`Pozlama_*.asset`) ve VR uyumlu `PostProcess_Gercekci.asset` (ACES Tonemapping, hafif Bloom).
- **VR / OpenXR:** OpenXR başlatıcısı ve kumanda profilleri açık; başlık bağlı olmayan bilgisayarda masaüstü test moduna otomatik düşer.

## 5. 16.12 Son Düzeltmeleri (Mutfak, Buzdolabı ve Ev Bake)
- **Mutfak dolap kapakları ve çekmece çakışması giderildi** (`ArtciSahneKurucu_Tasima.cs`, `ArtciSahneKurucu_EvEsya.cs`): Gizli menteşe ekseni (`PAY = 0.020f`, `oz = -0.019f`), `82°` açılma açısı, `0.040f` kulp çıkıntısı ve alt dolap menteşe yönü düzeltmesiyle 13 açık kapak/çekmecede **0 çakışma** doğrulandı.
- **Buzdolabı arka yüz ve alt tabanı eklendi** (`BuzdolabiArkasi` — `ArtciSahneKurucu_EvEsya.cs`): Devrildiğinde içi boş görünmemesi için metal arka sac, 15×25 soğutma ızgarası, kompresör yuvası, torna kompresör, bakır boru, etiket, ön uca kadar tam kapalı alt taban ve 4 köşe ayağı eklendi; açık çekmecelerle `7,7 cm` boşluk bırakacak şekilde `z = -3.47f` konumuna alındı.
- **`Level2_Ev` ışık haritası tekrar pişirildi (`IsikPisir()`):** Yeni sahne nesneleri için `LightingData.asset`, ışık haritaları, APV sondaları ve 10 `ReflectionProbe` yeniden bake edilip sahneye kaydedildi.

---

## 6. Güncel Proje Durumu ve Sonraki Oturum İçin Tespit Edilen Eksikler
Aşağıdaki maddeler 16.12 oynanış testi sonucunda not alındı (bir sonraki oturumda ele alınacak):
1. **Ev (`Level2_Ev`):** Sonuç ekranındaki *"Deprem başlarken ocak açıktı"* ceza koşulu (`EvSenaryosu.cs:112`) mantıksız — kaldırılacak veya anlamlı hâle getirilecek.
2. **Okul (`Level1_Okul`):** Sandalyeler ve insanların oturuş yönü ters, oyuncu oturamıyor; öğretmen masasındaki sandalye ve masa üstü eşyaları gereksiz/düzensiz.
3. **Etkileşim mekaniği:** *"Birini kurtar"*, *"Yardım et"*, *"Vur"*, *"Seslen"* gibi sadece tuşa basılarak tetiklenen ve hiçbir görsel/işitsel/fiziksel geri bildirimi olmayan metinsel aksiyonlar minimuma indirilecek veya gerçek geri bildirimli mekaniklere dönüştürülecek.
4. **Final – Enkaz (`Level4_Enkaz`):** Mevcut enkaz alanı gerçekçi dar bir enkaz boşluğu yerine fazla büyük bir oda gibi duruyor; baştan daha dar ve klostrofobik biçimde yeniden tasarlanacak.
5. **Sesler:** Oyundaki seslerin neredeyse tamamı yapay/kötü durumda; kaliteli ve gerçekçi ses tasarımına geçilecek.
6. **Diğer kalan işler:** Gerçek VR başlık testi, `README.md` / `BENIOKU.md` güncellemesi, kullanılmayan model temizliği ve son optimizasyon.

---

## 7. 17.12 Eğitim Simülasyonuna Geçiş ve Yeni Ev Akışı
- **Puan, yıldız, rekor ve zorluk kaldırıldı.** Sonuç ekranı yalnızca doğruları ve dikkat edilecekleri yazar.
- **Soru açıklamaları** panelin üstünde okunur hâle geldi.
- **Okul:** yere düşen çocuk olayı ve görevi tamamen kaldırıldı.
- **Ev:** bütün mobilyalar sarsıntıda sallanıyor, ayak sesi parke ve seramiğe uygun.
- **Ev'in yeni akışı:** deprem çantası (8 eşya) → sabitleme → 30 sn keşif → Çök-Kapan-Tutun → tahliye. "Deprem başlarken ocak açıktı" cezası ve "Ayakkabını giy" kaldırıldı.
- **Yeni altyapı:** gerçekçi eller, Türkçe sesli asistan ve alt yazı, yeşil/kırmızı alan halkaları, görev panosu.
- **Işık:** tavan birleşiminden sızan güneş çizgisi giderildi; `Level2_Ev` ışığı yeniden pişirildi.
- **Söndürücü iki elle kullanılıyor:** bir el tüpü, öbür el hortumun ucunu tutar; pim çekilip hortum tutulmadan tetik çalışmaz. Sıradaki parça parlar.
- **Deprem çantası elde taşınıyor:** kulpundan tutulup odalarda gezdirilir, eşyalar öbür elle içine atılır.
- **VR düzeltmesi (`OyuncuSecici.cs`):** kumandalar pim, hortum ucu, kapı kolu ve vana gibi tetik çarpıştırıcılı parçaları görmüyordu; artık tutulabiliyor.
- **Asistan sesi** robotik Windows sesinden doğal bir yapay zekâ sesine geçti (`Assets/Audio/KAYNAKLAR.txt`), kullanıcı tarafından onaylandı.

---

## 8. 17.12 — Okul ve Enkaz'a 3B Eller, Gerçek VR Kontrolü ve Enkaz Kurtarma Yenilemesi
- **Okul (`Level1_Okul` — `ArtciSahneKurucu_OkulYeni.cs`, `OkulSenaryosu.cs`, `BasCantasi.cs`, `DokunmaYeri.cs`, `EylemNoktasi.cs`):**
  - Gerçekçi 3B eller (`VrElGorseli` / `ElModeli`) ve fiziksel VR el kontrolü eklendi: tahliye planına yaklaşarak/dokunarak inceleme, sıranın altında ayak tutunma + çantayı elle başın üstünde koruma (`BasCantasi`), asansör düğmesine dokunma, el ağız hizasındayken seslenme (`Seslenme`), acil çıkış kapısı kolunu itme.
  - Sahne yeniden kurulup ışık haritası ve yansıma sondaları (`IsikPisir()`) yeniden pişirildi.
- **Final – Enkaz (`Level4_Enkaz` — `ArtciSahneKurucu_Enkaz.cs`, `EnkazYoneticisi.cs`, `KurtarmaciBeden.cs`, `AgizBezi.cs`, `DarbeYuzeyi.cs`, `Konusma.cs`):**
  - Gerçekçi 3B eller ve fiziksel VR etkileşimleri eklendi: bezle ağız-burun kapatma (`AgizBezi`), demir çubuk/düdük kavrama ve kullanma, yan duvara elle/çubukla vurma (`DarbeYuzeyi`), itfaiyecinin uzattığı eli gerçekten kavrayıp bırakmama (`VrTutamak` + erken kavrama desteği `VrElYakala`).
  - İtfaiyeci kurtarma sahnesi prosedürel tüm-beden ters kinematikle (`KurtarmaciBeden.cs`) yenilendi: açıklıktaki taşları iki eliyle kavrayıp oynatarak tek tek çekip yana bırakıyor, kazazedeye bakıyor, avuç avuca kenetlenip dışarı çıkarıyor.
  - Konuşma balonu (`Konusma.cs`) çalıştırma sırası (`[DefaultExecutionOrder(250)]`) ve baret üstü yüksekliği düzeltilerek itfaiyecinin yüzünü kapatması giderildi.
  - Sahne yeniden kurulup ışık haritası (`IsikPisir()`) pişirildi; masaüstü ve simüle VR modunda uçtan uca doğrulandı.
- **Market (`Level3_Market`):** Şimdilik mevcut hâliyle bırakıldı (ileride kaldırılması planlanıyor).
- **Bekleyen:** Gerçek VR başlık (Meta Quest / OpenXR) ile canlı test, kullanılmayan model temizliği ve son optimizasyon.

---

## 9. 18.12 — Quest 3S Testi Sonrası Sunum Kolaylıkları
Gerçek gözlükle yapılan testte bölümler geçilemedi; seviye tasarımı değiştirilmeden kontroller ve kurallar kolaylaştırıldı. Sahne dosyalarına dokunulmadı: değişiklikler oyun başlarken koddan uygulanıyor, ışık haritaları geçerli.
- **Tut / bırak (`TutmaModu.cs`, yeni):** taşınan eşyalar yan tuşa bir basışla tutulur, ikinci basışla bırakılır; çanta artık elden kayıp düşmez. Kapı kolu, vana, şalter, pim, masa ayağı ve itfaiyecinin eli basılı tutmayla kalır. Hortum ucu da bir basışla tutulur (`VrTutamak.yapiskan`).
- **Eşyayla yükselme:** elde tutulan eşya oyuncunun gövdesine (CharacterController) çarpmıyor; eşya ayağın altına girip oyuncuyu üst kata kaldıramaz. Bırakılan eşya gövdeden uzaklaşınca yeniden çarpışır.
- **Kırık kol görüntüsü (`ElModeli.cs`):** ön kol elin sırtını izliyor, bilek yarıdan fazla bükülmüyor; avuç yukarı ya da geriye dönünce kol burulmuyor.
- **Bölüm kilitleri kaldırıldı (`Ilerleme.cs`):** menüden her bölüm seçilebilir.
- **Can, enerji ve süre kaldırıldı (`OyuncuDurumu.cs`, `OyunYoneticisi.cs`):** yara, yangın, duman, enkazdaki enerji kaybı ve süre dolması bölümü bitirmiyor; hasarda ekran yalnızca kısa bir an kızarır. Sarsıntıda dışarı kaçmak ve gazlı ortamda kıvılcım da artık bölümü bitirmez, uyarı verir.
- **Zıplama:** hazır XR düzeneğindeki 1,25 m zıplama 0,3 m'ye indi, havada ikinci zıplama kapandı (`OyuncuSecici.cs`).
- **Tuş ipuçları (`KontrolIpucu.cs`, yeni):** bölüm başında Quest tuşları bir kez yazılır; 20 saniye ilerleme olmazsa sıradaki görevin hangi tuşla yapılacağı söylenir; sarsıntıda korunmayan oyuncuya Çök-Kapan-Tutun hatırlatılır.
- **Denendi (simüle VR):** çanta tek basışla elde kalıyor ve ikinci basışla bırakılıyor; kapı kolu tuş bırakılınca bırakılıyor; 500 hasarda can 100'de kalıyor ve bölüm sürüyor; ipuçları çıkıyor; kollar altı zor açıda burulmuyor. Eşyayla yükselme simülasyonda yeniden oluşturulamadı; düzeltme gözlükte denenmeli.
- **Okul'un acil çıkış kapısı (`OkulSenaryosu.cs`, `OyuncuSecici.cs`):** gözlükte açılmıyordu, çünkü kumandanın yakın tutma algılayıcısı "Ignore Raycast" katmanındaki tutamakları görmüyordu. Sandalyeye oturma tutamağı da aynı sebeple çalışmıyordu. Artık algılanıyorlar. Kapı ayrıca yazdığı gibi itilerek açılıyor: koluna elle dokunmak ya da kapıya yaslanmak yeter.
- **İnsanların oyuncuyu yukarı itmesi (`Insan.cs`):** yürüyen kişinin gövdesi oyuncunun içine girince oyuncuyu kaldırıp sıkıştırıyordu. Kişilerin gövdesi artık oyuncuyla çarpışmıyor; kişiler oyuncunun çevresinden dolanmaya devam ediyor. Kemik ölçüsü alınamayan kişide arada çıkan NullReference hatası da giderildi.

## 10. 18.12 — VR Optimizasyonu (Quest 3S + RTX 2060, hedef 72 FPS)
Gözlükte yaklaşık 50 FPS görülüyordu. 72'ye çıkmak için kare süresinin yaklaşık 1,45 kat kısalması gerekiyor.
- **Ölçüm:** `ArtciPerf.Olc()` (Editor) sahneyi Quest 3S'in iki gözü boyutunda (2 × 1832×1920) çizip süreyi ölçer. Oyunun kodu, fizik ve animasyon kare başına ~3,5 ms; asıl yük çözünürlükle büyüyen ekran kartı işi.
- **URP ayarları (`PC_RPAsset`, kurucu `UrpAyarlariniOptimizeEt`):** 4x → 2x MSAA, gölge 42 m / 4 kademe → 20 m / 2 kademe (4096 atlas kaldı; ilk kademe 4 m, yakın gölge yine keskin; ötesi pişmiş shadowmask), yumuşak gölge yüksek → orta, hiçbir gölgelendiricinin kullanmadığı opak doku kopyası kapatıldı, bloom çeyrek çözünürlük ve 4 adım.
- **Sonuç (aynı bilgisayar, aynı açılar):** Okul 14,3 → 11,9 ms, Ev 12,9 → 10,9 ms. Bunun ~4–5 ms'si çözünürlükten bağımsız; ekran kartının payı %23–25 azaldı.
- **Otomatik çözünürlük (`DinamikCozunurluk.cs`, yeni):** VR'da ekran kartının kare süresini izler. 72 Hz bütçesinin %90'ını aşınca göz çözünürlüğünü %10 düşürür (en az %70), rahatlayınca geri yükseltir. Adımlar arasında 2,5 sn bekler. Ev'de %85 çözünürlük 9,4 ms ölçüldü. Editörde URP ayar dosyası değişmesin diye kapanınca eski değeri geri yazar.
- **Frame Timing Stats** açıldı (ekran kartı süresini okumak için).
- **Tavan lambalarının gerçek zamanlı gölgesi kapatıldı (`PC_RPAsset` → Additional Light Shadows):** en büyük yük buydu; 4 lamba her karede yüzlerce eşyayı kendi gölge haritasına yeniden çiziyordu. URP ek ışık gölgesi kapalıyken pişmiş shadowmask gölgesini tam güçte uygular, bu yüzden duvar, dolap, sıra gölgeleri yerinde kalır; yalnız hareket eden eşyanın lamba gölgesi gider. Güneşin gerçek zamanlı gölgesi aynen sürüyor.
- **Küçük ve uzak eşyayı çizmeme (`UzakCizim.cs`, yeni):** 4 m'den küçük her eşyaya tek seviyeli LODGroup eklenir; ekranda çok küçük kalınca (ekran yüksekliğinin %1,5'i, LOD Bias 2 ile ~%0,75) ne kendisi ne gölgesi çizilir. 35 cm'den küçük eşyalar gerçek zamanlı gölge düşürmez. Modellerin kendi detay seviyeleri (Mesh LOD, modellerde zaten açık; 8–9 seviye) bununla birlikte çalışmaya devam eder (ölçüldü).
- **Masaüstü sonuçları (editör, oyun penceresi 1101×506):**

| Bölüm | Üçgen | Çizim çağrısı | Gölge düşüren | FPS |
|---|---|---|---|---|
| Okul | 2,06 M → 0,92 M | 1068 → 544 | 763 → 239 | 216 → 225–233 |
| Ev | 2,57 M → 1,38 M | 1809 → 1099 | 1162 → 470 | 201 → 206 |
| Enkaz | 1,31 M → 1,10 M | 471 → 436 | 251 → 218 | 251 → 263 |

  Editörde FPS'in tavanını artık editörün kendisi belirliyor: oyunun işi kare başına ~2,7 ms (çizim 1,2 ms, kod 0,4 ms, animasyon 0,25 ms), editörle birlikte ~4,3–4,8 ms. Ekran kartı bu pencerede ~1,5–2 ms. Exe'de editör yükü olmadığı için FPS daha yüksek çıkar; exe'de ölçülmedi.

