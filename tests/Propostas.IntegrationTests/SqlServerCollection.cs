namespace Propostas.IntegrationTests;

/// <summary>Todos os testes da coleção compartilham o container e rodam em sequência.</summary>
[CollectionDefinition(Nome)]
public sealed class SqlServerCollection : ICollectionFixture<SqlServerFixture>
{
    public const string Nome = "SQL Server";
}
