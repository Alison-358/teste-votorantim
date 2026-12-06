namespace Propostas.Application.Common;

/// <summary>
/// Resultado explícito de um caso de uso. Evita exceções para fluxos esperados
/// (não encontrado, validação, conflito) e deixa a borda HTTP só traduzir para status code.
/// </summary>
public sealed class Result<T>
{
    private Result(ResultType tipo, T? valor = default, string? mensagem = null,
        IDictionary<string, string[]>? erros = null)
    {
        Tipo = tipo;
        Valor = valor;
        Mensagem = mensagem;
        Erros = erros;
    }

    public ResultType Tipo { get; }
    public T? Valor { get; }
    public string? Mensagem { get; }
    public IDictionary<string, string[]>? Erros { get; }

    public static Result<T> Ok(T valor) => new(ResultType.Sucesso, valor);
    public static Result<T> NaoEncontrado() => new(ResultType.NaoEncontrado);
    public static Result<T> Invalido(IDictionary<string, string[]> erros) => new(ResultType.Invalido, erros: erros);
    public static Result<T> Conflito(string mensagem) => new(ResultType.Conflito, mensagem: mensagem);
}
