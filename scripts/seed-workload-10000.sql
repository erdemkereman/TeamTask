-- TEAM-10: Run ONLY in TeamTaskPerformanceDb after applying EF migrations.
-- Uses dedicated benchmark data, intentionally bypassing the API's WIP limit.
SET NOCOUNT ON;
SET XACT_ABORT ON;

IF DB_NAME() <> N'TeamTaskPerformanceDb'
    THROW 50001, 'Select TeamTaskPerformanceDb before running this script.', 1;

IF OBJECT_ID(N'dbo.WorkItems', N'U') IS NULL
   OR OBJECT_ID(N'dbo.StatusHistories', N'U') IS NULL
   OR OBJECT_ID(N'dbo.Users', N'U') IS NULL
    THROW 50002, 'Apply the EF Core migrations first.', 1;

BEGIN TRY
    BEGIN TRANSACTION;

    -- Never delete or overwrite existing tasks. Run the seed only once.
    IF EXISTS (SELECT 1 FROM dbo.WorkItems)
        THROW 50003, 'Benchmark database already contains tasks. Use a fresh benchmark database or measure existing seed data.', 1;

    IF (SELECT COUNT(*) FROM dbo.Users WHERE Id IN (1, 2, 3, 4)) <> 4
        THROW 50004, 'The four case users must be seeded before running this script.', 1;

    DECLARE @Now datetime2(7) = SYSUTCDATETIME();

    CREATE TABLE #SampleTasks
    (
        Title nvarchar(80) NOT NULL PRIMARY KEY,
        AssignedUserId int NOT NULL,
        Priority int NOT NULL,
        DueDate datetime2(7) NOT NULL,
        Status int NOT NULL,
        StartedAt datetime2(7) NULL,
        CompletedAt datetime2(7) NULL
    );

    -- 10 x 10 x 10 x 10 = exactly 10,000 rows, without system-table dependencies.
    ;WITH Digits AS
    (
        SELECT n FROM (VALUES (0),(1),(2),(3),(4),(5),(6),(7),(8),(9)) AS d(n)
    ),
    Numbers AS
    (
        SELECT a.n + b.n * 10 + c.n * 100 + d.n * 1000 AS n
        FROM Digits a CROSS JOIN Digits b CROSS JOIN Digits c CROSS JOIN Digits d
    ),
    Cases AS
    (
        SELECT n,
               1 + n % 3 AS AssignedUserId,
               (n / 3) % 3 AS Status,
               DATEADD(day, CASE WHEN (n / 9) % 2 = 0 THEN -7 ELSE 7 END, @Now) AS DueDate,
               DATEADD(day, CASE WHEN (n / 18) % 2 = 0 THEN -5 ELSE -40 END, @Now) AS CompletionDate,
               1 + (n / 36) % 8 AS DurationHours
        FROM Numbers
    )
    INSERT INTO #SampleTasks (Title, AssignedUserId, Priority, DueDate, Status, StartedAt, CompletedAt)
    SELECT CONCAT(N'TEAM-10 Benchmark ', n + 1),
           AssignedUserId,
           (n / 9) % 3,
           DueDate,
           Status,
           CASE WHEN Status = 1 THEN DATEADD(day, -2, @Now)
                WHEN Status = 2 THEN DATEADD(hour, -DurationHours, CompletionDate)
                ELSE NULL END,
           CASE WHEN Status = 2 THEN CompletionDate ELSE NULL END
    FROM Cases;

    CREATE TABLE #InsertedTasks
    (
        Id int NOT NULL PRIMARY KEY,
        Title nvarchar(80) NOT NULL
    );

    INSERT INTO dbo.WorkItems (Title, AssignedUserId, Priority, DueDate, Status)
    OUTPUT inserted.Id, inserted.Title INTO #InsertedTasks (Id, Title)
    SELECT Title, AssignedUserId, Priority, DueDate, Status
    FROM #SampleTasks;

    -- Every InProgress or Done task has a start transition.
    INSERT INTO dbo.StatusHistories (WorkItemId, ChangedByUserId, OldStatus, NewStatus, ChangedAt)
    SELECT i.Id, s.AssignedUserId, 0, 1, s.StartedAt
    FROM #SampleTasks AS s
    JOIN #InsertedTasks AS i ON i.Title = s.Title
    WHERE s.StartedAt IS NOT NULL;

    -- Every Done task has a completion transition (some older than 30 days).
    INSERT INTO dbo.StatusHistories (WorkItemId, ChangedByUserId, OldStatus, NewStatus, ChangedAt)
    SELECT i.Id, s.AssignedUserId, 1, 2, s.CompletedAt
    FROM #SampleTasks AS s
    JOIN #InsertedTasks AS i ON i.Title = s.Title
    WHERE s.CompletedAt IS NOT NULL;

    COMMIT TRANSACTION;

    SELECT COUNT(*) AS SeededWorkItems FROM #InsertedTasks;

    -- Independent expected results computed from the source fixture.
    SELECT u.Id AS UserId, u.Name AS Username,
           SUM(CASE WHEN s.Status IN (0, 1) THEN 1 ELSE 0 END) AS OpenTaskCount,
           SUM(CASE WHEN s.Status <> 2 AND s.DueDate < @Now THEN 1 ELSE 0 END) AS OverdueTaskCount,
           AVG(CASE WHEN s.CompletedAt >= DATEADD(day, -30, @Now)
                    AND s.CompletedAt <= @Now
                    THEN CAST(DATEDIFF_BIG(millisecond, s.StartedAt, s.CompletedAt) AS float) / 3600000.0
                    ELSE NULL END) AS AverageCompletionHours
    FROM dbo.Users AS u
    LEFT JOIN #SampleTasks AS s ON s.AssignedUserId = u.Id
    GROUP BY u.Id, u.Name
    ORDER BY u.Id;

    SELECT COUNT(*) AS SeededStatusHistories
    FROM dbo.StatusHistories AS h
    INNER JOIN #InsertedTasks AS i ON i.Id = h.WorkItemId;

    DROP TABLE #InsertedTasks;
    DROP TABLE #SampleTasks;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
