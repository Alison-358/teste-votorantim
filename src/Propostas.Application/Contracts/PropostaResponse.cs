using Propostas.Domain;

namespace Propostas.Application.Contracts;

// A API não expõe a entidade de domínio diretamente: responde com este DTO.
public sealed record PropostaResponse(
    int Id,
    string NomeCliente,
    decimal Valor,
    StatusProposta Status,
    DateTime DataCriacao,
    DateTime? DataAtualizacao,
    int Versao)
{
    public static PropostaResponse De(Proposta p) =>
        new(p.Id, p.NomeCliente, p.Valor, p.Status, p.DataCriacao, p.DataAtualizacao, p.Versao);
}
