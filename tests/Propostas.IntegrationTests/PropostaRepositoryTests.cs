using Microsoft.EntityFrameworkCore;
using Propostas.Application.Abstractions;
using Propostas.Application.Contracts;
using Propostas.Domain;
using Propostas.Infrastructure.Persistence;
using Propostas.Infrastructure.Repositories;

namespace Propostas.IntegrationTests;

/// <summary>
/// Valida a Infrastructure contra o SQL Server de verdade: migrations, SQL gerado pelo EF,
/// collation, precisão de decimal, fuso das datas e concorrência.
/// </summary>
[Collection(SqlServerCollection.Nome)]
public sealed class PropostaRepositoryTests(SqlServerFixture banco) : IAsyncLifetime
{
    private static readonly DateTime Base = new(2026, 11, 1, 0, 0, 0, DateTimeKind.Utc);

    public Task InitializeAsync() => banco.LimparAsync();
    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task Migrations_estao_aplicadas_e_o_modelo_nao_tem_mudancas_pendentes()
    {
        await using var db = banco.NovoContexto();

        Assert.Empty(await db.Database.GetPendingMigrationsAsync());
        Assert.Contains(await db.Database.GetAppliedMigrationsAsync(), m => m.EndsWith("_Inicial", StringComparison.Ordinal));
        Assert.False(db.Database.HasPendingModelChanges());
    }

    [Fact]
    public async Task Listar_filtra_no_banco_ignorando_maiusculas_e_pagina_do_mais_recente()
    {
        await InserirAsync("Construtora Horizonte", 100m, Base);
        await InserirAsync("CONSTRUTORA HORIZONTE", 200m, Base.AddDays(1));
        await InserirAsync("Construtora Horizonte", 300m, Base.AddDays(2));
        await InserirAsync("Cimentos Aurora", 400m, Base.AddDays(3));

        await using var db = banco.NovoContexto();
        var pagina = await new PropostaRepository(db).ListarAsync(
            new PropostaFilter { Cliente = "horizonte", Pagina = 1, TamanhoPagina = 2 }, default);

        // O código original filtrava em memória com string.Contains (case-sensitive) e não achava "horizonte".
        Assert.Equal(3, pagina.Total);
        Assert.Equal([300m, 200m], pagina.Itens.Select(p => p.Valor));
    }

    [Fact]
    public async Task Listar_filtra_por_data_inicial()
    {
        await InserirAsync("Cliente Antigo", 1m, Base);
        await InserirAsync("Cliente Novo", 2m, Base.AddDays(10));

        await using var db = banco.NovoContexto();
        var pagina = await new PropostaRepository(db).ListarAsync(new PropostaFilter { DataInicio = Base.AddDays(5) }, default);

        Assert.Equal("Cliente Novo", Assert.Single(pagina.Itens).NomeCliente);
    }

    [Fact]
    public async Task Persiste_valor_com_duas_casas_e_le_datas_em_utc()
    {
        var proposta = await InserirAsync("Cliente", 15_000.55m, Base);

        await using var db = banco.NovoContexto();
        var lida = await new PropostaRepository(db).ObterResumoAsync(proposta.Id, default);

        Assert.NotNull(lida);
        Assert.Equal(15_000.55m, lida.Valor);
        Assert.Equal(DateTimeKind.Utc, lida.DataCriacao.Kind);
        Assert.Equal(Base, lida.DataCriacao);
    }

    [Fact]
    public async Task UnitOfWork_impede_que_uma_gravacao_simultanea_sobrescreva_a_outra()
    {
        var proposta = await InserirAsync("Cliente", 100m, Base);

        await using var ctxA = banco.NovoContexto();
        await using var ctxB = banco.NovoContexto();
        var a = await new PropostaRepository(ctxA).ObterAsync(proposta.Id, default);
        var b = await new PropostaRepository(ctxB).ObterAsync(proposta.Id, default);

        a!.Atualizar(200m, StatusProposta.EmAnalise, Base);
        await new UnitOfWork(ctxA).SalvarAsync(default);

        b!.Atualizar(300m, StatusProposta.EmAnalise, Base);
        await Assert.ThrowsAsync<ConcurrencyConflictException>(() => new UnitOfWork(ctxB).SalvarAsync(default));

        await using var verificacao = banco.NovoContexto();
        Assert.Equal(200m, (await verificacao.Propostas.SingleAsync(p => p.Id == proposta.Id)).Valor);
    }

    [Fact]
    public async Task Remover_exclui_do_banco()
    {
        var proposta = await InserirAsync("Cliente", 1m, Base);

        await using (var db = banco.NovoContexto())
        {
            var repositorio = new PropostaRepository(db);
            repositorio.Remover((await repositorio.ObterAsync(proposta.Id, default))!);
            await new UnitOfWork(db).SalvarAsync(default);
        }

        await using var verificacao = banco.NovoContexto();
        Assert.False(await verificacao.Propostas.AnyAsync());
    }

    private async Task<Proposta> InserirAsync(string cliente, decimal valor, DateTime criadaEm)
    {
        await using var db = banco.NovoContexto();
        var proposta = Proposta.Criar(cliente, valor, criadaEm);
        new PropostaRepository(db).Adicionar(proposta);
        await new UnitOfWork(db).SalvarAsync(default);
        return proposta;
    }
}
