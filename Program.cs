
using FluentValidation.AspNetCore;
using insure_truecaller.Validators;
using Serilog;
using insure_truecaller.Extensions;

var builder = WebApplication.CreateBuilder(args);

// -------------------- Serilog Setup --------------------
Log.Logger = new LoggerConfiguration()
    .ReadFrom.Configuration(builder.Configuration)
    .Enrich.FromLogContext()
    .WriteTo.File(
        path: "Logs/app-log-.txt",
        rollingInterval: RollingInterval.Day,
        retainedFileCountLimit: 7,
        shared: true)
    .CreateLogger();

builder.Host.UseSerilog();

// -------------------- Services --------------------
builder.Services.AddControllers()
    .AddFluentValidation(fv =>
        fv.RegisterValidatorsFromAssemblyContaining<PolicyRequestValidator>());

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddHttpClient();

// Example: Truecaller integration settings
builder.Services.Configure<TruecallerIntegrationSettings>(
    builder.Configuration.GetSection("TruecallerIntegrationSettings")
);

var app = builder.Build();

// -------------------- Middleware --------------------
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();
app.Run();
