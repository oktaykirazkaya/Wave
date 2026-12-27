<p align="center"><img src="src/Wave.png" width="88" alt="Wave"></p>
<h1 align="center">Wave Download Manager</h1>
<p align="center">Windows için indirme yöneticisi · Türkçe ve İngilizce · x64</p>
<p align="center"><a href="https://github.com/oktaykirazkaya/Wave/releases/latest"><img alt="Windows için indir" src="https://img.shields.io/badge/Windows_x64-Wave'i_indir-205BC6?style=for-the-badge"></a></p>
<p align="center"><a href="https://wavedm.tr/"><strong>Wave web sitesi</strong></a> · <a href="https://github.com/oktaykirazkaya/Wave/releases">Sürümler</a> · <a href="ROADMAP.md">Yol haritası</a> · <a href="docs/English.md">English</a> · <a href="https://github.com/oktaykirazkaya/Wave/issues">Sorun bildir</a> · <a href="https://buymeacoffee.com/oktaykirazkaya">Destek ol</a></p>

Bağlantıları topluca ekle, indirme hızını sınırla ve dosyalarını türlerine göre klasörlere ayır. Kuyruk ve planlama ekranından aynı anda indirilecek dosya sayısını 1 ile 6 arasında ayarlayabilir, indirmeleri geceye bırakabilirsin. Sunucu destekliyorsa büyük dosyaları dört parçaya böler ve kesilen indirmeleri kaldığı yerden sürdürür.

![Wave’in indirme rafı ve seçili kitabın arka kapağı. Örnek veriler kullanılmıştır.](docs/wave.png)

Sol menüde **İndirmeler**, **Kitaplık** veya **Araçlar** başlığına tıklayarak o bölümü daraltabilir ya da genişletebilirsin. Wave seçimini hatırlar. Ortadaki okla simge görünümüne geçince kapalı bölümler gizli kalır. **Seç** ile dosyaları toplu yönetebilirsin.

Dalga üzerindeki tekneler ilerlemeyi gösterir. Tekneye tıklayınca ilgili kitap seçilir. Deniz feneri kuyruk ayarlarını açar. Tüm işler başarıyla bitince uyku veya kapatma seçilebilir. **Ayarlar** bölümünden deniz efektlerini, pano önerilerini ve Windows ile başlatmayı yönetebilirsin.

Eklenti 0.4.14 ile **Sayfadaki bağlantılar** üzerinden adresleri filtreleyip seçebilirsin. **Wave’e gönder** yeni indirme penceresini açar. Eski masaüstü sürümlerinde seçilenleri kopyalayıp Wave’de Ctrl+V kullanabilirsin.

Modern görünümde her dosya rafta bir kitaptır. Seçtiğin kitabın kapağı dosya türüne göre değişir. Boyutu bilinen indirmelerde su seviyesi ilerlemeyi gösterir. Kitaba tıklayarak kaynağına, konumuna ve indirme işlemlerine ulaşabilirsin. Yedi gün sonra sabitlenmemiş kitaplar Depo filtresinde de görünür. Dosyaların diskteki konumu değişmez.

**Ayarlar → Wave rehberini aç** ile düğmeleri yerinde tanıyabilirsin. İleri ve Geri ile gez, Esc ile çık. İşaretli bir düğmeye tıklarsan tur biter ve seçtiğin işlem açılır.

## İlk indirme

1. [Son sürümden](https://github.com/oktaykirazkaya/Wave/releases/latest) **Wave-Setup-…exe** dosyasını indirip çalıştır. .NET ve medya araçları kurulum paketine dahildir.
2. **Yeni indirme** penceresine her satıra bir HTTP veya HTTPS bağlantısı yapıştır.
3. Dosya adını ve hedef klasörü kontrol edip **İndirmeyi başlat** düğmesine bas.

**Ayarlar** bölümünden Modern veya Retro görünümü, açık veya koyu temayı ve dört renk paletinden birini seçebilirsin.

Pencereyi ilk kapattığında **Sistem tepsisine küçült** veya **Wave’den çık** seçeneğini kullan. Wave’in aynı işlemi sonraki kapatmalarda da uygulaması için önce **Seçimimi hatırla** kutusunu işaretle. Kutuyu boş bırakırsan Wave bir sonraki kapatmada tekrar sorar. Tercihini **Ayarlar → Pencere kapatılınca** bölümünden değiştirebilirsin. Tepsi menüsündeki **Çıkış** her zaman Wave’i tamamen kapatır.

## Tarayıcıdan gönder

Wave’de **Tarayıcıyı bağla** menüsünden tarayıcını seç ve **Bağlantıyı etkinleştir** düğmesine bas. Chrome için aynı pencereden **Eklenti klasörünü aç**.

| Tarayıcı | Eklentiyi yükleme |
| --- | --- |
| Firefox | [Wave’i Mozilla Eklentileri’nde aç](https://addons.mozilla.org/tr/firefox/addon/wave-download-manager/) → **Firefox’a ekle** → İzinleri onayla. |
| Chrome | `chrome://extensions` → Geliştirici modu → Paketlenmemiş öğe yükle → `extension` klasörü |
| Edge | [Wave’i Edge mağazasında aç](https://microsoftedge.microsoft.com/addons/detail/knoffpfahhphklkganefnjnebcenelbh) → **Al** → **Uzantı ekle**. Wave 0.6.6 veya üzeri gerekir. |

Açık sekmeyi yenile. Bağlantılarda sağ tık menüsünü, açık PDF veya dosyada **Alt + Shift + W** kısayolunu kullan. Otomatik yakalamayı eklenti menüsünden kapatabilirsin.

## İndirmeleri sürdürme

- Normal dosyalarda yüzde, dosyanın tamamına göre hesaplanır. Aralık desteği varsa eksik baytlar alınır. Yoksa Wave önce açık bağlantıyı kullanır. Bağlantı kapanmışsa önceki baytları yeniden alıp diskteki kısımla karşılaştırır.
- **Ayrıntılar → Süresi dolan bağlantıyı değiştir** ile aynı dosya yoluna ait yeni adres girilebilir. Parçalı indirmede güçlü ETag ve boyut eşleşmelidir. Doğrulama başarısız olursa eski parçalar korunur.
- **Geçici parçaları silip baştan indir** seçeneği kayıtlı ilerlemeyi siler. Bu işlem ayrıca onay ister.
- **Sürdür** ve **Tümünü sürdür** aynı motoru kullanır. Yayın akışı değişirse veya uzak sunucu devam etmeyi reddederse her video için kaldığı yerden indirme garantisi yoktur.

## Video ve ilerleme

Wave, desteklenen YouTube videoları ve HLS/DASH yayınları için ses ve görüntüyü MKV dosyasında birleştirir. Kalite seçimi üst sınırdır. **≈** işareti tahmini ilerlemeyi gösterir. Wave 0.6.8, desteklenen kaynaklarda video parçalarını ve ilerlemeyi saklar. Sürdürürken yarım kalan son parça yeniden istenebilir. Bazı YouTube kaynakları için Node.js gerekebilir.

Yalnızca indirme iznin olan içerikleri kullan. DRM korumalı yayınlar desteklenmez. Süresi dolan bağlantılar veya oturum gerektiren kaynaklar çalışmayabilir. Wave tarayıcı çerezlerini kopyalamaz. Eklenti, medya bağlantısıyla birlikte oynatıcı isteğindeki kaynak site bilgisini aktarabilir.

## Güncelleme ve gizlilik

**Ayarlar → Güncellemeleri kontrol et** ile yeni sürümü bulabilir veya **Otomatik güncelleme** seçeneğini açıp kaydedebilirsin. Bu seçenek varsayılan olarak kapalıdır. Açıldığında Wave başlatılırken GitHub Releases kontrol edilir. Wave kuruluma geçmeden önce RSA-PSS imzasını ve sürüm numarasını doğrular, etkin indirmelerin bitmesini bekler.

İndirme adresleri sorgu parametreleriyle birlikte `%LOCALAPPDATA%\Akis\library.json` içinde düz metin olarak saklanır. Hata bildirirken bu dosyayı, özel bağlantıları veya imzalı URL’leri paylaşma.

[Derleme ve test](docs/Build.md) · [MIT lisansı](LICENSE) · [Üçüncü taraf bileşenleri](THIRD-PARTY.md)
