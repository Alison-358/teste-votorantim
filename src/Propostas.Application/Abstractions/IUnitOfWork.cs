namespace Propostas.Application.Abstractions;

// Porta (DIP): a Application define o que precisa; a Infrastructure implementa.
public interface IUnitOfWork
{
    /// <exception cref="ConcurrencyConflictException">Outra transação alterou o registro.</exception>
    Task SalvarAsync(CancellationToken ct);
}
