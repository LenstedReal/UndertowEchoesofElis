# Undertow: Echoes of Vanessa

*Fifteen years ago, Adrian's little sister vanished into the sea. Now her lullaby is calling from the deep — and something down there has learned to speak with her voice.*

Birinci şahıs psikolojik korku oyunu · Windows / Steam · Unity 6 HDRP · 10 dil · LenstedReal

## Oyun

Oyunun tamamı [`unity-project/`](unity-project/) klasöründe: Unity **6000.3.27f1**, HDRP 17.3.0, sürüm **1.0.0**. Açma, build alma ve güncel durum: [`unity-project/README.md`](unity-project/README.md).

## Belgeler
| Dosya | İçerik |
|---|---|
| [`docs/01_STORY_BIBLE.md`](docs/01_STORY_BIBLE.md) | Hikâyenin tamamı, karakterler, kronoloji, 4 Act, 3 son, ipucu haritası, ninni (**spoiler**) |
| [`docs/02_GAME_DESIGN_AND_TODO.md`](docs/02_GAME_DESIGN_AND_TODO.md) | Sistemler, ses motoru, altyazı, yayıncı tasarımı, Faz 0–4 yapılacaklar, riskler |
| [`docs/03_PROTOTYPE_AUDIT_TR.md`](docs/03_PROTOTYPE_AUDIT_TR.md) | Web prototipinin denetimi: Unity'ye taşınanlar, çelişkiler ve kararlar |
| [`unity-project/CHANGES.md`](unity-project/CHANGES.md) | Sürüm değişiklikleri |
| [`unity-project/KNOWN_ISSUES.md`](unity-project/KNOWN_ISSUES.md) | Bilinen durumlar ve sınırlar |
| [`attachments/UNDERTOW_MASTER_PROMPT_TR.md`](attachments/UNDERTOW_MASTER_PROMPT_TR.md) | Üretim talimatı ve kalite çıtası |
| [`attachments/MASTER_PLAN_TR.md`](attachments/MASTER_PLAN_TR.md) | İlk ana plan |

## Durum
- [x] Story Bible, oyun tasarımı, prototip denetimi
- [x] Unity 6 HDRP projesi: dört bölüm, üç son, 10 dil, ayarlar, fotoğraf modu (0.3.0)
- [x] Unity Build Automation ile ilk Windows build'i (0.3.0): açıldı, sesler çalıştı, ekran pembe kaldı → 0.3.1'de düzeltildi
- [x] 0.3.1: görüntü doğru; 0.3.2: tıklanabilir menüler ve geçici dokunmatik test tuşları
- [x] 0.3.3: klavye + fareye dönüş (dokunmatik tuşlar kaldırıldı), başsız benzetimle baştan sona hata taraması, eski bilgisayarlar için otomatik kalite ve F3 tanı paneli
- [x] 0.4.0: eski bilgisayarlar için grafik ayarları ve çizim ölçeği, donmayan aşamalı yükleme, dünyadaki yazıların düzeltilmesi (10 dilde), genişletilmiş emeği geçenler
- [x] 0.5.0: menüden önce açılış sahnesi, oyunun kendi fare imleci
- [x] 0.6.0: 2048'lik dokular, yelkenler, fener ışığı, liman fırtınası, Adrian'ın altyazılı tepkileri (10 dil), az bellek koruması ve çökme sonrası güvenli açılış
- [x] 1.0.0: yağmur ve ıslak zeminler, konuşan karakterler (10 dilde 560 kayıt), insan figürleri, gemi içi iskelet, yırtık yelkenler, parlaklık ekranı, Yeni Oyun girişi, 10 dilde yazım denetimi, başsız benzetim
- [ ] 1.0.0'ın gerçek ekran kartlı bir Windows bilgisayarda oynanış testi
- [ ] Gerçek oyuncu kaydı (seslendirme), 8 dilin anadili kontrolü
- [ ] Steam sayfası + demo, Next Fest

## Geçmiş

İlk tarayıcı prototipi (React + three.js) 20 Kasım 2026'da repodan kaldırıldı; dört bölümün yerleşimi ve bulmacaları Unity'ye taşınmıştı. Kodu git geçmişinde duruyor (`19ff2e2` ve öncesi).
