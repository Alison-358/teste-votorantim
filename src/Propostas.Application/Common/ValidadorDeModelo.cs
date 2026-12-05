using System.ComponentModel.DataAnnotations;

namespace Propostas.Application.Common;

/// <summary>
/// Valida DTOs pelas DataAnnotations. O [ApiController] já valida na borda HTTP; validar também
/// no caso de uso protege chamadas vindas de outros pontos (jobs, mensageria, testes).
/// </summary>
public static class ValidadorDeModelo
{
    public static bool EhValido(object modelo, out IDictionary<string, string[]> erros)
    {
        var resultados = new List<ValidationResult>();
        var valido = Validator.TryValidateObject(modelo, new ValidationContext(modelo), resultados, validateAllProperties: true);

        erros = resultados
            .SelectMany(r => (r.MemberNames.Any() ? r.MemberNames : [string.Empty])
                .Select(campo => (campo, mensagem: r.ErrorMessage ?? "Valor inválido.")))
            .GroupBy(x => x.campo)
            .ToDictionary(g => g.Key, g => g.Select(x => x.mensagem).ToArray());

        return valido;
    }
}
