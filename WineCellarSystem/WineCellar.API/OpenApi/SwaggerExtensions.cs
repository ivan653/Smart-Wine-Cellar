using System.Reflection;
using System.Xml.Linq;
using Microsoft.AspNetCore.Mvc.ApiExplorer;
using Microsoft.AspNetCore.Mvc.Controllers;

namespace WineCellar.API.OpenApi;

public static class SwaggerExtensions
{
    public static IServiceCollection AddWineCellarSwagger(this IServiceCollection services)
    {
        services.AddEndpointsApiExplorer();
        return services;
    }

    public static WebApplication UseWineCellarSwagger(this WebApplication app)
    {
        var xmlComments = LoadXmlComments();

        app.MapGet("/swagger/v1/swagger.json", (IApiDescriptionGroupCollectionProvider apiExplorer) =>
        {
            var paths = new Dictionary<string, Dictionary<string, object?>>();

            foreach (var group in apiExplorer.ApiDescriptionGroups.Items)
            {
                foreach (var desc in group.Items)
                {
                    var rawPath = "/" + (desc.RelativePath ?? string.Empty).TrimStart('/');
                    var normalizedPath = System.Text.RegularExpressions.Regex.Replace(rawPath, @"\{([^}:]+):[^}]+\}", "{$1}");
                    var method = (desc.HttpMethod ?? "GET").ToLowerInvariant();

                    if (!paths.TryGetValue(normalizedPath, out var operations))
                    {
                        operations = new Dictionary<string, object?>();
                        paths[normalizedPath] = operations;
                    }

                    string tag = "Devices";
                    string? summary = null;
                    var paramDocs = new Dictionary<string, string>();
                    string? returnsDoc = null;

                    if (desc.ActionDescriptor is ControllerActionDescriptor cad)
                    {
                        tag = cad.ControllerName;
                        var memberKey = BuildXmlMemberKey(cad.MethodInfo);
                        if (xmlComments.TryGetValue(memberKey, out var docEntry))
                        {
                            summary = docEntry.Summary;
                            paramDocs = docEntry.Params;
                            returnsDoc = docEntry.Returns;
                        }
                    }

                    var parameters = new List<object>();
                    object? requestBody = null;

                    foreach (var param in desc.ParameterDescriptions)
                    {
                        var sourceId = param.Source?.Id ?? string.Empty;
                        if (sourceId.Equals("Body", StringComparison.OrdinalIgnoreCase))
                        {
                            var schemaRef = GetSchemaForType(param.Type);
                            requestBody = new
                            {
                                required = true,
                                description = paramDocs.GetValueOrDefault(param.Name),
                                content = new Dictionary<string, object>
                                {
                                    ["application/json"] = new { schema = schemaRef }
                                }
                            };
                        }
                        else if (sourceId.Equals("Path", StringComparison.OrdinalIgnoreCase) ||
                                 sourceId.Equals("Query", StringComparison.OrdinalIgnoreCase))
                        {
                            parameters.Add(new
                            {
                                name = param.Name,
                                @in = sourceId.ToLowerInvariant(),
                                required = sourceId.Equals("Path", StringComparison.OrdinalIgnoreCase) || param.IsRequired,
                                description = paramDocs.GetValueOrDefault(param.Name),
                                schema = GetPrimitiveSchema(param.Type)
                            });
                        }
                    }

                    var responses = new Dictionary<string, object>();
                    foreach (var resp in desc.SupportedResponseTypes)
                    {
                        var code = resp.StatusCode.ToString();
                        var respDesc = code switch
                        {
                            "200" => returnsDoc ?? "Успішне виконання запиту (OK)",
                            "201" => returnsDoc ?? "Ресурс успішно створено (Created)",
                            "204" => returnsDoc ?? "Успішно виконано без тіла відповіді (No Content)",
                            "400" => "Помилка валідації вхідних даних (Bad Request)",
                            "404" => "Ресурс не знайдено (Not Found)",
                            _ => "Відповідь сервера"
                        };

                        if (resp.Type is not null && resp.Type != typeof(void) && resp.StatusCode != 204 && resp.StatusCode != 404)
                        {
                            responses[code] = new
                            {
                                description = respDesc,
                                content = new Dictionary<string, object>
                                {
                                    ["application/json"] = new { schema = GetSchemaForType(resp.Type) }
                                }
                            };
                        }
                        else
                        {
                            responses[code] = new { description = respDesc };
                        }
                    }

                    if (responses.Count == 0)
                    {
                        responses["200"] = new { description = returnsDoc ?? "OK" };
                    }

                    var op = new Dictionary<string, object?>
                    {
                        ["tags"] = new[] { tag },
                        ["summary"] = summary,
                        ["parameters"] = parameters,
                        ["responses"] = responses
                    };

                    if (requestBody is not null)
                    {
                        op["requestBody"] = requestBody;
                    }

                    operations[method] = op;
                }
            }

            var openApiDoc = new
            {
                openapi = "3.0.1",
                info = new
                {
                    title = "WineCellar.API — Система «Винний погріб»",
                    version = "v1",
                    description = "RESTful Web API для моніторингу мікроклімату та керування обладнанням винного погребу (CRUD, валідація, XML-документація)."
                },
                paths,
                components = new
                {
                    schemas = BuildComponentSchemas()
                }
            };

            return Results.Json(openApiDoc);
        }).ExcludeFromDescription();

        app.MapGet("/swagger", () => Results.Redirect("/swagger/index.html")).ExcludeFromDescription();

        app.MapGet("/swagger/index.html", () =>
        {
            const string html = """
            <!DOCTYPE html>
            <html lang="uk">
            <head>
              <meta charset="utf-8" />
              <meta name="viewport" content="width=device-width, initial-scale=1" />
              <title>Swagger UI — WineCellar.API</title>
              <link rel="stylesheet" href="https://unpkg.com/swagger-ui-dist@5/swagger-ui.css" />
              <style>
                body { margin: 0; background: #fafafa; }
              </style>
            </head>
            <body>
              <div id="swagger-ui"></div>
              <script src="https://unpkg.com/swagger-ui-dist@5/swagger-ui-bundle.js"></script>
              <script src="https://unpkg.com/swagger-ui-dist@5/swagger-ui-standalone-preset.js"></script>
              <script>
                window.onload = function () {
                  window.ui = SwaggerUIBundle({
                    url: "/swagger/v1/swagger.json",
                    dom_id: "#swagger-ui",
                    deepLinking: true,
                    presets: [
                      SwaggerUIBundle.presets.apis,
                      SwaggerUIStandalonePreset
                    ],
                    layout: "StandaloneLayout"
                  });
                };
              </script>
            </body>
            </html>
            """;
            return Results.Content(html, "text/html; charset=utf-8");
        }).ExcludeFromDescription();

        return app;
    }

    private static object GetPrimitiveSchema(Type? type)
    {
        var t = Nullable.GetUnderlyingType(type ?? typeof(string)) ?? (type ?? typeof(string));
        if (t == typeof(Guid))
            return new { type = "string", format = "uuid" };
        if (t == typeof(bool))
            return new { type = "boolean" };
        if (t == typeof(int) || t == typeof(long))
            return new { type = "integer" };
        return new { type = "string" };
    }

    private static object GetSchemaForType(Type? type)
    {
        if (type is null)
            return new { type = "object" };

        if (type.IsGenericType && typeof(System.Collections.IEnumerable).IsAssignableFrom(type) && type != typeof(string))
        {
            var itemType = type.GetGenericArguments()[0];
            return new
            {
                type = "array",
                items = GetSchemaForType(itemType)
            };
        }

        var name = type.Name;
        if (name is "DeviceDto" or "CreateDeviceRequest" or "UpdateDeviceRequest" or "SetDeviceStatusRequest" or "DeviceType")
        {
            return new Dictionary<string, string> { ["$ref"] = $"#/components/schemas/{name}" };
        }

        return GetPrimitiveSchema(type);
    }

    private static Dictionary<string, object> BuildComponentSchemas()
    {
        return new Dictionary<string, object>
        {
            ["DeviceType"] = new
            {
                type = "string",
                @enum = new[] { "Sensor", "Actuator" },
                description = "Тип обладнання винного погребу: Sensor (датчик) або Actuator (виконавчий пристрій)."
            },
            ["DeviceDto"] = new
            {
                type = "object",
                properties = new Dictionary<string, object>
                {
                    ["id"] = new { type = "string", format = "uuid" },
                    ["name"] = new { type = "string", example = "Кліматична установка охолодження" },
                    ["type"] = new { type = "string", example = "Actuator" },
                    ["isEnabled"] = new { type = "boolean", example = true }
                }
            },
            ["CreateDeviceRequest"] = new
            {
                type = "object",
                required = new[] { "name", "type" },
                properties = new Dictionary<string, object>
                {
                    ["name"] = new { type = "string", minLength = 1, maxLength = 100, example = "Зволожувач зали витримки" },
                    ["type"] = new Dictionary<string, string> { ["$ref"] = "#/components/schemas/DeviceType" },
                    ["temperature"] = new { type = "number", nullable = true, minimum = -50, maximum = 100, example = 12.5 },
                    ["humidity"] = new { type = "number", nullable = true, minimum = 0, maximum = 100, example = 70.0 }
                }
            },
            ["UpdateDeviceRequest"] = new
            {
                type = "object",
                required = new[] { "name", "type" },
                properties = new Dictionary<string, object>
                {
                    ["name"] = new { type = "string", minLength = 1, maxLength = 100, example = "Кліматична установка основної зали" },
                    ["type"] = new Dictionary<string, string> { ["$ref"] = "#/components/schemas/DeviceType" },
                    ["temperature"] = new { type = "number", nullable = true, minimum = -50, maximum = 100, example = 12.0 },
                    ["humidity"] = new { type = "number", nullable = true, minimum = 0, maximum = 100, example = 68.0 }
                }
            },
            ["SetDeviceStatusRequest"] = new
            {
                type = "object",
                required = new[] { "status" },
                properties = new Dictionary<string, object>
                {
                    ["status"] = new { type = "string", @enum = new[] { "Online", "Offline", "Maintenance" }, example = "Online" }
                }
            }
        };
    }

    private static string BuildXmlMemberKey(MethodInfo method)
    {
        var typeName = method.DeclaringType?.FullName;
        var parameters = method.GetParameters();
        if (parameters.Length == 0)
        {
            return $"M:{typeName}.{method.Name}";
        }

        var paramTypes = string.Join(",", parameters.Select(p => FormatXmlTypeName(p.ParameterType)));
        return $"M:{typeName}.{method.Name}({paramTypes})";
    }

    private static string FormatXmlTypeName(Type type)
    {
        if (type.IsGenericType)
        {
            var genericDefName = type.GetGenericTypeDefinition().FullName!;
            var tickIndex = genericDefName.IndexOf('`');
            if (tickIndex > 0)
            {
                genericDefName = genericDefName[..tickIndex];
            }

            var args = string.Join(",", type.GetGenericArguments().Select(FormatXmlTypeName));
            return $"{genericDefName}{{{args}}}";
        }

        return type.FullName ?? type.Name;
    }

    private sealed record XmlDocEntry(string? Summary, Dictionary<string, string> Params, string? Returns);

    private static Dictionary<string, XmlDocEntry> LoadXmlComments()
    {
        var result = new Dictionary<string, XmlDocEntry>(StringComparer.Ordinal);
        var xmlFile = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
        var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);

        if (!File.Exists(xmlPath))
        {
            return result;
        }

        var xdoc = XDocument.Load(xmlPath);
        foreach (var member in xdoc.Descendants("member"))
        {
            var name = member.Attribute("name")?.Value;
            if (string.IsNullOrWhiteSpace(name))
            {
                continue;
            }

            var summary = member.Element("summary")?.Value.Trim();
            var returns = member.Element("returns")?.Value.Trim();
            var prms = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            foreach (var p in member.Elements("param"))
            {
                var pName = p.Attribute("name")?.Value;
                if (!string.IsNullOrWhiteSpace(pName))
                {
                    prms[pName] = p.Value.Trim();
                }
            }

            result[name] = new XmlDocEntry(summary, prms, returns);
        }

        return result;
    }
}
