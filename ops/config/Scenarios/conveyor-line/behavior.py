# PySharp scenario: the experiment is defined outside the web application.
# The host exposes only `context` and the narrow `simulation` construction API.

heaviest_weight = max([package.WeightKg for package in context.InitialPackages])
speed = max(0.4, context.Conveyor.NominalSpeedMetersPerSecond - heaviest_weight * 0.005)

frame = simulation.Frame(speed)
moved_packages = []

for index, package in enumerate(context.InitialPackages):
    position = min(
        context.Conveyor.LengthMeters,
        package.PositionMeters + context.Elapsed.TotalSeconds * speed * (1 + index * 0.025)
    )
    moved = simulation.Move(package, position)
    moved_packages.append(moved)
    frame.AddPackage(moved)

for motor in context.Motors:
    load_amps = 0.0
    for package in moved_packages:
        if package.PositionMeters >= motor.ZoneStartMeters and package.PositionMeters < motor.ZoneEndMeters:
            load_amps += package.WeightKg * 0.30
    frame.AddMotorCurrent(motor.Id, motor.NominalCurrentAmps + load_amps)

result = frame.Build()

