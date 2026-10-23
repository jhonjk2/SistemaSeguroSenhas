using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace SistemaSeguroSenhas.Infrastructure.Persistence;

public class AppDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<AppDbContext>();

        // Define a string de conexão padrão para uso durante os comandos de Migration
        optionsBuilder.UseSqlite("Data Source=SistemaSeguroSenhas.db");

        return new AppDbContext(optionsBuilder.Options);
    }
}