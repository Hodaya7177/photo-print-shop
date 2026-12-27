using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using PrintShop.Api.Data;
using PrintShop.Api.Printing;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<PrintShopDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("PrintShop")));

builder.Services.Configure<PrinterSettings>(builder.Configuration.GetSection("Printer"));
builder.Services.AddSingleton<IPrinter, SimulatedPrinter>();
builder.Services.AddSingleton<FaultFlag>();
builder.Services.AddHostedService<PrinterWorker>();

builder.Services.AddControllers().AddJsonOptions(options =>
{
    // Return the status as text ("Received") and not as a number.
    options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());

    // For broken JSON, do not show internal C# type names in the 400 response.
    options.AllowInputFormatterExceptionMessages = false;
});

builder.Services.AddSwaggerGen(options =>
    options.IncludeXmlComments(Path.Combine(AppContext.BaseDirectory, "PrintShop.Api.xml")));

var app = builder.Build();

// Create the database, or update it to the latest migration, before the first request.
using (var scope = app.Services.CreateScope())
{
    scope.ServiceProvider.GetRequiredService<PrintShopDbContext>().Database.Migrate();
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.MapControllers();

app.Run();

// Lets the tests start the service.
public partial class Program;
