# Rapor ve hesap bütünlüğü incelemesi

## Çalıştırılan sonuç

**30 test: 20 geçti, 10 SQL entegrasyon testi atlandı, 0 başarısız.**
Çözüm derlemesi: **0 hata, 0 uyarı**. Ham sonuç: [report-audit.trx](TestResults/report-audit.trx).

SQL testleri çalışmadı: LocalDB registry erişimi başarısız; SQL Express'e Windows kimliğiyle bağlantı kurulamadı. SQL Client ile yapılan ayrı bağlantı denemesi de başarısız oldu. Atlanan testler SQL üzerinde geçmiş kabul edilmez. Çalışan servis testleri bellek repository'si, HTTP yetki testi gerçek MVC pipeline'ı kullanır; bunlar SQL sorgularını çalıştırmanın yerine geçmez.

Canlı bağlantı ayarları okunmadı, canlı veri değiştirilmedi. Migration oluşturulmadı; database update/Migrate/EnsureCreated çalıştırılmadı.

## Düzeltilenler

1. Repository ADO transaction'ını döndürürken EF transaction sahipliği kayboluyordu. Ortak `RepositoryTransaction` EF wrapper'ını da dispose ederek `CurrentTransaction` temizliğini sağlar. Aynı context'teki sonraki okuma/yazma eski transaction'a bağlanmaz.
2. Hesap yazmaları aynı SQL uygulama kilidini kullanır. Tek salonun farklı berberlerinin serializable aralık kilitleri de birlikte sıraya alınır. Rapor alt sorguları aynı kaynağı paylaşımlı kilit ve read transaction ile okur; hesap tamamlama/silme farklı alt raporların arasına giremez. Gerçek SQL eşzamanlılık testi ortam engeli nedeniyle henüz doğrulanmadı.
3. Aynı tamamlanmış hesaba ait tekrar `Complete` isteği mevcut faturayı koruyarak döner. Başka berberin hesabı bu yoldan kabul edilmez. Yeni ödeme/fatura üretilmez.
4. `AddItem` da beklenen adet kontrolü kullanır. Aynı eski adetle tekrar istek artışı ikinci kez uygulamaz. HTTP `AddItem` çağrıları `expectedQuantity` göndermelidir; mevcut mobil `ChangeQuantity` akışı korunmuştur.
5. Ödenmiş tutarın altına düşüren hizmet silme/adet azaltma reddedilir. Fazla tahsilatla tamamlama da reddedilir. Tamamlama kalan pozitif tutarı seçilen ödeme yöntemiyle bir kez kaydeder.
6. Başlangıç/tamamlama için `TimeProvider`; tamamlama, son ödeme ve fatura için aynı UTC anı kullanılır. Dashboard çalışan sıralaması da raporlarla aynı tamamlanma tarihini esas alır.
7. Önceki gün alınmış parçalı ödemeler, sonraki gün tamamlanan hesaplarda eski günlük rapordan düşüyordu: tamamlanma sınırı yanlışlıkla rapor döneminin sonuydu. Artık tamamlanma için raporun oluşturulma anı, tahsilat için gerçek ödeme zamanı kullanılır. Aynı düzeltme başlangıç saatine göre yoğunluk raporuna uygulandı. Açık/iptal edilmiş hesaplar dahil edilmez; geçmiş tahsilat raporu hesap daha sonra tamamlanınca gerçek ödeme gününü gösterir.
8. Geçmiş faturalar hizmet/çalışan adlarını canlı tablolardan okuyor. Yeni snapshot alanı/migration eklemeden geçmişi korumak için tarihçesi bulunan hizmetin İngilizce/Arapça adını ve çalışanın adını değiştirme engeli eklendi. Fiyat ve pasiflik değişebilir; geçmiş parasal tutarlar yeniden hesaplanmaz. Kullanılmamış kayıtlar yeniden adlandırılabilir.
9. Açık hesap iptali çocuk `Items`/`Payments` ve ana hesabı aynı transaction'da fiziksel silmeye devam eder. Fatura varsa silme reddedilir. Tamamlanmış hesap silinmez; `Cancelled` statüsünde yeni bir rapor satırı bırakılmaz. Invoice ve katalog kayıtları silinmez.

## Beklenen / gözlenen

| Senaryo | Bağımsız beklenen | Gözlenen |
|---|---|---|
| 2 × 35 + 100 | Brüt 170; vergisiz 161,91; KDV 8,09 | Servis testi aynı değerleri verdi |
| 3 × 35 + 100 | Brüt 205; vergisiz 195,24; KDV 9,76 | Servis testi aynı değerleri verdi; tekrar adet isteği artışı yinelemedi |
| 100 hesap, 40 nakit ön ödeme | 60 kalan ödeme; toplam 100; tek fatura | Nakit/kart seçeneklerinde servis testi geçti; tekrarda ek kayıt oluşmadı |
| 100 hesaba 110 ödeme | Tamamlama reddi; yeni fatura/ödeme yok | Servis testi geçti |
| Sahipsiz/başka berbere ait veya faturası olan iptal isteği | Silme reddi | Servis testi geçti |
| Boş/dolu kendi açık hesabı | İptal kabulü; ikinci istek yeni kayıt silmez | Servis testi geçti; gerçek çocuk silme/rollback SQL testi atlandı |
| 100 resmi KDV dahil tutar | 95,24 vergisiz + 4,76 KDV | Korundu |
| 100 tahsilatın iç ayırması | 5 ayrılan, 95 kalan | Ayrı alanlarda korundu; vergi/net ciro alanlarıyla birleştirilmedi |
| Ocak 31 gece 50 nakit, Şubat 1'de 85 kart ve tamamlama | Ocak tahsilatı 50; Şubat tahsilatı 85; Şubat cirosu 135 | Tarih/as-of parametre testi geçti; gerçek SQL sonucu **çalışmadı** |
| İki tamamlanmış hesap 135 + 200, çoklu satır/ödeme | Brüt 335; vergisiz 319,05; KDV 15,95; nakit 250; kart 85; fatura 2 | Gerçek SQL sonucu **çalışmadı** |
| Aynı anda tamamlama/silme ve farklı berberler | Tek tutarlı sonuç; mükerrer fatura/ciro yok | SQL testleri hazır, **çalışmadı** |
| Admin raporu / Berber ve anonim erişimi | Admin 200; Berber 403; anonim 401 | Gerçek MVC HTTP testi geçti |

## Kalan sınırlama

`ServiceSessionItem.Amount` KDV hariç satır toplamı olarak korunmuştur. KDV dahil satır fiyatının ayrıca kopyası yoktur. Örneğin `(0,10 + 0,32)` ve `(0,11 + 0,31)` farklı fiyat dağılımları, aynı 0,40 vergisiz / 0,02 KDV / 0,42 genel toplamı verebilir. Mevcut veriyle hangi dağılımın özgün olduğunu kesin belirlemek mümkün değildir. Uygulama bu durumda uyarı verir ve fiyat tahmin etmez; kuruş belirsizliğini gösteren test geçti. Bu durumdaki açık hesap tamamlama engeli ve geçmiş satır fiyatı belirsizliği migration/snapshot kararı olmadan tamamen giderilemedi. Kayıtlar otomatik değiştirilmedi, vergi kuralı değiştirilmedi.

## SQL testlerini çalıştırma

```powershell
$env:PICASSO_TEST_SQLSERVER = '.\SQLEXPRESS'
$env:PICASSO_REQUIRE_SQL_TESTS = '1'
dotnet test Tests/ReportIntegrity.Tests/ReportIntegrity.Tests.csproj --logger trx -p:UseAppHost=false "-p:OutputPath=$env:TEMP/PiccasoReportAuditTests/"
```

Yalnız yerel sunucu adı kabul edilir; uygulama connection string'i kullanılmaz. Test kullanıcısının ayrı test veritabanı oluşturma/silme yetkisi gerekir. Her SQL testi `Picasso_ReportAudit_<rastgele GUID>` isimli ayrı bir veritabanı oluşturur; mevcut EF modelinin DDL'ini yalnız bu yeni test alanına uygular ve sonunda yalnız bu doğrulanmış isimli alanı siler. Migration çalıştırılmaz. `PICASSO_REQUIRE_SQL_TESTS=1` bağlantı yoksa testleri başarısız yapar; varsayılan modda açık nedenle atlar.

SQL senaryoları: gerçek `ReportRepository` / `InvoiceRepository` sorguları; açık/tamamlanmış/Cancelled/silinmiş hesap; çoklu adet ve ödeme; fiyat/pasiflik/geçmiş ad koruması; tetikleyiciyle zorlanan yarım silme hatasında rollback; boş/sıfır/eksik fatura; Abu Dabi gece/ay/yıl sınırları; aynı/farklı berberlerin eşzamanlı tamamlama ve iptali; rapor sırasında tamamlama.

## Değişen dosyalar

- [ServiceSessionService](../../Infrastructure/Services/ServiceSessionService.cs): `AddItemAsync`, `CompleteAsync`, `Recalculate`, saat kaynağı.
- [ServiceSessionRepository](../../Infrastructure/Repositories/ServiceSessionRepository.cs): transaction, yazma kilidi, tamamlanmış hesap kontrolü.
- [RepositoryTransaction](../../Infrastructure/Repositories/RepositoryTransaction.cs): EF/ADO transaction sahipliği.
- [ReportService](../../Infrastructure/Services/ReportService.cs), [ReportRepository](../../Infrastructure/Repositories/ReportRepository.cs): tutarlı okuma ve ayrı tamamlanma sınırı.
- [InvoiceRepository](../../Infrastructure/Repositories/InvoiceRepository.cs): çalışan sıralaması tarih ölçütü.
- [ServiceService](../../Infrastructure/Services/ServiceService.cs), [ServiceRepository](../../Infrastructure/Repositories/ServiceRepository.cs): tarihsel hizmet adı koruması.
- [EmployeeService](../../Infrastructure/Services/EmployeeService.cs), [EmployeeRepository](../../Infrastructure/Repositories/EmployeeRepository.cs): tarihsel çalışan adı koruması.
- Arayüzler: [IServiceSessionService](../../Application/Interfaces/Services/IServiceSessionService.cs), [IServiceSessionRepository](../../Application/Interfaces/Repositories/IServiceSessionRepository.cs), [IReportRepository](../../Application/Interfaces/Repositories/IReportRepository.cs), [IServiceRepository](../../Application/Interfaces/Repositories/IServiceRepository.cs), [IEmployeeRepository](../../Application/Interfaces/Repositories/IEmployeeRepository.cs).
- [Berber HomeController](../../PicassoSystem/Areas/Berber/Controllers/HomeController.cs): beklenen adet kontrolü.
- [Rapor açıklaması](../../PicassoSystem/Areas/Admin/Views/Reports/Report.cshtml), [İngilizce kaynak](../../PicassoSystem/Resources/SharedResource.resx), [Arapça kaynak](../../PicassoSystem/Resources/SharedResource.ar.resx).
- [Çözüm](../../PicassoSystem.slnx), [test projesi](ReportIntegrity.Tests.csproj), [SQL alanı](SqlAuditDatabase.cs), [SQL testleri](SqlReportTests.cs), [servis testleri](ServiceRegressionTests.cs), [HTTP yetki testi](AuthorizationHttpTests.cs), [.gitignore](.gitignore), bu sonuç dosyası.
