using System.Reflection;
using Microsoft.Extensions.Logging.Abstractions;
using Propostas.Application.Abstractions;
using Propostas.Application.Contracts;
using Propostas.Application.Propostas;
using Propostas.Domain;

namespace Propostas.UnitTests;

/// <summary>
/// Implementação em memória da porta de repositório. Só é possível testar o caso de uso
/// sem banco porque ele depende de uma abstração (DIP).
/// </summary>
public sealed class RepositorioEmMemoria : IPropostaRepository
{
    private static readonly PropertyInfo PropriedadeId = typeof(Proposta).GetProperty(nameof(Proposta.Id))!;
    private int _proximoId = 1;

    public List<Proposta> Propostas { get; } = [];
    public PropostaFiltro? UltimoFiltro { get; private set; }

    public Task<PaginaResultado<PropostaResponse>> ListarAsync(PropostaFiltro filtro, CancellationToken ct)
    {
        UltimoFiltro = filtro;
        var itens = Propostas.Select(PropostaResponse.De).ToList();
        return Task.FromResult(new PaginaResultado<PropostaResponse>(itens, filtro.Pagina, filtro.TamanhoPagina, itens.Count));
    }

    public Task<PropostaResponse?> ObterResumoAsync(int id, CancellationToken ct) =>
        Task.FromResult(Propostas.Where(p => p.Id == id).Select(PropostaResponse.De).FirstOrDefault());

    public Task<Proposta?> ObterAsync(int id, CancellationToken ct) =>
        Task.FromResult(Propostas.FirstOrDefault(p => p.Id == id));

    /// <summary>Simula a identidade gerada pelo banco.</summary>
    public void Adicionar(Proposta proposta)
    {
        PropriedadeId.SetValue(proposta, _proximoId++);
        Propostas.Add(proposta);
    }

    public void Remover(Proposta proposta) => Propostas.Remove(proposta);

    public Proposta Semear(string cliente = "Cliente", decimal valor = 100m, StatusProposta status = StatusProposta.Rascunho)
    {
        var proposta = Proposta.Criar(cliente, valor, new DateTime(2026, 11, 1, 0, 0, 0, DateTimeKind.Utc));
        if (status != StatusProposta.Rascunho)
            proposta.Atualizar(valor, status, proposta.DataCriacao);
        Adicionar(proposta);
        return proposta;
    }
}

public sealed class UnitOfWorkFake : IUnitOfWork
{
    public int Salvamentos { get; private set; }

    /// <summary>Simula outra transação gravando entre a leitura e a escrita.</summary>
    public bool SimularConflitoDeConcorrencia { get; set; }

    public Task SalvarAsync(CancellationToken ct)
    {
        if (SimularConflitoDeConcorrencia)
            throw new ConflitoDeConcorrenciaException();

        Salvamentos++;
        return Task.CompletedTask;
    }
}

public sealed class RelogioFixo(DateTimeOffset agora) : TimeProvider
{
    public DateTimeOffset Agora { get; } = agora;
    public override DateTimeOffset GetUtcNow() => Agora;
}

/// <summary>Monta o caso de uso real com as portas falsas.</summary>
public sealed class Cenario
{
    public RepositorioEmMemoria Repositorio { get; } = new();
    public UnitOfWorkFake UnitOfWork { get; } = new();
    public RelogioFixo Relogio { get; } = new(new DateTimeOffset(2026, 12, 1, 12, 0, 0, TimeSpan.Zero));

    public PropostaService Servico() =>
        new(Repositorio, UnitOfWork, Relogio, NullLogger<PropostaService>.Instance);
}
