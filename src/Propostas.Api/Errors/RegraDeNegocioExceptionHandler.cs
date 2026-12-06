using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Propostas.Domain;

namespace Propostas.Api.Errors;

/// <summary>
/// Rede de segurança: se uma invariante do domínio for violada sem ter sido barrada antes,
/// responde 422 com ProblemDetails em vez de 500.
/// </summary>
public sealed class RegraDeNegocioExceptionHandler(IProblemDetailsService problemDetails) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken ct)
    {
        if (exception is not RegraDeNegocioException regra)
            return false;

        context.Response.StatusCode = StatusCodes.Status422UnprocessableEntity;

        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = context,
            Exception = exception,
            ProblemDetails = new ProblemDetails
            {
                Status = StatusCodes.Status422UnprocessableEntity,
                Title = "Regra de negócio violada",
                Detail = regra.Message
            }
        });
    }
}
