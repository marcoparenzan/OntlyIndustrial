using OntlyIndustrial.Fabric;
using OntlyIndustrial.Web;
using OntlyIndustrial.Web.Components;
using OntlyIndustrial.Scenarios;
using OntlyIndustrial.Web.Exploration;
using Microsoft.Extensions.FileProviders;

var builder = WebApplication.CreateBuilder(args);

// Keep environment-specific Fabric credentials and endpoints outside the Web project.
var configurationRoot = builder.Configuration["OntlyIndustrial:ConfigurationRoot"]
    ?? throw new InvalidOperationException("OntlyIndustrial:ConfigurationRoot is required.");
configurationRoot = Path.GetFullPath(configurationRoot);
builder.Configuration.AddJsonFile(
    Path.Combine(configurationRoot, "appsettings.json"),
    optional: false,
    reloadOnChange: true);
// Reuse Ralf's external configuration convention without copying AI credentials here.
var ralfConfigurationPath = Environment.GetEnvironmentVariable("RALFAI_CONFIG_PATH");
if (!string.IsNullOrWhiteSpace(ralfConfigurationPath))
{
    builder.Configuration.AddJsonFile(
        Path.GetFullPath(ralfConfigurationPath),
        optional: false,
        reloadOnChange: false);
}
// Ralf-prefixed and standard deployment secrets override JSON configuration.
builder.Configuration.AddEnvironmentVariables("RALFAI_");
builder.Configuration.AddEnvironmentVariables();

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();
builder.Services.Configure<FabricOptions>(builder.Configuration.GetSection(FabricOptions.SectionName));
builder.Services.AddSingleton(new OntlyContractCatalog(configurationRoot));
builder.Services.AddSingleton(sp =>
{
    var options = sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<FabricOptions>>().Value;
    return new FabricEventPublisher(options, sp.GetRequiredService<OntlyContractCatalog>());
});
builder.Services.AddSingleton(sp => new ScenarioCatalog(
    configurationRoot,
    sp.GetRequiredService<ILogger<ScenarioCatalog>>()));
builder.Services.AddSingleton<SimulationRuntime>();
builder.Services.AddSingleton(new ExplorerQuestionCatalog(configurationRoot));
builder.Services.AddSingleton<IIndustrialExplorerService, IndustrialExplorerService>();
builder.Services.AddSingleton(sp => new IndustrialChatService(
    builder.Configuration,
    sp.GetRequiredService<IIndustrialExplorerService>(),
    configurationRoot,
    sp.GetRequiredService<ILogger<IndustrialChatService>>()));
builder.Services.AddHostedService(sp => sp.GetRequiredService<SimulationRuntime>());

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();

app.UseAntiforgery();

// Publish only each HMI's assets. YAML and C# scripts stay server-side.
var scenarioCatalog = app.Services.GetRequiredService<ScenarioCatalog>();
foreach (var layout in scenarioCatalog.Layouts)
{
    if (!Directory.Exists(layout.AssetDirectory)) continue;
    app.UseStaticFiles(new StaticFileOptions
    {
        FileProvider = new PhysicalFileProvider(layout.AssetDirectory),
        RequestPath = $"/hmi-assets/{layout.Definition.Id}"
    });
}

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

var explorerApi = app.MapGroup("/api/explorer")
    .WithTags("Industrial explorer");

explorerApi.MapGet("/status", (IIndustrialExplorerService explorer) => Results.Ok(new
{
    fabricConfigured = explorer.IsFabricConfigured,
    mode = explorer.IsFabricConfigured ? "eventhouse" : "preview"
}))
    .WithName("GetIndustrialExplorerStatus");

explorerApi.MapGet("/runs", async (
    IIndustrialExplorerService explorer,
    CancellationToken cancellationToken) =>
    Results.Ok(await explorer.GetRunsAsync(cancellationToken)))
    .WithName("GetIndustrialExplorerRuns");

explorerApi.MapGet("/questions", (IIndustrialExplorerService explorer) =>
    Results.Ok(explorer.Questions))
    .WithName("GetIndustrialExplorerQuestions");

explorerApi.MapGet("/runs/{runId}/answers/{questionId}", async (
    string runId,
    string questionId,
    string? truckId,
    IIndustrialExplorerService explorer,
    CancellationToken cancellationToken) =>
{
    if (string.IsNullOrWhiteSpace(runId) || runId.Length > 200)
        return Results.BadRequest(new { error = "runId is required and cannot exceed 200 characters." });

    if (!explorer.Questions.Any(question => question.Id == questionId))
        return Results.BadRequest(new { error = "Unknown questionId.", available = explorer.Questions.Select(question => question.Id) });

    truckId = string.IsNullOrWhiteSpace(truckId) ? "T01" : truckId.Trim();
    if (truckId.Length > 100)
        return Results.BadRequest(new { error = "truckId cannot exceed 100 characters." });

    var answer = await explorer.AskAsync(questionId, runId.Trim(), truckId, cancellationToken);
    return answer is null
        ? Results.NotFound(new { error = "No answer was found for the selected run." })
        : Results.Ok(answer);
})
    .WithName("AskIndustrialExplorerQuestion");

explorerApi.MapGet("/runs/{runId}/package-impact", async (
    string runId,
    string? truckId,
    IIndustrialExplorerService explorer,
    CancellationToken cancellationToken) =>
{
    if (string.IsNullOrWhiteSpace(runId) || runId.Length > 200)
        return Results.BadRequest(new { error = "runId is required and cannot exceed 200 characters." });

    truckId = string.IsNullOrWhiteSpace(truckId) ? "T01" : truckId.Trim();
    if (truckId.Length > 100)
        return Results.BadRequest(new { error = "truckId cannot exceed 100 characters." });

    var answer = await explorer.GetPackageImpactAsync(runId.Trim(), truckId, cancellationToken);
    return answer is null
        ? Results.NotFound(new { error = "No package impact was found for the selected run and truck." })
        : Results.Ok(answer);
})
    .WithName("GetPackageImpactByTruck");

app.Run();
