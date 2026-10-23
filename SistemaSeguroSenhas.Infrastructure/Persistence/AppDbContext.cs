using Microsoft.EntityFrameworkCore;
using SistemaSeguroSenhas.Core.Entities;

namespace SistemaSeguroSenhas.Infrastructure.Persistence;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<Secret> Secrets { get; set; } = null!;
    public DbSet<ShareToken> ShareTokens { get; set; } = null!;

    // ... restante do código OnModelCreating
}