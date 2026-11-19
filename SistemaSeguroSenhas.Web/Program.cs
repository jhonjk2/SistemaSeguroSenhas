using Microsoft.EntityFrameworkCore;
using SistemaSeguroSenhas.Core.Interfaces;
using SistemaSeguroSenhas.Infrastructure.Cryptography;
using SistemaSeguroSenhas.Infrastructure.Persistence;
using SistemaSeguroSenhas.Infrastructure.Services;

var builder = WebApplication.CreateBuilder(args);

// Base de Dados (PostgreSQL no Render/Neon ou SQLite local)
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? "Data Source=SistemaSeguroSenhas.db";

builder.Services.AddDbContext<AppDbContext>(options =>
{
    if (connectionString.Contains("Host=", StringComparison.OrdinalIgnoreCase))
    {
        options.UseNpgsql(connectionString);
    }
    else
    {
        options.UseSqlite(connectionString);
    }
});

// Injeção de Dependência (Core -> Infrastructure)
builder.Services.AddScoped<ICryptographyService, AesEncryptionService>();
builder.Services.AddScoped<IHashService, HashService>();
builder.Services.AddScoped<IQrCodeService, QrCodeService>();
builder.Services.AddScoped<IEmailService, SmtpEmailService>();
builder.Services.AddHostedService<ExpiredSecretsCleanupService>();

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

// Cria/atualiza as tabelas automaticamente ao iniciar (PostgreSQL ou SQLite)
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    if (db.Database.IsNpgsql())
    {
        db.Database.EnsureCreated();
    }
    else
    {
        db.Database.Migrate();
    }
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseDefaultFiles(); // Faz o index.html abrir automaticamente na raiz "/"
app.UseStaticFiles();  // Permite servir ficheiros da pasta wwwroot

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

app.Run();