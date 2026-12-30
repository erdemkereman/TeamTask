## WIP Limiti ve Race Condition

**Karar:** WIP limiti kontrolünü Service katmanında ortak bir validation metodu olarak uyguladım. Hem durum değişikliğinde hem de aktif görevin başka bir kullanıcıya atanmasında bu metodu kullanıyorum.

**Neden:** İş kuralını tek bir noktada yönetmek, kod tekrarını önlemek ve test edilebilirliği artırmak.

**Alternatif:** Veritabanı seviyesinde transaction ve kilitleme mekanizmalarıyla kontrol sağlamak.

**Bedeli:** Mevcut kontrol ardışık isteklerde çalışır ancak eşzamanlı isteklerde veri bütünlüğünü garanti etmez.

### Düşünme Sorusu

**1. Mevcut kodumda iki istek aynı anda gelirse ne olur?**

Her iki istek de Mehmet'in aktif görev sayısını 2 olarak okuyabilir. İkisi de WIP kontrolünden geçerek görevleri InProgress durumuna getirirse Mehmet'in aktif görev sayısı 4 olabilir. Bu durum Race Condition olarak adlandırılır.

**2. Sınırın aşılmasını nasıl önlerim?**

SQL Server üzerinde Serializable isolation seviyesinde bir transaction kullanırım. Aktif görev sayısının okunmasını, iş kuralının kontrol edilmesini ve güncelleme işlemini aynı transaction içerisinde gerçekleştiririm. Bu yaklaşımı hem durum değişikliğinde hem de yeniden atama işleminde uygularım.

Olası deadlock durumlarını da yöneterek başarısız işlemin geri alınmasını sağlarım.

Mevcut sürümde concurrency çözümünün implementasyonu, temel gereksinimlere öncelik verilmesi nedeniyle ertelenmiştir.