# ARTÇI: Deprem ve Sonrası

Sanal Gerçeklik dersi — Grup 6
Yunis Teymurlu, Sabri Duruk, Batouchan Rıza

Unity 6 + XR Interaction Toolkit ile Meta Quest için yapılmış, level'lı ve eğitici bir deprem farkındalık oyunu.

## Level'lar
| Level | Mekân | Ne öğretir? |
|---|---|---|
| 1 – Okul | Sınıf, koridor, bahçe | Deprem öncesi tehlikeleri fark etme, Çök-Kapan-Tutun, sakin tahliye |
| 2 – Ev | Salon, mutfak, giriş | Ayakkabı (cam kırıkları), önce ocağı kapatma, söndürücü kullanımı |
| 3 – Apartman (gece) | Yatak odası, dumanlı koridor, merdiven | Fener, dumanda eğilme, asansör kullanmama, engelli komşuya yardım, hasar tespiti, 112 |
| Final – Enkaz altı | Yıkıntı boşluğu | Enerjiyi koruma, sessizlik anında düdük/boru ile işaret verme, bağırmama |

Ek özellikler: Kolay/Normal/Zor, rastgele başlangıç noktası ve deprem şiddeti, can-süre-puan, 3 yıldız, kilitli level'lar, Deprem Karnesi (AFAD önerileriyle), kumanda titreşimi, kodla üretilen sesler.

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
**VR:** yan tuş (kavrama) seç/tut, tetik aleti kullan, sol çubuk yürü, sağ çubuk ışınlan/dön, çömelmek için gerçekten eğil.
**Masaüstü:** WASD yürü, sağ tık bak, sol tık seç, E al, F kullan, Q bırak, C eğil, G depremi başlat, R yeniden başlat, Esc menü.
