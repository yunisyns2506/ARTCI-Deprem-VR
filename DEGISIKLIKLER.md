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
