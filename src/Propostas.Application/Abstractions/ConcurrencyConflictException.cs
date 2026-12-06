namespace Propostas.Application.Abstractions;

/// <summary>Abstrai a exceção específica do ORM (DbUpdateConcurrencyException).</summary>
public sealed class ConcurrencyConflictException(Exception? inner = null)
    : Exception("O registro foi alterado por outra transação.", inner);
