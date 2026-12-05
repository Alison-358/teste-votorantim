using Microsoft.EntityFrameworkCore;
using Propostas.Infrastructure.Persistence;
using Testcontainers.MsSql;

namespace Propostas.IntegrationTests;

/// <summary>
/// Sobe um SQL Server 2022 descartável (mesma imagem do docker-compose) uma única vez
/// para toda a suíte e aplica as migrations reais do projeto.
/// </summary>
public sealed class SqlServerFixture : IAsyncLifetime
{
    private readonly MsSqlContainer _container = new MsSqlBuilder()
        .WithImage("mcr.microsoft.com/mssql/server:2022-latest")
        .Build();

    public string ConnectionString => _container.GetConnectionString();

    public async Task InitializeAsync()
    {
        await _container.StartAsync();
        await using var db = NovoContexto();
        await db.Database.MigrateAsync();
    }

    public AppDbContext NovoContexto() =>
        new(new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(ConnectionString).Options);

    /// <summary>Isola os testes: cada um começa com a tabela vazia.</summary>
    public async Task LimparAsync()
    {
        await using var db = NovoContexto();
        await db.Propostas.ExecuteDeleteAsync();
    }

    public Task DisposeAsync() => _container.DisposeAsync().AsTask();
}

/// <summary>Todos os testes da coleção compartilham o container e rodam em sequência.</summary>
[CollectionDefinition(Nome)]
public sealed class SqlServerCollection : ICollectionFixture<SqlServerFixture>
{
    public const string Nome = "SQL Server";
}
