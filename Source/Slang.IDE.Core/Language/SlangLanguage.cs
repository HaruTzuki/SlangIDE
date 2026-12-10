namespace Slang.IDE.Core.Language
{
    /// <summary>The words of the Slang language, shared by every editor front end.</summary>
    public static class SlangLanguage
    {
        public static readonly IReadOnlyList<string> Keywords = new[]
        {
            "fn", "null", "int", "string", "bool", "float", "double", "return", "if", "for", "foreach",
            "while", "do", "else", "var", "struct", "class", "truth", "lie"
        };

        public static readonly IReadOnlyList<string> SystemFunctions = new[]
        {
            "printer", "first", "last", "rest", "push", "array", "randPick", "sort", "len", "Atoi", "randInt"
        };
    }
}
