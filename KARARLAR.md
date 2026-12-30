# Teknik Kararlar

## Katmanlı mimari ve iş kurallarının konumu

**Karar:** Controller, Service ve Repository sorumluluklarını ayırdım. Durum, yetki, WIP ve alt görev kuralları Service içerisinde; veri sorguları ve transaction yönetimi Repository içerisinde yer alıyor. Interface'ler üzerinden dependency injection kullandım. Salt okunur liste ve geçmiş sorgularında AsNoTracking, güncellemede EF Core change tracking kullandım.

**Neden:** HTTP katmanı ile iş kurallarını birbirinden ayırmak, aynı iş kuralını farklı endpoint'lerde tekrar etmemek ve veri erişimini mock ederek birim testleri gerçekleştirmek.

**Alternatif:** Controller içerisinden doğrudan DbContext kullanmak veya çok projeli Clean Architecture / CQRS yaklaşımını uygulamak.

**Bedeli:** Interface, DTO ve mapping nedeniyle daha fazla sınıf gerekiyor. Projenin kapsamı için ek uygulama katmanları ve framework'ler yerine sade katmanlı yapıyı tercih ettim.

## Header bazlı kullanıcı simülasyonu

**Karar:** X-User-Id header'ını CurrentUserMiddleware ile doğruladım. Veritabanından gelen kullanıcı kaydını yalnızca o HTTP isteğine ait HttpContext.Items içinde sakladım. Service katmanı kullanıcıya ICurrentUserService üzerinden erişiyor.

**Neden:** Kullanıcı doğrulamasını her Controller'da tekrarlamamak ve Admin/Member senaryolarını test etmeyi kolaylaştırmak.

**Alternatif:** JWT, ASP.NET Core Identity veya dış kimlik sağlayıcısı kullanmak.

**Bedeli:** Her API isteğinde bir kullanıcı sorgusu yapılır. Header tek başına güvenilir kimlik kanıtı değildir. Bu seçim vaka kapsamındaki simülasyondur; üretimde gerçek kimlik doğrulaması gerekir.

## Durum geçişleri, geçmiş ve API sözleşmesi

**Karar:** Oluşturma/güncelleme DTO'larını durum değiştirme DTO'sundan ayırdım ve durum değişikliği için ayrı endpoint tanımladım. İzin verilen geçişler ToDo → InProgress → Done ile sınırlı. Başarılı durum değişimi ile StatusHistory kaydı aynı DbContext, SaveChanges ve transaction içinde saklanıyor. Alt görev sorgularında ana görev kimliği de kontrol ediliyor. Hataları merkezi exception handler üzerinden ProblemDetails olarak döndürüyorum.

**Neden:** Genel güncelleme endpoint'inden iş kurallarının veya geçmiş kaydının atlanmasını engellemek; geçmiş ile görev durumunun tutarlı kalmasını ve istemcinin HTTP durum kodlarından hatayı ayırt edebilmesini sağlamak.

**Alternatif:** State machine kütüphanesi, domain event tabanlı geçmiş, her Controller'da ayrı hata yönetimi.

**Bedeli:** Geçiş kuralları genişledikçe Service ve testlerin güncellenmesi gerekir. Genel exception türlerini HTTP kodlarına eşlemek bu ölçekte pratiktir; daha büyük bir uygulamada iş kuralına özel exception türleri daha kesin hata ayrımı sunabilir. Görev silindiğinde ilişkili history ve alt görevler cascade delete ile silinir; geçmiş kalıcı, değiştirilemez bir audit sistemi değildir.

## WIP limiti ve race condition (TEAM-12)

**Karar:** WIP sınırını ortak Service validation metoduyla kontrol ediyorum. Durum değiştirme ve genel güncelleme/yeniden atama işlemlerini Repository'nin ExecuteSerializableAsync metodu ile aynı scoped DbContext ve Serializable transaction içerisinde çalıştırıyorum. Transaction, görev veritabanından ilk okunmadan önce başlıyor; ön koşullar, WIP sayımı, güncelleme ve varsa history yazımı birlikte commit ediliyor. Alt görev ekleme işlemini de aynı transaction yaklaşımına aldım.

**Neden:** İki eşzamanlı isteğin aynı kapasiteyi görüp 3 görev limitini aşmasını önlemek. Görev ilk okunmadan transaction başlatılması, aynı görev için durum değişikliğiyle yeniden atama yarışında eski durum bilgisinden kaynaklanabilecek kural atlamasını da önler.

**Alternatif:** Varsayılan Read Committed ile yalnızca SaveChanges kullanmak (WIP yarışını çözmez); kullanıcı bazlı database application lock (sp_getapplock) veya optimistic concurrency ile kullanıcı başına ortak bir kapasite kaydı ve yeniden deneme stratejisi.

**Bedeli:** Serializable, okunan kayıt/aralıklar üzerinde daha uzun süre kilit tuttuğundan beklemeleri ve deadlock olasılığını artırabilir. SQL Server'ın deadlock victim hatasını (1205) ve EF Core concurrency exception'ını Repository'de ConcurrencyConflictException'a dönüştürüyorum; merkezi handler 409 Conflict döndürüyor. Commit edilmeyen transaction dispose ile geri alınır. Otomatik retry yok; istemci güncel durumu okuyarak yeniden işlem yapabilir. Bu çözüm API yazımları için tasarlanmıştır, doğrudan SQL değişikliklerini engelleyen bir constraint değildir.

### Düşünme soruları

**1. Sadece ardışık WIP kontrolü olan ilk sürümde iki istek aynı anda gelirse ne olur?**

Mehmet'in 2 aktif görevi varken Mehmet A görevini, Ayşe de B görevini aynı anda başlatırsa, iki istek aynı görev sayısını okuyabilir. İkisi de WIP kontrolünü geçip farklı görevleri InProgress durumuna getirirse aktif görev sayısı 4'e çıkar. Bu bir race condition'dır. Tek SaveChanges kendi yazımlarını atomik yapar fakat öncesindeki count sorgusuyla arasındaki yarışı önlemez.

**2. Sınırın aşılmasını nasıl önledim?**

Serializable izolasyonunda SQL Server, WIP sayımı sırasında ilgili kayıt ve aralıkları transaction bitene kadar korur. İki transaction'ın da aynı son kapasiteyi başarılı şekilde tüketmesi engellenir. İkinci işlem yeni sayımı gördüğünde limit nedeniyle reddedilebilir; deadlock oluşursa SQL Server bir transaction'ı geri alabilir. Her iki durumda da başarısız istek 409 alır. Aktif görevin başka kullanıcıya atanması da aynı korumayı kullanır.

### Gerçek test sonuçları

Yerel SQL Server üzerinde ayrı TeamTaskConcurrencyDb veritabanı kullanıldı. 11 birim testinin tamamı ve 5 farklı eşzamanlı HTTP senaryosunun 3'er turu başarılı oldu.

| Senaryo | 1. tur | 2. tur | 3. tur |
|---|---|---|---|
| İki görevi başlatma | 409 / 200 | 200 / 409 | 200 / 409 |
| Başlatma / yeniden atama | 200 / 409 | 200 / 409 | 200 / 409 |
| İki aktif görevi yeniden atama | 409 / 200 | 200 / 409 | 409 / 200 |
| Aynı görevde başlatma / yeniden atama | 200 / 409 | 200 / 409 | 200 / 409 |
| Done / alt görev ekleme | 200 / 409 | 200 / 409 | 200 / 409 |

WIP senaryolarında ilgili kullanıcının aktif görev sayısı her turda 3 olarak kaldı. Başlatma/başlatma yarışlarında yalnızca bir yeni durum geçmişi kaydedildi. Betiğin tüm kalıcı durum kontrolleri başarılı oldu. Bu sonuçlar 15 istek çifti için gözlemlenmiştir. HTTP çağrıları yanıt beklemeden başlatılır; belirli bir deadlock'un gerçekleşmesi veya tüm olası işlem sıralarının test edilmesi garanti edilmez.

## İş yükü raporu ve performans (TEAM-10)

**Karar:** Raporu ayrı Controller, Service ve Repository ile geliştirdim. Kullanıcı bazlı sayımları ve ortalama süreyi SQL Server'da tek parametreli sorguda (EF Core Database.SqlQuery<T>, CTE, GROUP BY ve LEFT JOIN) hesaplıyorum. Sayımlar ve süre ortalamaları ayrı agregasyonlarda hesaplanıyor; StatusHistory satır sayısı görev sayısını şişirmiyor. Raporun başlangıç tablosu Users olduğu için görev bulunmayan kullanıcı da sonuçta yer alıyor.

**Neden:** 10.000 görevi ve geçmiş kayıtlarını uygulama belleğine taşımadan kullanıcı başına bir sonuç satırı almak, N+1 sorgularından kaçınmak ve SQL planını gözlemleyebilmek.

**Alternatif:** LINQ projection/grouping veya SQL view. Bu raporda doğrudan parametreli SQL ile hesaplama ve agregasyonlar açık şekilde tanımlandı.

**Bedeli:** Sorgu SQL Server'a özgü DATEDIFF_BIG kullanıyor; sağlayıcı değişirse uyarlama gerekir. Ek indeksler yazma ve depolama maliyeti oluşturur.

**Hesaplama tercihleri:** Açık görev = ToDo/InProgress; geciken görev = son tarihi UTC şu andan önce olan açık görev. Ortalama süre, son 30 günde Done geçişi olan görevlerin InProgress başlangıcı ile tamamlanma zamanı arasındaki farktan hesaplanır; başlangıç 30 günden eski olabilir. Rapor mevcut atanan kullanıcıya göre gruplanır. Tamamlanmış görev yeniden atanırsa geçmiş süre yeni kullanıcının raporuna yansır. Geçerli bir başlangıç/tamamlanma kaydı olmayan görev ortalamaya dahil edilmez. Uygun tamamlanma kaydı olmayan kullanıcı için ortalama null, gerçek sıfır saat ise 0'dır.

**İndeksler:**

- WorkItems(AssignedUserId, Status, DueDate): kullanıcı bazlı açık/geciken sayıları ve WIP sorguları.
- StatusHistories(OldStatus, NewStatus, ChangedAt, WorkItemId): son 30 gündeki Done geçişlerinin filtrelenmesi.
- StatusHistories(WorkItemId, OldStatus, NewStatus, ChangedAt): görevlerin InProgress başlangıç kayıtlarının bulunması.
- İlk sütunu aynı olan eski FK-only indekslerin yerine yeni bileşik indeksler kullanıldı.

### Örnek veri seti ve doğrulama

Ayrı TeamTaskPerformanceDb veritabanında 10.000 görev ve 9.999 durum geçmişi oluşturuldu. Can'ın hiç görevi yoktur. Bu performans veri setinde WIP limiti bilerek uygulanmaz; normal uygulama veritabanı etkilenmez. API yanıtı beklenen veri setiyle eşleşti:

| Kullanıcı | Açık | Geciken | Ortalama saat |
|---|---:|---:|---:|
| Ayşe | 2223 | 1112 | 4,47841726618705 |
| Mehmet | 2222 | 1112 | 4,47841726618705 |
| Zeynep | 2222 | 1112 | 4,47841726618705 |
| Can | 0 | 0 | null |

### Yerel performans sonuçları

| Ölçüm | Sonuç |
|---|---:|
| Isınma / ölçülen HTTP isteği | 3 / 10 |
| Ortalama HTTP gecikmesi | 44,88 ms |
| Medyan | 44,53 ms |
| P95 | 54,38 ms |
| Minimum | 33,89 ms |
| Maksimum | 54,38 ms |
| SQL CPU süresi | 47 ms |
| SQL elapsed time | 55 ms |
| Logical reads | 184 |
| Physical reads | 3 |

Execution Plan üzerinde WorkItems tablosunda Nonclustered Index Seek, Users tablosunda Clustered Index Scan gözlemlendi. StatusHistories indekslerinin plan üzerinde kullanımı doğrulanmadı. SQL Server ek bir indeks (WorkItems(Status) INCLUDE (AssignedUserId)) önerdi; mevcut ölçümler yeterli görüldüğünden, ek yazma ve depolama maliyeti oluşturmamak için eklenmedi. Ek indeksle bir karşılaştırmalı benchmark yapılmadı.

HTTP ölçümleri scripts/measure-workload.ps1, SQL ölçümleri ayrı SSMS çalıştırması ile scripts/measure-workload.sql üzerinden TEAM-10 aşamasında alındı. Ardışık istek ölçümüdür, eşzamanlı yük testi değildir. TEAM-12 transaction değişikliğinden sonra rapor performansı bu verilerle yeniden ölçülmedi; rapor sorgusu değiştirilmedi.
