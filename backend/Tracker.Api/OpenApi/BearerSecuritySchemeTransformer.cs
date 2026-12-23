using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace Tracker.Api.OpenApi;

/// <summary>
/// Adds HTTP Bearer (JWT) security scheme metadata to the OpenAPI v1 document so Swagger UI
/// provides an Authorize button that sends Authorization: Bearer {token} on protected routes.
/// </summary>
public sealed class BearerSecuritySchemeTransformer : IOpenApiDocumentTransformer
{
    public const string SchemeName = "Bearer";

    public Task TransformAsync(
        OpenApiDocument document,
        OpenApiDocumentTransformerContext context,
        CancellationToken cancellationToken)
    {
        document.Info.Title = "Tenant Issue Tracker API";
        document.Info.Version = "v1";
        document.Info.Description =
            "Multi-tenant issue tracker with strict EF Core tenant isolation, JWT RBAC, and append-only audit logging.";

        document.Components ??= new OpenApiComponents();
        document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
        document.Components.SecuritySchemes[SchemeName] = new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            In = ParameterLocation.Header,
            BearerFormat = "JWT",
            Description = "Paste the JWT returned by POST /api/auth/login."
        };

        var bearerRequirement = new OpenApiSecurityRequirement
        {
            [new OpenApiSecuritySchemeReference(SchemeName, document)] = []
        };

        foreach (var (path, pathItem) in document.Paths)
        {
            if (path.Equals("/api/auth/login", StringComparison.OrdinalIgnoreCase) || pathItem.Operations is null)
            {
                continue;
            }

            foreach (var operation in pathItem.Operations.Values)
            {
                operation.Security ??= [];
                operation.Security.Add(bearerRequirement);
            }
        }

        return Task.CompletedTask;
    }
}
