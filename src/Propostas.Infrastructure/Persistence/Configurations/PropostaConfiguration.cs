using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Propostas.Domain;

namespace Propostas.Infrastructure.Persistence.Configurations;

/// <summary>Mapeamento da entidade (fora do domínio, que permanece livre de atributos de ORM).</summary>
internal sealed class PropostaConfiguration : IEntityTypeConfiguration<Proposta>
{
    public void Configure(EntityTypeBuilder<Proposta> proposta)
    {
        proposta.ToTable("Propostas");
        proposta.HasKey(p => p.Id);

        proposta.Property(p => p.NomeCliente)
            .HasMaxLength(Proposta.TamanhoMaximoNome)
            .IsRequired();

        proposta.Property(p => p.Valor)
            .HasPrecision(18, 2);

        proposta.Property(p => p.Status)
            .HasConversion<string>()
            .HasMaxLength(20);

        proposta.Property(p => p.Versao)
            .IsConcurrencyToken();

        // Índices que suportam os filtros e a ordenação da listagem.
        proposta.HasIndex(p => p.DataCriacao);
        proposta.HasIndex(p => p.NomeCliente);
    }
}
