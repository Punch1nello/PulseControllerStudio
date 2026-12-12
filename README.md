<p align="center">
  <img src="docs/assets/banner.svg" alt="Pulse Controller Studio" width="100%">
</p>

<p align="center">
  <strong>Windows ve Linux için klavye, fare ve kontrolcü eşleme aracı</strong><br>
  Girişlerini sanal Xbox veya PlayStation denetleyicisine dönüştür; profillerini oyuna göre düzenle.
</p>

<p align="center">
  <a href="https://github.com/Punch1nello/PulseControllerStudio/releases/latest">Son sürümü indir</a>
  · Windows x64 EXE
  · Linux x86_64 AppImage
</p>

## Özellikler

- **Klavye + Fare → sanal kontrolcü:** Klavye tuşlarını, fare düğmelerini, tekerleği ve fare hareketini eşle.
- **Kontrolcüden kontrolcüye:** PlayStation ve Xbox girişlerini başka bir sanal kontrolcüye yönlendir.
- **Kontrolcüden klavyeye:** Kontrolcü tuşlarını klavye tuşu olarak gönder.
- **Düzenlenebilir profiller:** Giriş ve çıkış türü başına varsayılan eşlemeleri kullan veya kendi profilini oluştur.
- **Tek dosyalı dağıtım:** Windows sürümü tek EXE; Linux sürümü tek AppImage olarak yayımlanır.
- **Türkçe arayüz:** Kontrol merkezi, tuş atamaları, adaptif tetikler, ışıklandırma ve titreşim/ses sayfaları.

## Eşleme görseli

![Pulse Controller Studio giriş ve çıkış eşleme şeması](docs/assets/mapping-flow.svg)

Varsayılan klavye ve fare eşlemeleri FPS oyunlarına göre düzenlenmiştir: **sol tık → RT**, **sağ tık → LT**, **fare hareketi → sağ çubuk**, **tekerlek → D-pad**. Tuş atamaları sayfasındaki satırları değiştirerek oyununa göre uyarlayabilirsin.

## İndirme ve kurulum

GitHub'ın [Releases](https://github.com/Punch1nello/PulseControllerStudio/releases/latest) sayfasından işletim sistemine uygun tek dosyayı indir.

| Sistem | Dosya | İlk açılış |
|---|---|---|
| Windows 10/11 x64 | `PulseControllerStudio-Windows-x64.exe` | EXE içindeki kurulum ekranından VIIPER sürücüsünü tamamla. Yönetici onayı ve yeniden başlatma gerekebilir. Masaüstü kısayolu oluşturulur. |
| Linux x86_64 | `PulseControllerStudio-Linux-x86_64.AppImage` | AppImage'e çift tıkla. İlk açılışta grafiksel izin kurulumunu onayla; `/dev/input` ve `/dev/uinput` erişimi için oturumu yeniden aç. |

Linux AppImage Python, Tkinter ve evdev bileşenlerini içerir. CachyOS ve diğer dağıtımlarda izin kurulumu grafiksel yönetici onayıyla yapılır; uygulamayı kullanmak için her açılışta terminal komutu çalıştırmak gerekmez.

## Platform desteği

![Windows ve Linux özellik matrisi](docs/assets/platforms.svg)

Windows sanal kontrolcü sürücüsü için VIIPER kullanır. Linux fiziksel girişleri evdev ile okur ve sanal kontrolcüyü uinput üzerinden oluşturur. Linux'ta adaptif tetik ve fiziksel titreşim desteklenmez; bu ayarların sayfaları uygulamada açıklama gösterir. LED kontrolü bağlı denetleyici ve işletim sistemi arayüzüne bağlıdır.

## Projeyi derleme

### Windows x64

Windows'ta .NET 10 SDK ve internet bağlantısı ile PowerShell'de:

```powershell
powershell -ExecutionPolicy Bypass -File .\Windows\Build-Windows.ps1
```

Linux üzerinde Windows EXE'si üretmek için .NET 10 SDK, `curl` ve `sha256sum` gerekir:

```bash
bash Windows/Build-On-Linux.sh
```

### Linux x86_64 AppImage

CachyOS'ta Python 3, Tkinter, venv, pip ve internet bağlantısı gerekir. Tkinter kurulu değilse `tk` paketini kur. Ardından:

```bash
bash Linux/Linux-Source/Build-Linux.sh
```

Derleme betiği Python/evdev bağımlılıklarını paketler ve AppImage paketleme aracının SHA-256 değerini doğrular. AppImage'in diğer Linux dağıtımlarında çalışması hedef sistemin glibc sürümüne bağlıdır.

## Kaynak düzeni

```text
Windows/                 Windows Forms uygulaması ve derleme betikleri
Linux/Linux-Source/      Linux uygulaması, izin yardımcısı ve AppImage derlemesi
Linux/                   Masaüstü kısayolu ve kullanıcı belgeleri
docs/assets/             README için SVG görseller
```

EXE ve AppImage Git geçmişine eklenmez; indirme dosyaları Releases altında tutulur. Böylece depo kaynak kodu ve belgeler için küçük kalır.

