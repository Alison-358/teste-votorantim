using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Propostas.Domain;

namespace Propostas.Infrastructure.Persistence;

public static class DatabaseInitializer
{
    private const int MaxTentativas = 10;
    private static readonly TimeSpan IntervaloEntreTentativas = TimeSpan.FromSeconds(5);

    /// <summary>
    /// Aplica as migrations pendentes. Faz algumas tentativas porque, no Docker,
    /// o SQL Server pode ainda estar terminando de subir.
    /// </summary>
    public static async Task AplicarMigrationsAsync(this IServiceProvider services, bool popularDadosExemplo)
    {
        var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger(nameof(DatabaseInitializer));

        for (var tentativa = 1; ; tentativa++)
        {
            try
            {
                await using var scope = services.CreateAsyncScope();
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

                await db.Database.MigrateAsync();
                logger.LogInformation("Migrations aplicadas.");

                if (popularDadosExemplo)
                    await PopularAsync(db, scope.ServiceProvider.GetRequiredService<TimeProvider>());

                return;
            }
            catch (Exception ex) when (tentativa < MaxTentativas)
            {
                logger.LogWarning(ex, "Banco indisponível (tentativa {Tentativa}/{Max}).", tentativa, MaxTentativas);
                await Task.Delay(IntervaloEntreTentativas);
            }
        }
    }

    private static async Task PopularAsync(AppDbContext db, TimeProvider relogio)
    {
        if (await db.Propostas.AnyAsync())
            return;

        var agora = relogio.GetUtcNow().UtcDateTime;

        var aprovada = Proposta.Criar("Construtora Horizonte", 185_000m, agora.AddDays(-20));
        aprovada.Atualizar(180_000m, StatusProposta.Aprovada, agora.AddDays(-15));

        var emAnalise = Proposta.Criar("Mineração Vale Verde", 1_250_000m, agora.AddDays(-7));
        emAnalise.Atualizar(1_250_000m, StatusProposta.EmAnalise, agora.AddDays(-6));

        db.Propostas.AddRange(
            aprovada,
            emAnalise,
            Proposta.Criar("Cimentos Aurora", 47_300.50m, agora.AddDays(-3)),
            Proposta.Criar("Agro Campos Gerais", 98_900m, agora.AddDays(-1)),
            Proposta.Criar("Construtora Horizonte", 12_400m, agora));

        await db.SaveChangesAsync();
    }
}
