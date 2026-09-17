// Compiled once at startup. The context exposes Scenario, Conveyor, Motors,
// InitialPackages, Truck, Relationships and Elapsed.
new Func<ScenarioScriptContext, ScenarioFrame>(context =>
{
    var heaviestWeight = context.InitialPackages.Max(item => item.WeightKg);
    var speed = Math.Max(
        0.4,
        context.Conveyor.NominalSpeedMetersPerSecond - heaviestWeight * 0.005);

    var packages = context.InitialPackages.Select((item, index) => item with
    {
        PositionMeters = Math.Min(
            context.Conveyor.LengthMeters,
            item.PositionMeters + context.Elapsed.TotalSeconds * speed * (1 + index * 0.025))
    }).ToArray();

    var currents = context.Motors.ToDictionary(
        motor => motor.Id,
        motor => motor.NominalCurrentAmps + packages
            .Where(item =>
                item.PositionMeters >= motor.ZoneStartMeters &&
                item.PositionMeters < motor.ZoneEndMeters)
            .Sum(item => item.WeightKg) * 0.30);

    return new ScenarioFrame(speed, packages, currents);
})

