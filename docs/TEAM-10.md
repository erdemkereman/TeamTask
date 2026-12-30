# TEAM-10 – İş yükü raporu, 10.000 görev ve performans

## 1. Normal veritabanıyla doğrulama

Projeyi durdur. Solution kök dizininde PowerShell:

```powershell
dotnet build
dotnet ef migrations has-pending-model-changes --project TeamTask.Api
dotnet ef database update --project TeamTask.Api
dotnet run --project TeamTask.Api
```

Önceki migration'lar korunur. Yeni AddWorkloadIndexes migration'ı sadece indeksleri değiştirir. Snapshot elle eşleştirildiği için `has-pending-model-changes` kontrolünü atlama; beklenmeyen model farkı varsa migration uygulamadan önce incele.

Ayrı terminalde (API 5193 portunda çalışırken):

```powershell
Invoke-RestMethod -Uri "http://localhost:5193/api/reports/workload" -Headers @{"X-User-Id"="2"} | Format-Table
```

Dört kullanıcı; açık/geciken görev sayıları ve `averageCompletionHours` dönmeli. Son 30 günde tamamlanmış görevi olmayan kullanıcı için ortalama `null` olmalı. Header olmadan istek 401 dönmeli. Mevcut görev iş kuralları değişmedi.

## 2. İzole performans veritabanı

Normal API'yi durdur; aşağıdaki komutla ayrı veritabanına migration uygula (normal connection string değiştirilmez):

```powershell
$benchmarkConnection = "Server=localhost;Database=TeamTaskPerformanceDb;Trusted_Connection=True;TrustServerCertificate=True;"
dotnet ef database update --project TeamTask.Api --connection $benchmarkConnection
```

SSMS'te `TeamTaskPerformanceDb` veritabanını seç. `scripts/seed-workload-10000.sql` dosyasını aç ve F5 ile bir kez çalıştır. Betik normal TeamTaskDb üzerinde çalışmayı reddeder. Mevcut görevleri silmez; boş olmayan hedefte hata verir. Çıktı 10.000 görev, 9.999 durum geçmişi ve dört kullanıcının beklenen raporunu gösterir. Can'ın hiç görevi yoktur. Bazı tamamlanma geçmişleri 30 günden eskidir.

## 3. Performans ölçümü

Aynı API'yi ayrı bir PowerShell terminalinde test veritabanıyla ve 5194 portunda başlat:

```powershell
$env:ConnectionStrings__DefaultConnection = "Server=localhost;Database=TeamTaskPerformanceDb;Trusted_Connection=True;TrustServerCertificate=True;"
dotnet run --project TeamTask.Api --no-launch-profile --urls http://localhost:5194
```

Başka terminalde solution kök dizininden:

```powershell
Invoke-RestMethod -Uri "http://localhost:5194/api/reports/workload" -Headers @{"X-User-Id"="1"} | Format-Table
.\scripts\measure-workload.ps1
```

Betik raporun doğruluğunu her istekte beklenen değerlerle karşılaştırır ve 3 ısınma isteğinden sonra 10 isteğin HTTP sürelerini milisaniye cinsinden ölçer. Varsayılan 5194 adresi izole API'ye aittir. Gerekirse `-BaseUrl`, `-Iterations`, `-Warmup` parametrelerini kullan. Sorgu süresi ve gerçek plan ayrıca SSMS'te ölçülmelidir. Ölçümün hemen seed işleminden sonra alınması önerilir; örnek verinin göreli tarihleri ilerleyen günlerde değişeceğinden sabit beklenen değerler de değişir.

| Kullanıcı Id | Açık görev | Geciken görev | Ortalama (saat) |
|---:|---:|---:|---:|
| 1 | 2223 | 1112 | 4.47841726618705 |
| 2 | 2222 | 1112 | 4.47841726618705 |
| 3 | 2222 | 1112 | 4.47841726618705 |
| 4 | 0 | 0 | null |

SSMS ile indeksleri ve test verisini kontrol etmek için:

```sql
USE TeamTaskPerformanceDb;
SELECT COUNT(*) AS WorkItemCount FROM dbo.WorkItems;
SELECT COUNT(*) AS HistoryCount FROM dbo.StatusHistories;

SELECT OBJECT_NAME(i.object_id) AS TableName, i.name AS IndexName
FROM sys.indexes AS i
WHERE i.object_id IN (OBJECT_ID(N'dbo.WorkItems'), OBJECT_ID(N'dbo.StatusHistories'))
  AND i.name IS NOT NULL
ORDER BY TableName, IndexName;
```

SQL sorgu planını ve gerçek SQL süresini görmek için SSMS'te TeamTaskPerformanceDb üzerinde `scripts/measure-workload.sql` dosyasını aç. Include Actual Execution Plan (Ctrl+M) seç ve F5'e bas. Betik API'nin kullandığı sorgunun aynı SQL metnini çalıştırır; Messages sekmesinden CPU süresi, elapsed süre ve logical reads bilgilerini al. Sorguyu birkaç kez tekrarla ve planın seçtiği indeksleri KARARLAR.md'ye kaydet. İndekslerin kullanıldığını ölçmeden varsayma.

Testi bitirince Ctrl+C ile benchmark API'yi durdur. Benchmark API'yi çalıştırdığın terminalde:

```powershell
Remove-Item Env:ConnectionStrings__DefaultConnection -ErrorAction SilentlyContinue
```

Bundan sonra normal API'yi tekrar başlatabilirsin. Normal TeamTaskDb değiştirilmez (indeks migration'ı dışında).

## 4. Commit

```powershell
git status
git add .
git commit -m "feat: TEAM-10 implement workload report and performance benchmark"
git push -u origin feature/TEAM-10
```

Build, migration, rapor ve gerçek performans testi tamamlanmadan merge etme. KARARLAR.md içindeki ölçüm alanını gerçek çıktı ile doldur. Sonraki görev TEAM-11 (Automated Tests), TEAM-12 (Documentation), TEAM-13 (Final Review), TEAM-14 (isteğe bağlı Concurrency).
