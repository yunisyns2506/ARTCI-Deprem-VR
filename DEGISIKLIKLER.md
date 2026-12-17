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
