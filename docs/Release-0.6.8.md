**[Wave 0.6.8 indir · Download for Windows x64](https://github.com/oktaykirazkaya/Wave/releases/download/v0.6.8/Wave-Setup-0.6.8.exe)**

## Türkçe

- Desteklenen video kaynaklarında duraklatılan indirmeler için parçalar saklanır. Yarım kalan son parça yeniden alınabilir. Önceki sürümlerin sildiği parçalar kurtarılamaz.
- Aralık desteği olmayan sunucularda Wave önce açık bağlantıyı kullanır. Bağlantı kopmuşsa kaydedilen kısmı yeniden okuyup karşılaştırması gerekebilir. Uygun dosyalarda süresi dolan adresi Ayrıntılar’dan yenileyebilirsin.
- Alt şeritteki tekneler ilerlemeyi gösterir. Tekneye tıklayarak dosyayı, fenere tıklayarak kuyruk ayarlarını açabilirsin. Deniz efektleri Ayarlar’dan kapatılabilir.
- Tek satırlı araç çubuğu, çoklu seçim, kapalı grupları hatırlayan simge menüsü ve Windows görev çubuğunda ilerleme eklendi.
- Kuyruk başarıyla bitince uyku veya kapatma için 60 saniye içinde iptal edilebilen tek seferlik bir işlem seçebilirsin. Windows ile başlatma ve isteğe bağlı pano önerileri Ayarlar’da.
- Firefox ve Edge eklentisinin 0.4.14 sürümüyle gelen toplu bağlantı aktarımı için masaüstü desteği eklendi. Mağaza güncellemeleri ayrı dağıtılır.

Wave güncellemeleri RSA-PSS imzasıyla doğrular. Kurulum dosyasında Windows Authenticode imzası yoktur.

## English

- Resume supported video downloads using saved fragments. The last unfinished fragment may be requested again. Data discarded by older versions cannot be restored.
- Wave keeps the connection open where possible for servers without range support. After a disconnect, it may need to fetch the saved prefix again to verify it. Renew eligible download URLs in Details.
- Click a paper boat to find a download or the lighthouse to open queue settings. Sea effects are optional.
- Manage multiple files from a compact toolbar. Collapsed groups stay hidden in the icon sidebar. Track progress in the Windows taskbar.
- Schedule sleep or shutdown once after a successful queue, with a 60-second cancellation window. Configure startup and optional clipboard suggestions in Settings.
- Added desktop support for batch links from extension 0.4.14. Browser store updates roll out separately.

Wave verifies updates with a detached RSA-PSS signature. The installer has no Windows Authenticode signature. [Verification instructions](https://github.com/oktaykirazkaya/Wave/blob/v0.6.8/docs/Build.md#release-verification)
