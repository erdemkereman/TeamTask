-- Run on TeamTaskPerformanceDb immediately after seeding.
-- This is the same report query as WorkloadRepository.cs, with SQL variables
-- replacing EF Core parameters. Enable Include Actual Execution Plan (Ctrl+M).
SET NOCOUNT ON;

IF DB_NAME() <> N'TeamTaskPerformanceDb'
    THROW 50001, 'Select TeamTaskPerformanceDb before measuring.', 1;

DECLARE @utcNow datetime2(7) = SYSUTCDATETIME();
DECLARE @cutoff datetime2(7) = DATEADD(day, -30, @utcNow);
DECLARE @todo int = 0, @inProgress int = 1, @done int = 2;

SET STATISTICS IO ON;
SET STATISTICS TIME ON;

;WITH TaskCounts AS
(
    SELECT AssignedUserId,
           SUM(CASE WHEN Status IN (@todo, @inProgress) THEN 1 ELSE 0 END) AS OpenTaskCount,
           SUM(CASE WHEN Status <> @done AND DueDate < @utcNow THEN 1 ELSE 0 END) AS OverdueTaskCount
    FROM dbo.WorkItems
    GROUP BY AssignedUserId
),
RecentCompletions AS
(
    SELECT WorkItemId, MAX(ChangedAt) AS CompletedAt
    FROM dbo.StatusHistories
    WHERE OldStatus = @inProgress
      AND NewStatus = @done
      AND ChangedAt >= @cutoff
      AND ChangedAt <= @utcNow
    GROUP BY WorkItemId
),
CompletionTimes AS
(
    SELECT c.WorkItemId, c.CompletedAt, MAX(h.ChangedAt) AS StartedAt
    FROM RecentCompletions AS c
    INNER JOIN dbo.StatusHistories AS h ON h.WorkItemId = c.WorkItemId
        AND h.OldStatus = @todo
        AND h.NewStatus = @inProgress
        AND h.ChangedAt <= c.CompletedAt
    GROUP BY c.WorkItemId, c.CompletedAt
),
CompletionAverages AS
(
    SELECT w.AssignedUserId,
           AVG(CAST(DATEDIFF_BIG(millisecond, t.StartedAt, t.CompletedAt) AS float)
               / 3600000.0) AS AverageCompletionHours
    FROM CompletionTimes AS t
    INNER JOIN dbo.WorkItems AS w ON w.Id = t.WorkItemId
    WHERE w.Status = @done
    GROUP BY w.AssignedUserId
)
SELECT u.Id AS UserId,
       u.Name AS Username,
       COALESCE(c.OpenTaskCount, 0) AS OpenTaskCount,
       COALESCE(c.OverdueTaskCount, 0) AS OverdueTaskCount,
       a.AverageCompletionHours
FROM dbo.Users AS u
LEFT JOIN TaskCounts AS c ON c.AssignedUserId = u.Id
LEFT JOIN CompletionAverages AS a ON a.AssignedUserId = u.Id
ORDER BY u.Id;

SET STATISTICS TIME OFF;
SET STATISTICS IO OFF;
