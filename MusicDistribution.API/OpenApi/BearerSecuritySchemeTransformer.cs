using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace MusicDistribution.API.OpenApi;

/// <summary>
/// Declares the bearer scheme on the generated document. Without it the
/// document describes endpoints that return 401 without ever saying a token
/// is involved, and API clients generated from it have no way to send one.
/// </summary>
public class BearerSecuritySchemeTransformer : IOpenApiDocumentTransformer
{
    public Task TransformAsync(
        OpenApiDocument document,
        OpenApiDocumentTransformerContext context,
        CancellationToken cancellationToken)
    {
        document.Components ??= new OpenApiComponents();

        document.Components.SecuritySchemes ??=
            new Dictionary<string, IOpenApiSecurityScheme>();

        document.Components.SecuritySchemes["Bearer"] = new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
            In = ParameterLocation.Header,
            Description =
                "Paste the token from POST /api/auth/login. " +
                "Writes additionally require the Admin role."
        };

        return Task.CompletedTask;
    }
}
