using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Propostas.Api.Auth;
using Propostas.Application.Common;
using Propostas.Application.Contracts;
using Propostas.Application.Propostas;

namespace Propostas.Api.Controllers;

/// <summary>
/// Controller enxuto: só traduz HTTP &lt;-&gt; serviço. Regras e acesso a dados ficam no <see cref="IPropostaService"/>.
/// </summary>
[ApiController]
[Route("api/propostas")]
[Authorize(Roles = Papeis.Comercial)]
public sealed class PropostasController(IPropostaService service) : ControllerBase
{
    /// <summary>Lista propostas com filtro por cliente e data de criação, paginada.</summary>
    [HttpGet]
    [ProducesResponseType<PaginaResultado<PropostaResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Listar([FromQuery] PropostaFiltro filtro, CancellationToken ct) =>
        Traduzir(await service.ListarAsync(filtro, ct), Ok);

    [HttpGet("{id:int}")]
    [ProducesResponseType<PropostaResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Obter(int id, CancellationToken ct)
    {
        var proposta = await service.ObterAsync(id, ct);
        return proposta is null ? NotFound() : Ok(proposta);
    }

    [HttpPost]
    [ProducesResponseType<PropostaResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Criar(CriarPropostaRequest request, CancellationToken ct) =>
        Traduzir(await service.CriarAsync(request, ct),
            criada => CreatedAtAction(nameof(Obter), new { id = criada.Id }, criada));

    /// <summary>Atualiza valor e status. Envie a <c>versao</c> obtida no GET (controle de concorrência).</summary>
    [HttpPut("{id:int}")]
    [ProducesResponseType<PropostaResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Atualizar(int id, AtualizarPropostaRequest request, CancellationToken ct) =>
        Traduzir(await service.AtualizarAsync(id, request, ct), Ok);

    [HttpDelete("{id:int}")]
    [Authorize(Policy = Politicas.PodeExcluirPropostas)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Excluir(int id, CancellationToken ct) =>
        await service.ExcluirAsync(id, ct) ? NoContent() : NotFound();

    private IActionResult Traduzir<T>(Resultado<T> resultado, Func<T, IActionResult> sucesso) => resultado.Tipo switch
    {
        TipoResultado.Sucesso => sucesso(resultado.Valor!),
        TipoResultado.NaoEncontrado => NotFound(),
        TipoResultado.Invalido => BadRequest(new ValidationProblemDetails(resultado.Erros!)),
        TipoResultado.Conflito => Conflict(new ProblemDetails
        {
            Status = StatusCodes.Status409Conflict,
            Title = "Conflito",
            Detail = resultado.Mensagem
        }),
        _ => throw new InvalidOperationException($"Resultado não mapeado: {resultado.Tipo}")
    };
}
