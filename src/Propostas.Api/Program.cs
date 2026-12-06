using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc.Formatters;
using Microsoft.OpenApi.Models;
using Propostas.Api.Auth;
using Propostas.Api.Errors;
using Propostas.Application;
using Propostas.Infrastructure;
using Propostas.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("Propostas")
    ?? throw new InvalidOperationException("Connection string 'Propostas' não configurada.");

builder.Services
    .AddApplication()
    .AddInfrastructure(connectionString)
    .AddAutenticacaoJwt(builder.Configuration);

builder.Services
    // A API só fala JSON: sem o formatter de texto, o Swagger deixa de oferecer "text/plain".
    .AddControllers(o => o.OutputFormatters.RemoveType<StringOutputFormatter>())
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<RegraDeNegocioExceptionHandler>();
builder.Services.AddHealthChecks().AddDbContextCheck<AppDbContext>();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "Propostas API", Version = "v1" });
    c.IncludeXmlComments(Path.Combine(AppContext.BaseDirectory, "Propostas.Api.xml"));
    c.IncludeXmlComments(Path.Combine(AppContext.BaseDirectory, "Propostas.Application.xml"));

    var bearer = new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        Description = "Gere um token em POST /api/dev/token e cole aqui.",
        Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
    };
    c.AddSecurityDefinition("Bearer", bearer);
    c.AddSecurityRequirement(new OpenApiSecurityRequirement { [bearer] = [] });
});

var app = builder.Build();

app.UseExceptionHandler(); // erros não tratados viram ProblemDetails, sem stack trace para o cliente
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
    app.MapTokenDeDesenvolvimento();
}

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHealthChecks("/health").AllowAnonymous();

if (app.Configuration.GetValue<bool>("Database:AplicarMigrations"))
    await app.Services.AplicarMigrationsAsync(popularDadosExemplo: app.Environment.IsDevelopment());

await app.RunAsync();

public partial class Program;
