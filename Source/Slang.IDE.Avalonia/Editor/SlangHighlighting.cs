using System.Security;
using System.Text;
using System.Xml;
using AvaloniaEdit.Highlighting;
using AvaloniaEdit.Highlighting.Xshd;
using Slang.IDE.Core.Language;

namespace Slang.IDE.Avalonia.Editor;

/// <summary>Syntax colours of the Slang editor (same palette as the WinForms Scintilla editor).</summary>
public static class SlangHighlighting
{
    private static IHighlightingDefinition? _definition;

    public static IHighlightingDefinition Definition => _definition ??= Load();

    private static IHighlightingDefinition Load()
    {
        var xshd = new StringBuilder();
        xshd.Append("""
            <SyntaxDefinition name="Slang" xmlns="http://icsharpcode.net/sharpdevelop/syntaxdefinition/2008">
              <Color name="Comment" foreground="#40BF57" />
              <Color name="String" foreground="#C16D3A" />
              <Color name="Number" foreground="#B5CEA8" />
              <Color name="Keyword" foreground="#48A8EE" />
              <Color name="Function" foreground="#FFF5AC" />
              <Color name="Identifier" foreground="#9CDCFE" />
              <Color name="Operator" foreground="#E0E0E0" />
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
