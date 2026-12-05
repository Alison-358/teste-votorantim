using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Propostas.Api.Auth;

public static class Papeis
{
    public const string Comercial = "comercial";
    public const string Gestor = "comercial-gestor";
}

public static class Politicas
{
    public const string PodeExcluirPropostas = nameof(PodeExcluirPropostas);
}

public sealed class JwtOptions
{
    public const string Secao = "Jwt";

    public string Issuer { get; init; } = string.Empty;
    public string Audience { get; init; } = string.Empty;

    /// <summary>Chave HMAC (mín. 32 bytes). Vem de variável de ambiente/secret, nunca do código.</summary>
    public string Key { get; init; } = string.Empty;

    public SymmetricSecurityKey ChaveDeAssinatura()
    {
        var bytes = Encoding.UTF8.GetBytes(Key);
        if (bytes.Length < 32)
            throw new InvalidOperationException("Configure Jwt:Key (variável Jwt__Key) com pelo menos 32 caracteres.");
        return new SymmetricSecurityKey(bytes);
    }
}

public static class AutenticacaoExtensions
{
    public static IServiceCollection AddAutenticacaoJwt(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<JwtOptions>(configuration.GetSection(JwtOptions.Secao));

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();

        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IOptions<JwtOptions>>((bearer, jwt) =>
            {
                // Mantém os nomes curtos das claims ("role", "name"). Sem isso o handler
                // renomeia para os URIs de ClaimTypes e RoleClaimType = "role" nunca casa (403).
                bearer.MapInboundClaims = false;
                bearer.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidIssuer = jwt.Value.Issuer,
                    ValidAudience = jwt.Value.Audience,
                    IssuerSigningKey = jwt.Value.ChaveDeAssinatura(),
                    NameClaimType = "name",
                    RoleClaimType = "role",
                    ClockSkew = TimeSpan.FromSeconds(30)
                };
            });

        services.AddAuthorizationBuilder()
            .AddPolicy(Politicas.PodeExcluirPropostas, p => p.RequireRole(Papeis.Gestor));

        return services;
    }

    /// <summary>
    /// Emissor de token SOMENTE para desenvolvimento/avaliação. Em produção o token vem do
    /// provedor de identidade corporativo (Entra ID, Keycloak etc.).
    /// </summary>
    public static void MapTokenDeDesenvolvimento(this WebApplication app)
    {
        app.MapPost("/api/dev/token", (bool? gestor, IOptions<JwtOptions> jwt, TimeProvider relogio) =>
            {
                string[] papeis = gestor == true ? [Papeis.Comercial, Papeis.Gestor] : [Papeis.Comercial];
                var agora = relogio.GetUtcNow().UtcDateTime;

                var token = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
                {
                    Issuer = jwt.Value.Issuer,
                    Audience = jwt.Value.Audience,
                    IssuedAt = agora,
                    NotBefore = agora,
                    Expires = agora.AddHours(1),
                    Claims = new Dictionary<string, object>
                    {
                        ["sub"] = "avaliador",
                        ["name"] = "Avaliador",
                        ["role"] = papeis
                    },
                    SigningCredentials = new SigningCredentials(jwt.Value.ChaveDeAssinatura(), SecurityAlgorithms.HmacSha256)
                });

                return Results.Ok(new { access_token = token, token_type = "Bearer", expires_in = 3600, papeis });
            })
            .AllowAnonymous()
            .WithTags("Desenvolvimento")
            .WithSummary("Gera um JWT de teste (?gestor=true inclui permissão de exclusão).");
    }
}
