namespace Propostas.Domain;

public enum StatusProposta
{
    Rascunho,
    EmAnalise,
    Aprovada,
    Recusada,
    Cancelada
}

/// <summary>
/// Agregado Proposta. O estado só muda pelos métodos de domínio, que garantem as invariantes:
/// Id, status inicial, datas e versão nunca vêm do cliente (evita over-posting).
/// </summary>
public class Proposta
{
    public const int TamanhoMinimoNome = 2;
    public const int TamanhoMaximoNome = 200;

    public int Id { get; private set; }
    public string NomeCliente { get; private set; } = string.Empty;
    public decimal Valor { get; private set; }
    public StatusProposta Status { get; private set; }
    public DateTime DataCriacao { get; private set; }
    public DateTime? DataAtualizacao { get; private set; }

    /// <summary>Token de concorrência otimista: incrementado a cada alteração.</summary>
    public int Versao { get; private set; }

    private Proposta() { } // EF Core

    public static Proposta Criar(string nomeCliente, decimal valor, DateTime agoraUtc)
    {
        var nome = nomeCliente?.Trim() ?? string.Empty;
        if (nome.Length is < TamanhoMinimoNome or > TamanhoMaximoNome)
            throw new RegraDeNegocioException(
                $"O nome do cliente deve ter entre {TamanhoMinimoNome} e {TamanhoMaximoNome} caracteres.");

        GarantirValorPositivo(valor);

        return new Proposta
        {
            NomeCliente = nome,
            Valor = valor,
            Status = StatusProposta.Rascunho,
            DataCriacao = agoraUtc,
            Versao = 1
        };
    }

    /// <summary>Propostas já decididas (aprovada/recusada/cancelada) são imutáveis.</summary>
    public bool PodeSerAlterada => Status is StatusProposta.Rascunho or StatusProposta.EmAnalise;

    public void Atualizar(decimal valor, StatusProposta status, DateTime agoraUtc)
    {
        if (!PodeSerAlterada)
            throw new RegraDeNegocioException($"Propostas com status {Status} não podem ser alteradas.");

        if (!Enum.IsDefined(status))
            throw new RegraDeNegocioException("Status inválido.");

        GarantirValorPositivo(valor);

        Valor = valor;
        Status = status;
        DataAtualizacao = agoraUtc;
        Versao++;
    }

    private static void GarantirValorPositivo(decimal valor)
    {
        if (valor <= 0)
            throw new RegraDeNegocioException("O valor da proposta deve ser maior que zero.");
    }
}
