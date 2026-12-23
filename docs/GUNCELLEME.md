# Undertow | 3.1.1 · Güncelleme ve doğrulama

Unity Cloud için proje klasörü `unity-project`, editör sürümü `6000.3.27f1`. Kaynak güncellemesini 6703b49 üzerine uygulayın. Eski kayıtlarla denemeden önce kayıt klasörünün yedeğini alın.

Açılışta dil, parlaklık, korku ve ışık uyarıları, stüdyo kartı, geliştirici notu, dalış ve başlık akışı bulunuyor. Ana menüdeki yıldırım için ışık ayarını kontrol edin. Oynanışta hareket, ayak sesleri, eşya inceleme, anı sesleri, yakın çekimler, ayna, takip ve kayıt akışları değişti. 112 GLB dosyası değişti. Bazılarında yalnızca PBR malzemeleri yenilendi. Cerrah masası ve pruva figürü yeni geometri kullanıyor. Yeni karakter adlarında orta ad baş harfleri editoryal tercihtir. İngilizce ses kayıtları korundu. Türkçe telsiz, hedef ve final metinleri düzenlendi.

## Unity’de sınanacak oynanış

1. İlk açılış ile ikinci açılışı karşılaştırın. Işık azaltma açık ve kapalıyken menüyü kontrol edin. Yeni oyunda dalıştan Vera’ya geçin.
2. Birinci perdede kutuyu ve telsizi alın. Kalyonda çanları, ambarı, sandıkları ve kovalamacayı tamamlayın. Envanter açıkken inceleme ekranını açıp kapatın.
3. İkinci perdede batıkları, ip köprüyü ve iki çıkışı deneyin. Kaydı yükleyince doğma noktasını ve bulmaca durumunu kontrol edin.
4. Üçüncü perdede saatleri, galeri aynasını, kuyuyu ve Tamsin seçimini kontrol edin. Her kayıt yuvasından geri dönün.
5. Dördüncü perdede aynaları, sunağı ve kaçışı tamamlayın. Kutuyu Hester’a verip Tamsin’i bağışlamış ve en az dört çizim toplamışsanız Eve Dönüş, kutuyu verip bu koşullardan birini karşılamadıysanız Abla, tek başınıza kaçarsanız Sisin Sahibi beklenir.

## Test sınırları

Bağımsız .NET denetimi oyun mantığını, son koşullarını, temsilî kayıt dosyalarını ve C# sözdizimini kapsar. Unity API’leri, HDRP, animasyon, performans, ses dengesi ve gerçek girişlerle baştan sona oynanış için Unity’de test gerekir. EditMode ve PlayMode testleri proje içindedir. Bu paket bir Unity derlemesi değildir.

Kod ve içerik düzenlemesinde OpenAI Codex, açılış çizimlerinde yapay zekâ destekli üretim kullanıldı. Karakter kaynakları REOM.md içinde, bayrak çizim kaynakları unity-project/Docs/FLAGS.md içinde yer alır.

## 3.1.1 kontrolleri

Ayarlar → Oyun → Perde fotoğrafları varsayılan olarak kapalıdır. Açıldığında oynanan perde başına iki ayrı odada, aralarında en az 12 saniye ve 7 metre mesafe bulunan iki kare alır. Kayıt veya perde yeniden yüklenince çekim sayacı yenilenir. PNG dosyaları Unity persistentDataPath altında ActPhotos klasörüne yazılır. Bu işlem görüntüleri internete göndermez. Manuel fotoğraf modu ayrıca kullanılabilir.

Envanterde telsizi seçip F veya gamepad X ile duyduğunuz kayıtları sırayla dinleyin. Aynı tuş müzik kutusunu çalar ve okuma ekranında çizimi ters çevirir. Ses sekmesinde seslendirme, efekt, ortam ve müzik örnekleri bulunur. Ana menüde ışık azaltma kapalıysa ilk şimşek yaklaşık 3,5 saniye sonra çakar.

## Üretim ve bağımlılıklar

Unity 6000.3.27f1, HDRP/Core/Shader Graph/VFX Graph 17.3.0, Input System 1.11.2, uGUI 2.0.0, Steamworks.NET 2025.165.0. Tam liste unity-project/Packages/manifest.json içindedir. Otomatik güncelleme yerine proje sürümleri korundu. Python, NumPy, Pillow, Blender 4.3.2 ve FFmpeg çevrimdışı varlık üretimi, render ve kontrol için kullanıldı. C# denetimleri .NET 8, Roslyn ve NUnit ile yürütüldü. MakeHuman ve Reom atıfları ile Piper ses kaynakları unity-project/THIRD_PARTY_NOTICES.md içindedir.

Dört perde için güverte ve resifler, gelgit kıyısı ve batıklar, Saltmere yamaçları ve rıhtım, sualtı galerisi ve balık sürüsü eklendi. 52 ses dosyası yeniden üretildi. 37 Steam başarımı için 74 görsel ile on dilde metin listesi docs/steam altında. Steamworks yönetim panelinde kayıt ve yayın yapılmadı. Gerçek App ID projeye gömülmedi. Unity Cloud derlemesinde Steamworks.NET paketini çözümlemek için GitHub erişimi gereklidir.

## Dosya kapsamı

Önceki main sürümüyle ikili karşılaştırmada 112 modelden 53'ünün konum veya indeks dizisi, 105'inin gömülü görsel listesi değişti. Bu iki grup kesişir. Dört modelde her iki veri de korunur. Bu sayılar modelin tamamının yeniden tasarlandığını göstermez. Deniz haritası, soy ağacı, isim levhası, portre ve kabartmada yazılarla çizimler korunarak yeni yüzey haritaları üretildi. Araç unity-project/Tools/archive_surfaces.py içinde. Klasörlerdeki değişmeyen dosyalar ana daldan alınır. Projenin tamamı sıfırdan yazılmadı.

## Son denetim ve geriye uyumluluk

Dağıtılan ZIP tam kaynak ağacını içerir. Termux betiği değişmeyen dosyaları da içeren ağacı temiz bir main kopyasına uygular. Git yalnızca değişiklikleri hazırlar. Mevcut yerel depolara dokunulmaz.

Altı sahnenin dosya yolları, GUID değerleri, editör kurulum sırası ve HDRP referansı korundu. Oyunun dünyaları sahne yüklenince kodla oluşturuluyor. Kurulum sürümü 6 oldu. Editör eski malzeme önbelleğinde bir tanım eksikse kurulumu yeniden çalıştırır. Otomatik derlemede malzemeler tekrar üretilir, 16 rota ve kayıt sınırları kontrol edilir. Unity Test Runner içindeki ResourceTests açılış kaynaklarını, şimşek seslerini ve yüzeyleri sınar. Editor Play Mode testi ayrıca 112 modelin oyun yükleyicisiyle açılmasını, render bileşenlerini ve hata shader'ını denetler. Bu Unity testleri bu ortamda çalıştırılamadı.

Kayıt biçimi 4 korundu. Bellekteki kontrol noktası artık diskteki eski perdeye göre önceliklidir. Yanlış perdeye ait bölüm kopyası, geçersiz süre veya geçersiz perde numarası kurtarma akışına yönlendirilir. Geçersiz bir yazma isteği geçici kopyayı ezmez. Geçersiz çözünürlük ayarı masaüstüne geri döner. İlk profil ve grafik sıfırlama Ultra seçer. Önceden kaydedilmiş geçerli seçimler korunur.

Python 3 ile unity-project/Tools/release_check.py dosyası kaynak adlarını, sahneleri, ses dizinini, dil dosyalarını ve başarım simgelerini karşılaştırır. audit_media.py ve verify_glb.py ayrı olarak ses, resim ve model dosyalarını açar. Kaynak doğrulaması Unity derlemesi ya da ekran kartında performans testi yerine geçmez.
