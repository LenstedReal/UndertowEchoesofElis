# Bilinen durumlar ve sınırlar — v2.0.0 (6 Aralık 2026)

- 2.0.0 Unity ile derlenmedi ve oynanmadı (bu ortamda Unity ve ekran kartı yok). İlk açılışta derleme hatası çıkabilir.
- Karakterlerin duruşu ve ölçeği, kodla kurulan mekânların görüntüsü, dalgalanan bayrak, korkutma zamanlamaları ve
  ses karışımı gerçek bilgisayarda görülmeli.
- Boğulmuş kız, dalgıç ve Yaratık görselden üretilmiş derin kabartma modellerdir; oyunda her zaman oyuncuya döner.
- Steam başarımları ve Steam Cloud, Steamworks.NET paketi eklenene kadar yalnızca yerelde çalışır.
- Seslendirme sentetik (İngilizce); 8 dilin metni yapay zekâ taslağıdır.
- EditMode testleri Unity Test Runner'da çalıştırılmadı.

Aşağısı 1.0.0'ın kaydıdır.

# Bilinen durumlar ve sınırlar — v1.0.0 (4 Aralık 2026)

Bu liste, yapılmamış ya da burada doğrulanamamış her şeyi açıkça yazar.

## Gerçek testler (şimdiye kadar)

- **0.3.0:** Unity Build Automation gerçek Unity'de hatasız derledi (#4). Build bulut bilgisayarda (AirGPU, NVIDIA L4, Windows Server 2025) açıldı: oyun çalıştı, sesler geldi, ekran tamamen pembeydi → 0.3.1'de düzeltildi.
- **0.3.1:** aynı makinede açıldı, görüntü doğru. Parlaklık ekranı yalnızca klavye/kolla geçildiği için telefondan ilerlenemedi → 0.3.2.
- **0.3.2:** ana menüye kadar gelindi; menü görseli üst üste binmişti, açılış ekranlarının sırası karışık göründü → 0.3.3'te düzeltildi.
- **Eski bir bilgisayarda oynanış (büyük olasılıkla 0.3.2, dokunmatik tuşlu sürüm):** oyun açıldı ve oynandı. Yer yer dondu, hafif takıldı, açılış ekranları gecikti; bir kez Windows mavi ekran verip yeniden başladı; tebeşir yazısı duvarda görünmüyordu → 0.4.0 donmalara, takılmaya ve yazılara yöneliktir. **Mavi ekranın sebebi bilinmiyor** (aşağıda).
- **0.3.3, 0.4.0, 0.5.0, 0.6.0 ve 1.0.0 henüz hiçbir gerçek makinede açılmadı.** Aşağıdaki "Doğrulanmadı" bölümü bu sürümler için geçerlidir.

## 0.4.0'da nasıl test edildi

Çalışma sırasında bulut ortamı sıfırlandı; commit edilmemiş değişiklikler ve test araçları kayboldu. Değişiklikler yeniden yazıldı, araçlar yeniden kurulmadı. Bu yüzden 0.4.0'ın güvencesi 0.3.3'ünkinden **zayıftır**:

- Sıfırlamadan önce: grafik ayarları, aşamalı yükleme ve dünyadaki yazı sistemi derleme kapısından geçti (0 hata); grafik ayarları ve yükleme başsız benzetimde koştu (201 kontrolün 200'ü; kalan biri eski kalite numaralandırmasını bekleyen test beklentisiydi).
- Sıfırlamadan sonra: yeniden yazılan kod yalnızca Unity'siz **fark denetiminden** geçti (0.3.3'e göre yeni sözdizimi/tip hatası yok). 0.5.0'da derleme kapısı Unity'nin gerçek kaynak koduna karşı yeniden kuruldu: 0.4.0 ve 0.5.0'ın bütün kodu oyun ve editör yapılandırmasında **0 hata, 0 uyarı** ile derlendi; 53 mantık testi geçti. Başsız benzetim **yeniden kurulmadı**: dört bölüm, üç son ve kayıt bu kodla baştan sona koşulmadı.
- Dünyadaki yazı sistemi (duvara oturtma, dile göre görsel, saydam mürekkep malzemeleri) hiç çalıştırılmadı ve hiç görülmedi. İlk gerçek build'de bakılacak ilk yer burasıdır: yazı duvarın içinde kalabilir, ters ya da soluk görünebilir.
- Otomatik çizim ölçeği ve yeni kalite kademeleri gerçek donanımda ölçülmedi; eşik değerleri hesapla seçildi.

## Mavi ekran

Bir oyun tek başına Windows'u mavi ekrana düşüremez; mavi ekranı sürücü ya da donanım verir (çoğunlukla ekran kartı sürücüsü, aşırı ısınma, bellek ya da güç kaynağı). Oyun yalnızca o sorunu tetikleyecek kadar yük bindirir. 0.4.0 yükü azaltır (düşük kademeler, çizim ölçeği, sisin kapanması) ama sebebi bulmadan "düzeldi" denemez. Teşhis için gerekenler: mavi ekrandaki durdurma kodu (örn. `VIDEO_TDR_FAILURE`), ekran kartı ve işlemci modeli, RAM, Windows sürümü, mümkünse `Player.log` ve F3 panelinin fotoğrafı.

## 1.0.0'da yapılanlar ve kalanlar

Eski listedeki sekiz maddenin durumu:

1. Yeni Oyun girişi ve perde başlık kartları: **yapıldı.**
2. Parlaklık ekranı: **yenilendi.**
3. Gemi duvarları: **yapıldı** (I. perdenin 7 iç mekânında posta, dirsek, süpürgelik; tavan kirişleri zaten vardı). II. perdedeki büyük enkazın içinde zaten kendi kaburgaları olduğu için oraya eklenmedi. Yelkenlerin kare kare yırtılması 1.0.0'da tamamen düzeldi.
4. İnsan figürü: **yapıldı** (beş yerde siluet yerine gerçek oranlı figür). Sahte Vanessa, Ruth, Thorne ve Crane oyunda yalnızca ses olarak var; onların bedeni hiç yoktu, eklenmedi.
5. Yağmur: görünür yağmur, yağmur sesi, su birikintileri, ıslak zeminler, yerde sıçramalar ve su birikintisinde halkalar **yapıldı.**
6. Seslendirme: **yapıldı** (710 kayıt, 10 dil; sonların anlatımı dahil). Bunlar sentez seslerdir; gerçek oyuncu kaydı değildir. Kayıtlar burada dinlenemedi; yalnızca süreleri, seviyeleri ve kırpılma ölçüldü. eSpeak NG ile yapılan diller (İngilizce, İspanyolca Adrian ve Fransızca kadın sesleri dışındakiler) belirgin biçimde robotiktir.
7. Başsız benzetim: **yeniden kuruldu ve koştu** (ayrıntı: `CHANGES.md` → 1.0.0). Üç sonun her biri 10 dilde anlatımından jeneriğin sonuna kadar benzetimde koştu; sonlara giden dallar mantık katmanında test ediliyor. Benzetimden yazılımla çizilmiş önizlemeler alındı; bunlar Unity ekran görüntüsü değildir.
8. Gerçek donanımda ölçüm: **burada yapılamaz.** Mavi ekranın görüldüğü 2 GB RAM'li bilgisayar için 0.6.0'daki bellek koruması ve çökme sonrası güvenli açılış duruyor.

Yeni sınırlar:
- Dışarıdan bir kapıya bakarken yağmurun dış katmanları kapının birkaç metre içinde görünebilir.
- Gemi iskeletinin ayrıntı düzeyi bölüm yüklenirken seçilir; oyun içinde kalite değişince bir sonraki yüklemede uygulanır.
- Tablo dokuları 1024 x 1024 (diğer dokular 2048); çerçeveye uzatılmaz, kırpılarak oturur.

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

9. **Seslendirme sentez seslerle.** 71 replik 10 dilde açık kaynaklı konuşma sentezi ile seslendirildi (Piper, eSpeak NG; ayrıntı `Tools/voices_README.md`, lisanslar `THIRD_PARTY_NOTICES.md`). Gerçek oyuncu kaydı değildir. Kod önce `vo_<anahtar>_<dil>`, sonra `vo_<anahtar>` adlı kaydı arar, yoksa kısa "mırıltı" çalar; gerçek kayıtlar `Resources/Undertow/Audio` altına aynı adlarla konursa onları çalar.
10. **Müzik ve efektler** bu oyun için kodla üretildi (özgün, telifsiz). Profesyonel bir ses tasarımcısının elinden geçmedi.
11. **Görseller** prosedürel: modeller koddan kurulur, dokular üretilmiş JPG'lerdir. Fotogerçekçi 4K sanat değil; tutarlı ve okunaklı bir "sisli gri kutu+" seviyesindedir.
12. **8 dil yapay zekâ taslağı** (Deutsch, Français, Español LatAm, Português BR, Русский, 简体中文, 日本語, 한국어). Hepsi eksiksiz ve testlerden geçiyor (yer tutucular, ipucu saatleri, iki sesin ayrımı) ama anadili konuşan birinin okuması gerekir. İngilizce ve Türkçe elden yazıldı. 1.0.0'da 10 dilin hepsi baştan sona denetlendi (175 düzeltme).
13. Rusçada 1724 belgeleri IM FELL English yerine EB Garamond ile görünür (IM FELL'de Kiril harfi yok).
14. Başarımlar yerel olarak kaydedilir; **Steam başarımlarına bağlı değil** (Steamworks entegrasyonu yok).

## Depo

15. Önceki sürümden kalan, oyunun hiçbir yerde kullanmadığı 18 adet 4K PNG doku (359 MB, Git LFS), 10 OBJ model ve 5 eski malzeme depodan kaldırıldı. Git geçmişinde (`08d09c2` ve öncesi) duruyorlar; gerekirse geri getirilebilir.
17. Yeni klasör ve dosyaların `.meta` dosyaları yok; Unity ilk açılışta üretir. Onları da commit'lemek gerekir.
18. Eski kod (40 betik), eski prefab'lar, eski JSON yerelleştirme ve eski test dosyası yeni mimariyle değiştirildi; git geçmişinde (`db30c12`) duruyorlar.
