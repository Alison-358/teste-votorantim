using Microsoft.Extensions.DependencyInjection;
using Propostas.Application.Propostas;

namespace Propostas.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddSingleton(TimeProvider.System);
        services.AddScoped<IPropostaService, PropostaService>();
        return services;
    }
}
