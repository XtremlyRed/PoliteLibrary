using System.Text;
using System.Xml.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Polite;

internal sealed class DocumentationResolver(Compilation compilation)
{
    private readonly Dictionary<SyntaxTree, SemanticModel> models = [];

    public string? GetXml(ISymbol symbol)
    {
        string? xml = symbol.GetDocumentationCommentXml();
        if (!string.IsNullOrWhiteSpace(xml))
        {
            return xml;
        }

        foreach (SyntaxReference reference in symbol.DeclaringSyntaxReferences)
        {
            SyntaxTree tree = reference.SyntaxTree;
            if (tree.Options is not CSharpParseOptions options || options.DocumentationMode != DocumentationMode.None)
            {
                continue;
            }
            if (!models.TryGetValue(tree, out SemanticModel? model))
            {
                SyntaxTree parsed = CSharpSyntaxTree.ParseText(tree.GetText(), options.WithDocumentationMode(DocumentationMode.Parse), tree.FilePath);
                model = compilation.ReplaceSyntaxTree(tree, parsed).GetSemanticModel(parsed);
                models.Add(tree, model);
            }
            SyntaxNode node = model.SyntaxTree.GetRoot().FindNode(reference.Span, getInnermostNodeForTie: true);
            xml = model.GetDeclaredSymbol(node)?.GetDocumentationCommentXml();
            if (!string.IsNullOrWhiteSpace(xml))
            {
                return xml;
            }
        }
        return null;
    }

    public static void AppendComments(StringBuilder result, ISymbol symbol, string indent)
    {
        foreach (SyntaxReference reference in symbol.DeclaringSyntaxReferences)
        {
            foreach (SyntaxTrivia trivia in reference.GetSyntax().GetLeadingTrivia())
            {
                if (!trivia.IsKind(SyntaxKind.SingleLineCommentTrivia) && !trivia.IsKind(SyntaxKind.MultiLineCommentTrivia))
                {
                    continue;
                }
                string comment = trivia.ToFullString();
                if (reference.SyntaxTree.Options.DocumentationMode == DocumentationMode.None && (comment.StartsWith("///", StringComparison.Ordinal) && !comment.StartsWith("////", StringComparison.Ordinal) || comment.StartsWith("/**", StringComparison.Ordinal)))
                {
                    continue;
                }
                string[] lines = comment.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
                foreach (string line in lines)
                {
                    result.Append(indent).Append(line).Append('\n');
                }
            }
        }
    }

    public void AppendDocumentation(StringBuilder result, ISymbol symbol, string indent, INamedTypeSymbol? destinationType = null)
    {
        string? xml = GetXml(symbol);
        if (string.IsNullOrWhiteSpace(xml))
        {
            return;
        }

        XElement documentation = XElement.Parse(xml, LoadOptions.PreserveWhitespace);
        foreach (XAttribute? attribute in documentation.DescendantsAndSelf().Attributes("cref"))
        {
            ISymbol? referenced = DocumentationCommentId.GetFirstSymbolForReferenceId(attribute.Value, compilation) ?? DocumentationCommentId.GetFirstSymbolForDeclarationId(attribute.Value, compilation);
            if (referenced is not null)
            {
                SymbolDisplayFormat format = SymbolDisplayFormat.CSharpErrorMessageFormat.WithGlobalNamespaceStyle(SymbolDisplayGlobalNamespaceStyle.Included);
                attribute.Value = referenced.ToDisplayString(format);
            }
        }
        IEnumerable<XNode> nodes = documentation.Name.LocalName == "member" ? documentation.Nodes() : [documentation];
        foreach (XNode? node in nodes)
        {
            if (node is XText text && string.IsNullOrWhiteSpace(text.Value))
            {
                continue;
            }
            if (destinationType is not null && node is XElement element && element.Name.LocalName == "typeparam" && !destinationType.TypeParameters.Any(p => p.Name == (string?)element.Attribute("name")))
            {
                continue;
            }

            string[] lines = node.ToString(SaveOptions.DisableFormatting).Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
            int continuationIndent = lines.Skip(1).Where(line => !string.IsNullOrWhiteSpace(line)).Select(line => line.Length - line.TrimStart(' ', '\t').Length).DefaultIfEmpty(0).Min();
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i];
                if (i > 0)
                {
                    line = string.IsNullOrWhiteSpace(line) ? "" : line.Substring(continuationIndent);
                }

                result.Append(indent).Append("///");
                if (line.Length > 0)
                {
                    result.Append(' ').Append(line);
                }

                result.Append('\n');
            }
        }
    }
}
