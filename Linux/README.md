# Linux sürümü

`PulseControllerStudio-x86_64.AppImage` Linux x64 için tek çalıştırılabilir dosyadır. Python, Tkinter ve evdev uygulama paketinin içindedir; hedef bilgisayara ayrıca uygulama bağımlılığı kurmak gerekmez. Uygulamayı dosya yöneticisinde AppImage'e çift tıklayarak aç. İlk açılışta izin kurulumu ekranı çıkar; grafiksel yönetici onayını ver. Kurulum tamamlanınca AppImage `~/.local/opt/pulse-controller-studio/` altına kopyalanır; masaüstü ve uygulama menüsü kısayolları bu sabit konuma bağlanır. İzin adımı bir daha çalışmaz.

Linux arayüzü Windows sürümündeki kontrol merkezi, tuş atamaları, adaptif tetikler, ışıklandırma ve titreşim/ses sayfalarını aynı sırada sunar. Tuş atamalarında Klavye, Klavye + Fare, PlayStation ve Xbox girişleri ile Klavye, PlayStation veya Xbox çıkışlarını seçebilirsin. Her eşleme yolu için başlangıç eşlemeleri hazır gelir; satırları özelleştirebilirsin. Fare düğmeleri, tekerlek ve hareket yönleri de giriş olarak kullanılabilir. PlayStation yüz tuşları Çarpı/Daire/Kare/Üçgen olarak gösterilir ve Xbox A/B/X/Y ile aynı standart konumlara eşlenir. Linux PlayStation ve Xbox kollarını doğrudan `/dev/input` üzerinden okur. Profiller `~/.config/pulse-controller-studio/profiles.json` konumunda saklanır.

Linux uinput sanal kol erişimi için `/dev/uinput`, fiziksel girdileri yakalamak için `/dev/input` izinleri gerekir. İlk açılış sihirbazı bu izinleri grafiksel yönetici onayıyla ayarlar; terminal komutu yazılmaz. İzinlerin etkinleşmesi için oturumu kapatıp yeniden aç. AppImage'in yanındaki izin kısayolu da gerektiğinde manuel tekrar kurulum için durur. Işıklandırma sayfası Linux'un DualShock 4 ve DualSense LED arayüzünü kullanır; Xbox kolu renk denetimi sunmaz. Adaptif tetik ve fiziksel titreşim ayarları Linux'ta desteklenmediği için açıklamalı olarak görünür. Fare hareketi ve düğmeleri `/dev/input` aygıtlarından okunur; masaüstünün genel fare girdisini ele geçirmek masaüstü ortamına göre değişebilir.

## AppImage'i yeniden üretme

CachyOS derleme bilgisayarında Python 3, Tkinter, venv, pip ve internet bağlantısı gerekir. Tkinter yoksa CachyOS'ta `sudo pacman -S tk` kur. Linux klasörünün içinden çalıştır:

```bash
../Linux-Source/Build-Linux.sh
```

Betik Python/evdev çalışma zamanını AppImage'e ekler, AppImage paketleme aracının sabit sürümünü ve SHA-256 değerini doğrular, AppDir içinden çalıştırılabilir dosyayı üretir. Dosya Linux x64 içindir; dağıtımlar arası uyumluluk hedef sistemin glibc sürümüne bağlıdır. Eski `.run` ve `.tar.gz` paketleri artık kullanılmıyor.
