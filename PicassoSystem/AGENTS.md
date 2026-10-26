# PicassoSystem — Proje ve çalışma kuralları

## 1. Kullanıcıyla çalışma

- Projenin karar sahibi kullanıcıdır. Onun onayladığı kapsamı ve kod yöntemini izle.
- Türkçe, kısa ve somut iletişim kur. Uzun girişler, gereksiz teknik anlatımlar ve tekrarlar yazma.
- Yeni veya önemli bir yaklaşımı uygulamadan önce ne yaptığını ve nedenini birkaç cümleyle açıkla; rutin işlemleri tek tek anlatma.
- Kullanıcı bir işi yapmanı istiyorsa, kapsam içinde doğrudan uygula. Her adımda tekrar izin isteme.
- Kullanıcı “sadece analiz et”, “bir şey yapma”, “anlat” veya “prompt ver” diyorsa yalnızca bunu yap; proje dosyalarını değiştirme.
- Her işin sonunda kısa bir Türkçe sonuç ver: ne değişti, nasıl kontrol edildi, varsa kalan sorun.
- Değişen dosyalara tıklanabilir bağlantı ve ilgili sınıf/metot adını ver. Kullanıcı bu adreslerden kodu takip edecek. Erişemediğin dosyalar için bağlantı veya satır numarası uydurma.
- Her satıra veya sınıfa açıklama yazma. Yalnızca kritik, yeni veya ilk bakışta anlaşılmayan davranışlarda kısa Türkçe yorum kullan.
- Yeni paket, mimari yaklaşım, tasarım deseni veya mevcut yaklaşım dışında yardımcı yapı gerektiğinde önce gerekçesini kısa açıkla ve kullanıcıya sor. Mevcut yapıya uygun olağan sınıflar için sürekli izin isteme.
- Kod örneklerini kullanıcının yazım yöntemi için referans kabul et; başka projedeki özellikleri ve alanları PicassoSystem'e taşıma.
- Belirsiz bir iş kararını tahmin ederek kalıcı davranışa dönüştürme. Bağımsız işleri ilerlet, yalnızca gerekli kararı sor.

## 2. Projenin amacı ve kapsamı

PicassoSystem, tek salonun çalışanlarını, hizmet satışlarını, faturalarını ve basit randevularını yöneten kapalı bir ASP.NET Core MVC uygulamasıdır. Herkese açık üyelik veya çok kiracılı SaaS tasarımı bu kapsamda yoktur.

İki rol vardır: Manager (yönetici) ve Barber (berber). Tek yönetici kullanımı esas alınır; yeni roller veya yönetim seviyeleri eklenmez.

### Berberin akışı

1. Giriş yapar; dashboard'da büyük “Yeni işlem” düğmesini, kendi son 5 işlemini ve aylık işlemlerine erişimi görür.
2. Yeni müşteri hesabı/ziyareti açar. Müşteri adı isteğe bağlıdır; boş bırakılabilir.
3. Katalogdan hizmet seçer ve adet girer. Aynı hizmet birden fazla adet seçilebilir.
4. Vergisiz tutar, vergi ve genel toplam anlık gösterilir; kesin tutarlar sunucuda hesaplanır.
5. Nakit/kart ödemelerini kaydeder. Aynı hesap nakit ve kartla birlikte ödenebilir; tamamlamak için toplam ödeme hesap toplamını karşılamalıdır.
6. İşlemi tamamlar; yönetici onayı beklenmeden fatura oluşur. Fatura PDF olarak görüntülenip yazdırılabilir.
7. Kendi randevularını görür. Zamanı gelen randevu arayüzde belirgin/kırmızı gösterilir ve panel bildirimi sunulur; harici mesaj veya SMS entegrasyonu kendiliğinden eklenmez.

### Yöneticinin ekranları

- Dashboard: son 5 fatura, bu ay en çok fatura kesen 5 çalışan, aylık vergisiz gelir ve vergi toplamı.
- Çalışan ekleme/düzenleme/pasife alma; çalışan bazında işlem ve kazandırdığı ciro.
- Hizmet ve kategori yönetimi.
- Günlük/gün sonu, aylık ve yıllık raporlar: işlem sayısı, vergisiz gelir, vergi ve toplam ciro; nakit/kart tahsilatları ayrı.
- Çalışan karşılaştırması, en çok alınan hizmetler, işlem başlangıç zamanlarına göre yoğun saatler.
- Aylık raporda günlere, yıllık raporda aylara göre grafikler; mevcut kapsamda istenen PDF/Excel/CSV dışa aktarımları ilgili görev verildiğinde uygulanır.
- Çalışan ve saat aralığı seçerek basit randevu yönetimi.

“Çalışanın kazancı” salona kazandırdığı cirodur. Maaş, prim ve komisyon hesabı ekleme.

### Kapsam dışı

- Yönetici onay süreci.
- Customer tablosu, müşteri üyeliği veya CRM.
- Ürün satışı, stok ve depo yönetimi.
- CashSession, CashMovement ve CashMovementType.
- Kasa açma/kapama, başlangıç bakiyesi, para çekme/yatırma veya fiziksel kasa sayımı.
- SalonSettings tablosu, değişken para birimi ve CurrencyCode alanı.
- AppointmentService, randevu hizmet seçimi veya randevu raporları.
- Yapay zekâ özellikleri, mobil uygulama, Web API veya ayrı SPA frontend.

“Kasa” bu projede gün sonu nakit/kart tahsilat toplamlarının gösterilmesi anlamındadır; yeni kasa tablosu gerektirmez.

## 3. Teknoloji ve katmanlar

- .NET 8 / ASP.NET Core MVC + Razor Views, EF Core 8, MSSQL ve ASP.NET Core Identity kullan.
- Domain: entity'ler, enum'lar ve ortak model sınıfları.
- Application: DTO'lar, repository/servis arayüzleri ve mevcut yapıyla uyumlu doğrulama sözleşmeleri.
- Infrastructure: repository ve servis implementasyonları, EF Core erişimi.
- PicassoSystem: MVC controller'ları, View/ViewModel'ler, arayüz ve Program.cs kayıtları.
- Domain diğer proje katmanlarına referans vermez. Application Domain'e; Infrastructure Application ve Domain'e; MVC projesi Application ve Infrastructure'a referans verir.
- AppUser'ın konumunu ve mevcut Identity paketlerini repodan kontrol et. Kullanıcı istemeden taşıma veya katman düzenini yeniden kurma.
- Dependency injection için normal constructor ve private readonly alanlar kullan; örneklerdeki açık yazımı sürdür.
- Mevcut Program.cs içindeki kayıt düzenini koru. Ayrı DependencyInjection dosyası veya AddInfrastructure katmanı oluşturma.

## 4. Kod ve query yöntemi

Kullanıcının paylaştığı VehicleRepository ve RouteManagementService örnekleri kod tarzı referansıdır. Esas akış: MVC Controller → Service → Repository → AppDbContext.

- Repository arayüzleri Application/Interfaces/Repositories, servis arayüzleri Application/Interfaces/Services; DTO'lar Application/DTOs altında mevcut klasör düzenine uygun bulunur.
- Implementasyonlar Infrastructure/Repositories ve Infrastructure/Services altında bulunur.
- Veritabanı sorguları repository'de; iş kuralları, doğrulama ve işlemlerin koordinasyonu serviste; HTTP/MVC davranışı controller'da kalır.
- Controller'a DbContext veya iş mantığı yerleştirme. Razor View içinde veritabanı sorgusu çalıştırma.
- LINQ method syntax kullan: Where, OrderBy/ThenBy, Select ve async terminal metotlar.
- Okuma sorgularında AsNoTracking kullan. Güncellemede tracked entity getir; örneklerdeki GetTrackedByIdAsync yaklaşımını izle.
- DTO'yu Select içinde açıkça new ...Dto ile oluştur. Gereksiz Include ile entity grafiği yükleyip bellekte DTO'ya dönüştürme.
- Filtre, sıralama ve varsa sayfalamayı ToListAsync öncesinde uygula. Listeyi erken belleğe alıp sonra filtreleme yapma.
- İç koleksiyonları gerektiğinde navigation üzerinden filtrele/sırala ve DTO'ya projekte et. N+1 sorgu üretme.
- Aynı sorgu tekrar kullanılıyorsa repository içinde private IQueryable<Dto> ...Query(...) metodu kullanılabilir; her basit sorguyu zorunlu olarak parçalama.
- IQueryable'ı controller veya servis tüketimine açma. Listelerde örneklerdeki IReadOnlyList<Dto>, detayda Dto? yaklaşımını izle.
- Async I/O kullan; CancellationToken cancellationToken = default parametresini ilgili zincirde geçir. .Result ve .Wait() kullanma.
- Eklemede açık entity initializer, güncellemede açık property atamaları kullan. SaveChangesAsync çağrısının sorumluluğunu servis akışında açık tut.
- Geçersiz giriş, bulunamayan kayıt ve çakışmalar için mevcut dönüş biçimini koru; null/bool/Id dönüşlerini gereksiz bir genel Result sistemiyle değiştirme.
- Beklenen doğrulama hatalarında mevcut exception yaklaşımına uy; hataları boş catch ile yutma. SQL hata ayrıntılarını kullanıcıya gösterme.
- Generic Repository, UnitOfWork, CQRS, MediatR, AutoMapper, Specification veya yeni genel yardımcı altyapıyı kendiliğinden ekleme.
- Örnek projelerdeki int kimlikleri, IsDeleted, Translations ve rota/araç özelliklerini kopyalama. Bu projedeki gerçek alanları ve Guid kimlikleri kullan.
- Tekrarlanan Any kontrolleri veya gereksiz sorgular gibi örnekteki verimsizlikleri taklit etme; açık yazım yöntemini koruyarak gerekli sorguyu üret.

## 5. Veritabanı modeli

Güncel repo dosyalarını incele; aşağıdaki onaylı modeli kullanıcı istemeden genişletme:

| Model | Görev ve temel bağlantı |
| --- | --- |
| AppUser | IdentityUser<Guid>; giriş hesabı ve IsActive. Dil tercihi alanı yok. |
| Employee | AppUserId ile kullanıcıya bağlı çalışan; Name, IsActive. |
| ServiceCategory | NameEn, NameAr; hizmet kategorisi. |
| Service | Kategoriye bağlı hizmet; NameEn, NameAr, Price, IsActive. |
| ServiceSession | Çalışanın müşteri hesabı; nullable CustomerName, başlangıç/bitiş, durum ve vergi/toplam alanları. |
| ServiceSessionItem | ServiceSessionId, ServiceId, Quantity ve Amount; iki navigation. |
| Payment | ServiceSessionId, Amount, Method ve PaidAt. |
| Invoice | Hesaba bire bir bağlı fatura; InvoiceNumber, IssuedAt. |
| Appointment | Yalnızca EmployeeId, StartsAt, EndsAt ve Employee navigation. |

- BaseEntity ortak Guid Id, CreatedAt ve UpdatedAt alanlarını verir; ayrı tablo değildir.
- Model, kolon, tablo, metot ve değişken adları İngilizce olsun; İngilizce tablo isimlerini koru.
- Quantity adet; Amount vergi hariç satır toplamıdır. Aynı hizmetin adedini artır; aynı hesapta aynı hizmet için mükerrer satır üretme.
- ServiceSessionItem'a UnitPrice veya hizmet adı ekleme. Seçimde Service.Price üzerinden Amount hesapla, tamamlanan satır tutarını kaydet; geçmiş raporları güncel katalog fiyatından yeniden hesaplama.
- Vergi oranını tahmin etme veya %5 gibi bir değeri kendiliğinden sabitleme. İşlemdeki TaxRate ve toplamları sakla. Gerçek para birimi/vergi oranı henüz belirtilmemişse gerekli görevde sor.
- Para için decimal kullan; toplamları istemciden güvenilir veri olarak kabul etme.
- Günlük gelir ve tahsilat aynı kavram değildir: ciroyu tamamlanan hesaplardan, ödeme yöntemine göre tahsilatı Payments üzerinden hesapla; join nedeniyle hesap toplamını mükerrer sayma.
- Çalışan/hizmetleri pasife alma yaklaşımını koru; geçmiş ilişkileri bozan silme veya zincirleme silme ekleme.
- Berber tamamlanmış hesap, ödeme ve faturayı değiştiremez/silemez. Adminin düzeltme yetkisi istenmiştir ancak izin verilen alanlar ve silme kapsamı henüz net değildir; ilgili özelliği yazmadan önce sor. Genel sınırsız silme/düzenleme yetkisi varsayma.
- Eski faturanın hizmet adı katalog değişince nasıl korunacağı henüz kararlaştırılmamıştır. Gerekli görevde bunu kısa belirt; onaysız snapshot alanı veya yeni tablo ekleme.

## 6. Tek dosyada DbContext

- DbContext yalnızca Infrastructure/Data/AppDbContext.cs içinde olsun.
- DbSet'ler, ilişkiler, tablo adları, precision, string uzunlukları, indeksler ve check constraint'ler aynı sınıfın OnModelCreating metodunda tanımlansın.
- Ayrı IEntityTypeConfiguration sınıfları, Configurations klasörü, ConfigureBase extension'ı veya ApplyConfigurationsFromAssembly kullanma.
- IdentityDbContext<AppUser, IdentityRole<Guid>, Guid> yapısını ve base.OnModelCreating çağrısını koru.
- Mevcut çalışan EF kurallarını sadeleştirme bahanesiyle silme veya çoğaltma. İlişkilerin shadow FK/istenmeyen kolon üretmediğini kontrol et.
- Tutarlar decimal(18,2), TaxRate decimal(5,2); Arapça metinler Unicode olsun. Tarihler UTC saklanır; arayüzde salonun saat dilimine çevrilir. Salonun saat dilimini konumdan tahmin etme.
- Ayrı design-time factory veya yeni context altyapısı ekleme; gerekirse önce açıkla ve sor.
- Kullanıcı açıkça istemedikçe migration oluşturma, kaldırma, değiştirme veya uygulama. Update-Database, dotnet ef database update, EnsureCreated, Database.Migrate ve şema/veri değiştiren SQL çalıştırma. Otomatik migration/seed ekleme.

## 7. Arayüz, dil ve yetki

- Güncel kullanıcı kararı: bu görevde ve kalan görevlerde arayüz yalnız İngilizce (LTR) hazırlanır. Dil seçimi, Arapça çeviriler ve RTL çalışması en son ayrı görevde yapılır. Türkçe geliştirici iletişimi korunur.
- Şimdilik dil seçimi ekleme; kullanıcıya görünen doğrulama ve hata mesajlarını İngilizce yaz. Dil desteği görevinde panelden dil değiştirme ele alınır; AppUser'a PreferredLanguage ekleme.
- Mevcut NameEn/NameAr yaklaşımını koru; örnek projedeki çeviri tablolarını buraya taşıma.
- Özellikle berber ekranını telefonda rahat kullanılacak şekilde yap; yeni işlem ve hizmet/adet seçimi kolay olsun.
- İstenmeyen emoji, pazarlama sloganı, AI izlenimi veren süslemeler veya yeni tasarım sistemi ekleme; mevcut arayüzü takip et.
- Rol ve kayıt sahipliğini sunucuda kontrol et. Berberin başka çalışanın işlemine/randevusuna erişimini yalnızca arayüzde gizleyerek koruma.
- MVC form değişikliklerinde antiforgery ve model doğrulamasını koru. Şifreleri Identity yönetsin; düz metin şifre tutma.

## 8. İşin sınırı ve doğrulama

- Yalnızca istenen işi yap; bağlantısız refactor, toplu biçimlendirme, dosya taşıma veya özellik ekleme yapma.
- Önce mevcut kodu ve bu işi etkileyen kuralları oku. Kullanıcının daha yeni açık talimatı bu dosyadaki eski kararı değiştiriyorsa yeni talimatı uygula.
- Küçük değişiklikleri gereksiz dosyalara bölme; anlaşılır ve mevcut yöntemle tutarlı çözüm üret.
- Kod değişikliğinden sonra uygun build ve ilgili mevcut kontrolleri çalıştır. Gereksiz test projesi oluşturma; kritik hesap/ödeme kurallarında gerekli kontrol ihtiyacını belirt.
- Başarısız veya çalıştırılmamış kontrolü başarılı diye yazma. Ortam engelini kısa ve açık bildir.
- Veritabanı bağlantı bilgilerini, şifreleri ve API anahtarlarını çıktı veya repoya ekleme.
- Kullanıcı istemeden commit, push, deploy veya canlı ortam değişikliği yapma.

## 9. Henüz kesinleştirilmemiş kararlar

- Adminin tamamlanmış işlem/fatura/ödemede değiştirebileceği alanlar ve silme/iptal yetkisi.
- Sabit para birimi, vergi yüzdesi ve salonun saat dilimi.
- Geçmiş PDF faturalarında katalogdan bağımsız hizmet adı saklama yöntemi.

Bu kararlar ilgili işi engellemediği sürece tekrar tekrar soru sorma; gerektiği noktada kısa ve somut sor.
