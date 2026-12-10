using System.Reflection;
using Newtonsoft.Json;

namespace Slang.IDE.Core.Projects
{
    /// <summary>
    /// Project templates shipped with the IDE (embedded JSON resources, same on every OS).
    /// </summary>
    public static class TemplateCatalog
    {
        public static IReadOnlyList<Templates> GetAll()
        {
            var assembly = typeof(TemplateCatalog).Assembly;
            var list = new List<Templates>();

            foreach (var resource in assembly.GetManifestResourceNames()
                         .Where(n => n.Contains(".Templates.", StringComparison.Ordinal) && n.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
                         .OrderBy(n => n, StringComparer.Ordinal))
            {
                using var stream = assembly.GetManifestResourceStream(resource)!;
                using var reader = new StreamReader(stream);
                var template = JsonConvert.DeserializeObject<Templates>(reader.ReadToEnd());
                if (template != null && !string.IsNullOrWhiteSpace(template.Name))
                {
                    list.Add(template);
                }
            }

            return list;
        }
    }
}
