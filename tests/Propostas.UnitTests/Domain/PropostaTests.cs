using Propostas.Domain;

namespace Propostas.UnitTests.Domain;

/// <summary>Testes unitários puros do agregado: sem banco, sem framework.</summary>
public sealed class PropostaTests
{
    private static readonly DateTime Agora = new(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Criar_inicia_em_rascunho_na_versao_1_com_nome_normalizado()
    {
        var proposta = Proposta.Criar("  Cimentos Aurora ", 10m, Agora);

        Assert.Equal("Cimentos Aurora", proposta.NomeCliente);
        Assert.Equal(StatusProposta.Rascunho, proposta.Status);
        Assert.Equal(Agora, proposta.DataCriacao);
        Assert.Null(proposta.DataAtualizacao);
        Assert.Equal(1, proposta.Versao);
    }

    [Theory]
    [InlineData("", 10)]
    [InlineData(" A ", 10)]
    [InlineData("Cliente", 0)]
    [InlineData("Cliente", -1)]
    public void Criar_com_dados_invalidos_viola_regra(string nome, decimal valor)
    {
        Assert.Throws<RegraDeNegocioException>(() => Proposta.Criar(nome, valor, Agora));
    }

    [Fact]
    public void Atualizar_altera_dados_e_incrementa_versao()
    {
        var proposta = Proposta.Criar("Cliente", 10m, Agora);

        proposta.Atualizar(20m, StatusProposta.EmAnalise, Agora.AddHours(1));

        Assert.Equal(20m, proposta.Valor);
        Assert.Equal(StatusProposta.EmAnalise, proposta.Status);
        Assert.Equal(Agora.AddHours(1), proposta.DataAtualizacao);
        Assert.Equal(2, proposta.Versao);
    }

    [Theory]
    [InlineData(StatusProposta.Aprovada)]
    [InlineData(StatusProposta.Recusada)]
    [InlineData(StatusProposta.Cancelada)]
    public void Proposta_finalizada_nao_pode_ser_alterada(StatusProposta statusFinal)
    {
        var proposta = Proposta.Criar("Cliente", 10m, Agora);
        proposta.Atualizar(10m, statusFinal, Agora);

        Assert.False(proposta.PodeSerAlterada);
        Assert.Throws<RegraDeNegocioException>(() => proposta.Atualizar(99m, StatusProposta.EmAnalise, Agora));
        Assert.Equal(10m, proposta.Valor);
    }

    [Fact]
    public void Atualizar_com_valor_invalido_ou_status_inexistente_viola_regra()
    {
        var proposta = Proposta.Criar("Cliente", 10m, Agora);

        Assert.Throws<RegraDeNegocioException>(() => proposta.Atualizar(0m, StatusProposta.EmAnalise, Agora));
        Assert.Throws<RegraDeNegocioException>(() => proposta.Atualizar(10m, (StatusProposta)99, Agora));
        Assert.Equal(1, proposta.Versao);
    }
}
