# ARTÇI: Deprem ve Sonrası

Sanal Gerçeklik dersi — Grup 6
Yunis Teymurlu, Sabri Duruk, Batouchan Rıza

Unity 6 + XR Interaction Toolkit ile Meta Quest için yapılmış, bölümlerden oluşan bir deprem eğitimi simülasyonu.

## Level'lar
| Level | Mekân | Ne öğretir? |
|---|---|---|
| 1 – Okul | Sınıf, koridor, yan bahçe | Karmaşada doğru karar, Çök-Kapan-Tutun, acil çıkış, yoklama |
| 2 – Ev | 2+1 daire, merdiven, toplanma alanı | Deprem çantası, mobilya sabitleme, güvenli alanlar, yangın, gaz, elektrik, tahliye |
| 3 – Market | Market, depo, otopark | İkinci çıkışı bilme, kalabalığı yönlendirme, yardım çağırma |
| Final – Enkaz altı | Yıkıntı boşluğu | Enerjiyi koruma, sessizlik anında düdük/boru ile işaret verme, bağırmama |

Puan, yıldız, rekor ve zorluk yoktur. Bölüm sonunda doğru yapılanlar ve dikkat edilecekler yazar; Deprem Karnesi AFAD önerilerini gösterir.

## Kurulum
1. `Assets/Scripts` ve `Assets/Editor` klasörlerini Unity projesinin `Assets` klasörüne kopyalayın (aynı isimli dosyaların üzerine yazın).
2. Unity'de üst menü: **ARTCI > 1 - Tum Sahneleri Kur (Menu + 4 Level)**
3. Açılan `AnaMenu` sahnesinde Play'e basın.

## Menü
- **ARTCI > 1**: bütün sahneleri kurar, Build Settings'i ayarlar
- **ARTCI > Tek Sahne Kur**: yalnızca bir sahneyi yeniden kurar
- **ARTCI > 2**: VR / masaüstü modu
- **ARTCI > 3**: bütün level'ları açar (test)
- **ARTCI > 4**: ilerlemeyi sıfırlar
- **ARTCI > 5**: Scene panelini ekran görüntüsü açısına getirir

## Kontroller
**VR:** yan tuş (kavrama) seç/tut (alet, çanta, masa ayağı, enkazda itfaiyeci eli), tetik aleti kullan (söndürücüde bir el tüpü, öbür el hortumu tutar), elle dokun/it/vur (acil çıkış, asansör, enkaz duvarı, ağız bezi), sol çubuk yürü, sağ çubuk ışınlan/dön, çömelmek için gerçekten eğil, başını iki elinle koru.
**Masaüstü:** WASD yürü, sağ tık bak, sol tık seç, E al/kullan, sol tık aleti kullan, Q bırak, C çök, sağ tık sarsıntıda başını koru, G depremi başlat, R yeniden başlat, Esc menü.
