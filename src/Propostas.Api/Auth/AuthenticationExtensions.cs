using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Propostas.Api.Auth;

public static class AuthenticationExtensions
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
            .AddPolicy(Policies.PodeExcluirPropostas, p => p.RequireRole(Roles.Gestor));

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
                string[] papeis = gestor == true ? [Roles.Comercial, Roles.Gestor] : [Roles.Comercial];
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
