-- OntlyIndustrial / 05 / Lakehouse master data and static topology
-- Environment: Fabric notebook using Spark SQL and OntlyIndustrialLakehouse.
-- Source of truth: $(configFolder)\Scenarios\conveyor-line\simulator.yaml.
-- Safe to rerun: MERGE updates canonical rows and inserts missing rows.

-- ENTITY TABLES ---------------------------------------------------------------

CREATE TABLE IF NOT EXISTS Conveyors (
    ConveyorId STRING,
    Name STRING,
    LengthMeters DOUBLE,
    NominalSpeedMetersPerSecond DOUBLE
) USING DELTA;

CREATE TABLE IF NOT EXISTS Motors (
    MotorId STRING,
    Name STRING,
    ConveyorId STRING,
    ZoneStartMeters DOUBLE,
    ZoneEndMeters DOUBLE,
    NominalCurrentAmps DOUBLE
) USING DELTA;

CREATE TABLE IF NOT EXISTS Packages (
    PackageId STRING,
    WeightKg DOUBLE
) USING DELTA;

CREATE TABLE IF NOT EXISTS Trucks (
    TruckId STRING,
    Name STRING
) USING DELTA;

-- STATIC RELATIONSHIP TABLES --------------------------------------------------

CREATE TABLE IF NOT EXISTS MotorDrivesConveyor (
    MotorId STRING,
    ConveyorId STRING
) USING DELTA;

CREATE TABLE IF NOT EXISTS PackageTravelsOnConveyor (
    PackageId STRING,
    ConveyorId STRING
) USING DELTA;

-- CANONICAL SIMULATOR ROWS ----------------------------------------------------

MERGE INTO Conveyors AS target
USING (SELECT * FROM VALUES
    ('C01', 'Main conveyor', 10.0D, 1.20D)
    AS source(ConveyorId, Name, LengthMeters, NominalSpeedMetersPerSecond)) AS source
ON target.ConveyorId = source.ConveyorId
WHEN MATCHED THEN UPDATE SET
    target.Name = source.Name,
    target.LengthMeters = source.LengthMeters,
    target.NominalSpeedMetersPerSecond = source.NominalSpeedMetersPerSecond
WHEN NOT MATCHED THEN INSERT (ConveyorId, Name, LengthMeters, NominalSpeedMetersPerSecond)
VALUES (source.ConveyorId, source.Name, source.LengthMeters, source.NominalSpeedMetersPerSecond);

MERGE INTO Motors AS target
USING (SELECT * FROM VALUES
    ('M01', 'Drive motor 01', 'C01', 0.0D, 5.0D, 5.0D),
    ('M02', 'Drive motor 02', 'C01', 5.0D, 10.0D, 5.0D)
    AS source(MotorId, Name, ConveyorId, ZoneStartMeters, ZoneEndMeters, NominalCurrentAmps)) AS source
ON target.MotorId = source.MotorId
WHEN MATCHED THEN UPDATE SET
    target.Name = source.Name,
    target.ConveyorId = source.ConveyorId,
    target.ZoneStartMeters = source.ZoneStartMeters,
    target.ZoneEndMeters = source.ZoneEndMeters,
    target.NominalCurrentAmps = source.NominalCurrentAmps
WHEN NOT MATCHED THEN INSERT (MotorId, Name, ConveyorId, ZoneStartMeters, ZoneEndMeters, NominalCurrentAmps)
VALUES (source.MotorId, source.Name, source.ConveyorId, source.ZoneStartMeters, source.ZoneEndMeters, source.NominalCurrentAmps);

MERGE INTO Packages AS target
USING (SELECT * FROM VALUES
    ('P001', 6.0D), ('P002', 14.0D), ('P003', 9.0D), ('P004', 18.0D)
    AS source(PackageId, WeightKg)) AS source
ON target.PackageId = source.PackageId
WHEN MATCHED THEN UPDATE SET target.WeightKg = source.WeightKg
WHEN NOT MATCHED THEN INSERT (PackageId, WeightKg) VALUES (source.PackageId, source.WeightKg);

MERGE INTO Trucks AS target
USING (SELECT * FROM VALUES ('T01', 'Loading truck') AS source(TruckId, Name)) AS source
ON target.TruckId = source.TruckId
WHEN MATCHED THEN UPDATE SET target.Name = source.Name
WHEN NOT MATCHED THEN INSERT (TruckId, Name) VALUES (source.TruckId, source.Name);

MERGE INTO MotorDrivesConveyor AS target
USING (SELECT * FROM VALUES ('M01', 'C01'), ('M02', 'C01') AS source(MotorId, ConveyorId)) AS source
ON target.MotorId = source.MotorId AND target.ConveyorId = source.ConveyorId
WHEN NOT MATCHED THEN INSERT (MotorId, ConveyorId) VALUES (source.MotorId, source.ConveyorId);

MERGE INTO PackageTravelsOnConveyor AS target
USING (SELECT * FROM VALUES
    ('P001', 'C01'), ('P002', 'C01'), ('P003', 'C01'), ('P004', 'C01')
    AS source(PackageId, ConveyorId)) AS source
ON target.PackageId = source.PackageId AND target.ConveyorId = source.ConveyorId
WHEN NOT MATCHED THEN INSERT (PackageId, ConveyorId) VALUES (source.PackageId, source.ConveyorId);

-- Do not create physical telemetry tables with the names below. Create OneLake
-- shortcuts from Eventhouse: MotorTelemetry, ConveyorTelemetry, PackageTelemetry,
-- PackageConveyorEvents and PackageTruckEvents.

-- VALIDATION ------------------------------------------------------------------
SELECT * FROM Conveyors ORDER BY ConveyorId;
SELECT * FROM Motors ORDER BY MotorId;
SELECT * FROM Packages ORDER BY PackageId;
SELECT * FROM Trucks ORDER BY TruckId;
SELECT * FROM MotorDrivesConveyor ORDER BY MotorId;
SELECT * FROM PackageTravelsOnConveyor ORDER BY PackageId;
