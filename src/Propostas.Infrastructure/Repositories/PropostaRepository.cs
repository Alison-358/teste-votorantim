using Microsoft.EntityFrameworkCore;
using Propostas.Application.Abstractions;
using Propostas.Application.Contracts;
using Propostas.Domain;
using Propostas.Infrastructure.Persistence;

namespace Propostas.Infrastructure.Repositories;

public sealed class PropostaRepository(AppDbContext db) : IPropostaRepository
{
    /// <summary>
    /// Refatoração do GetPropostas original: filtros, ordenação e paginação são executados
    /// no SQL Server (IQueryable), sem carregar a tabela inteira em memória.
    /// </summary>
    public async Task<PaginaResultado<PropostaResponse>> ListarAsync(PropostaFiltro filtro, CancellationToken ct)
    {
        var query = Filtrar(db.Propostas.AsNoTracking(), filtro);

        var total = await query.CountAsync(ct);

        var itens = await query
            .OrderByDescending(p => p.DataCriacao)
            .ThenByDescending(p => p.Id)
            .Skip((filtro.Pagina - 1) * filtro.TamanhoPagina)
            .Take(filtro.TamanhoPagina)
            .Select(p => new PropostaResponse(
                p.Id, p.NomeCliente, p.Valor, p.Status, p.DataCriacao, p.DataAtualizacao, p.Versao))
            .ToListAsync(ct);

        return new PaginaResultado<PropostaResponse>(itens, filtro.Pagina, filtro.TamanhoPagina, total);
    }

    public Task<PropostaResponse?> ObterResumoAsync(int id, CancellationToken ct) =>
        db.Propostas
            .AsNoTracking()
            .Where(p => p.Id == id)
            .Select(p => new PropostaResponse(
                p.Id, p.NomeCliente, p.Valor, p.Status, p.DataCriacao, p.DataAtualizacao, p.Versao))
            .FirstOrDefaultAsync(ct);

    public Task<Proposta?> ObterAsync(int id, CancellationToken ct) =>
        db.Propostas.FirstOrDefaultAsync(p => p.Id == id, ct);

    public void Adicionar(Proposta proposta) => db.Propostas.Add(proposta);

    public void Remover(Proposta proposta) => db.Propostas.Remove(proposta);

    private static IQueryable<Proposta> Filtrar(IQueryable<Proposta> query, PropostaFiltro filtro)
    {
        if (!string.IsNullOrWhiteSpace(filtro.Cliente))
        {
            var cliente = filtro.Cliente.Trim();
            query = query.Where(p => p.NomeCliente.Contains(cliente));
        }

        if (filtro.DataInicio is { } dataInicio)
            query = query.Where(p => p.DataCriacao >= dataInicio);

        return query;
    }
}
