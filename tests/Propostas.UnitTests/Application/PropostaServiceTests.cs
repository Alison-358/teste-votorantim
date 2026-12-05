using Propostas.Application.Common;
using Propostas.Application.Contracts;
using Propostas.Domain;

namespace Propostas.UnitTests.Application;

/// <summary>Casos de uso testados de forma isolada, com as portas substituídas por fakes.</summary>
public sealed class PropostaServiceTests
{
    private readonly Cenario _cenario = new();

    // ---------- Listar ----------

    [Theory]
    [InlineData(0, 20)]
    [InlineData(1, 0)]
    [InlineData(1, PropostaFiltro.TamanhoMaximoPagina + 1)]
    public async Task Listar_com_paginacao_invalida_nao_consulta_o_repositorio(int pagina, int tamanho)
    {
        var resultado = await _cenario.Servico().ListarAsync(new PropostaFiltro { Pagina = pagina, TamanhoPagina = tamanho });

        Assert.Equal(TipoResultado.Invalido, resultado.Tipo);
        Assert.Null(_cenario.Repositorio.UltimoFiltro);
    }

    [Fact]
    public async Task Listar_valido_repassa_o_filtro_ao_repositorio()
    {
        _cenario.Repositorio.Semear();
        var filtro = new PropostaFiltro { Cliente = "Cliente", Pagina = 1, TamanhoPagina = 10 };

        var resultado = await _cenario.Servico().ListarAsync(filtro);

        Assert.Equal(TipoResultado.Sucesso, resultado.Tipo);
        Assert.Same(filtro, _cenario.Repositorio.UltimoFiltro);
        Assert.Single(resultado.Valor!.Itens);
    }

    // ---------- Obter ----------

    [Fact]
    public async Task Obter_inexistente_retorna_null()
    {
        Assert.Null(await _cenario.Servico().ObterAsync(42));
    }

    // ---------- Criar ----------

    [Fact]
    public async Task Criar_persiste_com_dados_definidos_pelo_servidor()
    {
        var resultado = await _cenario.Servico().CriarAsync(new CriarPropostaRequest { NomeCliente = "Agro Campos", Valor = 1500.75m });

        Assert.Equal(TipoResultado.Sucesso, resultado.Tipo);
        var criada = resultado.Valor!;
        Assert.True(criada.Id > 0);
        Assert.Equal(StatusProposta.Rascunho, criada.Status);
        Assert.Equal(_cenario.Relogio.Agora.UtcDateTime, criada.DataCriacao);
        Assert.Equal(1, criada.Versao);
        Assert.Equal(1, _cenario.UnitOfWork.Salvamentos);
    }

    [Theory]
    [InlineData("", 10)]
    [InlineData("X", 10)]
    [InlineData("Cliente válido", 0)]
    [InlineData("Cliente válido", -5)]
    public async Task Criar_invalido_nao_persiste(string nome, decimal valor)
    {
        var resultado = await _cenario.Servico().CriarAsync(new CriarPropostaRequest { NomeCliente = nome, Valor = valor });

        Assert.Equal(TipoResultado.Invalido, resultado.Tipo);
        Assert.Empty(_cenario.Repositorio.Propostas);
        Assert.Equal(0, _cenario.UnitOfWork.Salvamentos);
    }

    // ---------- Atualizar ----------

    [Fact]
    public async Task Atualizar_inexistente_retorna_nao_encontrado()
    {
        var resultado = await _cenario.Servico().AtualizarAsync(42, Atualizacao(versao: 1));

        Assert.Equal(TipoResultado.NaoEncontrado, resultado.Tipo);
    }

    [Fact]
    public async Task Atualizar_valido_altera_e_persiste()
    {
        var proposta = _cenario.Repositorio.Semear();

        var resultado = await _cenario.Servico().AtualizarAsync(proposta.Id,
            Atualizacao(versao: 1, valor: 250m, status: StatusProposta.EmAnalise));

        Assert.Equal(TipoResultado.Sucesso, resultado.Tipo);
        Assert.Equal(250m, resultado.Valor!.Valor);
        Assert.Equal(StatusProposta.EmAnalise, resultado.Valor.Status);
        Assert.Equal(2, resultado.Valor.Versao);
        Assert.Equal(_cenario.Relogio.Agora.UtcDateTime, resultado.Valor.DataAtualizacao);
        Assert.Equal(1, _cenario.UnitOfWork.Salvamentos);
    }

    [Fact]
    public async Task Atualizar_com_versao_desatualizada_retorna_conflito_sem_persistir()
    {
        var proposta = _cenario.Repositorio.Semear();

        var resultado = await _cenario.Servico().AtualizarAsync(proposta.Id, Atualizacao(versao: 7, valor: 999m));

        Assert.Equal(TipoResultado.Conflito, resultado.Tipo);
        Assert.Equal(100m, proposta.Valor);
        Assert.Equal(0, _cenario.UnitOfWork.Salvamentos);
    }

    [Fact]
    public async Task Atualizar_quando_outra_transacao_grava_antes_retorna_conflito()
    {
        var proposta = _cenario.Repositorio.Semear();
        _cenario.UnitOfWork.SimularConflitoDeConcorrencia = true;

        var resultado = await _cenario.Servico().AtualizarAsync(proposta.Id, Atualizacao(versao: 1));

        Assert.Equal(TipoResultado.Conflito, resultado.Tipo);
    }

    [Theory]
    [InlineData(StatusProposta.Aprovada)]
    [InlineData(StatusProposta.Recusada)]
    [InlineData(StatusProposta.Cancelada)]
    public async Task Atualizar_proposta_finalizada_retorna_conflito(StatusProposta statusFinal)
    {
        var proposta = _cenario.Repositorio.Semear(status: statusFinal);

        var resultado = await _cenario.Servico().AtualizarAsync(proposta.Id, Atualizacao(versao: proposta.Versao));

        Assert.Equal(TipoResultado.Conflito, resultado.Tipo);
        Assert.Equal(0, _cenario.UnitOfWork.Salvamentos);
    }

    [Fact]
    public async Task Atualizar_sem_status_e_invalido()
    {
        var proposta = _cenario.Repositorio.Semear();

        var resultado = await _cenario.Servico().AtualizarAsync(proposta.Id,
            new AtualizarPropostaRequest { Valor = 10m, Status = null, Versao = 1 });

        Assert.Equal(TipoResultado.Invalido, resultado.Tipo);
        Assert.Contains(nameof(AtualizarPropostaRequest.Status), resultado.Erros!.Keys);
    }

    // ---------- Excluir ----------

    [Fact]
    public async Task Excluir_inexistente_retorna_false_sem_persistir()
    {
        Assert.False(await _cenario.Servico().ExcluirAsync(123));
        Assert.Equal(0, _cenario.UnitOfWork.Salvamentos);
    }

    [Fact]
    public async Task Excluir_existente_remove_e_persiste()
    {
        var proposta = _cenario.Repositorio.Semear();

        Assert.True(await _cenario.Servico().ExcluirAsync(proposta.Id));
        Assert.Empty(_cenario.Repositorio.Propostas);
        Assert.Equal(1, _cenario.UnitOfWork.Salvamentos);
    }

    private static AtualizarPropostaRequest Atualizacao(int versao, decimal valor = 100m,
        StatusProposta status = StatusProposta.EmAnalise) =>
        new() { Valor = valor, Status = status, Versao = versao };
}
