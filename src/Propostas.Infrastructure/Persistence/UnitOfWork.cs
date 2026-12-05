using Microsoft.EntityFrameworkCore;
using Propostas.Application.Abstractions;

namespace Propostas.Infrastructure.Persistence;

public sealed class UnitOfWork(AppDbContext db) : IUnitOfWork
{
    public async Task SalvarAsync(CancellationToken ct)
    {
        try
        {
            // Para entidades com token de concorrência, o EF gera "UPDATE ... WHERE Versao = @lida".
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            throw new ConflitoDeConcorrenciaException(ex);
        }
    }
}
