-- OntlyIndustrial / 06 / Incremental event-derived Lakehouse context
-- Environment: Fabric notebook using Spark SQL and OntlyIndustrialLakehouse.
-- Dependencies: five Eventhouse shortcuts and 05-lakehouse-master.sql.
--
-- IMPORTANT
-- These are materialized Delta tables, not live views. Run this notebook after
-- a simulation or configure a Fabric schedule. Every execution reads the source
-- shortcuts and MERGEs only new or completed RunId + PackageId lifecycles.

-- One row per package, truck and simulation run. The business key includes
-- RunId so repeated demonstrations never overwrite one another.
CREATE TABLE IF NOT EXISTS PackageLoadedOnTruck (
    RunId STRING,
    PackageId STRING,
    TruckId STRING,
    LoadedAt TIMESTAMP
) USING DELTA;

MERGE INTO PackageLoadedOnTruck AS target
USING (
    SELECT
        RunId,
        PackageId,
        TruckId,
        MIN(Timestamp) AS LoadedAt
    FROM PackageTruckEvents
    WHERE EventType = 'PackageLoaded'
    GROUP BY RunId, PackageId, TruckId
) AS source
ON  target.RunId = source.RunId
AND target.PackageId = source.PackageId
AND target.TruckId = source.TruckId
WHEN MATCHED THEN UPDATE SET
    target.LoadedAt = source.LoadedAt
WHEN NOT MATCHED THEN INSERT (RunId, PackageId, TruckId, LoadedAt)
VALUES (source.RunId, source.PackageId, source.TruckId, source.LoadedAt);

-- PackageJourney can be inserted when PackageEntered arrives and completed on a
-- later execution after PackageExited. Reprocessing is safe because the source
-- aggregation always returns the earliest lifecycle timestamps for the run.
CREATE TABLE IF NOT EXISTS PackageJourney (
    RunId STRING,
    PackageId STRING,
    ConveyorId STRING,
    EnteredAt TIMESTAMP,
    ExitedAt TIMESTAMP
) USING DELTA;

MERGE INTO PackageJourney AS target
USING (
    SELECT
        RunId,
        PackageId,
        MAX(CASE
            WHEN EventType IN ('PackageEntered', 'PackageExited') THEN ConveyorId
        END) AS ConveyorId,
        MIN(CASE WHEN EventType = 'PackageEntered' THEN Timestamp END) AS EnteredAt,
        MIN(CASE WHEN EventType = 'PackageExited' THEN Timestamp END) AS ExitedAt
    FROM PackageConveyorEvents
    WHERE EventType IN ('PackageEntered', 'PackageExited')
    GROUP BY RunId, PackageId
) AS source
ON  target.RunId = source.RunId
AND target.PackageId = source.PackageId
WHEN MATCHED THEN UPDATE SET
    target.ConveyorId = source.ConveyorId,
    target.EnteredAt = source.EnteredAt,
    target.ExitedAt = source.ExitedAt
WHEN NOT MATCHED THEN INSERT (RunId, PackageId, ConveyorId, EnteredAt, ExitedAt)
VALUES (source.RunId, source.PackageId, source.ConveyorId, source.EnteredAt, source.ExitedAt);

-- One current-state row per package. PackageLoadedOnTruck remains the complete
-- history; this table is convenient for Digital Twin mappings that need the
-- latest load without producing one relationship row for every simulation run.
CREATE TABLE IF NOT EXISTS PackageLatestLoad (
    PackageId STRING,
    TruckId STRING,
    RunId STRING,
    LoadedAt TIMESTAMP
) USING DELTA;

MERGE INTO PackageLatestLoad AS target
USING (
    SELECT PackageId, TruckId, RunId, LoadedAt
    FROM (
        SELECT *,
            ROW_NUMBER() OVER (
                PARTITION BY PackageId
                ORDER BY LoadedAt DESC, RunId DESC
            ) AS rn
        FROM PackageLoadedOnTruck
    )
    WHERE rn = 1
) AS source
ON target.PackageId = source.PackageId
WHEN MATCHED THEN UPDATE SET
    target.TruckId = source.TruckId,
    target.RunId = source.RunId,
    target.LoadedAt = source.LoadedAt
WHEN NOT MATCHED THEN INSERT (PackageId, TruckId, RunId, LoadedAt)
VALUES (source.PackageId, source.TruckId, source.RunId, source.LoadedAt);


-- Validation. LatestSourceAt newer than LatestDerivedAt means the notebook must
-- run again or the scheduled execution has failed.
SELECT
    (SELECT MAX(Timestamp) FROM PackageTruckEvents
     WHERE EventType = 'PackageLoaded') AS LatestSourceAt,
    (SELECT MAX(LoadedAt) FROM PackageLoadedOnTruck) AS LatestDerivedAt;

SELECT *
FROM PackageLoadedOnTruck
ORDER BY RunId DESC, LoadedAt;

SELECT *
FROM PackageJourney
ORDER BY RunId DESC, PackageId;

SELECT *
FROM PackageLatestLoad
ORDER BY PackageId;
