using System.ComponentModel.DataAnnotations;
using Propostas.Domain;

namespace Propostas.Application.Contracts;

// Range de decimal com cultura invariante para não depender do idioma do servidor (pt-BR usa vírgula).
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
