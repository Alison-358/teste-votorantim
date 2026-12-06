using Propostas.Application.Abstractions;

namespace Propostas.UnitTests;

public sealed class FakeUnitOfWork : IUnitOfWork
{
    public int Salvamentos { get; private set; }

    /// <summary>Simula outra transação gravando entre a leitura e a escrita.</summary>
    public bool SimularConflitoDeConcorrencia { get; set; }

    public Task SalvarAsync(CancellationToken ct)
    {
        if (SimularConflitoDeConcorrencia)
            throw new ConcurrencyConflictException();

        Salvamentos++;
        return Task.CompletedTask;
    }
}
