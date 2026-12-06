namespace Propostas.UnitTests;

public sealed class FixedTimeProvider(DateTimeOffset agora) : TimeProvider
{
    public DateTimeOffset Agora { get; } = agora;
    public override DateTimeOffset GetUtcNow() => Agora;
}
