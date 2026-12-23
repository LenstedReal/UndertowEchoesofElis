# UNDERTOW: Echoes of Elis — Unity 6 HDRP (v2.0.0)

Birinci şahıs, hikâye odaklı psikolojik korku oyunu. Prolog, dört perde (Merciful Requiem, Gemi Mezarlığı, Saltmere, Batık Tapınak), üç son, on dil.

| | |
|---|---|
| Unity Editor | **6000.3.27f1** |
| Render pipeline | HDRP **17.3.0** |
| Input | Input System (yalnızca yeni sistem) |
| Modeller | Oyunun kendi GLB okuyucusu `GlbLoader` (`Resources/Undertow/Models/*.glb.bytes`, 112 model; paket yok) |
| Hedef | Windows x86-64, DirectX 11 / DirectX 12 |
| Sürüm | `bundleVersion` 2.0.0 |

## Durum — dürüst özet

- 2.0.0 bu ortamda **Unity ile derlenmedi ve oynanmadı** (Unity ve ekran kartı yok). C# kodu sözdizimi denetiminden geçti (102 dosya, 0 hata); her API çağrısı gerçek tanımına karşı elle kontrol edildi. İlk açılışta derleme hatası çıkabilir: hata metnini ya da F3 panelinin fotoğrafını gönder.
- 10 dilin her biri 1022 anahtarın tamamını içeriyor; yer tutucular ve not uzunlukları Python kopyasıyla denetlendi. EditMode testleri Unity'de çalıştırılmadı.
- Seslendirme açık kaynaklı konuşma sentezi (Piper) ile; her dilde İngilizce ses, kendi dilinde altyazı.
- Türkçe dışındaki 8 dil yapay zekâ taslağıdır; yayından önce anadili konuşan biri okumalı.
- Steam: başarımlar ve bulut kayıt kodu hazır, Steamworks.NET paketi eklenince devreye girer (`docs/steam/README.md`).

Ayrıntı: [`../CHANGELOG.md`](../CHANGELOG.md), [`KNOWN_ISSUES.md`](KNOWN_ISSUES.md).

## Sanal makinede test hakkında (önemli)

HDRP, compute shader destekleyen **gerçek bir DirectX 11/12 ekran kartı** ister. VirtualBox ve Hyper-V'nin varsayılan sanal ekran kartlarıyla oyun açılmaz, siyah ekranda kalır ya da hemen kapanır. Sanal makinede denemek için GPU paylaşımı/geçişi gerekir (Hyper-V GPU-P, Proxmox/VFIO gibi). En güvenilir test: gerçek bir Windows bilgisayar (Windows 10 21H1 ya da yenisi). Rahat oynamak için tahmini donanım (ölçülmedi): GTX 1060 / RX 580 sınıfı ekran kartı, 8 GB RAM. Daha zayıf kartlarda oyun ilk açılışta Düşük kaliteyle başlar; ayrıntı: [`KNOWN_ISSUES.md`](KNOWN_ISSUES.md) → "Eski bilgisayarlar".

## Projeyi açma

1. Unity Hub'dan **Unity 6000.3.27f1** kur; "Windows Build Support (IL2CPP)" modülünü ekle.
2. Unity Hub > **Add > Add project from disk** > `unity-project` klasörünü seç.
3. İlk açılış birkaç dakika sürer (paketler indirilir, dokular içe aktarılır).
4. Derleme bitince **kurulum kendiliğinden çalışır**: HDRP varlığını atar, sahneleri build listesine ekler, oyuncu ayarlarını (Linear renk, DX11 + DX12) yapar ve malzemeleri `Resources/Undertow/Materials` altına üretir. Çalışmazsa: **Undertow > Run Project Setup**.
5. **Undertow > Open Scene > Main Menu** ile ana menüyü aç ve **Play**'e bas. Bölümleri tek tek denemek için `Open Scene > Act I…IV`.
6. Sorun ararken: **Undertow > Validate Project** sahneleri, HDRP ayarını, yazı tiplerini, dokuları, malzemeleri, sesleri, 10 dilin anahtarlarını ve dört bölümün yürüyüşünü kontrol eder; sonucu Console'a yazar.
7. İlk açılışta Unity yeni dosyalar için `.meta` dosyaları üretir; bunları da commit'le.

## Windows build

- Editörden: **Undertow > Build Windows 64-bit Release Player** → `Builds/Windows64/Release/UndertowEchoesOfElis.exe`
- Geliştirme sürümü: **Undertow > Build Windows 64-bit Development Player**
- **Unity Build Automation:** panelde ek ayar gerekmez. Her build'den önce `UndertowBuildPreprocess` çalışır: malzemeleri `Resources/Undertow/Materials` altına üretir ve `UI/Default` shader'ını build'e ekler. Bu adım olmadan build açılır ama her şey pembe görünür (0.3.0'da olan buydu). Çıkan exe'nin adı build hedefinin adıdır (ör. `Undertow Windows 64.exe`); ZIP'teki `*_BurstDebugInformation_DoNotShip` ve `*_BackUpThisFolder_ButDontShipItWithYourGame` klasörleri oyuna gerekmez, Steam'e yüklenmez.
- `DevOps/unity_build_automation.yaml` yalnızca adımların açıklamasıdır; Build Automation bu dosyayı okumaz. Komut satırı giriş noktaları: `UndertowAssetImportQuality.ConfigureAllProjectAssets`, `UndertowHDRPSceneBuilder.BuildAllScenes`, `UndertowBatchValidator.ValidateAll`, `UndertowBatchValidator.BuildWindows64Release`.

## Kontroller

| | Klavye + fare | Kumanda |
|---|---|---|
| Yürü | W A S D ya da ok tuşları | Sol çubuk |
| Bak | Fare | Sağ çubuk |
| Kullan / al / saklan | E ya da sol tık | A |
| Fener | F | Y |
| Dinle (basılı tut) | Q ya da sağ tık | LT |
| Nefes tut (saklanırken) | Boşluk | RT |
| Koş | Sol Shift | Sol çubuğa bas |
| Eğil | C ya da Sol Ctrl | B |
| Envanter (3D inceleme) | Tab ya da I | Select |
| Günlük | J | D-pad sağ |
| Telsiz | R | D-pad sol |
| Duraklat | Esc | Start |
| Fotoğraf modu | P | D-pad aşağı |
| Arayüzü gizle | H | D-pad yukarı |
| Tanı paneli | F3 | — |

Tuşlar Ayarlar → Kontroller'den değiştirilebilir. **F3** kare hızını, ekran kartını, çözünürlüğü, bulunulan odayı ve son hatayı gösterir; sorun bildirirken bu panelin fotoğrafı yeterlidir.


## Oyunda neler var

- **Açılış:** ilk çalıştırmada dil ve parlaklıktan sonra daktiloyla yazılan içerik uyarısı, ışığa duyarlılık notu ve kulaklık önerisi, "LenstedReal Studio sunar", geliştiricinin kısa notu, sessizlik, derinlik sineması, başlık ("The ocean never forgets.") ve ana menü. Sonraki açılışlarda kısa bir hatırlatma kartıyla başlar. Unity'nin kendi açılış ekranı kapalıdır; stüdyo kartının görselindeki "Made with Unity" satırı geliştiricinin tercihidir.
- **Dünya:** sahneler boş kabuktur; prolog, Vera teknesi ve dört perdenin 3B dünyası oyun açılırken koddan kurulur (geometri, dekor, modeller, eşyalar, ışık, yağmur). Kalyonun kıçında rüzgârda dalgalanan Türk bayrağı, Saltmere malikânesinde simli İngiliz bayraklı tablo.
- **Karakterler:** Elis, Vera (genç/yaşlı), Daniel (genç/yaşlı), Callum (dalgıç/maskeli), Kaptan Merrow, Hester (Keeper), Lord Ashcombe, Tamsin Pell, boğulmuş kız, dalgıç, Yaratık.
- **Korku:** Keeper iz sürer, sesi duyar, ışığı görür; perde başına iki kovalamaca, çarpan kapılar. Saklanma (fıçı, dolap, ranza altı…), aralıktan bakış, nefes tutma, saklanma yerini arayan Keeper. Yaratık her perdede 5-6 kez: yüze atlama, arkada bir an, koridor sonunda, camda yosunlu el. Ağlama ve kanlı el izleri, Callum'un kask kamerası, ayna anları.
- **Sistemler:** fener ve yağ, beyin simgeli akıl göstergesi, annenin yaşlanan sesiyle 10 telsiz çağrısı, 3D envanter, dinleme ile yön bulma, kameraya düşen yağmur damlaları, kontrol noktalı kayıt (3 yuva, yedekli güvenli yazma), bölüm seçimi.
- **Bulmacalar:** beş çan, kanca ve iki kasa, fener–nota ve çan teknesi, saat kulesinin üç kadranı (11:40 · 03:17 · 06:05), dört ayna ve prizma, sunak ve son seçim.
- **Sonlar:** Eve Dönüş, Kız Kardeş, Keeper.
- **Ayarlar:** dil, altyazı, parlaklık ve gamma, FOV, kafa sallanması, ekran sarsıntısı, flaşları azalt, kamera yağmur damlaları, ses grupları, tuş atama (klavye + kumanda), ekran ve kalite ayarları, yayıncı modu.
- **Ekstralar:** 37 başarım (Steam'e yansır), çizim galerisi, görülen sonlar, bölüm seçimi, jenerik.

## Diller

`Assets/_Project/Resources/Undertow/Loc/<kod>.txt` — biçim: `anahtar = değer`, `\n` satır sonu, `#` yorum. İngilizce kaynak metin; diğer diller anahtar bazında İngilizceye düşer (ama hepsi şu an eksiksiz).

| Dil | Durum |
|---|---|
| English, Türkçe | Tam, elden yazıldı |
| Deutsch, Français, Español (Latinoamérica), Português (Brasil), Русский, 简体中文, 日本語, 한국어 | Tam ama **yapay zekâ taslağı** — anadili konuşan biri okumalı |

Çince, Japonca ve Korece için Windows'un kendi yazı tipleri kullanılır (Microsoft YaHei, Yu Gothic, Malgun Gothic).

## Klasörler

```
Assets/_Project/
  Scripts/Logic/     saf C#: içerik (prolog + 4 perde), bulmacalar, akıl sağlığı, fener, sonlar, kayıt, yerelleştirme tablosu
  Scripts/Runtime/   Unity: dünya kurucu, oyuncu, ses, arayüz, sahne akışı
  Scripts/Editor/    kurulum, doğrulama, build, içe aktarma ayarları
  Tests/EditMode/    mantık + yerelleştirme testleri
  Resources/Undertow/  Audio (OGG), Models (GLB), Textures (JPG), Fonts (OFL), Loc (10 dil), UI, Writing
  Scenes/            6 boş sahne kabuğu (dünya koddan kurulur)
```

`Resources/Undertow` içindeki dosyalar Git LFS'e girmez (iç içe `.gitattributes`); taze bir klondan oyun LFS indirmeden derlenir.


## Lisanslar

Yazı tipleri SIL Open Font License 1.1 ile: [`THIRD_PARTY_NOTICES.md`](THIRD_PARTY_NOTICES.md). Karakter gövdeleri MakeHuman (CC0), modeller oyunun kendi okuyucusuyla açılır (glTF paketi yok), bayrak simgeleri flag-icons (MIT), sentetik sesler Piper (MIT, LibriTTS CC BY 4.0). Müzik, ses efektleri, dokular ve metinler bu oyun için üretildi.
