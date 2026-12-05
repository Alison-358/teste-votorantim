using Propostas.Application.Contracts;
using Propostas.Domain;

namespace Propostas.Application.Abstractions;

// Portas (DIP): a Application define o que precisa; a Infrastructure implementa.
// Interfaces pequenas e específicas (ISP) em vez de um repositório genérico.

public interface IPropostaRepository
{
    /// <summary>Consulta paginada (lado de leitura): projeção direta para o DTO, sem rastreamento.</summary>
    Task<PaginaResultado<PropostaResponse>> ListarAsync(PropostaFiltro filtro, CancellationToken ct);

    Task<PropostaResponse?> ObterResumoAsync(int id, CancellationToken ct);

    /// <summary>Carrega o agregado para alteração (lado de escrita).</summary>
    Task<Proposta?> ObterAsync(int id, CancellationToken ct);

    void Adicionar(Proposta proposta);

    void Remover(Proposta proposta);
}

public interface IUnitOfWork
{
    /// <exception cref="ConflitoDeConcorrenciaException">Outra transação alterou o registro.</exception>
    Task SalvarAsync(CancellationToken ct);
}

/// <summary>Abstrai a exceção específica do ORM (DbUpdateConcurrencyException).</summary>
public sealed class ConflitoDeConcorrenciaException(Exception? inner = null)
    : Exception("O registro foi alterado por outra transação.", inner);
