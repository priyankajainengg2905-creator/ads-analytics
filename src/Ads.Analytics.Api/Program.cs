using Ads.Analytics.Api.Insights;
using Ads.Analytics.Api.Storage;
using Ads.Analytics.Api.Tenancy;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;

var builder = WebApplication.CreateBuilder(args);

builder.Logging.ClearProviders();
builder.Logging.AddJsonConsole();

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddProblemDetails();
builder.Services.AddHealthChecks();

builder.Services.Configure<TenantStoreOptions>(builder.Configuration.GetSection(TenantStoreOptions.SectionName));
builder.Services.Configure<InsightsOptions>(builder.Configuration.GetSection(InsightsOptions.SectionName));

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<ITenantStore, ConfiguredTenantStore>();
builder.Services.AddSingleton<ICacheClient, InMemoryCacheClient>();
builder.Services.AddSingleton<ILiveCounterStore, CacheLiveCounterStore>();
builder.Services.AddSingleton<InMemoryAggregateStore>();
builder.Services.AddSingleton<IAggregateStore>(sp => sp.GetRequiredService<InMemoryAggregateStore>());
builder.Services.AddSingleton<IInsightsService, InsightsService>();
builder.Services.AddHostedService<SampleDataLoader>();
builder.Services.AddScoped<TenantContext>();

var app = builder.Build();

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseMiddleware<TenantResolutionMiddleware>();
app.MapControllers();
app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false });
app.MapHealthChecks("/health/ready");

app.Run();
