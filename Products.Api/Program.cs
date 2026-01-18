using MassTransit;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using Products.Api;
using Products.Api.Consumers;
using Products.Api.Data;
using Serilog;

var builder = WebApplication.CreateBuilder(args);


builder.Host.UseSerilog((context, configuraion) => configuraion.ReadFrom.Configuration(context.Configuration));
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddOpenApi();

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("Postgres")));

builder.Services.AddMassTransit(x =>
{
    // Register the consumer
    x.AddConsumer<ProductChangeConsumer>();

    x.UsingRabbitMq((context, cfg) =>
    {
        cfg.Host(builder.Configuration.GetConnectionString("RabbitMQ"));

        // Configure the consumer to listen to the Debezium exchange
        cfg.ReceiveEndpoint("product-updates", e =>
        {
            e.ConfigureConsumeTopology = false; // Disable automatic topology configuration
            e.DefaultContentType = new System.Net.Mime.ContentType("application/json");
            e.UseRawJsonSerializer();

            // Bind to Debezium fanout exchange (no routing key needed for fanout)
            e.Bind("product-updates", x =>
            {
                x.ExchangeType = "fanout";
            });

            e.ConfigureConsumer<ProductChangeConsumer>(context);
        });
    });
});

builder.Services
    .AddOpenTelemetry()
    .ConfigureResource(resource => resource.AddService("Products.Api"))
    .WithTracing(tracing =>
    {
        tracing
            .AddHttpClientInstrumentation()
            .AddAspNetCoreInstrumentation()
            .AddNpgsql()
            .AddSource(MassTransit.Logging.DiagnosticHeaders.DefaultListenerName)
            .AddOtlpExporter();
    });

builder.Services.AddHostedService<ProductGeneratorService>();

var app = builder.Build();

// Configure the HTTP request pipeline.
// if (app.Environment.IsDevelopment())
// {
app.UseSwagger();
app.UseSwaggerUI();

app.ApplyMigrations();
// }

app.UseHttpsRedirection();

app.MapGet("/products", async (AppDbContext db) =>
{
    return await db.Products.AsNoTracking().ToListAsync();
})
.WithName("GetProducts");

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.Migrate();
}

app.Run();

