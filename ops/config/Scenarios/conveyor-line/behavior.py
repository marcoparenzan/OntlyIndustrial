# PySharp scenario: the experiment is defined outside the web application.
# The host exposes only `context` and the narrow `simulation` construction API.

heaviest_weight = max([package.WeightKg.Value for package in context.InitialPackages])
speed = max(0.4, context.Conveyor.NominalSpeedMetersPerSecond.Value - heaviest_weight * 0.005)

frame = simulation.Frame(speed)
moved_packages = []

for index, package in enumerate(context.InitialPackages):
    position = min(
        context.Conveyor.LengthMeters.Value,
        package.PositionMeters.Value + context.Elapsed.TotalSeconds * speed * (1 + index * 0.025)
    )
    moved = simulation.Move(package, position)
    moved_packages.append(moved)
    frame.AddPackage(moved)

for motor in context.Motors:
    load_amps = 0.0
    for package in moved_packages:
        if package.PositionMeters.Value >= motor.ZoneStartMeters.Value and package.PositionMeters.Value < motor.ZoneEndMeters.Value:
            load_amps += package.WeightKg.Value * 0.30
    frame.AddMotorCurrent(motor.Id.Value, motor.NominalCurrentAmps.Value + load_amps)

result = frame.Build()
