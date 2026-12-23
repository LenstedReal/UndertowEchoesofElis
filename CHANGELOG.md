# Sürüm notları

## 3.1.1 — Kaynak güncellemesi

- Açılış akışı, ana menü fırtınası, ses önizlemeleri ve perde fotoğrafları.
- Dört perdede yeni çevre, karakter hareketleri, etkileşim ve anlatı düzenlemeleri.
- 112 GLB güncellemesi, yeni pruva figürü ve cerrah masası, yüzey haritaları ve 52 yeni ses dosyası.
- Kayıt ve ayar kurtarma, üçüncü perde kararının sonlara yansıması, Steam başarımlarının yeniden eşitlenmesi.
- [Kurulum, test kapsamı ve üç sonun koşulları](docs/GUNCELLEME.md). Unity oynanış doğrulaması bekliyor.

## 2.0.0 — Echoes of Elis

Baştan yenilenmiş oyun: yeni hikâye, yeni açılış ve menü, yeniden kurulan dört perde, yeni sistemler.

**Hikâye ve açılış**
- Yeni ad ve hikâye: **UNDERTOW: Echoes of Elis** / *Elis'in Yankıları* (docs/01_STORY_BIBLE.md).
- Açılış, ilk çalıştırmada: dil ve parlaklık → daktiloyla yazılan içerik uyarısı → ışığa duyarlılık notu ve
  kulaklık önerisi → "LenstedReal Studio sunar" → geliştiricinin kısa notu (ilk oyunu; hikâyeden hiçbir şey
  anlatmaz) → beş saniye sessizlik → uzakta gövde gıcırtısı ve derin uğultu → derinlik sineması → başlık ve
  "The ocean never forgets." satırı → ana menü. Sonraki açılışlarda: kısa ışık ve kulaklık hatırlatması, stüdyo,
  derinlik, başlık, menü. Daktilo sayfasında bir tuş yazıyı tamamlar, ikincisi sayfayı çevirir.
- Unity'nin kendi açılış ekranı kapalı (proje kurulum betiği kapatır); stüdyo kartının görselindeki
  "Made with Unity" satırı ise geliştiricinin tercihiyle duruyor. Bayrak yok; bayraklar dil listesinde ve oyun
  dünyasında.
- Prolog "Sinyal" (2026): maskeli dalgıcın yeşil kask kamerası, sisteki kalyon, sarı yağmurluklu kız. Yalnızca
  Yeni Oyun'da bir kez oynar, atlanabilir.
- 1. perde Vera teknesinde başlar: müzik kutusu, annenin telsizi, iskelede sıkışıp kalan sağ çizme
  (sonrasında ayak sesi bir çizme bir çıplak ayak). Vera bağlıyken yelkenleri iniktir: ana yelken bumbada
  sarılı durur; açık yelken oyuncunun başladığı yerde gözünün önünü kapatmaz.

**Mekânlar**
- 1. perdede ambar kapağı açılmadan ambara inilemiyor: kapağın örtmediği merdiven boşluğuna güverteden atlanabiliyordu.
  Bir bayrakla açılan her oda (1. perde kapak merdiveni, 3. perde deniz merdiveni) açılana kadar her yönden kapalı.
- Eşyaların içinden geçilmiyor: yere basan, yolu kesecek büyüklükteki masa, fıçı, sandık, raf gibi eşyalar artık
  katı (kapı ağızları, hikâye eşyaları ve dar geçitler serbest kalır; Keeper eskisi gibi hareket eder).
- Kapıların önü serbest: katı hale gelen eşyalar kapı ağzının 2,4 m önüne konmaz, kapı 1,7 m'den açılır
  (1. perdede cerrahın kamarasının kapısı açılmıyordu).
- 3. perde: malikânedeki büyük merdiven çıkılabiliyor (basamaklar 0,48 m yükseliyordu, Lord'un beklediği sahanlığa
  çıkılamıyordu); bahçedeki kuru çitler artık parlayan turkuaz kutu değil. Uzaktaki kalyon (resim kartı) 2. ve 3.
  perdede sisin içinde, tabanı suyun altında ve yüzü hep oyuncuya dönük: yandan bakınca havada duran tahta gibi görünmüyor.
- Sınır koruması kapalı odaları da dışarı sayar: açılmamış bir odaya kayan oyuncu son güvenli noktasına döner.
- Görüntü: gölgelerde soğuk, ışıklarda sıcak hafif renk dengesi; normal haritaların çatlaklarını koyulaştıran mikro gölge
  (Düşük ve üstü); temas gölgeleri artık Orta kalitede de açık; parıltı (bloom) kalitesi kademeye göre.
- Kullanılmayan modeller oyuna girdi: 1997'deki genç Vera (1. perde, kıç güvertesinde bakınca kaybolan bir görüntü),
  genç Daniel (2. perde, kendi kampının küpeştesinde) ve ambar merdiveni (3. perde, depoda duvara dayalı, katı).
- 3. perde, papaza giden yol: tek parça burun kayası yamaç yolunun üstüne taşıp içinden geçilen bir duvar gibi
  duruyor, şapelin tahta zeminiyle aynı yükseklikte titreşiyordu. Kaya artık üç parça ve hep yürünen zeminin altında.
- Eğilerek geçilen yerler: 1. perde alt güverte koridoru, 2. perde Karanlık Geçit ve 4. perde gelgit tünelinde yola
  devrilmiş bir kiriş var (yerden 1,15 m); altından ancak eğilerek (Ctrl) geçilir, ayaktayken kısa bir ipucu çıkar.
- Perde geçişlerinde bir önceki perdenin bütün modelleri, dokuları ve malzemeleri bellekten atılır; zayıf
  ekran kartlarında 3. perdenin dakikalarca yüklenip donması buna bağlıydı.
- "Çok düşük" kalitede önemli ışıklar küçük bir gölge bırakır: gölgesiz eşyalar havada duruyormuş gibi görünüyordu.
- 2. perde geçitleri (Karanlık Geçit, Son Geçit ve diğerleri): batık gövdeler artık kendi kenarının dışına taşmıyor.
  Önceden bir gövde geçidin ağzını kapatıyor, oyuncu içinden geçip arkasını görüyordu ("yol var ama yok").
- Sınır koruması: oyuncu bir duvarın içine, gövdenin dışına ya da denizin üstüne kayarsa bir an içinde en son
  durduğu güvenli noktaya geri konur (her yürünebilir yer bir odadır; odaların dışı yasak bölgedir).
- 1. perde, Merciful Requiem: yeni hikâyeye göre döşendi; kıçta resmî ölçülerde, rüzgârda dalgalanan Türk bayrağı.
- 2. perde, gemi mezarlığı: babanın kampı, Tamsin'in teknesi, Keeper'ın odası, fener ve çan bulmacası.
- 3. perde, Saltmere: liman, sokaklar, şapelde Daniel, Ashcombe malikânesi (simli İngiliz bayraklı tablo),
  saat kulesi bulmacası (11:40, 03:17, 06:05).
- 4. perde, tapınak: mızrak düşüşü, Callum'un kamerası, Tide merdiveninde son kovalamaca.
- Üç son: Eve Dönüş (eski iskelede 70 yaşındaki Vera Elis'e sarılır), Kız Kardeş, Keeper.

**Karakterler ve modeller**
- 112 model oyunda: bütün karakterler (Elis, Vera, Daniel, Callum, Merrow, Hester, Ashcombe, Tamsin,
  boğulmuş kız, dalgıç, yaratık), mobilya, eşyalar, yapılar, gemiler, bayraklar, yaratık figürü.
- İki kötü varlık: kovalayan Keeper (Hester) ve ani korkutmaları yapan Yaratık.
- Dokuz MakeHuman karakteri yeniden üretildi: ayak biçimli kabuklar yerine tabanı ve topuğu olan gerçek bot ve
  ayakkabılar, düz kol ağzı, paça ve yaka kenarları, bacakları saran ceket etekleri, belli pantolonlar.
- Soy ağacı görseli (familytree_a.jpg) yeniden çizildi: gövde artık "Elis Whitlock, 1997" adının üstünden geçmiyor.

**Sistemler**
- Keeper: iz süren, sesi duyan, ışığı gören avcı; perde başına iki kovalamaca, çarpan kapılar.
- Saklanma: fıçı, dolap, ranza altı ve daha fazlası; aralıktan bakış, nefes tutma, Keeper'ın saklanma yerini araması.
- Yaratık korkutmaları: her perdede 5-6 tane, en az 4 dakika arayla, kovalamaca ve saklanma sırasında yok.
- Yüz parlaması korkutmasında kırpılmış yüz resmi artık yok (scare_face.png kaldırıldı): bakış bir an Keeper'a
  döner, ekranın kenarı kırmızıya çalar (Flaşları azalt açıkken daha yumuşak).
- 3D envanter (Tab): toplanan eşyalar gerçek modeliyle çevrilerek incelenir.
- El telsizi (R): annenin yaşlanan sesi, 10 çağrı. Beyin simgeli akıl göstergesi.
- Kameraya düşen yağmur damlaları, çatıya çarpan gerçek yağmur, aydınlatılmış atmosfer.
- Steam: 37 başarım (paket kurulunca Steam'e yansır), Steam Cloud ayarı belgede; güvenli kayıt (yedekli yazma).
- Kız, dalgıç ve Varlık görüntü kabartmalarında kenarlar elle izlenen hatlarla temizlendi (bacaklar, botlar, kollar, etek ucu); arka plan parçaları kalmadı.
- Çerçeveli soy ağacı modeli (soy_agaci) yeni soy ağacı resmini taşıyor.
- Eski kayıtlar için özel işlem yok: eski bir kayıt herkesinki gibi okunur, okunamıyorsa diğer bozuk kayıtlar gibi kenara alınır.
- Derleme düzeltmesi: Steamworks köprüsü (SteamworksBackend.cs + Undertow.Steam.asmdef) Steamworks.NET kurulana kadar `docs/steam/steamworks_bridge/` klasöründe duruyor; paket yokken bu ayrı derleme birimi Unity Build Automation derlemesini bozuyordu. Oyun şimdilik Steam kapalı derlenir.
- Derleme düzeltmesi: glTFast paketi Unity Build Automation'da oyun derlemesini bozuyordu (glTFast'sız test dalı derlendi, glTFast'lı sürüm derlenmedi). Paket kaldırıldı; 112 model `Resources/Undertow/Models/*.glb.bytes` olarak duruyor ve oyunun kendi okuyucusu `GlbLoader` ile açılıyor (düğüm adları, iskeletli karakterler, malzemeler ve dokular aynı). Model malzemeleri için üç yeni şablon malzeme: model_opaque, model_twosided, model_cutout (alfa kesmeli).
- Oynanış düzeltmeleri (ilk gerçek oynanıştan): 1. Perde'de ayak izleri artık kıç güvertesindeki yağ şişesine gidiyor ve bu bölümde ilk bulunan yağ şişesi "kıç güvertesinde yağ bul" görevini tamamlıyor. Model dokuları 1024 piksele indirildi (modeller 700 MB'tan 416 MB'a; bölüm yüklemesi çok daha kısa).
- docs/steam: 74 başarım simgesi (37 açık, 37 kilitli) ve tamamı kodla üretilmiş 47 saniyelik tanıtım videosu (telsiz, kalyon, kask kamerası, sisin tuttuğu çocukların kronolojisi 1724–1997, soy ağacı, çizim, nabız, atlayış, başlık; hiçbir sahnede yakınlaştırma yok)
  (oyun içi çekim değildir).
- Yeni ayarlar: gamma, kamera yağmur damlaları, flaşları azalt.

**Dil ve ses**
- 10 dilde tam metin; İngilizce seslendirme, her dilde kendi altyazısı. Açılış metinleri de 10 dilde.
- Açılış için yeni sesler: üç daktilo tuş vuruşu ve alçak su altı uğultusu (oyun için sentezlendi, dışarıdan
  kayıt yok).
- Jenerik: MakeHuman (CC0), flag-icons (MIT), Piper ses atıfları.

## 1.0.0

İlk sürüm (Undertow: Echoes of Vanessa).
