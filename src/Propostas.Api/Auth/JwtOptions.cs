using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace Propostas.Api.Auth;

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
