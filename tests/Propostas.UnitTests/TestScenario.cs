using Microsoft.Extensions.Logging.Abstractions;
using Propostas.Application.Propostas;

namespace Propostas.UnitTests;

/// <summary>Monta o caso de uso real com as portas falsas.</summary>
public sealed class TestScenario
{
    public InMemoryPropostaRepository Repositorio { get; } = new();
    public FakeUnitOfWork UnitOfWork { get; } = new();
    public FixedTimeProvider Relogio { get; } = new(new DateTimeOffset(2026, 12, 1, 12, 0, 0, TimeSpan.Zero));

    public PropostaService Servico() =>
        new(Repositorio, UnitOfWork, Relogio, NullLogger<PropostaService>.Instance);
}
