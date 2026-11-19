using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using SistemaSeguroSenhas.Infrastructure.Persistence;

namespace SistemaSeguroSenhas.Infrastructure.Services;

public class ExpiredSecretsCleanupService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<ExpiredSecretsCleanupService> _logger;
    private readonly TimeSpan _interval = TimeSpan.FromMinutes(30);

    public ExpiredSecretsCleanupService(
        IServiceScopeFactory scopeFactory,
        ILogger<ExpiredSecretsCleanupService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Serviço de limpeza Zero-Retention iniciado.");

        while (!stoppingToken.IsCancellationRequested)
        {
            await CleanExpiredSecretsAsync(stoppingToken);
            await Task.Delay(_interval, stoppingToken);
        }
    }

    private async Task CleanExpiredSecretsAsync(CancellationToken cancellationToken)
    {
        try
        {
            using var scope = _scopeFactory.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            var now = DateTime.UtcNow;

            var expiredSecretIds = await context.ShareTokens
                .Where(t => t.ExpiresAt <= now || t.IsUsed)
                .Select(t => t.SecretId)
                .Distinct()
                .ToListAsync(cancellationToken);

            if (expiredSecretIds.Count > 0)
            {
                var secretsToRemove = await context.Secrets
                    .Where(s => expiredSecretIds.Contains(s.Id))
                    .ToListAsync(cancellationToken);

                context.Secrets.RemoveRange(secretsToRemove);
                await context.SaveChangesAsync(cancellationToken);

                _logger.LogInformation(
                    "Purga Zero-Retention concluída: {Count} segredo(s) expirado(s) removido(s).",
                    secretsToRemove.Count);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro ao executar a limpeza automática de segredos expirados.");
        }
    }
}