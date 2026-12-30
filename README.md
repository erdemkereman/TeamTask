# TeamTask API

Takım içindeki görevleri oluşturmak, atamak, takip etmek ve kullanıcı bazlı iş yükünü raporlamak için geliştirilmiş REST API. Proje, backend staj vaka çalışmasının iş kurallarını ve eşzamanlı işlem senaryolarını kapsar.

## Teknolojiler ve mimari

- ASP.NET Core Web API / .NET 10
- Entity Framework Core / Microsoft SQL Server
- OpenAPI / Swagger UI
- MSTest / Moq

`Controller → Service → Repository → AppDbContext → SQL Server`

Controller HTTP istek ve yanıtlarını, Service iş kurallarını, Repository veri erişimini yönetir. Bağımlılıklar interface'ler üzerinden enjekte edilir. DTO'lar API sözleşmesini entity'lerden ayırır. Hatalar merkezi exception handler ve ProblemDetails ile döndürülür.

## Kurulum

Gereksinimler: .NET 10 SDK, çalışan SQL Server instance'ı, Git. SQL performans betiklerini çalıştırmak için SSMS kullanılabilir.

Repoyu klonlayıp `TeamTask.sln` dosyasının bulunduğu dizinde PowerShell açın. Varsayılan bağlantı `TeamTask.Api/appsettings.json` içindedir:

```text
Server=localhost;Database=TeamTaskDb;Trusted_Connection=True;TrustServerCertificate=True;
```

Instance farklıysa yerel bağlantı ayarını düzenleyin veya `ConnectionStrings__DefaultConnection` ortam değişkeniyle override edin. Varsayılan bağlantı yerel Windows kimlik doğrulamasına yöneliktir. Gerçek bağlantı parolalarını repoya eklemeyin.

```powershell
dotnet restore
dotnet build
dotnet tool install --global dotnet-ef --version 10.0.11
dotnet ef database update --project TeamTask.Api
dotnet run --project TeamTask.Api --launch-profile http
```

EF CLI zaten kuruluysa yeniden kurmak yerine `dotnet ef --version` ile 10.x sürümünü kontrol edin. Migration'lar veritabanı şemasını, indeksleri ve örnek kullanıcıları oluşturur.

- API: http://localhost:5193
- Swagger UI: http://localhost:5193/swagger/index.html
- OpenAPI: http://localhost:5193/openapi/v1.json
- Hazır istekler: [TeamTask.Api.http](TeamTask.Api/TeamTask.Api.http)

Swagger geliştirme ortamında aktiftir. API isteklerinde gerekli kullanıcı header'ı, hazır HTTP dosyasında ve aşağıdaki PowerShell örneklerinde yer alır.

## Kullanıcı simülasyonu

Tüm API isteklerinde `X-User-Id` header'ı gönderilmelidir. Middleware kullanıcının varlığını kontrol eder ve istek kapsamında saklar.

| ID | Kullanıcı | Rol |
|---:|---|---|
| 1 | Ayşe | Admin |
| 2 | Mehmet | Member |
| 3 | Zeynep | Member |
| 4 | Can | Member |

Bu, vaka kapsamındaki kullanıcı simülasyonudur; gerçek kimlik doğrulama değildir. Header değiştirilebilir ve üretim ortamında kimlik kanıtı olarak kullanılamaz.

## İş kuralları

- Yeni görevler ToDo durumunda oluşturulur; geçerli akış ToDo → InProgress → Done şeklindedir. Durum atlama veya geri dönüş yoktur.
- Durumu yalnızca atanan kullanıcı veya Admin değiştirebilir.
- Kullanıcı başına InProgress görev limiti 3'tür. Aktif görev yeniden atanırken hedef kullanıcının kapasitesi de kontrol edilir. Admin bu kuraldan muaf değildir.
- Tamamlanmamış alt görev varken ana görev Done yapılamaz. Done durumundaki göreve yeni alt görev eklenemez.
- Başarılı durum değişiklikleri eski ve yeni durum, işlemi yapan kullanıcı ve UTC zamanıyla geçmiş tablosuna yazılır.
- Durum geçişi, yeniden atama ve alt görev ekleme kontrolleri Serializable transaction içerisinde gerçekleşir. Eşzamanlı işlemlerden kaynaklanan kural ihlalleri ve tanınan concurrency çakışmaları 409 Conflict döndürür.

Durum değerleri: ToDo = 0, InProgress = 1, Done = 2. Öncelik değerleri: Low = 0, Medium = 1, High = 2.

## API uçları

| Metot | Endpoint | İşlem |
|---|---|---|
| GET | /api/workitems | Listeleme, filtreleme, sayfalama |
| GET | /api/workitems/{id} | Görev detayı |
| POST | /api/workitems | Görev oluşturma |
| PUT | /api/workitems/{id} | Güncelleme / yeniden atama |
| DELETE | /api/workitems/{id} | Görev silme |
| PATCH | /api/workitems/{id}/status | Durum değiştirme |
| GET | /api/workitems/{id}/history | Durum geçmişi |
| GET | /api/workitems/{id}/subtasks | Alt görevleri listeleme |
| POST | /api/workitems/{id}/subtasks | Alt görev oluşturma |
| PATCH | /api/workitems/{id}/subtasks/{subTaskId}/complete | Alt görev tamamlama |
| GET | /api/reports/workload | İş yükü raporu |

Listeleme parametreleri: `pageNumber` (varsayılan 1), `pageSize` (varsayılan 10, en fazla 100), `status` ve `assignedUserId` (isteğe bağlı).

Hata yanıtları: 400 geçersiz veri, 401 eksik/geçersiz kullanıcı, 403 yetkisiz durum değişikliği, 404 kayıt bulunamadı, 409 iş kuralı veya concurrency çakışması, 500 diğer beklenmeyen sunucu hataları.

## Örnek kullanım

API açıkken ayrı PowerShell terminalinde çalıştırın. Bu akış yeni veritabanında veya Mehmet'in aktif görev sayısı 3'ten azken uygulanabilir.

```powershell
$baseUrl = "http://localhost:5193/api/workitems"
$headers = @{"X-User-Id" = "2"}
$body = @{
    title = "API development"
    assignedUserId = 2
    priority = 1
    dueDate = (Get-Date).ToUniversalTime().AddDays(7).ToString("o")
} | ConvertTo-Json

$task = Invoke-RestMethod -Uri $baseUrl -Method Post -Headers $headers -ContentType "application/json" -Body $body
$id = $task.id

$subTask = Invoke-RestMethod -Uri "$baseUrl/$id/subtasks" -Method Post -Headers $headers -ContentType "application/json" -Body '{"title":"Database configuration"}'

Invoke-RestMethod -Uri "$baseUrl/$id/status" -Method Patch -Headers $headers -ContentType "application/json" -Body '{"status":1}'
Invoke-RestMethod -Uri "$baseUrl/$id/subtasks/$($subTask.id)/complete" -Method Patch -Headers $headers
Invoke-RestMethod -Uri "$baseUrl/$id/status" -Method Patch -Headers $headers -ContentType "application/json" -Body '{"status":2}'
Invoke-RestMethod -Uri "$baseUrl/$id/history" -Headers $headers
Invoke-RestMethod -Uri "${baseUrl}?pageNumber=1&pageSize=10&assignedUserId=2" -Headers $headers
Invoke-RestMethod -Uri "http://localhost:5193/api/reports/workload" -Headers $headers
```

Diğer endpoint'ler ve negatif senaryolar için `TeamTask.Api/TeamTask.Api.http` dosyasını kullanabilirsiniz. Görev ve alt görev ID'lerini oluşturma yanıtlarından alarak dosyanın başındaki değişkenlere yazın.

## Testler

```powershell
dotnet test
```

| Test | Son yerel sonuç |
|---|---|
| MSTest / Moq Service birim testleri | 11 başarılı, 0 başarısız, 0 atlandı |
| SQL Server üzerinde eşzamanlı HTTP senaryoları | 15 istek çifti başarılı (5 senaryo × 3 tur) |

Birim testleri geçiş, yetki, WIP, alt görev ve yeniden atama kontrollerini kapsar. Eşzamanlı HTTP betiği gerçek veritabanı üzerinde kalıcı durum ve geçmiş bilgilerini doğrular.

Concurrency testi için normal API'yi durdurup ayrı, boş veritabanı kullanın:

```powershell
$connection = "Server=localhost;Database=TeamTaskConcurrencyDb;Trusted_Connection=True;TrustServerCertificate=True;"
dotnet ef database update --project TeamTask.Api --connection $connection
$env:ConnectionStrings__DefaultConnection = $connection
dotnet run --project TeamTask.Api --no-launch-profile --urls http://localhost:5195
```

API açıkken ayrı bir terminalde solution kök dizininden:

```powershell
.\scripts\test-concurrency.ps1
```

Beklenen çıktı: `PASS: 15 concurrent request pairs; all persisted-state checks passed.` Test yalnızca kendi oluşturduğu görevleri siler. Test bitince API'yi durdurun ve API'yi çalıştırdığınız terminalde `Remove-Item Env:ConnectionStrings__DefaultConnection -ErrorAction SilentlyContinue` komutuyla override'ı kaldırın. Ayrıntılar: [docs/TEAM-12.md](docs/TEAM-12.md).

## İş yükü raporu ve performans

`GET /api/reports/workload` her kullanıcı için açık görev sayısı, gecikmiş açık görev sayısı ve son 30 günde tamamlanan geçerli görevlerin ortalama tamamlanma süresini (saat) döndürür. Görevi olmayan kullanıcı da sonuçta yer alır. Geçerli tamamlanma verisi yoksa ortalama null olur.

Rapor SQL Server üzerinde tek parametreli sorgu ile hesaplanır. 10.000 görev için TEAM-10 aşamasındaki yerel ölçümde ortalama HTTP yanıt süresi **44,88 ms**, P95 **54,38 ms** olarak kaydedilmiştir. Bu ölçüm ardışık 10 HTTP isteğine aittir; yük testi veya başka bir ortam için performans garantisi değildir.

### 10.000 görevli örnek veri

Normal API'yi durdurun. Ayrı performans veritabanı oluşturun:

```powershell
$benchmarkConnection = "Server=localhost;Database=TeamTaskPerformanceDb;Trusted_Connection=True;TrustServerCertificate=True;"
dotnet ef database update --project TeamTask.Api --connection $benchmarkConnection
```

SSMS'te TeamTaskPerformanceDb veritabanını seçip `scripts/seed-workload-10000.sql` dosyasını bir kez çalıştırın. Betik 10.000 görev ve 9.999 geçmiş kaydı oluşturur. Normal veritabanında çalışmayı reddeder.

```powershell
$env:ConnectionStrings__DefaultConnection = $benchmarkConnection
dotnet run --project TeamTask.Api --no-launch-profile --urls http://localhost:5194
```

Ayrı terminalde, seed işleminden hemen sonra:

```powershell
.\scripts\measure-workload.ps1
```

SQL sorgu süresi ve yürütme planı için SSMS'te `scripts/measure-workload.sql` çalıştırılır. API'yi durdurduktan sonra aynı terminalde bağlantı override'ını kaldırın. Ayrıntılı test adımları [docs/TEAM-10.md](docs/TEAM-10.md) dosyasındadır.

## Teknik kararlar ve kapsam

Mimari, iş kuralları, concurrency yaklaşımı, alternatifler, indeksler ve ölçüm detayları [KARARLAR.md](KARARLAR.md) dosyasında açıklanmıştır.

Transaction çözümü API üzerinden çalışan işlemlerin tutarlılığını hedefler. Doğrudan veritabanına yapılan kural dışı SQL yazımlarını engelleyen bir WIP constraint'i değildir. Serializable izolasyon daha uzun kilit beklemeleri oluşturabilir; tanınan çakışmalarda otomatik retry yerine 409 ile istemciye bilgi verilir.
