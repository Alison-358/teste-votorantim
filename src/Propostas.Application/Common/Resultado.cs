namespace Propostas.Application.Common;

public enum TipoResultado
{
    Sucesso,
    NaoEncontrado,
    Invalido,
    Conflito
}

/// <summary>
/// Resultado explícito de um caso de uso. Evita exceções para fluxos esperados
/// (não encontrado, validação, conflito) e deixa a borda HTTP só traduzir para status code.
/// </summary>
public sealed class Resultado<T>
{
    private Resultado(TipoResultado tipo, T? valor = default, string? mensagem = null,
        IDictionary<string, string[]>? erros = null)
    {
        Tipo = tipo;
        Valor = valor;
        Mensagem = mensagem;
        Erros = erros;
    }

    public TipoResultado Tipo { get; }
    public T? Valor { get; }
    public string? Mensagem { get; }
    public IDictionary<string, string[]>? Erros { get; }

    public static Resultado<T> Ok(T valor) => new(TipoResultado.Sucesso, valor);
    public static Resultado<T> NaoEncontrado() => new(TipoResultado.NaoEncontrado);
    public static Resultado<T> Invalido(IDictionary<string, string[]> erros) => new(TipoResultado.Invalido, erros: erros);
    public static Resultado<T> Conflito(string mensagem) => new(TipoResultado.Conflito, mensagem: mensagem);
}
