using Scriban;
using Scriban.Runtime;

namespace FinBeat.Notify.Consumer.Common.Services;

internal sealed class TemplateService : ITemplateService
{
    private readonly TemplateCache _templateCache = new();

    public async Task<string> RenderAsync(string templateBody, Dictionary<string, string> templateParameters)
    {
        var template = _templateCache.GetOrSetTemplate(templateBody);
        var model = new ScriptObject();

        foreach (var (key, value) in templateParameters)
            model.Add(key, value);

        var context = new TemplateContext();
        context.PushGlobal(model);

        return await template.RenderAsync(context);
    }
}
