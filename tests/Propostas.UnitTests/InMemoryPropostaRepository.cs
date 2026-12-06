using System.Reflection;
using Propostas.Application.Abstractions;
using Propostas.Application.Contracts;
using Propostas.Domain;

namespace Propostas.UnitTests;

/// <summary>
/// Implementação em memória da porta de repositório. Só é possível testar o caso de uso
/// sem banco porque ele depende de uma abstração (DIP).
/// </summary>
public sealed class InMemoryPropostaRepository : IPropostaRepository
{
    private static readonly PropertyInfo PropriedadeId = typeof(Proposta).GetProperty(nameof(Proposta.Id))!;
    private int _proximoId = 1;

    public List<Proposta> Propostas { get; } = [];
    public PropostaFilter? UltimoFiltro { get; private set; }

    public Task<PagedResult<PropostaResponse>> ListarAsync(PropostaFilter filtro, CancellationToken ct)
    {
        UltimoFiltro = filtro;
        var itens = Propostas.Select(PropostaResponse.De).ToList();
        return Task.FromResult(new PagedResult<PropostaResponse>(itens, filtro.Pagina, filtro.TamanhoPagina, itens.Count));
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
