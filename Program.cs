using IIIF.POC.EventSourcedManifestStore.Endpoints;
using IIIF.POC.EventSourcedManifestStore.Infrastructure;
using IIIF.POC.EventSourcedManifestStore.Services;
using KurrentDB.Client;

var builder = WebApplication.CreateBuilder(args);

var connectionString =
    builder.Configuration["KurrentDB:ConnectionString"]
    ?? throw new InvalidOperationException(
        "KurrentDB:ConnectionString is not configured.");

var settings =
    KurrentDBClientSettings.Create(connectionString);

builder.Services.AddSingleton(
    new KurrentDBClient(settings));

builder.Services.AddRazorPages();

builder.Services.AddSingleton<ManifestEventSerializer>();
builder.Services.AddScoped<KurrentManifestEventStore>();
builder.Services.AddScoped<ManifestApplicationService>();
builder.Services.AddSingleton<KurrentManifestActivityLog>();
builder.Services.AddScoped<ChangeDiscoveryService>();

builder.Services
    .AddOptions<ChangeDiscoveryOptions>()
    .BindConfiguration(ChangeDiscoveryOptions.SectionName)
    .ValidateDataAnnotations()
    .ValidateOnStart();

// Browser-based IIIF clients read the public JSON endpoints from other origins.
builder.Services.AddCors(
    options => options.AddPolicy(
        IiifEndpoints.CorsPolicy,
        policy => policy
            .AllowAnyOrigin()
            .AllowAnyHeader()
            .WithMethods("GET")));

builder.Services.AddResponseCompression(
    options =>
    {
        options.EnableForHttps = true;
        options.MimeTypes = ["application/ld+json", "application/json"];
    });

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();

// Only the public JSON: compressing HTML with antiforgery tokens over HTTPS would invite BREACH.
app.UseWhen(
    context => context.Request.Path.StartsWithSegments("/iiif"),
    branch => branch.UseResponseCompression());

app.UseStaticFiles();
app.UseRouting();
app.UseCors();
app.MapRazorPages();
app.MapIiifEndpoints();

app.Run();
