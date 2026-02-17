using System.Text.Json;
using System.Text.Json.Serialization;
using CubaTee.API.Infrastructure;
using CubaTee.API.Merchandise;
using CubaTee.API.Printful;
using CubaTee.API.Printful.Models;
using CubaTee.API.Stripe;
using Microsoft.EntityFrameworkCore;
using Serilog;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);
ConfigurationManager config = builder.Configuration;
IServiceCollection services = builder.Services;
var host = builder.Host;

services.AddSwaggerGen();
services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
        options.JsonSerializerOptions.ReferenceHandler = ReferenceHandler.IgnoreCycles;
    });
services.AddOpenApi();
services.AddEndpointsApiExplorer();

// CONFIG
services.Configure<PrintfulConfig>(config.GetSection("Printful"));
services.Configure<StripeConfig>(config.GetSection("Stripe"));
host.UseSerilog((hostContext, services, loggerConfiguration) => loggerConfiguration
    .WriteTo.File($"../../logs/cuba.tee.api-.log", buffered: false, rollingInterval: RollingInterval.Day)
    .MinimumLevel.Debug()
    .Enrich.FromLogContext());

// INFRA
services.AddDbContext<CubaTeeDbContext>(options => options.UseNpgsql(builder.Configuration.GetConnectionString("Postgres")));

// CORS
services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
        policy.WithOrigins("http://localhost:8080")
            .AllowAnyHeader()
            .AllowAnyMethod());
});

// SERVICES
services.AddHttpClient();
services.AddScoped<IStripeService, StripeService>();
services.AddScoped<IMerchandiseRepository, MerchandiseRepository>();
services.AddScoped<IPrintfulService, PrintfulService>();

WebApplication app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
    app.MapOpenApi();

    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<CubaTeeDbContext>();
    db.Database.Migrate();
}

app.UseCors();
app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();
app.Run();
