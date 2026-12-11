using System.Security;
using System.Text;
using System.Xml;
using AvaloniaEdit.Highlighting;
using AvaloniaEdit.Highlighting.Xshd;
using Slang.IDE.Avalonia.Services;
using Slang.IDE.Core.Language;
using Slang.IDE.Core.Themes;

namespace Slang.IDE.Avalonia.Editor;

/// <summary>Syntax colours of the Slang editor, taken from the theme.</summary>
public static class SlangHighlighting
{
    /// <summary>The definition with the colours of the theme in use; built again when the theme changes.</summary>
    public static IHighlightingDefinition Definition => Load(ThemeService.Current);

    private static IHighlightingDefinition Load(ThemePalette palette)
    {
        var c = palette.Colors;
        var xshd = new StringBuilder();
        xshd.Append($$"""
            <SyntaxDefinition name="Slang" xmlns="http://icsharpcode.net/sharpdevelop/syntaxdefinition/2008">
              <Color name="Comment" foreground="{{c["syntaxComment"]}}" />
              <Color name="String" foreground="{{c["syntaxString"]}}" />
              <Color name="Number" foreground="{{c["syntaxNumber"]}}" />
              <Color name="Keyword" foreground="{{c["syntaxKeyword"]}}" />
              <Color name="Function" foreground="{{c["syntaxFunction"]}}" />
              <Color name="Identifier" foreground="{{c["syntaxIdentifier"]}}" />
              <Color name="Operator" foreground="{{c["syntaxOperator"]}}" />
              <RuleSet>
                <Span color="Comment" begin="//" />
                <Span color="Comment" multiline="true" begin="/\*" end="\*/" />
                <Span color="String">
                  <Begin>"</Begin>
                  <End>"</End>
                  <RuleSet>
                    <Span begin="\\" end="." />
                  </RuleSet>
                </Span>
            """);
        AppendWords(xshd, "Keyword", SlangLanguage.Keywords);
        AppendWords(xshd, "Function", SlangLanguage.SystemFunctions);
        xshd.Append("""
                <Rule color="Number">\b\d+(\.\d+)?\b</Rule>
                <Rule color="Identifier">\b[A-Za-z_][A-Za-z0-9_]*\b</Rule>
                <Rule color="Operator">[+\-*/%=&lt;&gt;!&amp;|^~?:]</Rule>
              </RuleSet>
            </SyntaxDefinition>
            """);

        using var reader = XmlReader.Create(new StringReader(xshd.ToString()));
        return HighlightingLoader.Load(reader, HighlightingManager.Instance);
    }

    private static void AppendWords(StringBuilder xshd, string color, IEnumerable<string> words)
    {
        xshd.Append($"<Keywords color=\"{color}\">");
        foreach (var word in words)
        {
            xshd.Append("<Word>").Append(SecurityElement.Escape(word)).Append("</Word>");
        }

        xshd.AppendLine("</Keywords>");
    }
}
