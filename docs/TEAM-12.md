# TEAM-12 – Concurrency Management

## Tasarım

WIP kontrolü ve güncelleme arasında oluşabilecek race condition için SQL Server Serializable isolation seviyesinde transaction kullanılır. Repository'nin ExecuteSerializableAsync metodu, Service tarafından verilen işlemi aynı scoped AppDbContext ve transaction içinde çalıştırır. Transaction ilk görev sorgusundan önce başlar; başarılı işlem commit edilir, başarısız işlemde dispose ile commit edilmemiş değişiklikler geri alınır.

- Durum değiştirme (iş kuralı kontrolleri, durum geçmişi, SaveChanges).
- Görev güncelleme / yeniden atama (durum okuma, hedef kullanıcının WIP kontrolü, SaveChanges).
- Alt görev ekleme (ana görev durumu kontrolü, ekleme). Bu ek koruma Done geçişiyle eşzamanlı alt görev ekleme yarışını da kapsar.

SQL Server, Serializable izolasyonunda aralık kilitleriyle phantom okumaları engeller. Birbirini bekleyen iki transaction'dan biri deadlock victim (1205) olabilir. Bu hata doğrudan veya EF Core tarafından sarılmış şekilde gelirse ConcurrencyConflictException üzerinden 409 Conflict döner. Otomatik retry yapılmaz; istemci güncel durumu okuyup işlemin hâlen geçerli olup olmadığına karar verebilir. Normal WIP ve durum kuralı ihlalleri de 409 döner.

Mevcut AssignedUserId, Status, DueDate bileşik indeksi WIP sayımına uygundur. Ek migration ya da yeni paket gerekmez. Transaction süresince kilitler tutulduğundan bekleme ve deadlock ihtimali artabilir. Bu çözüm API üzerinden ilerleyen işlemleri kapsar; doğrudan SQL ile yapılan kural dışı değişiklikleri engelleyen bir DB constraint değildir.

## 1. Build ve unit test

Solution kök dizininde:

```powershell
dotnet build
dotnet test
```

Mevcut 10 birim testi korunur. Transaction callback'i için Moq setup eklenmiş, ayrıca yeniden atamanın transaction callback'i içinde çalıştığını doğrulayan bir test eklenmiştir. Son yerel çalıştırmada 11 testin tamamı geçti; başarısız ve atlanan test yok. Unit testler SQL Server kilit davranışını tek başına kanıtlamaz.

## 2. Gerçek SQL Server üzerinde eşzamanlı HTTP testi

Normal API'yi durdurun. Performans veritabanını veya normal uygulama veritabanını kullanmayın. Ayrı, boş bir veritabanına migration uygulayın.

```powershell
$connection = "Server=localhost;Database=TeamTaskConcurrencyDb;Trusted_Connection=True;TrustServerCertificate=True;"
dotnet ef database update --project TeamTask.Api --connection $connection
$env:ConnectionStrings__DefaultConnection = $connection
dotnet run --project TeamTask.Api --no-launch-profile --urls http://localhost:5195
```

Başka bir PowerShell terminalinde solution kök dizininden:

```powershell
.\scripts\test-concurrency.ps1
```

Varsayılan 3 tur, her turda 5 çift HTTP isteği gönderilir. İki HTTP çağrısı da ilk yanıtı beklemeden başlatılır. Her senaryoda başarı ve 409 çiftinin yanında veritabanında kalıcı hâle gelen görev durumları/sayıları veya geçmiş kayıtları API üzerinden doğrulanır:

| Senaryo | Beklenen |
|---|---|
| Mehmet ve Ayşe, iki farklı görevi aynı anda başlatır | 200 ve 409; Mehmet'in WIP sayısı 3; yeni history sayısı 1 |
| Görev başlatma ve aktif görevi Mehmet'e atama | 200 ve 409; WIP 3; kazanan işlem kalıcı |
| İki aktif görevi Mehmet'e yeniden atama | 200 ve 409; WIP 3 |
| Tek görevi başlatma ve kapasitesi dolu kullanıcıya atama | 200 ve 409; hedef kullanıcının WIP sayısı 3 |
| Görevi Done yapma ve tamamlanmamış alt görev ekleme | 200/409 veya 409/201; Done görevde açık alt görev yok |

HTTP çağrılarının uygulama içinde tam olarak aynı anda aynı noktaya ulaşması garanti edilmediğinden test kesin bir yapay deadlock üretmez; gerçek HTTP yarışlarını tekrarlar. Unit ve HTTP testleri yerelde çalıştırılmadan başarılı olarak raporlanmamalıdır.

Betik boş olmayan görev veritabanında çalışmayı reddeder. Sadece oluşturduğu görevleri kendi ID'leri üzerinden siler. Port 5195 için izole API kullanımı zorunludur. Rapor benchmark verilerine dokunulmaz.

Test bitince Ctrl+C ile API'yi durdurun, aynı terminalde:

```powershell
Remove-Item Env:ConnectionStrings__DefaultConnection -ErrorAction SilentlyContinue
```

Gerçek yerel çalıştırmada 15 istek çiftinin tamamı başarılı oldu. Tur bazlı sonuçlar ve teknik kararlar [KARARLAR.md](../KARARLAR.md) dosyasındadır.
