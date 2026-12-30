WIP Limiti ve Race Condition
Karar: WIP limiti kontrolünü Service katmanında ortak bir validation metodu olarak uyguladım. Hem durum değişikliğinde hem de aktif görevin başka bir kullanıcıya atanmasında bu metodu kullanıyorum.

Neden: İş kuralını tek bir noktada yönetmek, kod tekrarını önlemek ve test edilebilirliği artırmak.

Alternatif: Veritabanı seviyesinde transaction ve kilitleme mekanizmalarıyla kontrol sağlamak.

Bedeli: Mevcut kontrol ardışık isteklerde çalışır ancak eşzamanlı isteklerde veri bütünlüğünü garanti etmez.
Düşünme Sorusu
1. Mevcut kodumda iki istek aynı anda gelirse ne olur?

Her iki istek de Mehmet'in aktif görev sayısını 2 olarak okuyabilir. İkisi de WIP kontrolünden geçerek görevleri InProgress durumuna getirirse Mehmet'in aktif görev sayısı 4 olabilir. Bu durum Race Condition olarak adlandırılır.

2. Sınırın aşılmasını nasıl önlerim?

SQL Server üzerinde Serializable isolation seviyesinde bir transaction kullanırım. Aktif görev sayısının okunmasını, iş kuralının kontrol edilmesini ve güncelleme işlemini aynı transaction içerisinde gerçekleştiririm. Bu yaklaşımı hem durum değişikliğinde hem de yeniden atama işleminde uygularım.

Olası deadlock durumlarını da yöneterek başarısız işlemin geri alınmasını sağlarım.

Mevcut sürümde concurrency çözümünün implementasyonu, temel gereksinimlere öncelik verilmesi nedeniyle ertelenmiştir.
İş Yükü Raporu ve Performans (TEAM-10)
Karar: Raporu ayrı bir Controller, Service ve Repository ile geliştirdim. Kullanıcı bazlı sayımları ve ortalama süreyi SQL Server'da tek bir parametreli sorguda (EF Core Database.SqlQuery<T>, CTE, GROUP BY ve LEFT JOIN) hesaplıyorum. Sayımlar ve süre ortalamaları ayrı agregasyonlarda hesaplanıyor; StatusHistory satır sayısı görev sayısını şişirmiyor. Raporun başlangıç tablosu Users olduğu için görev bulunmayan kullanıcı da dönüyor.

Neden: 10.000 görevi ve geçmiş kayıtlarını uygulama belleğine taşımadan yalnızca kullanıcı başına bir sonuç satırı almak, N+1 sorgularından kaçınmak ve SQL tarafında hesaplanan raporu okunabilir tutmak.

Alternatif: LINQ ile veritabanı seviyesinde projection/grouping veya bir SQL view kullanmak. Bu raporda doğrudan parametreli SQL'i tercih ettim; sorgunun ve agregasyonların davranışını açıkça görebiliyorum.

Bedeli: Sorgu SQL Server'a özgü (DATEDIFF_BIG); veritabanı sağlayıcısı değişirse uyarlama gerekir. Ek indeksler depolama ve yazma maliyeti oluşturur.

Hesaplama tercihleri: Açık görev = ToDo veya InProgress; geciken görev = son tarihi UTC şu andan önce olan Done dışındaki görev. Ortalama saat cinsinden hesaplanır; son 30 günde Done geçişi gerçekleşen görevlerin InProgress başlangıç tarihi ile Done tarihi arasındaki fark kullanılır (başlangıcın 30 günden eski olması geçerlidir). Rapor mevcut atanan kullanıcıya göre gruplanır; tamamlanmış görevi başka kullanıcıya atama durumunda geçmiş süre de raporda yeni kullanıcıya geçer. Geçerli bir başlangıç/tamamlanma kaydı olmayan görev ortalamaya dahil edilmez. Uygun tamamlanma kaydı olmayan kullanıcının ortalaması null, gerçek sıfır saat ise 0'dır. Sınır ve tarih karşılaştırmaları UTC kabul edilir.

İndeksler:
- WorkItems(AssignedUserId, Status, DueDate): kullanıcı bazlı açık/geciken sayıları ve WIP sorgusu için kapsayıcı aday.
- StatusHistories(OldStatus, NewStatus, ChangedAt, WorkItemId): son 30 gündeki Done geçişlerini tarih aralığıyla filtrelemek için.
- StatusHistories(WorkItemId, OldStatus, NewStatus, ChangedAt): görevin InProgress başlangıcını bulmak için.
- İlk sütunu aynı olan eski FK-only indeksler yerine yeni bileşik indeksler kullanılır. Sorgu planında gözlemlenen kullanım aşağıdaki performans sonuçlarında belirtilmiştir.
  Performans ölçümü: Ayrı TeamTaskPerformanceDb veritabanına SQL betiğiyle 10.000 görev ve 9.999 durum geçmişi oluşturulur. Can'ın (ID 4) hiç görevi yoktur. Örnek veride WIP limiti bilerek uygulanmaz; normal uygulama veritabanı etkilenmez. scripts/measure-workload.ps1 3 ısınma, 10 ölçüm yaparak sonuçların doğruluğunu ve uçtan uca HTTP gecikmesini ölçer. Bu değer SQL sorgu süresiyle birebir aynı değildir; SSMS üzerinde scripts/measure-workload.sql ile ayrıca SQL sorgusu ölçülebilir.

Performans Sonuçları:
- Görev sayısı: 10.000
- Durum geçmişi sayısı: 9.999
- Ölçüm: 3 ısınma ve 10 HTTP isteği
- Ortalama yanıt süresi: 44,88 ms
- Medyan: 44,53 ms
- P95: 54,38 ms
- Minimum: 33,89 ms
- Maksimum: 54,38 ms
- SQL CPU süresi: 47 ms
- SQL elapsed time: 55 ms
- Logical reads: 184
- Physical reads: 3
  Execution Plan üzerinde WorkItems tablosunda Nonclustered Index Seek gözlemlendi. Users tablosunda Clustered Index Scan görüldü; StatusHistories indekslerinin plan üzerinde kullanımı doğrulanmadı.

SQL Server ek bir indeks önerdi ancak mevcut performans yeterli olduğundan ek yazma ve depolama maliyeti oluşturmamak için bu indeks eklenmedi.

Bütün rapor sonuçları beklenen veri setiyle eşleşti. Ölçümler yerel ortamda, ardışık HTTP istekleriyle yapıldı. SQL süresi ayrı bir SSMS çalıştırmasından alınmıştır; bu ölçüm eşzamanlı yük testi değildir.