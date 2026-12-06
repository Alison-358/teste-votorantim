using System.ComponentModel.DataAnnotations;
using Propostas.Domain;

namespace Propostas.Application.Contracts;

public sealed class PropostaFilter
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
