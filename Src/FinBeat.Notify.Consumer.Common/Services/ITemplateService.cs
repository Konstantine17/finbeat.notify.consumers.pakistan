namespace FinBeat.Notify.Consumer.Common.Services;

/// <summary>
/// Provides functionality to render templates with parameters.
/// </summary>
public interface ITemplateService
{
    /// <summary>
    /// Renders a template with the provided parameters.
    /// </summary>
    /// <param name="templateBody">The template body to render</param>
    /// <param name="templateParameters">The parameters to use for rendering the template</param>
    /// <returns></returns>
    public Task<string> RenderAsync(string templateBody, Dictionary<string, string> templateParameters);
}
