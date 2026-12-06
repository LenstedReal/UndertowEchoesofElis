# Değişiklikler (0.3–1.0, Echoes of Vanessa dönemi)

> Bu dosya 2.0 öncesinin kaydıdır. 2.0.0 sürüm notları: [`../CHANGELOG.md`](../CHANGELOG.md).

## 1.0.0 — 4 Aralık 2026

Yağmur, konuşan karakterler, gerçek insan figürleri, gemi içi iskelet, yeni parlaklık ekranı, Yeni Oyun girişi ve 10 dilde baştan sona yazım denetimi. 0.6.0'daki her şey bu sürümde de var. Bu ortamda Unity ve ekran kartı yok: sürüm Unity'nin kendisiyle derlenmedi ve gerçek bir bilgisayarda oynanmadı (ayrıntı aşağıda, "Bu sürümde ne çalıştırıldı").

### Hava ve gerilim
- **Yağmur (I–III. perde):** açık havada kameranın çevresinde üç katmanlı, rüzgârla hafif eğik yağan yağmur (kalite Çok düşük–Düşük'te tek katman). Yalnızca tavanı olmayan dış mekânlarda görünür; içeri girince bir saniyede söner, dışarı çıkınca yeniden başlar. Fener ve şimşek yağmuru aydınlatır, kendisi parlamaz.
- **Yağmur sesi:** dışarıda açık yağmur, içeride duvarların ardından boğuk yağmur; geçişte iki ses birbirine karışır. 24 saniyelik kesintisiz döngüler, ortam ses ayarına ve dinleme moduna bağlı.
- **Su birikintileri:** her perdede en çok 14 (odada en çok 3), açık havadaki düz ahşap ve taş zeminlerde; kapı ağızlarından, eşyalardan ve engellerden uzak, gerçek çarpıştırıcılarla denetlenerek yerleşir.
- **Islak zemin:** açık güverteler ve liman sokakları koyulaştı ve ıslak parlıyor (güverte parlaklığı 0,42 → 0,60, kaldırım 0,50 → 0,68). İç mekân zeminleri kuru kaldı.
- **Yağmur sıçramaları ve su halkaları:** açık havada yere düşen damlalar küçük sıçramalar yapar (Orta ve üstünde saniyede 70, Düşük'te 20, Çok düşük'te yok); yalnızca çatısız dış zeminde görünür, suda ve saçak altında asla. Su birikintilerinde halkalar açılır (Orta ve üstü). Hepsi tek çizimle, kare başına bellek ayırmadan çalışır; oyun duraklayınca durur.
- **Yağmur artık içe aktarma ayarına bağlı değil:** yağmur, sıçrama ve halka dokuları oyun açılırken kodla, gerçek saydamlık kanalıyla üretilir.
- **IV. perde (Batık Tapınak):** yağmur yok; yakında damlayan su ve 70–140 saniyede bir tapınağın sarsılması: derin taş gıcırtısı, ekran sarsıntısı, yakına düşen moloz, fenerin titremesi. Ses altyazısı 10 dilde.

### Karakterler konuşuyor
- **Seslendirme (10 dilde, açık kaynak, sıfır maliyet):** 71 replik × 10 dil = 710 kayıt. Adrian'ın 14 tepki ve 6 hikâye repliği, Nessa'nın 20 ve sahte Vanessa'nın 16 repliği, üç sonun 15 anlatım satırı. Her karakterin kendi sesi var: Adrian korkmuş, alçak sesli bir adam; Nessa uzaktan, yankıyla gelen sekiz yaşında bir kız; sahte Vanessa nefesli, hafif çift sesli ve tekinsiz bir kadın. İngilizcede sinir ağı tabanlı Piper (MIT) ve LibriTTS ile eğitilmiş ses modeli (CC BY 4.0), Fransızcada kadın seslerinde Piper'ın SIWIS ile eğitilmiş modeli (CC BY 4.0), İspanyolca Adrian'da Piper'ın kamu malı carlfm modeli, diğer dillerde eSpeak NG 1.52.0. Atıflar jenerikte. MBROLA sesleri, lisansları satılan bir üründe kullanımı yasakladığı için kullanılmadı. Kayıtlar oyunun dil ayarına göre çalınır (`vo_<anahtar>_<dil>`); kaydı olmayan replikte eski mırıltı çalar, altyazı süresi kaydın uzunluğuna göre ayarlanır. Ayrıntı ve yeniden üretme: `Tools/voices_README.md`.
- **Sonlar seslendirildi:** sakin, alçak sesli bir kadın anlatıcı; "Yüzey" sonunda annenin telesekreter mesajı telefon sesi ve bant cızırtısıyla; "Akıntı" sonunda Adrian'ın sudan gelen sesi. Uzun bir satırda sahne, kayıt bitene kadar bekler.
- **Nessa ve sahte Vanessa da tepki veriyor (12 yeni replik, 10 dilde):** fener yağsız kalıp sönünce ve Adrian'ın aklı toparlanınca Nessa; aklı kayarken ve karanlıkta oyalandıkça sahte Vanessa konuşur. Fısıltı omzun hemen arkasından gelir (Nessa solda, sahte Vanessa sağda); altyazıda yön işareti çıkar. Hikâyede sesleri ilk kez duyulmadan konuşmazlar.
- Tepkiler not, günlük, menü, ara sahne ya da başka bir konuşma sırasında söylenmez; altyazı kapalıyken de birbirinin üstüne binmez.

### Görüntü
- **Gemi içi iskelet (I. perde, 7 iç mekân):** yan duvarlarda 0,63–0,7 m arayla posta (kaburga) kerestesi; gövde duvarlarında duvardan 12 cm çıkar, ortada kalınlaşır. Her tavan kirişinin duvara oturduğu yerde demir cıvatalı kavisli dirsek; her duvarın dibinde süpürgelik kerestesi. Kapı ağızları, eşyalar ve eşyaların çevresi boş bırakıldı; hiçbirinin çarpıştırıcısı yok, oyuncunun başına değmez (en alçak dirsek 2,12 m). Kalite Çok düşük–Düşük'te sadeleşir (2.922 üçgen; Orta ve üstünde 11.672).
- **İnsan figürleri:** siluetlerin yerine gerçek oranlı, giyinik figürler (yetişkin 7,5, çocuk 5,5 baş boyu; yüz, kulak, el ve başparmak, ceket, elbise, gecelik, pantolon, çizme, saç): Vali'nin taş heykeli, pruva figürü, aynadaki çocuk, "Cevap" sonunda el ele yürüyen iki çocuk ve Nessa'nın bebeği. Figür başına 1.700–2.900 üçgen.
- **Tablolar:** kaptan kamarasında iki yağlı boya tablo (yelken açmış bir kalyon; soluk bir portre), limandaki meyhanede fırtınalı bir deniz manzarası. Fırça izi, çatlamış vernik, sararmış cila ve tuval dokusu kodla üretildi (`Tools/paintings.py`). Tablolar kapı, pencere, eşya ve gemi iskeletiyle çakışmayan uç duvarlarda; resim çerçeveye uzatılmaz, kırpılır.
- **Yelkenler:** 0.6.0'da yırtıklar hâlâ basamak basamak (kare kare) kesiliyordu; önizleme çiziminde görüldü. Artık kumaşın her sütunu yırtık bir çizgide biter ve delikler yuvarlak, düzensiz kenarlıdır; hiçbir yerde kare boşluk kalmaz.

### Açılış ve bölümler
- **Parlaklık ekranı yenilendi:** siyah üzerinde üç işaret (zar zor / görünür / net görünür), 16 basamaklı gri şerit, canlı değer göstergesi, `<` `>`, Sıfırla ve Onayla. Klavye (oklar/A-D, Enter, Esc, R), fare ve kol ile tam çalışır; Onayla açılışta seçili gelir, ekranda takılıp kalınmaz. Kaydedilen değer ve adımları değişmedi.
- **Yeni Oyun girişi:** siyah ekranda Adrian'ın üç satırlık anlatımı (gök gürültüsü ve gövde gıcırtısıyla), ardından "I. Perde — Lanetli Kalyon" başlık kartı ve geminin çanı. II–IV. perdeye ilk kez gelindiğinde kısa başlık kartı. Herhangi bir tuş 0,5 saniyeden sonra geçer. Kayıt yüklemede, Devam Et'te ve bölüm seçiminde gösterilmez; giriş sürerken oyun başlamaz ve duraklatma menüsü açılmaz.

### Metinler
- **10 dilde yazım ve anlam denetimi:** 175 düzeltme (en/tr/de/fr/es'te 71, pt-BR/ru/zh/ja/ko'da 104). Örnekler: Türkçede "figür başı" → "pruva figürü", "Vali'nin" → "Valinin", "Yakında" → "Yakınlarda"; Almancada, Fransızcada ve İspanyolcada anlam kaymaları ve hitap tutarlılığı; Japonca ve Korecede gemi adı "マーシフル / 머시풀" olarak birleştirildi. Ninninin iki biçimi ("küçük yan" / "küçük dalga") bilerek farklıdır ve her dilde korundu.
- **Hikâye denetimi:** bütün metinler Story Bible ile karşılaştırıldı (yıllar 1724/2009/2024, saatler 11:40 · 03:17 · 06:05, adlar, akrabalıklar, ninninin "yan / dalga" mantığı, ipucu haritası, üç sonun koşulları). Metinde çelişki yok. Kodda bir çelişki bulundu ve düzeltildi: III. perdede çağrıya cevap vermeyen oyuncu, tapınakta Nessa'nın ninnisini seçince "Cevap verdin" sesini ve seslerin serbest kaldığı sahneyi görüyor, ama yine "Akıntı" sonuna gidiyordu. Artık cevapsız kalan çağrıda sahte Vanessa konuşur ve Adrian aşağı çekilir; kural ("cevapsız kalan çağrı alınır") bozulmaz. Story Bible'a lostromo Will Ashby ile karısı Bess eklendi; "Yüzey" sonunun anlatımı metne uyduruldu.
- **Türkçe ikinci denetim:** 14 düzeltme daha. Örnekler: annenin mektubunda anlam hatası ("Aileden elimde kalan tek şey bu."), "Agnes gemisi", açılış satırı "Deniz, kendisine verileni alıkoyar.", başarımlarda son adları tırnak içinde, jenerikte "SESLENDİRME".
- **Yeni Oyun girişi hikâyeye uyduruldu:** ilk sürümde Adrian ninniyi "fırtınanın getirdiği bir şarkı" olarak duyuyordu; Story Bible'a göre ise Nessa on beş yıl önce kaybolmuştu ve Adrian'ı gemiye, bir enkazdan çıkardığı müzik kutusunun kendi kendine çaldığı ninni götürür. Üç satır 10 dilde buna göre yeniden yazıldı.
- Story Bible 1.0.0'a göre güncellendi: Adrian'ın kısa tepkileri ve giriş anlatımı, Nessa ile sahte Vanessa'nın kendiliğinden konuşmaları kurala bağlandı.
- 21 yeni anahtar; her dilde 753 anahtar.

### Düzeltmeler
- **Kayıt Yükle ekranı:** "[Del] Kaydı sil" yazısı 10 dilde "< Geri" düğmesinin üstüne biniyordu (başsız benzetimde ölçüldü); yazı düğmenin sağına alındı.
- **Undertow > Validate Project** adımları sesleri (`"step_" + zemin + ...`) eksik dosya sanıp üç yanlış hata veriyordu; artık yalnızca tam ses adlarını denetler.
- Seslendirmesi olmayan replikler için konsola her seferinde "missing audio clip" uyarısı düşmüyor.
- Dil oyun içinde değiştirilince ekranda duran altyazı eski dilde kalıyordu; artık silinir, sonraki satır yeni dilde gelir.
- Seslendirme kayıtları bellekte sıkıştırılmış tutulur ve çalarken çözülür: 710 kaydın hepsi oyuna girse de bellekte birkaç MB yer kaplar (2 GB RAM'li makineler için).

### Bu sürümde ne çalıştırıldı
- **Derleme kapısı** (Unity 6000.3'ün, HDRP 17.3'ün, Input System 1.11.2'nin gerçek C# kaynaklarına karşı): oyun 65 dosya, editör 70 dosya; 0 hata, 0 uyarı.
- **Mantık testleri:** 53/53 (dört perdenin bütün dalları, 10 dil tablosunun eksiksizliği ve yer tutucular dahil).
- **Varlık denetimi** (Validate Project'in kurallarının Unity'siz kopyası): her malzemenin dokusu, koddaki her ses adı, koddaki her metin anahtarı 10 dilde var; 0 hata.
- **Başsız benzetim yeniden kuruldu ve koştu:** oyunun kendi kodu Unity'nin yerine geçen ekransız bir motorda çalıştı. Açılış (dil → uyarı → yeni parlaklık ekranı → ana menü); 10 dilde 18 menü ekranı (3.083 yazı ölçüldü); I. perdede HUD, duraklatma, günlük ve ayarlar (781 yazı); dört perdenin girişi ve başlık kartları 10 dilde (16.072 ölçüm); Yeni Oyun → giriş → I. perde, hem girişi bekleyerek hem tuşla geçerek, ardından 60 saniye oynanış; II–IV. perde 30'ar saniye; kayıt ve yükleme. **Hiçbir senaryoda hata fırlatılmadı; hiçbir dilde yazı kutusundan taşmadı ya da başka yazının üstüne binmedi.** 0.6.0 kodunda bulunan tek gerçek kusur (Kayıt Yükle ekranındaki çakışma) düzeltildi ve düzeltme benzetimde doğrulandı. Ayrıca 10 dilde: dört perdenin 42 notu, mektubu, çizimi ve kaseti not okuyucuda (1.360 yazı ölçüldü), üç sonun her biri anlatım altyazıları ve son başlığıyla jeneriğin sonuna kadar, oradan ana menüye (30 koşu), cevap anı ve fotoğraf modu. **Hiçbirinde hata yok, hiçbir yazı taşmıyor ya da üst üste binmiyor;** en sıkı yer, "Yüzey" sonunda annenin iki satırlık altyazısı (Japonca, Korece, Çince, Rusça: kutunun %95'i). Sınırları: Windows'un Çince/Japonca/Korece yazı tipleri yerine benzerleri ölçüldü (±%10); fizik basitleştirilmiş.
- **Önizleme çizimleri:** başsız benzetimin kurduğu sahnelerin (oyunun kendi geometrisi, dokuları ve ışıkları) yazılımla çizilmiş görüntüleri. Bunlar Unity/HDRP ekran görüntüsü değildir: yağmur katmanları, sis ve ışık yaklaşık çizilir.
- **Çalıştırılmayanlar:** Unity'nin kendisiyle build (shader derleme, içe aktarma), gerçek bilgisayarda oynanış ve ölçüm. Sesler dinlenemedi; yalnızca süre, seviye ve kırpılma ölçüldü. Yağmur sıçramaları, su halkaları ve tablolar hiçbir ekranda görülmedi; boyutları ve sıklıkları hesapla seçildi.

## 0.6.0 — 4 Aralık 2026

2K dokular, fırtına, Adrian'ın tepkileri, eski bilgisayar koruması. 0.5.0'daki her şey bu sürümde de var. **Bu sürüm 1.0.0 değildir** ve gerçek Unity'de henüz denenmedi (kalanlar: `KNOWN_ISSUES.md` → "1.0.0 için kalanlar").

### Görüntü
- **Dokular 2048 x 2048:** 19 malzemenin hepsi (renk + normal haritası) 1024'ten 2048'e çıktı.
  - Gemi malzemeleri baştan üretildi: gövde ve güverte tek tek tahtalardan oluşuyor; damar, tahta araları, ek yerleri, çivi delikleri, tuz lekesi ve nem izi var. Düz duvarlar artık kaplama gibi görünür.
  - Yelken: dokuma kanvas, dikişli dikey kumaş şeritleri, su lekesi ve küf. Eski dokudaki gri kare yamalar kaldırıldı.
  - Halat (burgulu lifler), kumaş (dokuma), demir (pas ve oyuklar), pirinç (yeşil patina ve çizikler) de yeniden üretildi.
  - Taş, kaldırım, kiremit, sıva, kum, su, kâğıt ve parşömen 2048'e büyütülüp ince ayrıntı eklendi.
  - Dokuları üreten betik depoda: `unity-project/Tools/textures2k.py` (Python 3 + numpy + Pillow; sabit tohumla her seferinde aynı dokular).
- **Yelkenler:** yırtıklar artık kare kare eksik parça değil. Kumaş ince bir ızgarayla örülür; alt kenar düzensiz yırtılır, birkaç küçük yuvarlak delik açılır; rüzgâr bir tarafı biraz daha doldurur.
- **Fener ışığı:** #FF9227 (~2200 K) yerine #FFA34F (~2600 K). HDRP rengi doğrusal uzaya çevirince eski değer kırmızı-turuncu görünüyordu; yeni değer sıcak kehribar. Arayüzün turuncu vurgu rengi değişmedi.

### Fırtına ve gerilim
- Şimşek ve gök gürültüsü artık III. perdede (liman) de var; I. ve II. perdede daha sık (20–55 saniyede bir). Yakına düşen yıldırım ekranı sarsar.
- **Adrian konuşuyor:** çevresinde olanlara birinci ağızdan, kısa tepkiler veriyor; altyazıyla, seçili dilde (10 dil). Olaylar: yakına düşen yıldırım, karanlığa girmek, fenerin yağının azalması, varlığın yaklaşması, aklının kaymaya başlaması. Tepkiler birbirinin ve bölümün kendi repliklerinin üstüne binmez (en az 22 saniye arayla, aynı olay için 70–150 saniye), not, günlük ya da menü açıkken söylenmez.
- Bu satırların sesli okunuşu henüz yok (yalnızca altyazı).

### Eski bilgisayar koruması
- **Bellek koruması:** RAM'i 3,5 GB'tan az makinede dokular ayar ne olursa olsun en çok yarım boyutta, 2,6 GB'tan azda (2 GB'lık makineler) çeyrek boyutta tutulur.
- **Çökme sonrası güvenli açılış:** oyun çalışırken kayıt klasöründe bir `session.lock` dosyası tutar, düzgün çıkışta siler. Açılışta bu dosya duruyorsa (çökme, elektrik kesintisi, mavi ekran) oyun en hafif kademeyle başlar ve bunu 10 dilde bir bildirimle söyler; oyuncu ayarları sonra yükseltebilir.
- Sürüm 0.6.0. Yerelleştirme: 10 dilin her birinde 732 anahtar.

### Bu sürümde ne çalıştırıldı
- Derleme kapısı (Unity'nin gerçek C# kaynaklarına karşı): oyun ve editör yapılandırması 0 hata, 0 uyarı.
- Mantık testleri: 53/53 (10 dil tablosunun eksiksizliği dahil).
- Dokular: hepsi 2048 x 2048, döşenebilir, normal haritaları Unity kuralına göre (yeşil yukarı).
- **Çalıştırılmayanlar:** Unity'nin kendisiyle build, başsız benzetim ve gerçek cihaz testi. Dokular, yelkenler ve tepkiler oyunun içinde görülmedi.

## 0.5.0 — 1 Aralık 2026

Açılış sahnesi ve oyunun kendi fare imleci. 0.4.0'daki her şey bu sürümde de var. **Bu sürüm de 1.0.0 değildir** ve gerçek Unity'de henüz denenmedi (kalanlar: `KNOWN_ISSUES.md` → "1.0.0 için kalanlar").

- **Açılış sahnesi:** stüdyo kartından sonra, ana menüden önce. Siyah üzerinde iki satır belirir ve söner; ardından geminin çanı bir kez vururken başlık gelir ("UNDERTOW", altında "Echoes of Vanessa") ve başlığın altındaki ince çizgi ortadan dışa doğru kendini çizer. Tema müziği başlıkla birlikte girer. Herhangi bir tuş ya da fare tıklaması doğrudan menüye geçer; ekranın altında bunu söyleyen soluk bir satır durur. İki satır 10 dilde yazıldı.
- **Fare imleci:** koyu kenarlı, kehribar çizgili fildişi bir ok; koyu menülerde kolay bulunur. 32 x 32 pikseli kodun içinde saklıdır, içe aktarma ayarı gerektirmez. Bir şey ters giderse sistemin kendi imleci kalır.
- **Günlük**, onu açan tuşla da kapanır (önceden yalnızca Esc ile kapanıyordu).
- **Ayarlar:** sayfayı sıfırlama tuşu (R) artık önce onay sorar; tek tuşla bütün sayfa silinmez (10 dilde).
- Sürüm 0.5.0. Yerelleştirme: 10 dilin her birinde 716 anahtar.

### Bu sürümde ne çalıştırıldı
- **Derleme kapısı yeniden kuruldu:** oyunun bütün kodu, Unity'nin gerçek C# kaynak koduna karşı derlendi (UnityCsReference 6000.3 dalı, HDRP ve Core 6000.3, Input System 1.11.2; uGUI için yalnızca 1.0.0 kaynağı bulunabildi). Oyun (player) yapılandırması: 60 dosya, **0 hata, 0 uyarı**; editör yapılandırması: 65 dosya, **0 hata, 0 uyarı** (eskimiş API uyarıları dahil). Kapının duyarlılığı, bilerek yazılmış 10 hatalı satırla denendi: 10'unu da yakaladı.
- Mantık testleri: **53/53 geçti** (.NET 8 üzerinde kendi küçük test koşucumla; Unity Test Runner'da değil).
- İmleç verisi .NET'te çözüldü: 4096 bayt (32 x 32 x 4), beklenen boyut.
- Yerelleştirme betiği: 10 tabloda 716'şar anahtar; eksik, fazla, yinelenen ya da boş yok; kodun kullandığı anahtarların hepsi tabloda.
- **Çalıştırılmayanlar:** Unity'nin kendisiyle build (shader derleme, içe aktarma, HDRP varlığı), başsız benzetim (yeniden kurulmaya başlandı, bitmedi) ve gerçek cihaz testi. Açılış sahnesi ve imleç hiçbir ekranda görülmedi; açılışın süreleri ve yazı boyutları hesapla seçildi.

## 0.4.0 — 1 Aralık 2026

Eski bilgisayarlar için gerçek grafik ayarları, donmayan yükleme ve dünyadaki yazıların düzeltilmesi. İlk gerçek oynanış geri bildirimindeki şikâyetlere yanıt: oyunun yer yer donakalması, eski bilgisayarda takılma, tebeşir yazısının duvarda görünmemesi, dil ekranındaki "(taslak)" yazısı, yetersiz emeği geçenler.

**Bu sürüm 1.0.0 değildir.** Yeni açılış sahnesi, gemi duvarı / yelken gibi görsellerin yenilenmesi, insan figürü ve özel fare imleci henüz yapılmadı (liste: `KNOWN_ISSUES.md` → "1.0.0 için kalanlar"). **Gerçek Unity'de ve gerçek ekran kartında bu sürüm henüz denenmedi.**

### Performans ve grafik ayarları
- Kalite artık beş kademeli: Çok düşük / Düşük / Orta / Yüksek / Ultra. Kademe, altındaki ayarlar için hazır seviyedir; birini elle değiştirince kademe adının yanında yıldız çıkar.
- **Çizim ölçeği (yeni):** 3B görüntü %50–100 arasında daha az pikselle çizilip büyütülür; menüler ve yazılar net kalır. "Otomatik" seçilince oyun kare hızını izler: hedefin altına düşünce ölçeği kendisi düşürür, rahatlayınca adım adım yükseltir. Eski ekran kartları için en etkili ayar budur.
- Yeni ayarlar: Gölgeler (Kapalı–Yüksek), Sis ve ışık huzmeleri (Sade + üç kademe), Ortam gölgelemesi, Doku kalitesi (Yarım / Tam), Işık taşması. Hareket bulanıklığı Erişilebilirlik sekmesinden Görüntü sekmesine taşındı. Her ayarın altında ne işe yaradığını anlatan bir satır var (10 dilde).
- Ayarların hiçbiri süs değil: her biri HDRP'de kamera başına bir özelliği gerçekten açıp kapatır (gölge haritaları, temas gölgeleri, ortam gölgelemesi, hacimsel sis, hareket vektörleri, hareket bulanıklığı, alan derinliği, ışık taşması, film greni, renk sapması).
- Hacimsel sis en düşük kademede bile açıktı (eski kartlarda en pahalı etki). Artık "Sade" seviyesinde tamamen kapanır.
- Işıklar ve gölgeleri uzaklaşınca söner; gölge çözünürlüğü ve hangi ışıkların gölge düşürdüğü kademeye bağlıdır.
- HDRP varlığında oyunun hiç kullanmadığı özellikler kapatıldı (ekran uzayı yansımaları, SSGI, yüzey altı saçılımı, hacimsel bulutlar, su sistemi, decal, ışın izleme ve benzerleri): daha az shader varyantı, daha kısa derleme, daha az bellek. Bu ayar build'den önce kendiliğinden uygulanır.
- İlk açılışta kademe makineye göre seçilir (ekran kartı belleği, RAM, işlemci iş parçacığı sayısı, gömülü grafik). Eski ayar dosyaları yeni numaralandırmaya çevrilir.
- F3 paneli artık çizim ölçeğini, gölge / sis / ortam gölgelemesi seviyesini ve grafik API'sini de gösterir.

### Donmalar
- Bölüm artık tek karede kurulmuyor. Yükleme ekranı açıkken sırayla malzemeler, dünya, ağ (mesh) birleştirme, sesler ve yazı tipleri hazırlanır; sonra kamera bir tur çevrilerek shader'lar ve dokular oyun başlamadan ısıtılır. Yükleme ekranında ince bir ilerleme çubuğu var.
- Sesler ilk çalındıkları anda diskten okunuyordu (ilk kapı, ilk adım, ilk fısıltı anında takılma). Artık yükleme sırasında arka planda yüklenir (`Resources/Undertow/audio_index.txt`, 118 ses).
- Aşamalı yüklemede hata olursa 0.3.3'teki hata ekranı ve ana menüye dönüş aynen çalışır.

### Dünyadaki yazılar
- **Tebeşir yazısı artık duvarda.** Sebep: yazı taşıyan yüzeyler duvara doğru bakıyordu, yani oyuncuya arkaları dönüktü. Aynı hata yüzünden ana direkteki oyma, çerçeveli portre ve soyağacı boş görünüyor; iğnelenmiş çizimler ve deniz haritası ters (ayna görüntüsü) çıkıyor; geminin isim tahtası görünmüyordu. Hepsi düzeltildi.
- Yazılar artık nesnenin kendisine işlenir: tebeşir doğrudan duvar kaplamasına (konumu duvara ışınla oturtulur), oyma direğin eğrisine, tapınak yazıları bronz levhaya, enkaz adları boyalı tahtaya. Yazının arkasındaki kutu gibi tabelalar kaldırıldı.
- Dünyadaki yazılar seçili dilde görünür: 10 yazı × 10 dil = 100 görsel (`Resources/Undertow/Writing/`). Dil değişince yerinde güncellenir. Önceden yalnızca İngilizceydi ve Act II'deki dört enkaz tahtası aynı görseli paylaşıyordu.
- Türkçe metin: "PATIENCE" ve "MERIDIAN" gemi adları yanlışlıkla "PATİENCE" / "MERİDİAN" yazılıyordu.

### Arayüz
- Dil ekranı: başlık ekrandan taşıyordu ve "Idioma" iki kez yazıyordu. "(taslak)" eki kaldırıldı. Çince / Japonca / Korece dil adları, o dil seçili değilken de doğru yazı tipiyle çizilir.
- Not okurken altyazı, notun imzasının üstüne biniyordu; not açıkken altyazı gizlenir.
- Kilitli başarım işareti bazı yazı tiplerinde boş kutu olarak çıkıyordu.
- Emeği geçenler genişletildi (10 dilde): dünyanın nasıl kurulduğu, yazı tipleri ve sahipleri, lisans, motor ve paket sürümleri.
- Kullanılmayan `MainMenuKeyArt.png`, build'e girmesin diye `Resources` klasöründen `Art/KeyArt` klasörüne taşındı (silinmedi).
- Sürüm 0.4.0. Yerelleştirme: 10 dilin her birinde 713 anahtar.

### Bu sürümde ne çalıştırıldı
- Bu sürümün çalışması sırasında bulut çalışma ortamı sıfırlandı; commit edilmemiş değişiklikler ve test araçları (derleme kapısı, başsız benzetim) kayboldu. Değişiklikler aynı içerikle yeniden yazıldı; araçlar yeniden **kurulmadı**.
- Sıfırlamadan **önce**: grafik ayarları, kamera bağlantıları, ayarlar ekranı, editör kurulumu, aşamalı yükleme ve dünyadaki yazı sistemi derleme kapısından geçti (0 hata). Grafik ayarları ve aşamalı yükleme başsız benzetimde koştu: 201 kontrolün 200'ü geçti; kalan biri, eski kalite numaralandırmasını bekleyen test beklentisiydi (oyun hatası değil).
- Sıfırlamadan **sonra**, yeniden yazılan kodun tamamı için yalnızca **fark denetimi** yapıldı: 0.3.3 ve 0.4.0 kaynakları Unity olmadan derlenip karşılaştırıldı. 0.4.0'da yeni sözdizimi ya da tip hatası yok; yeni çözülemeyen adların hepsi beklenen Unity tipleri. Bu denetim gerçek derlemenin yerini tutmaz.
- Yeni kullanılan HDRP adları (25 kare ayarı, 23 pipeline ayarı, dinamik çözünürlük, kamera ve ışık üyeleri) Unity'nin 6000.3 HDRP kaynak koduyla karşılaştırıldı; hepsi orada var. Bu yalnızca adları doğrular; tiplerin ve davranışın doğruluğunu değil.
- Dünyadaki yazı sistemi hiçbir zaman çalıştırılmadı ve hiçbir ekranda görülmedi (yalnızca derlendi). Dil ekranı, altyazı ve başarım işareti düzeltmeleri yalnızca fark denetiminden geçti.
- Yerelleştirme betikle denetlendi: 10 tablonun her birinde 713 anahtar; eksik, fazla, yinelenen ya da boş anahtar ve yer tutucu uyuşmazlığı yok; kodun kullandığı anahtarların hepsi tabloda var.
- **Çalıştırılmayanlar:** Unity derlemesi, Unity Test Runner, 53 mantık testi, derleme kapısı ve başsız benzetimin 0.4.0 koduyla yeniden koşusu, gerçek cihaz testi. Görüntü, kare hızı ve bellek **ölçülmedi**.

## 0.3.3 — 22 Kasım 2026

Klavye + fareye dönüş ve kapsamlı hata taraması. Oyunun kendi kodu, Unity'nin yerine geçen başsız (ekransız) bir benzetimde baştan sona çalıştırıldı: açılış, bütün menüler, dört bölüm, üç son, kayıt/yükleme, klavye-fare kontrolleri. Bulunan hatalar aşağıda. **Gerçek Unity'de ve gerçek ekran kartında bu sürüm henüz denenmedi** (bkz. `KNOWN_ISSUES.md`).

### Kontroller
- **Dokunmatik test tuşları kaldırıldı.** Oyun yine klavye + fare (WASD / ok tuşları, fare ile bakış) ve kumanda ile oynanır. Dokunmatik tuşlar gerekirse git geçmişinde: `495d24a`.
- 0.3.2'nin tıklanabilir menüleri kaldı (parlaklık ekranındaki `<` `>` Onayla, menülerde "Geri").
- Tuş atarken Esc ile vazgeçince Ayarlar ekranı da kapanıyordu; artık yalnızca atama iptal olur.
- Uzun listelerde (Ayarlar, Başarımlar) fare tekerleği çalışmıyordu: liste her karede seçili satıra geri kayıyordu. Artık liste yalnızca klavye/kumanda ile gezinince seçimi izler.
- Act I'in başında yürüme / kullanma / günlük tuşlarını gösteren kısa ipucu eklendi (10 dilde).

### Oynanışı kilitleyen ya da bozan hatalar
- **Top güvertesine inen merdiven:** zemin çarpıştırıcıları olması gerekenden kalındı, oyuncunun başı güverte kenarına takılıyordu. Kat döşemeleri seviye derleyicisinin varsaydığı kalınlığa (0,3 m) indirildi.
- **Vanessa'nın kamarasının kapısı** yanlış katta kuruluyordu: kamara baştan açıktı, ön güvertede ise boşta duran bir kapı ve görünmez bir duvar vardı. Engeller artık kendi kapı aralığının zeminine kurulur.
- **Bölüm sonu:** bölümü bitiren olay iki kez tetiklenebiliyor, geçiş kararmasında oyun takılabiliyordu. Bölüm bitişi tek seferlik yapıldı; kararma artık durdurulan bir işleme bağlı değil, takılamaz.
- **Bakışı çeviren sahneler** (ör. "şuraya bak" anları) bir işlem kesilirse oyuncunun kontrolünü geri vermeyebiliyordu; kilit her durumda açılır.
- **Fener doluyken yağ şişesi:** şişe alınamıyor, ona bağlı hedef de ilerlemiyordu. Şişe yerinde kalır, hedef tamamlanır.
- **Act II sandık bulmacası** kayıttan yüklenince yanlış anahtarla eşitleniyordu (`a2c` → `a2x`).
- **Son sahneler:** kamera kayması oyunun toplam çalışma süresine bağlıydı; uzun bir oturumdan sonra Cevap ve Akıntı sonlarında kamera yüzlerce metre öteye gidebiliyordu.
- **Menü müziği** bölümlere taşıyordu; sahne değişirken kararmayla birlikte söner.

### Görüntü
- **Işık şiddeti:** nokta ve spot ışıklar lümen olarak yazılıyordu, HDRP 17 ise bu değeri kandela olarak okur; ışıklar tasarlanandan ~12,5 kat parlaktı. Dönüşüm eklendi. Sahneler 0.3.2'ye göre **belirgin biçimde daha karanlık** (tasarlandığı gibi: fener yakını aydınlatır, 5 m ötesi neredeyse siyah). Fazla karanlık gelirse Ayarlar → Görüntü → Parlaklık.
- **Ana menüde üst üste binen görüntü:** arka plan sahnesi ile menü görseli aynı anda çiziliyordu; menü artık yalnızca 3B sahneyi kullanır.
- **Açılış sırası:** dil / uyarı / parlaklık ekranları arasında menünün arka planı bir an görünüyordu. İlk açılış ekranlarının arkasında siyah perde var; menü yalnızca stüdyo kartından sonra gelir.
- **Boru biçimli modeller** (halatlar, lomboz halkaları, teyp sapı) yön değiştirince çöküyor ya da siyah yüzey veriyordu; kesit artık yol boyunca taşınıyor.
- **Kol (lever)** çekilince hiçbir şey görünmüyordu (kolun modeli yoktu); taban ve kol eklendi. Çan, ayna, sandık, kapak ve kadran hareketleri üst üste tetiklenince kaymıyor.
- **Farklı ekran oranları:** arayüz 4:3, 5:4, 16:10, 21:9 ekranlarda kesilmiyor (tuval artık her yönde en az 1920×1080). Menü gölgeleri ekran yüksekliğine uzar.
- **Kapalı mekânlar:** kamaraların ve ambarın kendi ortam ışığı ve sis ayarı kameraya hiç uygulanmıyordu (kamera o katmanı okumuyordu); içeriler açık güverte kadar aydınlık kalıyordu. Artık uygulanır.
- Hikâyede fenerin söndüğü anda alev gerçekten söner (önceden bir sonraki karede geri yanıyordu).
- Fotoğraf modunda sürüm yazısı fotoğrafa girmez.
- Kalite ayarı bölüm ortasında değişince var olan ışıkların gölgeleri de yeni ayara geçer (önceden bölüm yeniden yüklenene kadar eski kalıyordu).

### Eski bilgisayarlar için
- **İlk açılışta kalite, ekran kartına göre seçilir:** 1,8 GB'tan az görüntü belleği ya da 7 GB'tan az RAM → Düşük; 3,5 GB'tan az → Orta; diğerleri → Yüksek. Ayarlardan değiştirilebilir.
- **F3:** gizli tanı paneli (kare hızı, ekran kartı ve belleği, çözünürlük, kalite, sahne/oda/konum, son hata). Sorun bildirirken bu panelin fotoğrafı yeterli.
- **Hata ekranı:** bir bölüm kurulurken hata olursa siyah ekranda kalmak yerine sebebi yazan bir ekran çıkar; ana menüye dönülür ya da oyundan çıkılır. Kayıtlar etkilenmez.

### Diğer
- Ses motorunda `Start` adlı parametreli bir yöntem Unity'de her açılışta "Script error" uyarısı verirdi; adı değişti.
- Sürüm 0.3.3. Yerelleştirme: 10 dilin her birinde 689 anahtar.

### Bu sürümde ne çalıştırıldı
- Derleme kapısı (oyun ve editör yapılandırması): 0 hata, 0 uyarı.
- Mantık testleri: 53/53.
- Başsız benzetim: 6 senaryo, **201 kontrol, hepsi geçti** — açılış sırası; bütün menüler ve ayar sekmeleri; dört bölümün dünyasının kurulması (ağ ve çarpıştırıcı denetimi); Yeni Oyun'dan jeneriğe üç tam oynanış (üç son); 4:3 / 5:4 / 16:10 / 21:9 ve 10 dilde taşma denetimi; WASD, ok tuşları, fare, koşma, eğilme, fener, dinleme, günlük, duraklatma, fotoğraf modu, kayıt ve Devam Et; bir bölümün kurulurken bilerek bozulması (hata ekranı ve ana menüye dönüş).
- Benzetim Unity değildir: görüntü, ışık, ses karışımı ve kare hızı **ölçülmedi**.

## 0.3.2 — 22 Kasım 2026

0.3.1 bulut bilgisayarda açıldı: görüntü doğru (pembe ekran gitti), sürüm v0.3.1. Ama oyun telefondan Moonlight ile oynanırken ilerlenemedi: Moonlight'ın ekran kolu bu makinede Windows'a ulaşmıyor, dokunmalar oyuna yalnızca fare tıklaması olarak geliyor.

- **Dokunmatik test kontrolleri (geçici, yalnızca test için):** Oynanış sırasında ekranda tıklanabilir tuşlar var. Sol tarafta İLERİ / GERİ / SOL / SAĞ (aç-kapa), DUR, KOŞ, EĞİL, DÜZ BAK, < DÖN / ARKA / DÖN >. Sağ tarafta AL / KULLAN, FENER, DİNLE, GÜNLÜK, MENÜ. Dünyada bir yere dokununca bakış oraya döner, nişangâha dokununca bakılan eşya kullanılır. Kol ya da klavye kullanılınca tuşlar gizlenir. **Steam sürümünden önce kapatılacak:** `Scripts/Runtime/UI/TouchControls.cs` içinde `Enabled = false`.
- **Fare ve dokunmayla kullanım (kalıcı):** Parlaklık ekranına tıklanabilir `<`, `>` ve Onayla düğmeleri eklendi; önceden yalnızca klavye ve kolla geçiliyordu. Menülerin, günlüğün, ayarların ve galerinin sol altına tıklanabilir "Geri" eklendi. Jenerik, fare basılı tutulunca hızlanır.
- Sürüm 0.3.2.

## 0.3.1 — 22 Kasım 2026

İlk gerçek test: 0.3.0'ın Unity Build Automation build'i (#4) bulut bilgisayarda (NVIDIA L4, Windows Server 2025) açıldı. Oyun çalıştı, sesler geldi, ama ekran baştan sona pembe kaldı.

- **Sebep:** Build Automation, Unity'yi batch modda çalıştırır; projeyi açınca kendiliğinden çalışan kurulum bu modda atlanıyordu. Malzeme kütüphanesi `Resources` altına üretilmediği için HDRP Lit/Unlit shader'ları build'e girmedi. Ayrıca arayüzün tamamı koddan kurulduğu için `UI/Default` shader'ına build'de hiçbir şey bağlanmıyordu. Shader'ı bulamayan her şey Unity'nin hata rengiyle (pembe) çiziliyor.
- **Düzeltme:** Yeni `UndertowBuildPreprocess`, Build Automation dahil her build'den önce çalışır: malzemeleri üretir ve `UI/Default` ile `Sprites/Default`'u Always Included Shaders listesine ekler. Malzeme üretilemezse build pembe bir oyun çıkarmak yerine açık bir hata mesajıyla durur.
- `GraphicsSettings.asset` dosyasına Always Included Shaders listesi eklendi.
- HDRP shader'ları adla bulunamazsa paket yolundan yüklenir.
- Build Automation panelinde ek ayar gerekmez.
- Sürüm 0.3.1. Sağ alttaki sürüm yazısından yeni build'i ayırt edebilirsin.

## Depo temizliği — 20 Kasım 2026

Oyun koduna, sürüm bilgilerine ve oyunun `.md` belgelerine dokunulmadı. Silinenlerin hepsi git geçmişinde duruyor.

- Oyunun hiçbir yerde kullanmadığı eski sanat dosyaları kaldırıldı: 18 adet 4K PNG doku (359 MB, Git LFS), 10 OBJ model, 5 eski malzeme. Kodda, sahnelerde ve ayarlarda bunlara tek bir bağlantı yoktu. Taze bir klon artık 359 MB indirmez, Unity'nin ilk açılışı kısalır.
- Birebir aynı kopyalar kaldırıldı: ana üretim talimatının iki `.txt` kopyası (aslı `.md` duruyor), talimat paketinin `-2.zip` kopyası, `AbyssalRequiem_UnityAI_Pack.zip` (aynısı öteki Abyssal Requiem paketinin içindeydi), `artifacts/` içindeki iki görsel (aynıları `public/` içinde).
- Önceki teslimin artık var olmayan dosyaları gösteren iki SHA-256 listesi kaldırıldı.
- Repoda yalnızca oyun ve belgeleri kaldı. İlk tarayıcı prototipi (`src`, `public`, `server`, `scripts`, `migrations`, `.vercel`, çalışma alanı ayarları, web projesi ayar dosyaları ve `AGENTS.md`), `artifacts/` görselleri, ekteki referans görseller ve eski paket zip'leri kaldırıldı. Dört bölümün yerleşimi ve bulmacaları zaten Unity'ye taşınmıştı.
- Kalanlar: `unity-project/` (oyun), `README.md`, `docs/` (hikâye, tasarım, denetim), `attachments/` içindeki iki `.md` ve `.gitignore`.

## 0.3.0 — 20 Kasım 2026

Önceki sürüm (`db30c12`, Unity 6000.0.23f1) üzerine yeniden yapım. Onaylanan plana göre.

### Motor ve proje
- Unity **6000.3.27f1**'e geçildi; HDRP / core / shadergraph / vfx **17.3.0**, Input System 1.11.2, uGUI 2.0.0, Test Framework 1.4.5.
- `activeInputHandler` yalnızca yeni Input System; renk alanı Linear; grafik API'leri DX12 + DX11.
- HDRP varlığı doğru betik GUID'iyle yeniden yazıldı; ilk açılışta otomatik kurulum (HDRP ataması, build sahneleri, oyuncu ayarları, malzeme üretimi).
- Unity Build Automation tanımı yeni sürüme güncellendi; giriş noktaları aynı kaldı.

### Mimari
- Oyun kodu dört derlemeye ayrıldı: `Undertow.Logic` (Unity'siz, test edilebilir), `Undertow.Runtime`, `Undertow.Editor`, `Undertow.Tests.EditMode`.
- Sahneler boş kabuk; dört bölümün dünyası oyun açılırken veriden kurulur.
- Eski 40 betik, eski prefab'lar, eski JSON yerelleştirme ve eski test dosyası kaldırıldı (git geçmişinde duruyor).

### Oyun
- Dört bölüm hikâye kanonuna göre baştan kuruldu: kalyon (gövde, direkler, yelkenler, top güvertesi, 8 kamara), gemi mezarlığı (enkaz labirenti, çadır, çan teknesi, sis kapısı, koy), Port Saint-Clair (sular altındaki sokaklar, 5 bina, saat kulesi, Vali'nin konağı, aynalı salon, deniz merdivenleri), batık tapınak (aynalar, balina galerisi, sunak).
- Fener/yağ, gizli akıl sağlığı, dinleme, Echo/Mimic sesleri, ipucu sistemi, kontrol noktaları, 3 kayıt yuvası, bölüm seçimi, üç son ve gizli ninni.
- Arayüz: açılış (dil, uyarı, parlaklık, logo), ana menü, ayarlar (5 sekme), duraklatma, günlük, not okuyucu, fotoğraf modu, cevap anı, ekstralar, jenerik.
- 136 özgün ses, 55 doku, 5 OFL yazı tipi eklendi.

### Bu sürümün son geçişinde
- **Yerelleştirme:** 10 dilin tamamı, her biri 685 anahtar (arayüz, notlar, sesler, ipuçları, başarımlar, sonlar, jenerik, günlük satırları). İngilizce ve Türkçe elden; diğer 8 dil yapay zekâ taslağı.
- **Yerelleştirme testleri:** her tablonun okunması, eksiksizliği, bilinmeyen anahtar olmaması, yer tutucuların İngilizceyle eşleşmesi, boş değer olmaması, notların 80 kelimeyi aşmaması, iki sesin her dilde ayırt edilebilmesi, kadran saatlerinin ipuçlarında bulunması.
- **Yayıncı modu** artık gerçekten bir şey yapıyor: fotoğraf kaydedildiğinde tam yol (Windows kullanıcı adı) yerine yalnızca dosya adı gösterilir ve ses sınırlayıcı zorla açılır.
- Fotoğraf modunda kumandayla pozlama (L3/R3) ve odak (X basılı + LT/RT) eklendi.
- Sonların anlatıcı satırları konuşmacı adı olmadan gösterilir.
- Türkçede oyma yazı başlıkları büyük harfe doğru çevrilir (i → İ).
- Rusça için 1724 belgeleri Kiril harfli bir yazı tipine düşer.
- Doğrulayıcı `hud.` ve `toast.` anahtarlarını da denetler; `msg.bells_solved_` gibi önekleri yanlışlıkla eksik anahtar saymaz.
- Soy ağacı dokusu düzeltildi: Ruth Crane 1966–2021 (eskisi 1977'ydi; Adrian doğduğunda 15 yaşında oluyordu) ve bağlantı çizgileri gerçek bir ağaç gibi çizildi.
- `Resources/Undertow` altındaki ses, doku, yazı tipi ve dil dosyaları Git LFS dışında tutulur.
- README, bilinen durumlar ve üçüncü taraf bildirimleri yeniden yazıldı.
