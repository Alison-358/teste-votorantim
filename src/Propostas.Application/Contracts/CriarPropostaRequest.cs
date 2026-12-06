using System.ComponentModel.DataAnnotations;
using Propostas.Domain;

namespace Propostas.Application.Contracts;

// Range de decimal com cultura invariante para não depender do idioma do servidor (pt-BR usa vírgula).
public sealed class CriarPropostaRequest
{
    [Required, StringLength(Proposta.TamanhoMaximoNome, MinimumLength = Proposta.TamanhoMinimoNome)]
    public string NomeCliente { get; init; } = string.Empty;

    [Range(typeof(decimal), "0.01", "9999999999999999.99",
        ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true)]
    public decimal Valor { get; init; }
}
