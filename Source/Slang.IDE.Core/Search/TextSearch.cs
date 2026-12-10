#nullable enable
using System.Text.RegularExpressions;

namespace Slang.IDE.Core.Search
{
    public sealed record SearchOptions(bool MatchCase = false, bool WholeWord = false, bool UseRegex = false);

    /// <summary>One match; knows how to build its replacement text (with $1 groups in regex mode).</summary>
    public sealed class SearchHit
    {
        private readonly Match _match;
        private readonly bool _regex;

        internal SearchHit(Match match, bool regex)
        {
            _match = match;
            _regex = regex;
        }

        public int Start => _match.Index;
        public int Length => _match.Length;
        public int End => _match.Index + _match.Length;

        public string ReplacementFor(string replacement) => _regex ? _match.Result(replacement) : replacement;
    }

    /// <summary>Find and replace on plain text. UI independent, so every editor front end shares it.</summary>
    public static class TextSearch
    {
        /// <summary>Builds the matcher. Throws <see cref="ArgumentException"/> when a regular expression is invalid.</summary>
        public static Regex Build(string pattern, SearchOptions options)
        {
            var body = options.UseRegex ? pattern : Regex.Escape(pattern);
            if (options.WholeWord)
            {
                body = $@"(?<!\w)(?:{body})(?!\w)";
            }

            var flags = RegexOptions.CultureInvariant | RegexOptions.Multiline;
            if (!options.MatchCase)
            {
                flags |= RegexOptions.IgnoreCase;
            }

            return new Regex(body, flags, TimeSpan.FromSeconds(2));
        }

        /// <summary>First match that starts at or after <paramref name="start"/>; wraps to the top when asked.</summary>
        public static SearchHit? FindNext(string text, string pattern, SearchOptions options, int start, bool wrap = true)
        {
            if (string.IsNullOrEmpty(pattern))
            {
                return null;
            }

            var regex = Build(pattern, options);
            start = Math.Clamp(start, 0, text.Length);

            var hit = NextNonEmpty(regex, text, start);
            if (hit is null && wrap && start > 0)
            {
                hit = NextNonEmpty(regex, text, 0);
            }

            return hit is null ? null : new SearchHit(hit, options.UseRegex);
        }

        /// <summary>Last match that ends at or before <paramref name="end"/>; wraps to the bottom when asked.</summary>
        public static SearchHit? FindPrevious(string text, string pattern, SearchOptions options, int end, bool wrap = true)
        {
            if (string.IsNullOrEmpty(pattern))
            {
                return null;
            }

            var regex = Build(pattern, options);
            Match? before = null;
            Match? last = null;

            foreach (Match m in regex.Matches(text))
            {
                if (m.Length == 0)
                {
                    continue;
                }

                last = m;
                if (m.Index + m.Length <= end)
                {
                    before = m;
                }
            }

            var hit = before ?? (wrap ? last : null);
            return hit is null ? null : new SearchHit(hit, options.UseRegex);
        }

        /// <summary>Every non-empty match, in document order.</summary>
        public static IReadOnlyList<SearchHit> FindAll(string text, string pattern, SearchOptions options)
        {
            if (string.IsNullOrEmpty(pattern))
            {
                return Array.Empty<SearchHit>();
            }

            return Build(pattern, options).Matches(text)
                .Where(m => m.Length > 0)
                .Select(m => new SearchHit(m, options.UseRegex))
                .ToList();
        }

        public static int Count(string text, string pattern, SearchOptions options)
        {
            if (string.IsNullOrEmpty(pattern))
            {
                return 0;
            }

            return Build(pattern, options).Matches(text).Count(m => m.Length > 0);
        }

        public static (string Text, int Count) ReplaceAll(string text, string pattern, string replacement, SearchOptions options)
        {
            if (string.IsNullOrEmpty(pattern))
            {
                return (text, 0);
            }

            var regex = Build(pattern, options);
            var count = 0;
            var result = regex.Replace(text, m =>
            {
                if (m.Length == 0)
                {
                    return m.Value;
                }

                count++;
                return options.UseRegex ? m.Result(replacement) : replacement;
            });

            return (result, count);
        }

        private static Match? NextNonEmpty(Regex regex, string text, int start)
        {
            var m = regex.Match(text, start);
            while (m.Success && m.Length == 0)
            {
                m = m.NextMatch();
            }

            return m.Success ? m : null;
        }
    }
}
