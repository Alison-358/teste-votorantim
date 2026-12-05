using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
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

[Collection(SqlServerCollection.Nome)]
public sealed class ApiTests : IAsyncLifetime
{
    private readonly SqlServerFixture _banco;
    private readonly ApiFactory _api;

    public ApiTests(SqlServerFixture banco)
    {
        _banco = banco;
        _api = new ApiFactory(banco.ConnectionString);
    }

    public Task InitializeAsync() => _banco.LimparAsync();

    public async Task DisposeAsync() => await _api.DisposeAsync();

    [Fact]
    public async Task Sem_token_ou_com_token_invalido_retorna_401()
    {
        var anonimo = _api.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonimo.GetAsync("/api/propostas")).StatusCode);

        anonimo.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", "abc.def.ghi");
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonimo.GetAsync("/api/propostas")).StatusCode);
    }

    [Fact]
    public async Task Fluxo_completo_de_uma_proposta()
    {
        var comercial = await ClienteAsync();
        var gestor = await ClienteAsync(gestor: true);

        // Criar: status e id enviados pelo cliente são ignorados (over-posting).
        var criacao = await comercial.PostAsJsonAsync("/api/propostas",
            new { nomeCliente = "Cliente Integração", valor = 1500.50m, status = "Aprovada", id = 777 });
        Assert.Equal(HttpStatusCode.Created, criacao.StatusCode);
        var criada = await criacao.Content.ReadFromJsonAsync<JsonElement>();
        var id = criada.GetProperty("id").GetInt32();
        Assert.NotEqual(777, id);
        Assert.Equal("Rascunho", criada.GetProperty("status").GetString());

        // O Location aponta para um recurso que existe.
        Assert.Equal(HttpStatusCode.OK, (await comercial.GetAsync(criacao.Headers.Location)).StatusCode);

        // Listar com filtro, paginado.
        var lista = await comercial.GetFromJsonAsync<JsonElement>("/api/propostas?cliente=integra&tamanhoPagina=5");
        Assert.Equal(1, lista.GetProperty("total").GetInt32());

        // Atualizar e concorrência.
        var atualizacao = new { valor = 2000m, status = "EmAnalise", versao = 1 };
        Assert.Equal(HttpStatusCode.OK, (await comercial.PutAsJsonAsync($"/api/propostas/{id}", atualizacao)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await comercial.PutAsJsonAsync($"/api/propostas/{id}", atualizacao)).StatusCode);

        // Excluir: só gestor.
        Assert.Equal(HttpStatusCode.Forbidden, (await comercial.DeleteAsync($"/api/propostas/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await gestor.DeleteAsync($"/api/propostas/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await gestor.GetAsync($"/api/propostas/{id}")).StatusCode);
    }

    [Fact]
    public async Task Payload_invalido_retorna_400_em_problem_json()
    {
        var comercial = await ClienteAsync();

        var resposta = await comercial.PostAsJsonAsync("/api/propostas", new { nomeCliente = "", valor = -1 });

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
        Assert.Equal("application/problem+json", resposta.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Health_check_confirma_conexao_com_o_banco()
    {
        var resposta = await _api.CreateClient().GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
    }

    private async Task<HttpClient> ClienteAsync(bool gestor = false)
    {
        var client = _api.CreateClient();
        var resposta = await client.PostAsync($"/api/dev/token?gestor={gestor}", null);
        resposta.EnsureSuccessStatusCode();
        var token = (await resposta.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("access_token").GetString();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }
}
