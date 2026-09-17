-- OntlyIndustrial / 07 / Lakehouse SQL analytics endpoint views
-- Environment: SQL analytics endpoint of OntlyIndustrialLakehouse.
-- Dependencies: scripts 05 and 06 plus the five Eventhouse shortcuts.
-- Run each CREATE OR ALTER VIEW batch independently if the editor rejects GO.

-- Latest observation for each motor, regardless of simulation run.
CREATE OR ALTER VIEW dbo.vw_LatestMotorState AS
WITH ranked AS (
    SELECT RunId, Timestamp, MotorId, CurrentAmps,
        ROW_NUMBER() OVER (PARTITION BY MotorId ORDER BY Timestamp DESC) AS RowNumber
    FROM dbo.MotorTelemetry
)
SELECT RunId, Timestamp, MotorId, CurrentAmps
FROM ranked WHERE RowNumber = 1;
GO

-- Latest observation for the conveyor.
CREATE OR ALTER VIEW dbo.vw_LatestConveyorState AS
WITH ranked AS (
    SELECT RunId, Timestamp, ConveyorId, SpeedMetersPerSecond,
        ROW_NUMBER() OVER (PARTITION BY ConveyorId ORDER BY Timestamp DESC) AS RowNumber
    FROM dbo.ConveyorTelemetry
)
SELECT RunId, Timestamp, ConveyorId, SpeedMetersPerSecond
FROM ranked WHERE RowNumber = 1;
GO

-- Latest position for every package.
CREATE OR ALTER VIEW dbo.vw_LatestPackageState AS
WITH ranked AS (
    SELECT RunId, Timestamp, PackageId, PositionMeters,
        ROW_NUMBER() OVER (PARTITION BY PackageId ORDER BY Timestamp DESC) AS RowNumber
    FROM dbo.PackageTelemetry
)
SELECT RunId, Timestamp, PackageId, PositionMeters
FROM ranked WHERE RowNumber = 1;
GO

-- Semantic package context at the RunId + PackageId grain.
-- RunIds includes incomplete runs observed either on the conveyor or at loading.
-- CROSS JOIN preserves every canonical package for each observed run; both
-- event-derived joins use the complete business key and cannot mix demo runs.
CREATE OR ALTER VIEW dbo.vw_PackageContext AS
WITH RunIds AS (
    SELECT RunId FROM dbo.packagejourney
    UNION
    SELECT RunId FROM dbo.packageloadedontruck
)
SELECT
    runs.RunId,
    pkg.PackageId,
    pkg.WeightKg,
    COALESCE(journey.ConveyorId, traversal.ConveyorId) AS ConveyorId,
    loaded.TruckId,
    journey.EnteredAt,
    journey.ExitedAt,
    loaded.LoadedAt
FROM RunIds AS runs
CROSS JOIN dbo.packages AS pkg
LEFT JOIN dbo.packagetravelsonconveyor AS traversal
    ON traversal.PackageId = pkg.PackageId
LEFT JOIN dbo.packagejourney AS journey
    ON journey.RunId = runs.RunId
    AND journey.PackageId = pkg.PackageId
LEFT JOIN dbo.packageloadedontruck AS loaded
    ON loaded.RunId = runs.RunId
    AND loaded.PackageId = pkg.PackageId;
GO
