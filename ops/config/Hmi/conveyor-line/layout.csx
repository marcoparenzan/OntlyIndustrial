// Optional HMI behavior. It maps live package positions to scene X coordinates.
// The context exposes Layout, Scene, Snapshot, Visuals and Panels.
new Func<HmiScriptContext, HmiFrame>(context =>
{
    var template = context.Visuals.Single(item => item.Id == "packages");
    var movement = template.Movement!;
    var inputRange = Math.Max(0.001, movement.InputMax - movement.InputMin);
    var outputRange = movement.XMax - movement.XMin;

    var visualStates = context.Snapshot.Packages.ToDictionary(
        package => package.Id.Value,
        package =>
        {
            var progress = Math.Clamp((package.PositionMeters.Value - movement.InputMin) / inputRange, 0, 1);
            return new HmiVisualState(movement.XMin + progress * outputRange, template.Boundary.Y);
        });

    return new HmiFrame(visualStates);
})
