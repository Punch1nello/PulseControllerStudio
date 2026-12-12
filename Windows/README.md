# Windows uygulaması

`PulseControllerStudio.exe`, uygulama, .NET çalışma zamanı, HID desteği ve VIIPER kurulum bileşenini tek dosyada taşır; ayrıca .NET ya da uygulama bileşeni indirmek gerekmez. İlk açılışta kurulum ekranı açılır. VIIPER sihirbazını tamamlayıp Windows yönetici iznini ver; sürücü kurulumu yeniden başlatma isteyebilir. Kurulum tamamlanınca EXE `%LOCALAPPDATA%\Programs\PulseControllerStudio` altına kopyalanır ve masaüstü kısayolu bu sabit konuma bağlanır. Sürücü kurulumu bir daha açılmaz; yeni EXE’yi çalıştırdığında kurulu kopya güncellenir.

## Linux'tan Windows exe'si derleme

Linux'ta .NET 10 SDK, `curl` ve `sha256sum` gereklidir. Bu klasörde:

```bash
./Build-On-Linux.sh
```

Betik Windows x64 hedefli tek exe'yi `Windows/PulseControllerStudio.exe` olarak üretir. İlk derlemede Windows hedefleme paketlerini indirmek için ağ bağlantısı gerekir.

## Windows'tan derleme

Windows'ta .NET 10 SDK ve internet bağlantısıyla PowerShell'de:

```powershell
powershell -ExecutionPolicy Bypass -File .\Build-Windows.ps1
```

Üretilen exe Windows x64 içindir. VIIPER sürücüsü kurulduktan sonra Windows yeniden başlatma isteyebilir.

Tuş atamalarında giriş ve çıkış cihazını Klavye, Klavye + Fare, PlayStation veya Xbox olarak seçebilirsin. Her cihaz çifti için standart eşlemeler otomatik gelir; satırları düzenleyebilir veya standartlara dönebilirsin. Fare sol/sağ/orta ve yan düğmeleri, tekerlek ve hareket yönleri eşlemeye açıktır. Xbox girdileri XInput'tan, PlayStation girdileri Windows joystick/HID arayüzünden okunur.

Işıklandırma bölümü bağlı DualShock 4 ve DualSense kollarının LED rengini ve sahnesini ayarlar. Adaptif tetikler, titreşim ve ses seçenekleri kullanılan denetleyiciye göre değişir; Xbox kollarında RGB renk denetimi yoktur. Sanal denetleyici sürücüsü ilk kurulumda yüklenir ve Windows yönetici onayı isteyebilir.

## Geliştirme notları

- Hedef: Windows 10/11, x64.
- Tek exe üretmek için .NET 10 SDK ve internet bağlantısı gerekir; VIIPER kurulum dosyası derleme sırasında indirilip SHA-256 ile doğrulanır.
- Windows'ta PowerShell betiği, Linux'ta `Build-On-Linux.sh` kullanılabilir.
- Üretilen exe kaynak deposuna eklenmez; indirme için GitHub Releases bölümündeki dosyayı kullan.

