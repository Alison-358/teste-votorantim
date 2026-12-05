using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Propostas.Application.Abstractions;
using Propostas.Infrastructure.Persistence;
using Propostas.Infrastructure.Repositories;

namespace Propostas.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, string connectionString)
    {
        services.AddDbContext<AppDbContext>(options =>
            options.UseSqlServer(connectionString, sql => sql.EnableRetryOnFailure()));

        services.AddScoped<IPropostaRepository, PropostaRepository>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        return services;
    }
}
