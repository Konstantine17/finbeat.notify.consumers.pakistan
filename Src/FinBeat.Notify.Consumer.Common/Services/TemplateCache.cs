using Scriban;

namespace FinBeat.Notify.Consumer.Common.Services;

// Todo: Concept: Caching templates to avoid parsing the same template multiple times
internal class TemplateCache
{
    private readonly Dictionary<long, TemplateCacheEntity> _templateCache = new();
    private readonly TimeSpan _cacheExpiration = TimeSpan.FromMinutes(5);
    private readonly Lock _templateCacheLock = new();

    public class TemplateCacheEntity(DateTime ExpiresAt, Template Template)
    {
        public DateTime ExpiresAt { get; set; } = ExpiresAt;
        public Template Template { get; set; } = Template;
    }
    
    public Template GetOrSetTemplate(string templateBody)
    {
        CleanupCache();
        lock (_templateCacheLock)
        {
            var templateHash = templateBody.GetHashCode();
            if (_templateCache.TryGetValue(templateHash, out var cachedTemplate))
            {
                cachedTemplate.ExpiresAt = DateTime.UtcNow + _cacheExpiration; // Reset expiration time
                return cachedTemplate.Template;
            }

            // creating new template and caching it
            var template = Template.Parse(templateBody);
            _templateCache[templateHash] = new TemplateCacheEntity(DateTime.UtcNow + _cacheExpiration, template);
            return template;
        }
    }

    private void CleanupCache()
    {
        // Prevent double cleanup if multiple threads call this method simultaneously
        if (!_templateCacheLock.TryEnter()) return;
        try
        {
            var now = DateTime.UtcNow;
            var expiredKeys = _templateCache
                .Where(kvp => kvp.Value.ExpiresAt < now)
                .Select(kvp => kvp.Key)
                .ToList();

            foreach (var key in expiredKeys)
            {
                _templateCache.Remove(key);
            }
        }
        finally
        {
            _templateCacheLock.Exit();
        }
    }
}
