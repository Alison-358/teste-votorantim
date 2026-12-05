using System.ComponentModel.DataAnnotations;
using Propostas.Domain;

namespace Propostas.Application.Contracts;

// DTOs de entrada/saída: a API não expõe nem recebe a entidade de domínio diretamente.
// Ranges de decimal usam cultura invariante para não depender do idioma do servidor (pt-BR usa vírgula).

public sealed class CriarPropostaRequest
{
    [Required, StringLength(Proposta.TamanhoMaximoNome, MinimumLength = Proposta.TamanhoMinimoNome)]
    public string NomeCliente { get; init; } = string.Empty;

    [Range(typeof(decimal), "0.01", "9999999999999999.99",
        ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true)]
    public decimal Valor { get; init; }
}

public sealed class AtualizarPropostaRequest
{
    [Range(typeof(decimal), "0.01", "9999999999999999.99",
        ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true)]
    public decimal Valor { get; init; }

    [Required, EnumDataType(typeof(StatusProposta))]
    public StatusProposta? Status { get; init; }

    /// <summary>Versão lida pelo cliente (GET). Se a proposta mudou desde então, a API responde 409.</summary>
    [Range(1, int.MaxValue)]
    public int Versao { get; init; }
}

public sealed class PropostaFiltro
{
    public const int TamanhoMaximoPagina = 100;

    [StringLength(Proposta.TamanhoMaximoNome)]
    public string? Cliente { get; init; }

    /// <summary>Data inicial (UTC) de criação.</summary>
    public DateTime? DataInicio { get; init; }

    [Range(1, int.MaxValue)]
    public int Pagina { get; init; } = 1;

    [Range(1, TamanhoMaximoPagina)]
    public int TamanhoPagina { get; init; } = 20;
}

public sealed record PropostaResponse(
    int Id,
    string NomeCliente,
    decimal Valor,
    StatusProposta Status,
    DateTime DataCriacao,
    DateTime? DataAtualizacao,
    int Versao)
{
    public static PropostaResponse De(Proposta p) =>
        new(p.Id, p.NomeCliente, p.Valor, p.Status, p.DataCriacao, p.DataAtualizacao, p.Versao);
}

public sealed record PaginaResultado<T>(
    IReadOnlyList<T> Itens,
    int Pagina,
    int TamanhoPagina,
    int Total);
