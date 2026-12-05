namespace Propostas.Domain;

/// <summary>Violação de uma invariante do domínio.</summary>
public sealed class RegraDeNegocioException(string mensagem) : Exception(mensagem);
