using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace Mikaela.Prestamos.Api.Swagger;

public class FixedSecurityRequirement : OpenApiSecurityRequirement
{
    public FixedSecurityRequirement(string schemeId, IEnumerable<string>? scopes = null)
    {
        this[new OpenApiSecuritySchemeReference(schemeId)] = scopes?.ToList() ?? [];
    }

    public override void SerializeAsV3(IOpenApiWriter writer)
    {
        writer.WriteStartObject();
        foreach (var kvp in this)
        {
            var id = kvp.Key.Reference!.Id;
            writer.WritePropertyName(id!);
            writer.WriteStartArray();
            foreach (var scope in kvp.Value)
            {
                if (scope is not null)
                    writer.WriteValue(scope);
            }
            writer.WriteEndArray();
        }
        writer.WriteEndObject();
    }

    public override void SerializeAsV31(IOpenApiWriter writer)
    {
        writer.WriteStartObject();
        foreach (var kvp in this)
        {
            var id = kvp.Key.Reference!.Id;
            writer.WritePropertyName(id!);
            writer.WriteStartArray();
            foreach (var scope in kvp.Value)
            {
                if (scope is not null)
                    writer.WriteValue(scope);
            }
            writer.WriteEndArray();
        }
        writer.WriteEndObject();
    }
}

public class SecurityDocumentFilter : IDocumentFilter
{
    public void Apply(OpenApiDocument document, DocumentFilterContext context)
    {
        document.Security =
        [
            new FixedSecurityRequirement("Bearer")
        ];
    }
}
