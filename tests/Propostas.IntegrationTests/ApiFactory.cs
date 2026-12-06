using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Propostas.IntegrationTests;

/// <summary>A API inteira (pipeline HTTP real + JWT) falando com o SQL Server do container.</summary>
public sealed class ApiFactory(string connectionString) : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("ConnectionStrings:Propostas", connectionString);
        builder.UseSetting("Jwt:Key", "chave-de-teste-com-pelo-menos-32-caracteres!");
        builder.UseSetting("Database:AplicarMigrations", "false"); // a fixture já aplicou
    }
}
