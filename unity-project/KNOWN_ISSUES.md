# 3.1.1 sürümünde doğrulama bekleyen konular

[3.1.1 test kapsamı ve oynanış kontrol listesi](../docs/GUNCELLEME.md). Unity Cloud, Play Mode, GPU performansı, ses dengesi, eski oyuncu kayıtları ve canlı Steam oturumu doğrulanmadı. Yeni profiller Ultra ile başlar. Düşük bellekli makinelerde çözünürlük, gölge ve sis ayarlarını düşürmek gerekebilir. Steamworks.NET projeye eklenmiştir.

Aşağıdaki notlar 2.0.0 arşivine aittir. Güncel sürümün test sonuçları için yukarıdaki bağlantıyı kullanın.

# Bilinen durumlar ve sınırlar — v2.0.0 (6 Aralık 2026)

## Doğrulama
- 2.0.0 Unity ile derlenmedi ve oynanmadı (geliştirme ortamında Unity ve ekran kartı yok). İlk açılışta derleme hatası çıkabilir;
  hata metnini ya da F3 panelinin fotoğrafını gönder.
- C# kodu sözdizimi denetiminden geçti (102 dosya, 0 hata); API çağrıları gerçek tanımlarına karşı elle kontrol edildi.
- 10 dilin her biri 1022 anahtarın tamamını içeriyor; yer tutucular ve not uzunlukları denetlendi. EditMode testleri Unity
  Test Runner'da çalıştırılmadı.

## Görülmesi gerekenler
- Karakterlerin duruşu ve ölçeği, kodla kurulan mekânların ışığı ve görüntüsü, kalyonda dalgalanan Türk bayrağı.
- Korkutma ve kovalamaca zamanlamaları, saklanma yerlerinin yerleşimi (uymayan yer çalışırken atlanır ve günlüğe yazılır).
- Yeni 2K dokuların normal haritalarının yönü (yüzey pürüzü ters görünürse bildir).
- Yeni açılış: daktilo yazısının hızı ve tuş sesi, sayfaların sığması (özellikle uzun dillerde), stüdyo kartında
  "sunar" yazısının yeri, başlığın altındaki "The ocean never forgets." satırı, beş saniyelik sessizlik.
- Yeniden üretilen dokuz karakterin botları, paçaları ve etekleri (hareket ederken iskelete uyumu).

## İçerik
- Boğulmuş kız, dalgıç ve Yaratık görselden üretilmiş derin kabartma modellerdir; oyunda her zaman oyuncuya döner.
- Seslendirme sentetik (Piper, İngilizce); her dilde İngilizce ses ve kendi dilinde altyazı. Gerçek kayıtlar
  `Resources/Undertow/Audio` altına aynı adlarla (`vo_<anahtar>_<dil>.ogg`) konursa onlar çalar.
- Müzik ve efektler oyun için üretildi (sentez ve fiziksel modelleme); profesyonel ses tasarımından geçmedi.
  Açılışın daktilo tuşları ve uğultusu da böyle üretildi.
- Unity'nin kendi açılış ekranı kapalıdır; stüdyo kartının görselinde (`UI/boot_studio.png`) "Made with Unity"
  satırı geliştiricinin tercihiyle durur.
- `docs/steam/` altındaki tanıtım videosu kodla üretildi; oyun içi çekim değildir. Gerçek ekran görüntüsü ve
  oynanış videosu için oyunun bir Windows bilgisayarda çalıştırılması gerekir.
- Türkçe dışındaki 8 dil yapay zekâ taslağıdır; yayından önce anadili konuşan biri okumalı.
- Steam başarımları ve Steam Cloud, Steamworks.NET paketi eklenene kadar yalnızca yerelde çalışır (`docs/steam/README.md`).
- Ürün adı 2.0 ile `Undertow: Echoes of Elis` oldu; kayıtlar artık bu adın klasöründe (Windows: `%USERPROFILE%\AppData\LocalLow\LenstedReal\` altında).
- Koddaki bazı iç adlar (ör. `VoiceKind.Adrian` = Elis, `speaker.vanessa` = Tamsin, `a1_nessa` odası) 1.0'dan kalmadır;
  oyuncuya görünmezler, kayıt ve ses dosyası adları bozulmasın diye değiştirilmedi.

## Eski bilgisayarlar (2013 dolayı)

- Windows 10 21H1 (derleme 19043) ya da daha yenisi ve **DirectX 11 destekli, compute shader çalıştırabilen** bir ekran kartı şart. Windows 7 / 8.1'de açılmaz.
- İşlemciye gömülü eski grafiklerde (Intel HD 4000 / 4600 gibi) açılsa bile çok düşük kare hızı beklenir. O dönemin orta-üst ayrı kartlarında (GTX 660 / 760, R9 270 sınıfı) Düşük kalitede denenebilir.
  **Ölçülen:** Intel HD Graphics (Ivy Bridge, 128 MB VRAM) ile oyun açılıyor, menü ve 1. perde oynanıyor; 2.0.0'ın ilk
  build'inde 3. perde dakikalarca yüklenip dondu. Sebep, önceki perdelerin modellerinin bellekte kalmasıydı; artık her
  perde geçişinde eski modeller boşaltılıyor (yeniden ölçülmedi). Steam'de önerilen asgari: ayrı ekran kartı, 2 GB VRAM, 8 GB RAM.
- Oyun zayıf kartlarda ilk açılışta kendiliğinden Çok düşük ya da Düşük kademeyle başlar. Takılıyorsa: Ayarlar → Görüntü'de Çizim ölçeği'ni Otomatik yap ya da düşür, Sis'i Sade, Gölgeler'i Kapalı yap; yetmezse çözünürlüğü düşür.
- Açılmazsa ya da siyah ekran gelirse: ekran kartı sürücüsünü güncelle. Sebep `Player.log` dosyasına yazılır (`%USERPROFILE%\AppData\LocalLow\LenstedReal\` altındaki oyun klasöründe); o dosyayı ya da F3 panelinin fotoğrafını gönder.

## Donanım

- HDRP gerçek bir DirectX 11/12 ekran kartı ister. **VirtualBox / Hyper-V'nin varsayılan sanal ekran kartıyla çalışmaz** (siyah ekran, açılmama ya da çökme). Sanal makinede GPU geçişi gerekir; en güvenilir test gerçek bilgisayardır.
- Çince, Japonca, Korece metinler Windows'un sistem yazı tiplerini kullanır (Microsoft YaHei, Yu Gothic, Malgun Gothic). Bunlar yoksa Unity'nin genel yedek yazı tipine düşer.

