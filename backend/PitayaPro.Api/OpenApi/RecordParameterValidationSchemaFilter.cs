using System.ComponentModel.DataAnnotations;
using System.Globalization;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace PitayaPro.Api.OpenApi;

/// <summary>
/// Positional records (e.g. <c>UpsertPlantRequest</c>) put their validation attributes on the
/// constructor parameters - that's where MVC reads them from. Swashbuckle 6.9 only looks at
/// properties, so without this filter openapi.json would leave out rules the API really enforces.
/// Documentation only: this does not change what the API accepts.
/// </summary>
public sealed class RecordParameterValidationSchemaFilter : ISchemaFilter
{
    public void Apply(OpenApiSchema schema, SchemaFilterContext context)
    {
        if (schema.Properties is not { Count: > 0 })
        {
            return;
        }

        // Swashbuckle 6.9 also ignores [AllowedValues] (newer than it), so list those values as an enum.
        foreach (var member in context.Type.GetProperties())
        {
            if (member.GetCustomAttributes(typeof(AllowedValuesAttribute), inherit: true).FirstOrDefault() is not AllowedValuesAttribute allowed)
            {
                continue;
            }

            var (_, property) = schema.Properties
                .FirstOrDefault(p => string.Equals(p.Key, member.Name, StringComparison.OrdinalIgnoreCase));
            if (property is null)
            {
                continue;
            }

            property.Enum = allowed.Values
                .OfType<string>()
                .Select(v => (Microsoft.OpenApi.Any.IOpenApiAny)new Microsoft.OpenApi.Any.OpenApiString(v))
                .ToList();
        }

        foreach (var parameter in context.Type.GetConstructors().SelectMany(c => c.GetParameters()))
        {
            var (name, property) = schema.Properties
                .FirstOrDefault(p => string.Equals(p.Key, parameter.Name, StringComparison.OrdinalIgnoreCase));
            if (property is null)
            {
                continue;
            }

            foreach (var attribute in parameter.GetCustomAttributes(inherit: true))
            {
                switch (attribute)
                {
                    case RequiredAttribute:
                        schema.Required.Add(name);
                        property.Nullable = false;
                        break;
                    case MaxLengthAttribute maxLength:
                        property.MaxLength = maxLength.Length;
                        break;
                    case MinLengthAttribute minLength:
                        property.MinLength = minLength.Length;
                        break;
                    case RangeAttribute range:
                        property.Minimum = Convert.ToDecimal(range.Minimum, CultureInfo.InvariantCulture);
                        property.Maximum = Convert.ToDecimal(range.Maximum, CultureInfo.InvariantCulture);
                        break;
                }
            }
        }
    }
}
