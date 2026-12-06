using Propostas.Application.Common;
using Propostas.Application.Contracts;

namespace Propostas.Application.Propostas;

public interface IPropostaService
{
    Task<Result<PagedResult<PropostaResponse>>> ListarAsync(PropostaFilter filtro, CancellationToken ct = default);
    Task<PropostaResponse?> ObterAsync(int id, CancellationToken ct = default);
    Task<Result<PropostaResponse>> CriarAsync(CriarPropostaRequest request, CancellationToken ct = default);
    Task<Result<PropostaResponse>> AtualizarAsync(int id, AtualizarPropostaRequest request, CancellationToken ct = default);
    Task<bool> ExcluirAsync(int id, CancellationToken ct = default);
}
