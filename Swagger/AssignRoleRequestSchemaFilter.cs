using BackendChallenge.Api.Models.Constants;
using BackendChallenge.Api.Models.Dtos.Roles;
using Microsoft.OpenApi.Any;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace BackendChallenge.Api.Swagger;

public class AssignRoleRequestSchemaFilter : ISchemaFilter
{
    public void Apply(OpenApiSchema schema, SchemaFilterContext context)
    {
        if (context.Type != typeof(AssignRoleRequest) ||
            !schema.Properties.TryGetValue("roleName", out var roleNameSchema))
        {
            return;
        }

        roleNameSchema.Type = "string";
        roleNameSchema.Enum = RoleNames.All
            .Select(roleName => new OpenApiString(roleName))
            .Cast<IOpenApiAny>()
            .ToList();
    }
}
