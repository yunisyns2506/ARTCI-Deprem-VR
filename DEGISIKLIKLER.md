# Yapılan Değişiklikler (`feat/gercekci-modeller-ve-kurgu`)

Bu dalda **ARTÇI: Deprem ve Sonrası** VR projesine gerçekçi 3B modeller, fiziksel VR etkileşimleri, çok katlı Türkiye mimarisi, görev yönlendirme sistemi ve VR için optimize edilmiş ışıklandırma/post-processing eklendi.

## 1. Gerçekçi 3B Modeller, Dokular ve Ateş Efekti
- **55 / 55 model prefab'ı** (`Assets/Models/ARTCI/`) ve **10 / 10 PBR yüzey dokusu** gerçek dünya ölçülerine (`1 birim = 1 m`) göre dönüştürülüp URP/Lit materyalleriyle projeye entegre edildi.
- **Vefects Free Fire URP** ateş efekti (`Assets/Models/Vefects_Ates/`) eklendi; VR performansı için ısı dalgası (`Distortion`) ve parçacık ışıkları çıkarıldı, ateş ışığı ve ölçeği dengelendi.
- Tüm model/doku lisansları ve yapılan değişiklikler `Assets/Models/ARTCI/KAYNAKLAR.txt` dosyasına işlendi.

## 2. Fiziksel VR Etkileşimleri ve Oynanış Düzeltmeleri
- **Masa altına girme (Çök-Kapan-Tutun) düzeltmesi:**
  - `VrGovdeTakip.cs`: VR oyuncusunun `CharacterController` kapsülü başlık (HMD) yüksekliğini ve konumunu her kare takip ederek eğilince `0,45 m`'ye kadar alçalır.
  - `MasaustuTestKontrol.cs`: Çömelme yüksekliği ve `skinWidth` düzeltildi, masa altındayken üst engel kontrolü eklendi.
- **Fiziksel yakın tutma (`YakinTutmaFiltresi.cs`):** Yangın söndürücü, el feneri, düdük, demir çubuk, L-demir ve afet çantası eşyalarının uzaktan lazerle ele çekilmesi engellendi; VR'da yaklaşıp fiziksel olarak sapından (`TutmaNoktasi`) tutulması sağlandı.
- **Yeni fiziksel eğitim mekanikleri:**
  - **L-Demir ile mobilya sabitleme (`LDemirAparati.cs`, `SabitlemeYuvasi.cs`):** Yüksek dolap/kitaplık/gardırop duvar birleşimlerindeki yeşil hedef yuvalarına L-demir takılarak mobilyalar sabitlenir (sabitlenmeyenler depremde devrilir).
  - **Afet Çantası hazırlama (`AfetCantasi.cs`, `CantaEsyasi.cs`):** 5 acil durum eşyası (su, konserve, ilaç, fener, telsiz) odalardan toplanıp canlı sayaçlı (`0/5 → 5/5`) afet çantasına yerleştirilir.
  - **Sigorta Kutusu / Ana Şalter (`SalterKolu.cs`):** Level 2'deki "ayakkabını giy" görevi kaldırılıp giriş kapısı yanına fiziksel elektrik şalteri eklendi.
- **Diegetik yönlendirme arayüzü:** Duvara asılı `GÖREVLER` panosu (`GorevPanosu.cs`), görünür yarı saydam `Hayat Üçgeni` / güvenli bölge hacimleri (`GuvenliAlanGorseli.cs`), koyu yarı saydam HUD kartı ve duvar arkasından görünmeyen 3B yazı shader'ı (`Assets/Shaders/Yazi3B.shader`).

## 3. Çok Katlı Türkiye Mimarisi ve Sahne Kurguları
- **Level 1 – Okul (`ArtciSahneKurucu_Okul.cs`):** 3 katlı Türk okulu, 1. kat sınıfı (`9-A`), kalorifer petekleri, PVC pencereler, sınıf dolabı L-demir sabitleme, duvar görev panosu, merdiven kovasıyla çevre duvarlı asfalt okul bahçesine tahliye.
- **Level 2 – Ev (`ArtciSahneKurucu_Ev.cs`):** 5 katlı Türk apartmanının 1. katında `14 m × 10 m` geniş **2+1 daire** (merkezi antre, ayrı salon, ayrı mutfak, ayrı yatak odası), L-demir sabitleme, 5 eşyalı afet çantası, ocak yangını + söndürücü + sigorta şalteri, dışarıda asansörlü kat sahanlığı ve merdiven kovası.
- **Level 3 – Apartman (Gece) (`ArtciSahneKurucu_Apartman.cs`):** 5 katlı gece apartmanı, perde/kalorifer/gardırop sabitleme/Hayat Üçgeni, karanlık gece gökyüzü ve ışıklı komşu apartmanlar.
- **Final – Enkaz Altı (`ArtciSahneKurucu_Enkaz.cs`):** Kırık beton parçaları (`BetonParca_1..3`), çatlaktan vuran spot gün ışığı huzmesi, bükülmüş demirler ve enkaz görev panosu.
- **Ana Menü (`ArtciSahneKurucu_Menu.cs`):** Çok katlı apartmanlarla çevrili mahalle parkı.

## 4. Işıklandırma ve VR Optimizasyonlu Post-Processing
- `ArtciSahneKurucu_Isik.cs`: Sahnelere özel prosedürel gökyüzü (Gündüz / Akşamüstü / Gece / Enkaz), `Trilight` ortam ışığı, açılışta 1 kez hesaplanan `ReflectionProbe` ve VR dostu URP Global Volume (**ACES Tonemapping**, düşük maliyetli hafif **Bloom**, renk dengesi; Motion Blur / DoF kapalı).
- `PC_RPAsset.asset` (`MSAA 4x`) ve `PC_Renderer.asset` (yarı çözünürlüklü `SSAO`) VR performansı için ayarlandı.
