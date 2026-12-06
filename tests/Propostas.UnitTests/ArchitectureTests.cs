using System.Reflection;
using Propostas.Application.Propostas;
using Propostas.Domain;
using Propostas.Infrastructure.Persistence;

namespace Propostas.UnitTests;

/// <summary>
/// Protege a regra de dependência da Clean Architecture: as camadas internas
/// nunca dependem das externas (nem de EF Core / ASP.NET).
/// </summary>
public sealed class ArchitectureTests
{
    private static readonly Assembly Domain = typeof(Proposta).Assembly;
    private static readonly Assembly Application = typeof(PropostaService).Assembly;
    private static readonly Assembly Infrastructure = typeof(AppDbContext).Assembly;

    private static string[] Referencias(Assembly assembly) =>
        assembly.GetReferencedAssemblies().Select(a => a.Name!).ToArray();

    [Fact]
    public void Domain_nao_depende_de_nenhuma_outra_camada_nem_de_frameworks()
    {
        var referencias = Referencias(Domain);

        Assert.DoesNotContain(referencias, r => r.StartsWith("Propostas.", StringComparison.Ordinal));
        Assert.DoesNotContain(referencias, r => r.StartsWith("Microsoft.EntityFrameworkCore", StringComparison.Ordinal));
        Assert.DoesNotContain(referencias, r => r.StartsWith("Microsoft.AspNetCore", StringComparison.Ordinal));
    }

    [Fact]
    public void Application_depende_apenas_do_Domain_e_nao_conhece_EF_nem_HTTP()
    {
        var referencias = Referencias(Application);

        Assert.Contains(Domain.GetName().Name, referencias);
        Assert.DoesNotContain(Infrastructure.GetName().Name, referencias);
        Assert.DoesNotContain("Propostas.Api", referencias);
        Assert.DoesNotContain(referencias, r => r.StartsWith("Microsoft.EntityFrameworkCore", StringComparison.Ordinal));
        Assert.DoesNotContain(referencias, r => r.StartsWith("Microsoft.AspNetCore", StringComparison.Ordinal));
    }

    [Fact]
    public void Infrastructure_nao_depende_da_Api()
    {
        Assert.DoesNotContain("Propostas.Api", Referencias(Infrastructure));
    }
}
