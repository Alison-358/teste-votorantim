using Microsoft.Extensions.Logging;
using Propostas.Application.Abstractions;
using Propostas.Application.Common;
using Propostas.Application.Contracts;
using Propostas.Domain;

namespace Propostas.Application.Propostas;

public interface IPropostaService
{
    Task<Resultado<PaginaResultado<PropostaResponse>>> ListarAsync(PropostaFiltro filtro, CancellationToken ct = default);
    Task<PropostaResponse?> ObterAsync(int id, CancellationToken ct = default);
    Task<Resultado<PropostaResponse>> CriarAsync(CriarPropostaRequest request, CancellationToken ct = default);
    Task<Resultado<PropostaResponse>> AtualizarAsync(int id, AtualizarPropostaRequest request, CancellationToken ct = default);
    Task<bool> ExcluirAsync(int id, CancellationToken ct = default);
}

/// <summary>
/// Casos de uso de Proposta: orquestra validação, domínio e persistência (via portas),
/// sem conhecer EF Core ou HTTP.
/// </summary>
public sealed class PropostaService(
    IPropostaRepository repositorio,
    IUnitOfWork unitOfWork,
    TimeProvider relogio,
    ILogger<PropostaService> logger) : IPropostaService
{
    private const string MensagemAlteradaPorOutroUsuario =
        "A proposta foi alterada por outro usuário. Recarregue os dados e tente novamente.";

    public async Task<Resultado<PaginaResultado<PropostaResponse>>> ListarAsync(
        PropostaFiltro filtro, CancellationToken ct = default)
    {
        if (!ValidadorDeModelo.EhValido(filtro, out var erros))
            return Resultado<PaginaResultado<PropostaResponse>>.Invalido(erros);

        return Resultado<PaginaResultado<PropostaResponse>>.Ok(await repositorio.ListarAsync(filtro, ct));
    }

    public Task<PropostaResponse?> ObterAsync(int id, CancellationToken ct = default) =>
        repositorio.ObterResumoAsync(id, ct);

    public async Task<Resultado<PropostaResponse>> CriarAsync(CriarPropostaRequest request, CancellationToken ct = default)
    {
        if (!ValidadorDeModelo.EhValido(request, out var erros))
            return Resultado<PropostaResponse>.Invalido(erros);

        var proposta = Proposta.Criar(request.NomeCliente, request.Valor, Agora());

        repositorio.Adicionar(proposta);
        await unitOfWork.SalvarAsync(ct);

        logger.LogInformation("Proposta {PropostaId} criada para {Cliente} com valor {Valor}.",
            proposta.Id, proposta.NomeCliente, proposta.Valor);

        return Resultado<PropostaResponse>.Ok(PropostaResponse.De(proposta));
    }

    public async Task<Resultado<PropostaResponse>> AtualizarAsync(
        int id, AtualizarPropostaRequest request, CancellationToken ct = default)
    {
        if (!ValidadorDeModelo.EhValido(request, out var erros))
            return Resultado<PropostaResponse>.Invalido(erros);

        var proposta = await repositorio.ObterAsync(id, ct);
        if (proposta is null)
            return Resultado<PropostaResponse>.NaoEncontrado();

        if (proposta.Versao != request.Versao)
            return Resultado<PropostaResponse>.Conflito(MensagemAlteradaPorOutroUsuario);

        if (!proposta.PodeSerAlterada)
            return Resultado<PropostaResponse>.Conflito($"Propostas com status {proposta.Status} não podem ser alteradas.");

        var (valorAnterior, statusAnterior) = (proposta.Valor, proposta.Status);
        proposta.Atualizar(request.Valor, request.Status!.Value, Agora());

        try
        {
            await unitOfWork.SalvarAsync(ct);
        }
        catch (ConflitoDeConcorrenciaException)
        {
            // Outra requisição gravou entre a nossa leitura e a nossa escrita.
            return Resultado<PropostaResponse>.Conflito(MensagemAlteradaPorOutroUsuario);
        }

        logger.LogInformation(
            "Proposta {PropostaId} atualizada: valor {ValorAnterior} -> {ValorNovo}, status {StatusAnterior} -> {StatusNovo}.",
            proposta.Id, valorAnterior, proposta.Valor, statusAnterior, proposta.Status);

        return Resultado<PropostaResponse>.Ok(PropostaResponse.De(proposta));
    }

    public async Task<bool> ExcluirAsync(int id, CancellationToken ct = default)
    {
        var proposta = await repositorio.ObterAsync(id, ct);
        if (proposta is null)
            return false;

        repositorio.Remover(proposta);
        await unitOfWork.SalvarAsync(ct);

        logger.LogWarning("Proposta {PropostaId} do cliente {Cliente} excluída.", proposta.Id, proposta.NomeCliente);
        return true;
    }

    private DateTime Agora() => relogio.GetUtcNow().UtcDateTime;
}
