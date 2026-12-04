# Bilinen durumlar ve sınırlar — v0.6.0 (4 Aralık 2026)

Bu liste, yapılmamış ya da burada doğrulanamamış her şeyi açıkça yazar.

## Gerçek testler (şimdiye kadar)

- **0.3.0:** Unity Build Automation gerçek Unity'de hatasız derledi (#4). Build bulut bilgisayarda (AirGPU, NVIDIA L4, Windows Server 2025) açıldı: oyun çalıştı, sesler geldi, ekran tamamen pembeydi → 0.3.1'de düzeltildi.
- **0.3.1:** aynı makinede açıldı, görüntü doğru. Parlaklık ekranı yalnızca klavye/kolla geçildiği için telefondan ilerlenemedi → 0.3.2.
- **0.3.2:** ana menüye kadar gelindi; menü görseli üst üste binmişti, açılış ekranlarının sırası karışık göründü → 0.3.3'te düzeltildi.
- **Eski bir bilgisayarda oynanış (büyük olasılıkla 0.3.2, dokunmatik tuşlu sürüm):** oyun açıldı ve oynandı. Yer yer dondu, hafif takıldı, açılış ekranları gecikti; bir kez Windows mavi ekran verip yeniden başladı; tebeşir yazısı duvarda görünmüyordu → 0.4.0 donmalara, takılmaya ve yazılara yöneliktir. **Mavi ekranın sebebi bilinmiyor** (aşağıda).
- **0.3.3, 0.4.0, 0.5.0 ve 0.6.0 henüz hiçbir gerçek makinede açılmadı.** Aşağıdaki "Doğrulanmadı" bölümü bu sürümler için geçerlidir.

## 0.4.0'da nasıl test edildi

Çalışma sırasında bulut ortamı sıfırlandı; commit edilmemiş değişiklikler ve test araçları kayboldu. Değişiklikler yeniden yazıldı, araçlar yeniden kurulmadı. Bu yüzden 0.4.0'ın güvencesi 0.3.3'ünkinden **zayıftır**:

- Sıfırlamadan önce: grafik ayarları, aşamalı yükleme ve dünyadaki yazı sistemi derleme kapısından geçti (0 hata); grafik ayarları ve yükleme başsız benzetimde koştu (201 kontrolün 200'ü; kalan biri eski kalite numaralandırmasını bekleyen test beklentisiydi).
- Sıfırlamadan sonra: yeniden yazılan kod yalnızca Unity'siz **fark denetiminden** geçti (0.3.3'e göre yeni sözdizimi/tip hatası yok). 0.5.0'da derleme kapısı Unity'nin gerçek kaynak koduna karşı yeniden kuruldu: 0.4.0 ve 0.5.0'ın bütün kodu oyun ve editör yapılandırmasında **0 hata, 0 uyarı** ile derlendi; 53 mantık testi geçti. Başsız benzetim **yeniden kurulmadı**: dört bölüm, üç son ve kayıt bu kodla baştan sona koşulmadı.
- Dünyadaki yazı sistemi (duvara oturtma, dile göre görsel, saydam mürekkep malzemeleri) hiç çalıştırılmadı ve hiç görülmedi. İlk gerçek build'de bakılacak ilk yer burasıdır: yazı duvarın içinde kalabilir, ters ya da soluk görünebilir.
- Otomatik çizim ölçeği ve yeni kalite kademeleri gerçek donanımda ölçülmedi; eşik değerleri hesapla seçildi.

## Mavi ekran

Bir oyun tek başına Windows'u mavi ekrana düşüremez; mavi ekranı sürücü ya da donanım verir (çoğunlukla ekran kartı sürücüsü, aşırı ısınma, bellek ya da güç kaynağı). Oyun yalnızca o sorunu tetikleyecek kadar yük bindirir. 0.4.0 yükü azaltır (düşük kademeler, çizim ölçeği, sisin kapanması) ama sebebi bulmadan "düzeldi" denemez. Teşhis için gerekenler: mavi ekrandaki durdurma kodu (örn. `VIDEO_TDR_FAILURE`), ekran kartı ve işlemci modeli, RAM, Windows sürümü, mümkünse `Player.log` ve F3 panelinin fotoğrafı.

## 1.0.0 için kalanlar

1. Yeni Oyun'dan önce bölüme özgü giriş sahnesi. (Menüden önceki açılış sahnesi 0.5.0'da eklendi; gerçek ekranda henüz görülmedi.)
2. Parlaklık (gama) ekranının yenilenmesi.
3. Görseller: 0.6.0'da dokular 2048'e çıktı, fener rengi düzeldi, yelkenler artık kare kare yırtılmıyor. Kalan: gemi duvarlarına geometri ayrıntısı (kaburgalar, kirişler).
4. İnsan figürü (şimdilik yalnızca siluet).
5. Yağmur: görünür yağmur, sıçramalar, su birikintileri, ıslak yüzeyler. (Şimşek ve gök gürültüsü I–III. perdede var.)
6. Adrian'ın tepkilerinin sesli okunuşu (açık kaynaklı, ücretsiz bir ses sentezleyiciyle); altyazıları 0.6.0'da 10 dilde var.
7. Başsız benzetimin bitirilmesi (motor çekirdeği yazıldı, henüz koşmadı); dört bölüm, üç son, kaydet/yükle ve 10 dilin baştan sona koşulması; benzetimden ekran görüntüleri.
8. Gerçek donanımda ölçüm. Mavi ekranın görüldüğü bilgisayarda büyük olasılıkla 2 GB RAM vardı; 0.6.0'daki bellek koruması ve çökme sonrası güvenli açılış bunun için.

## 0.3.3'te nasıl test edildi

Unity ve ekran kartı olmayan bir ortamda, oyunun kendi kodu Unity'nin yerine geçen **başsız bir benzetimde** çalıştırıldı (MonoBehaviour döngüsü, eşyordamlar, sahne yükleme, Input System tuş yolları, uGUI seçim/tıklama, kutu çarpıştırıcılarla fizik, karakter denetleyicisi). 201 kontrolün hepsi geçti: açılış, menüler, dört bölümün kurulması, üç tam oynanış (üç son), ekran oranları, 10 dil, klavye-fare kontrolleri, kayıt/yükleme.

Bu benzetimin **göremediği** şeyler: gerçek görüntü (ışık, sis, gölge, shader), ses karışımı, kare hızı ve bellek, HDRP'nin gerçek davranışı, Windows'a özgü pencere/çözünürlük geçişleri, gerçek kumanda. Benzetim "kod takılmıyor, kilitlenmiyor, hata fırlatmıyor, oyun baştan sona bitirilebiliyor" der; "güzel görünüyor ve akıcı" diyemez.

## Doğrulanmadı

1. **Unity Editor'de hiç açılmadı.** Kod, Unity 6000.3.27f1 / HDRP 17.3.0 / Input System 1.11.2 / uGUI kaynak kodundan üretilmiş API taslaklarına karşı derlendi (0 hata, 0 uyarı). Önceki sürümleri Build Automation gerçek Unity'de derledi; 0.4.0 için yeni build alınmalı (0.4.0'ın derleme durumu yukarıda).
2. **Gerçek ekranda oynanmadı.** Dört bölüm hem mantık katmanında hem başsız benzetimde baştan sona oynatıldı; 3B dünyada gerçek ışık ve sesle bir insan tarafından denenmedi. Görsel kusurlar (yanlış yöne bakan eşya, birbirine giren dekor, fazla karanlık köşe) ilk gerçek testte çıkabilir.
3. **Işık artık çok daha karanlık.** 0.3.3 ışık birimini düzeltti (lümen → kandela) ve kapalı mekânların ortam ışığını devreye aldı; sahneler 0.3.2'dekinden belirgin biçimde karanlık. Değerler hesapla ayarlandı, gözle değil. Fazla karanlıksa Ayarlar → Görüntü → Parlaklık; yine yetmezse bildir, pozlama değerini değiştiririm.
4. **Testler Unity'de koşmadı.** 53 test .NET 8 üzerinde kendi küçük NUnit uyumlu koşucumla geçti. Unity Test Runner'da (Mono) aynı sonucu vermeleri beklenir ama denenmedi.
5. **Performans ölçülmedi.** Kare hızı, bellek, yükleme süreleri bilinmiyor. Eski ya da zayıf ekran kartlarında oyun ilk açılışta Düşük kaliteyle başlar; yine de akıcı olacağı garanti değil. **F3** paneli kare hızını ve ekran kartını gösterir.
6. **Steam'e yüklenmedi.** Steamworks entegrasyonu yok.

## Eski bilgisayarlar (2013 dolayı)

- Windows 10 21H1 (derleme 19043) ya da daha yenisi ve **DirectX 11 destekli, compute shader çalıştırabilen** bir ekran kartı şart. Windows 7 / 8.1'de açılmaz.
- İşlemciye gömülü eski grafiklerde (Intel HD 4000 / 4600 gibi) açılsa bile çok düşük kare hızı beklenir. O dönemin orta-üst ayrı kartlarında (GTX 660 / 760, R9 270 sınıfı) Düşük kalitede denenebilir. **Hiçbiri ölçülmedi.**
- Oyun zayıf kartlarda ilk açılışta kendiliğinden Çok düşük ya da Düşük kademeyle başlar. Takılıyorsa: Ayarlar → Görüntü'de Çizim ölçeği'ni Otomatik yap ya da düşür, Sis'i Sade, Gölgeler'i Kapalı yap; yetmezse çözünürlüğü düşür.
- Açılmazsa ya da siyah ekran gelirse: ekran kartı sürücüsünü güncelle. Sebep `Player.log` dosyasına yazılır (`%USERPROFILE%\AppData\LocalLow\LenstedReal\` altındaki oyun klasöründe); o dosyayı ya da F3 panelinin fotoğrafını gönder.

## Donanım

7. HDRP gerçek bir DirectX 11/12 ekran kartı ister. **VirtualBox / Hyper-V'nin varsayılan sanal ekran kartıyla çalışmaz** (siyah ekran, açılmama ya da çökme). Sanal makinede GPU geçişi gerekir; en güvenilir test gerçek bilgisayardır.
8. Çince, Japonca, Korece metinler Windows'un sistem yazı tiplerini kullanır (Microsoft YaHei, Yu Gothic, Malgun Gothic). Bunlar yoksa Unity'nin genel yedek yazı tipine düşer.

## İçerik

9. **Seslendirme yok.** Konuşmaların yerinde kısa geçici "mırıltı" sesleri ve altyazı var. Kod, `vo_<anahtar>` adlı bir ses dosyası bulursa onu çalar; gerçek kayıtlar `Resources/Undertow/Audio` altına bu adlarla eklenebilir.
10. **Müzik ve efektler** bu oyun için kodla üretildi (özgün, telifsiz). Profesyonel bir ses tasarımcısının elinden geçmedi.
11. **Görseller** prosedürel: modeller koddan kurulur, dokular üretilmiş JPG'lerdir. Fotogerçekçi 4K sanat değil; tutarlı ve okunaklı bir "sisli gri kutu+" seviyesindedir.
12. **8 dil yapay zekâ taslağı** (Deutsch, Français, Español LatAm, Português BR, Русский, 简体中文, 日本語, 한국어). Hepsi eksiksiz ve testlerden geçiyor (yer tutucular, ipucu saatleri, iki sesin ayrımı) ama anadili konuşan birinin okuması gerekir. İngilizce ve Türkçe elden yazıldı.
13. Rusçada 1724 belgeleri IM FELL English yerine EB Garamond ile görünür (IM FELL'de Kiril harfi yok).
14. Başarımlar yerel olarak kaydedilir; **Steam başarımlarına bağlı değil** (Steamworks entegrasyonu yok).

## Depo

15. Önceki sürümden kalan, oyunun hiçbir yerde kullanmadığı 18 adet 4K PNG doku (359 MB, Git LFS), 10 OBJ model ve 5 eski malzeme depodan kaldırıldı. Git geçmişinde (`08d09c2` ve öncesi) duruyorlar; gerekirse geri getirilebilir.
16. `README_DELIVERY.md`, `DELIVERY_AUDIT.md` ve `Docs/` altındaki belgeler önceki teslimi anlatır (tarih kaydı). O teslimin SHA-256 listeleri artık var olmayan dosyaları gösterdiği için kaldırıldı.
17. Yeni klasör ve dosyaların `.meta` dosyaları yok; Unity ilk açılışta üretir. Onları da commit'lemek gerekir.
18. Eski kod (40 betik), eski prefab'lar, eski JSON yerelleştirme ve eski test dosyası yeni mimariyle değiştirildi; git geçmişinde (`db30c12`) duruyorlar.
