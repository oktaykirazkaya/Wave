# Wave yol haritası

Wave’in ilk önceliği, tarayıcı eklentisini mağazadan kurup Windows uygulamasına bağlamayı kolaylaştırmak. İndirme motorundaki değişiklikleri ise hız, dosya bütünlüğü ve kaynak tüketimi ölçümlerine göre değerlendireceğiz.

[Son kararlı sürüm](https://github.com/oktaykirazkaya/Wave/releases/latest) · [Kurulum rehberi](README.md#tarayıcıdan-gönder) · [Öneri ve hata bildirimleri](https://github.com/oktaykirazkaya/Wave/issues)

## Yayında

- **Windows x64** · [Wave 0.6.8](https://github.com/oktaykirazkaya/Wave/releases/tag/v0.6.8)
- **Edge** · [Wave 0.4.13](https://microsoftedge.microsoft.com/addons/detail/knoffpfahhphklkganefnjnebcenelbh) Microsoft Edge Add-ons mağazasında yayında.
- **Firefox** · [Wave 0.4.13](https://addons.mozilla.org/tr/firefox/addon/wave-download-manager/versions/) Mozilla mağazasında yayımlandı. Web sitesi ve kurulum belgeleri artık mağazaya yönlendiriyor.
- **Web sitesi** · [wavedm.tr](https://wavedm.tr/) Türkçe ve İngilizce olarak yayında. İndirme düğmesi GitHub’daki son kararlı Windows paketini buluyor. Ziyaret istatistikleri için Cloudflare Web Analytics kullanılıyor.

## Wave 0.6.8

- **Kuyruk** · Planlanan işler dahil indirmeler başarıyla bitince tek seferlik uyku veya kapatma ve 60 saniyelik iptal süresi.
- **Sürdürme** · Aralık destekli dosyalarda kalan baytlar, desteklemeyenlerde açık bağlantı veya kaydedilmiş kısmı karşılaştırarak devam etme. Uyumlu videolarda geçici dosyaları ve parça kaydını koruma.
- **Arayüz** · Katlanmış grupları hatırlayan simge menüsü, tek satırlı araç çubuğu, çoklu seçim, görev çubuğu ilerlemesi ve isteğe bağlı deniz efektleri.
- **Tarayıcı** · Eklenti 0.4.14 ile açık sayfadaki HTTP ve HTTPS bağlantılarını listeleme, filtreleme ve seçilenleri tek seferde Wave’in onay penceresine gönderme.

## Sıradaki öncelik · Tarayıcı mağazaları

| Tarayıcı | Mevcut durum | Sonraki adım |
| --- | --- | --- |
| Firefox | Mağazada yayında | Yeni sürümlerde bağlantıyı test etmek |
| Edge | Mağazada yayında | Yeni sürümlerde bağlantıyı test etmek |
| Opera | Uyumluluk testi planlandı | Windows bağlantısını doğrulayıp Opera Add-ons’a başvurmak |
| Chrome | Geliştirici modunda kurulabiliyor | Chrome Web Store’a başvurmak |
| Brave | Chrome mağaza paketiyle test planlandı | Chrome Web Store üzerinden kurulumu ve otomatik güncellemeyi doğrulamak |

### Mağaza başvuruları için hazırlık

- [ ] Her tarayıcı iznini ilgili işlevle eşleştirmek ve kullanılmayan izinleri kaldırmak.
- [x] [Türkçe ve İngilizce gizlilik açıklaması](https://wavedm.tr/privacy/) yayımlandı.
- [ ] Her mağaza için kurulum paketi, açıklama, ekran görüntüleri ve inceleme ekibinin tekrarlayabileceği test adımları hazırlamak.
- [x] Firefox ve Edge mağaza bağlantılarını uygulamaya eklemek ve Edge mağaza kimliğini Windows bağlantısına tanımlamak.
- [ ] Mevcut kurulumları koruyarak Opera ve Brave bağlantılarını sınamak.

**Yayın ölçütü** · Her tarayıcıda temiz bir profille kurulumu, yeniden başlatmayı ve önceki sürümden güncellemeyi deneyeceğiz. Dosya, PDF ve gömülü video aktarımını doğrulayacağız. Otomatik yakalama kapalıyken veya Wave’e ulaşılamadığında indirme tarayıcıda devam edebilmeli.

## Performans ölçümü · Wave ve IDM

İlk karşılaştırmada Wave 0.6.4 temel alınacak. Sonraki sürümler aynı yöntemle ölçülecek.

| Senaryo | Ölçüm |
| --- | --- |
| 100 MB, 1 GB, 5 GB ve eşzamanlı dosyalar | İlk bayta kadar geçen süre, toplam süre, ortalama hız ve eşzamanlı bağlantı sayısı |
| Duraklatma, 10 saniyelik kesinti ve parçalı indirmeyi desteklemeyen sunucu | Toparlanma süresi, yeniden aktarılan veri ve başarısız denemeler |
| İzinli test videosu | Algılama, aktarım ve birleştirme süreleri |
| Boşta ve yük altında çalışma | Yardımcı süreçler dahil ortalama CPU ve en yüksek RAM kullanımı |

- [ ] Bilinen bir 100 MB dosyayı yerel HTTP sunucusundan indirerek ilk testi otomatikleştirmek. Her indirmede SHA-256 değerini kaynakla karşılaştırmak.
- [ ] Aynı donanım ve ağ koşullarında bir ısınma turunun ardından uygulama başına beş ölçüm almak. Başlangıç sırasını değiştirmek ve varsayılan ayarlarla eşit bağlantı sayılarını ayrı değerlendirmek.
- [ ] Yerel ağ ve internet sonuçlarını ayrı yayımlamak. Rapora uygulama sürümlerini, test koşullarını, medyanı, değer aralığını, başarısız denemeleri ve ham CSV verilerini eklemek.

## Planlanan sürümler

Sürüm numaraları geliştirme hedeflerini gösterir. Kapsam ve sıra, test sonuçlarına ve kullanıcı geri bildirimlerine göre değişebilir.

### 0.7 · Arayüz ve erişilebilirlik

- [x] İndirmeler, Kitaplık ve Araçlar bölümlerini bağımsız daraltmak ve tercihleri saklamak.
- [x] Yedi dosya kategorisi için ayrı raf kapakları çizmek.
- [ ] Yan menüyü, simgeleri ve satır aralıklarını küçük pencerelerde daha okunaklı hâle getirmek.
- [ ] Raf ve kompakt liste arasında geçiş yaparken aramayı, filtreleri ve seçili dosyayı korumak. Retro görünümü ayrı tutmak.
- [ ] Uzun dosya adlarını kitap sırtlarında okunaklı göstermek. Su dolma animasyonunu ve tamamlanma efektini azaltılmış hareket tercihine uyarlamak.
- [ ] Klavye kısayollarını, sağ tık menüsünü ve uygulama içi rehberi iki dilde, açık ve koyu temada sınamak.

### 0.8 · İndirme motoru

- [x] Aynı dosya yolundaki süresi dolan adresi yenilerken güçlü ETag, boyut ve aralık yanıtlarını denetlemek. Uyuşmazlıkta parçaları korumak.
- [ ] Farklı CDN adreslerinde ve yenilenen medya listelerinde dosya kimliğini güvenilir biçimde doğrulamak.
- [ ] Haftanın belirli günlerinde tekrarlanan kuyruklar ve kaçırılan çalıştırmalar için kullanıcı tercihleri.
- [ ] Alan adı veya dosya uzantısına göre özel kategori ve klasör kuralları.
- [ ] Hız ve kalan süre tahminlerini iyileştirmek. Kaynak sağlama toplamı sunuyorsa dosyayı indirme sonunda doğrulamak.
- [ ] Dosya başına 1, 4, 8, 16 ve 32 bağlantıyı karşılaştırmak. Eşzamanlı dosya sayısını ayrı yönetmek.
- [ ] Ölçümler fayda gösterirse yavaş kalan parçaları dinamik olarak yeniden bölmek ve açık bağlantıların yeniden kullanımını ölçmek. Sunucu sınır koyduğunda veya hız artmadığında bağlantı sayısını azaltmak.

Wave 0.6.4, uygun sunucularda 4 MiB ve üzeri dosyaları dört parçaya böler. 32 bağlantı deneylerdeki üst sınırdır.

### 0.9 · Medya algılama ve tarayıcı denetimleri

- [ ] Beş tarayıcıda doğrudan dosya, PDF, gömülü video, HLS ve DASH testlerini ortaklaştırmak. Kaçırılan ve yanlış algılanan dosyaları raporlamak.
- [ ] Sayfa bağlantılarına dosya türü filtreleri eklemek. Desteklenen videolarda kalite ve ses biçimi seçimi sunmak.
- [ ] Siteye özel yakalama tercihleri eklemek. Oturum gerektiren bağlantılarda özel adresleri günlüklere yazmadan hatanın nedenini açıklamak.

- [ ] Oturum gerektiren indirmelerde tarayıcı üzerinden devam etme ve yalnızca kullanıcı onayıyla ilgili isteğe özel erişim seçeneklerini değerlendirmek. Kalıcı çerez aktarımından kaçınmak.

### 1.0 · Kararlılık

- [ ] Temiz Windows kurulumunda yükleme, kaldırma ve önceki sürümlerden yükseltme işlemlerini sınamak. Geçmişin ve yarım indirmelerin korunduğunu doğrulamak.
- [ ] Uzun süreli CPU ve bellek testlerini tamamlamak. Veri kaybına veya kurulum hatalarına yol açan sorunları gidermek.
- [ ] Yayımlanan paketi GitHub’dan yeniden indirerek güncelleme imzasını, sürüm numarasını ve dosya bütünlüğünü doğrulamak.

## 1.0 sonrası · Araştırma

İndirme motorunu Windows arayüzünden ayırıp Avalonia ile bir raf prototipi geliştirmeyi planlıyoruz. macOS’ta indirme, tarayıcı bağlantısı, medya araçları ve paketleme denemeleri Linux desteğinin kapsamını belirlemeye yardımcı olacak.

- [ ] Zamanlanabilir site tarayıcısı için alan adı, derinlik, hız ve boyut sınırlarını araştırmak.
- [ ] FTP ve MMS desteğini kullanıcı talebi, bakım maliyeti ve güvenlik açısından değerlendirmek.
