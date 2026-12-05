using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Propostas.Infrastructure.Persistence;

/// <summary>
/// Usado apenas pelo `dotnet ef` para gerar migrations, sem subir a API nem precisar de um SQL Server.
/// </summary>
public sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer("Server=localhost;Database=Propostas;Trusted_Connection=True;TrustServerCertificate=True")
            .Options);
}
