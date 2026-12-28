using BuildMore.Application.Exceptions;
using BuildMore.Application.Models;
using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace BuildMore.WebAPI.OpenApi;

/// <summary>
/// Adds the types no endpoint names but the frontend receives: the code of a refused request, and what the live connection
/// sends. Their TypeScript types are then generated like all the others.
/// </summary>
public class ExtraSchemasFilter : IDocumentFilter
{
    public void Apply(OpenApiDocument swaggerDoc, DocumentFilterContext context)
    {
        context.SchemaGenerator.GenerateSchema(typeof(ErrorCode), context.SchemaRepository);
        context.SchemaGenerator.GenerateSchema(typeof(DataChange), context.SchemaRepository);
    }
}
