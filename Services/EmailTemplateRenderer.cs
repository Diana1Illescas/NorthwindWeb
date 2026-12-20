using System.Net;

namespace NorthwindWeb.Services;

public interface IEmailTemplateRenderer
{
    Task<string> RenderAsync(string templateName, IDictionary<string, string?> values);
}

public sealed class EmailTemplateRenderer : IEmailTemplateRenderer
{
    private readonly string _templatesPath;

    public EmailTemplateRenderer(IWebHostEnvironment env)
        => _templatesPath = Path.Combine(env.ContentRootPath, "Templates");

    public async Task<string> RenderAsync(
        string templateName, IDictionary<string, string?> values)
    {
        var path = Path.Combine(_templatesPath, templateName);
        var html = await File.ReadAllTextAsync(path);

        foreach (var (key, value) in values)
            html = html.Replace("{{" + key + "}}",
                WebUtility.HtmlEncode(value ?? string.Empty));

        return html;
    }
}