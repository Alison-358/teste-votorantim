using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Propostas.Api.Auth;
using Propostas.Api.Controllers;
using Propostas.Application.Contracts;
using Propostas.Domain;

namespace Propostas.UnitTests.Api;

/// <summary>Garante a tradução correta de resultados de negócio para códigos HTTP.</summary>
public sealed class PropostasControllerTests
{
    private readonly TestScenario _cenario = new();
    private readonly PropostasController _controller;

    public PropostasControllerTests() => _controller = new PropostasController(_cenario.Servico());

    [Fact]
    public async Task Get_por_id_inexistente_retorna_404()
    {
        Assert.IsType<NotFoundResult>(await _controller.Obter(1, default));
    }

    [Fact]
    public async Task Get_por_id_existente_retorna_200()
    {
        var proposta = _cenario.Repositorio.Semear();

        var ok = Assert.IsType<OkObjectResult>(await _controller.Obter(proposta.Id, default));
        Assert.Equal(proposta.Id, Assert.IsType<PropostaResponse>(ok.Value).Id);
    }

    [Fact]
    public async Task Post_valido_retorna_201_apontando_para_o_get()
    {
        var resposta = await _controller.Criar(new CriarPropostaRequest { NomeCliente = "Cliente", Valor = 10m }, default);

        var criado = Assert.IsType<CreatedAtActionResult>(resposta);
        Assert.Equal(nameof(PropostasController.Obter), criado.ActionName);
        Assert.IsType<PropostaResponse>(criado.Value);
    }

    [Fact]
    public async Task Post_invalido_retorna_400_com_erros_por_campo()
    {
        var resposta = await _controller.Criar(new CriarPropostaRequest { NomeCliente = "", Valor = -1m }, default);

        var badRequest = Assert.IsType<BadRequestObjectResult>(resposta);
        var problema = Assert.IsType<ValidationProblemDetails>(badRequest.Value);
        Assert.Contains(nameof(CriarPropostaRequest.Valor), problema.Errors.Keys);
        Assert.Contains(nameof(CriarPropostaRequest.NomeCliente), problema.Errors.Keys);
    }

    [Fact]
    public async Task Put_inexistente_retorna_404()
    {
        var resposta = await _controller.Atualizar(7,
            new AtualizarPropostaRequest { Valor = 1m, Status = StatusProposta.EmAnalise, Versao = 1 }, default);

        Assert.IsType<NotFoundResult>(resposta);
    }

    [Fact]
    public async Task Put_com_versao_antiga_retorna_409_problem_details()
    {
        var proposta = _cenario.Repositorio.Semear();

        var resposta = await _controller.Atualizar(proposta.Id,
            new AtualizarPropostaRequest { Valor = 2m, Status = StatusProposta.EmAnalise, Versao = 99 }, default);

        var conflito = Assert.IsType<ConflictObjectResult>(resposta);
        Assert.Equal(409, Assert.IsType<ProblemDetails>(conflito.Value).Status);
    }

    [Fact]
    public async Task Delete_retorna_204_e_depois_404()
    {
        var proposta = _cenario.Repositorio.Semear();

        Assert.IsType<NoContentResult>(await _controller.Excluir(proposta.Id, default));
        Assert.IsType<NotFoundResult>(await _controller.Excluir(proposta.Id, default));
    }

    [Fact]
    public void Controller_exige_perfil_comercial_e_delete_exige_politica_de_gestor()
    {
        var naClasse = typeof(PropostasController).GetCustomAttribute<AuthorizeAttribute>();
        Assert.Equal(Roles.Comercial, naClasse?.Roles);

        var noDelete = typeof(PropostasController).GetMethod(nameof(PropostasController.Excluir))!
            .GetCustomAttribute<AuthorizeAttribute>();
        Assert.Equal(Policies.PodeExcluirPropostas, noDelete?.Policy);

        Assert.DoesNotContain(typeof(PropostasController).GetMethods(),
            m => m.GetCustomAttribute<AllowAnonymousAttribute>() is not null);
    }
}
