// Compiled once at startup. The context exposes Scenario, Conveyor, Motors,
// InitialPackages, Truck, Relationships and Elapsed.
new Func<ScenarioScriptContext, ScenarioFrame>(context =>
{
    var heaviestWeight = context.InitialPackages.Max(item => item.WeightKg.Value);
    var speed = Math.Max(
        0.4,
        context.Conveyor.NominalSpeedMetersPerSecond.Value - heaviestWeight * 0.005);

    var packages = context.InitialPackages.Select((item, index) => item with
    {
        PositionMeters = new PositionMeters(Math.Min(
            context.Conveyor.LengthMeters.Value,
            item.PositionMeters.Value + context.Elapsed.TotalSeconds * speed * (1 + index * 0.025)))
    }).ToArray();

    var currents = context.Motors.ToDictionary(
        motor => motor.Id.Value,
        motor => motor.NominalCurrentAmps.Value + packages
            .Where(item =>
                item.PositionMeters.Value >= motor.ZoneStartMeters.Value &&
                item.PositionMeters.Value < motor.ZoneEndMeters.Value)
            .Sum(item => item.WeightKg.Value) * 0.30);

    return new ScenarioFrame(speed, packages, currents);
})
