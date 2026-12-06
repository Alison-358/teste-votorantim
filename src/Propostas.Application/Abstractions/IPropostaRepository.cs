using Propostas.Application.Contracts;
using Propostas.Domain;

namespace Propostas.Application.Abstractions;

// Porta (DIP): a Application define o que precisa; a Infrastructure implementa.
// Interface específica (ISP) em vez de um repositório genérico.
public interface IPropostaRepository
{
    /// <summary>Consulta paginada (lado de leitura): projeção direta para o DTO, sem rastreamento.</summary>
    Task<PagedResult<PropostaResponse>> ListarAsync(PropostaFilter filtro, CancellationToken ct);

    Task<PropostaResponse?> ObterResumoAsync(int id, CancellationToken ct);

    /// <summary>Carrega o agregado para alteração (lado de escrita).</summary>
    Task<Proposta?> ObterAsync(int id, CancellationToken ct);

    void Adicionar(Proposta proposta);

    void Remover(Proposta proposta);
}
