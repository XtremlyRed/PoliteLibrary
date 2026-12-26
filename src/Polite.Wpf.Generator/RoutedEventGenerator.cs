using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace Polite.Wpf;

[Generator(LanguageNames.CSharp)]
public sealed class RoutedEventGenerator : IIncrementalGenerator
{
    private static readonly DiagnosticDescriptor InvalidEvent = new("POLITE001", "Invalid routed event declaration", "Cannot generate routed event '{0}': {1}", "Polite.Wpf.Analyzer", DiagnosticSeverity.Error, true);

    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        IncrementalValuesProvider<(IEventSymbol Event, AttributeData Attribute)> events = context.SyntaxProvider.ForAttributeWithMetadataName(
            "Polite.Wpf.RoutedEventAttribute",
            static (node, _) => node is EventFieldDeclarationSyntax or VariableDeclaratorSyntax or EventDeclarationSyntax,
            static (syntaxContext, _) => (Event: (IEventSymbol)syntaxContext.TargetSymbol, Attribute: syntaxContext.Attributes[0])
        );
        context.RegisterSourceOutput(events.Collect().Combine(context.CompilationProvider), static (productionContext, input) => GenerateAll(productionContext, input.Right, input.Left));
    }

    private static void GenerateAll(SourceProductionContext context, Compilation compilation, ImmutableArray<(IEventSymbol Event, AttributeData Attribute)> events)
    {
        Dictionary<INamedTypeSymbol, StringBuilder> groups = [with(SymbolEqualityComparer.Default)];
        HashSet<ISymbol> seen = [with(SymbolEqualityComparer.Default)];
        foreach ((IEventSymbol Event, AttributeData Attribute) in events)
        {
            if (!seen.Add(Event))
            {
                continue;
            }

            string? generated = Generate(context, compilation, Event, Attribute);
            if (generated is null)
            {
                continue;
            }
            if (!groups.TryGetValue(Event.ContainingType, out StringBuilder? source))
            {
                groups.Add(Event.ContainingType, source = new StringBuilder());
            }
            source.AppendLine(generated);
        }

        int index = 0;
        foreach (StringBuilder source in groups.Values)
        {
            context.AddSource("RoutedEvent_" + index++ + ".g.cs", SourceText.From(source.ToString(), Encoding.UTF8));
        }
    }

    private static string? Generate(SourceProductionContext context, Compilation compilation, IEventSymbol eventSymbol, AttributeData attribute)
    {
        SyntaxReference? reference = eventSymbol.DeclaringSyntaxReferences.FirstOrDefault();
        SyntaxNode? node = reference?.GetSyntax();
        EventFieldDeclarationSyntax? syntax = node as EventFieldDeclarationSyntax ?? node?.Parent?.Parent as EventFieldDeclarationSyntax;
        INamedTypeSymbol owner = eventSymbol.ContainingType;
        Stack<TypeDeclarationSyntax> declarations = new();
        string? error = null;
        if (syntax is null || syntax.Declaration.Variables.Count != 1 || !syntax.Modifiers.Any(SyntaxKind.PartialKeyword) || eventSymbol.IsStatic || eventSymbol.IsAbstract || eventSymbol.IsVirtual || eventSymbol.IsOverride)
        {
            error = "declare a non-static, non-virtual partial event without accessors, with one event per declaration";
        }
        else if (!DerivesFrom(owner, compilation.GetTypeByMetadataName("System.Windows.UIElement")) && !DerivesFrom(owner, compilation.GetTypeByMetadataName("System.Windows.ContentElement")) && !DerivesFrom(owner, compilation.GetTypeByMetadataName("System.Windows.UIElement3D")))
        {
            error = "the containing type must derive from UIElement, ContentElement, or UIElement3D";
        }
        else if (eventSymbol.Type.TypeKind != TypeKind.Delegate)
        {
            error = "the event type must be a delegate";
        }
        else if (owner.GetMembers(eventSymbol.Name + "Event").Length != 0)
        {
            error = "the routed event identifier already exists";
        }

        var routing = attribute.ConstructorArguments.Length > 0 ? attribute.ConstructorArguments[0].Value : null;
        if (routing is not int strategy || strategy < 0 || strategy > 2)
        {
            error = "RoutingStrategy must be Tunnel, Bubble, or Direct";
        }

        for (INamedTypeSymbol? current = owner; current is not null; current = current.ContainingType)
        {
            TypeDeclarationSyntax? declaration = current.DeclaringSyntaxReferences.Select(r => r.GetSyntax()).OfType<TypeDeclarationSyntax>().FirstOrDefault();
            if (declaration is null || !declaration.Modifiers.Any(SyntaxKind.PartialKeyword) || (declaration is not ClassDeclarationSyntax && declaration is not RecordDeclarationSyntax { ClassOrStructKeyword.RawKind: 0 or (int)SyntaxKind.ClassKeyword }))
            {
                error = "the containing type and all enclosing types must be partial classes";
                break;
            }
            declarations.Push(declaration);
        }
        if (error is not null)
        {
            context.ReportDiagnostic(Diagnostic.Create(InvalidEvent, node?.GetLocation(), eventSymbol.Name, error));
            return null;
        }

        var typeName = eventSymbol.Type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
        var annotatedTypeName = eventSymbol.Type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat.WithMiscellaneousOptions(SymbolDisplayFormat.FullyQualifiedFormat.MiscellaneousOptions | SymbolDisplayMiscellaneousOptions.IncludeNullableReferenceTypeModifier));
        StringBuilder source = new();
        GeneratedCodeInfo.AppendHeader(source, typeof(RoutedEventGenerator));
        source.AppendLine("#nullable enable").AppendLine();
        var indent = "";
        if (!owner.ContainingNamespace.IsGlobalNamespace)
        {
            source.Append("namespace ").AppendLine(owner.ContainingNamespace.ToDisplayString());
            source.AppendLine("{");
            indent += "    ";
        }
        foreach (TypeDeclarationSyntax declaration in declarations)
        {
            source.Append(indent).Append("partial ").Append(declaration is RecordDeclarationSyntax ? "record class " : "class ").Append(declaration.Identifier.Text).AppendLine(GeneratedCodeInfo.FormatTypeParameters(declaration.TypeParameterList));
            source.Append(indent).AppendLine("{");
            indent += "    ";
        }
        GeneratedCodeInfo.AppendDocumentation(source, indent,
            "<summary>",
            "Identifies the " + eventSymbol.Name + " routed event.",
            "</summary>");
        GeneratedCodeInfo.AppendFieldAttributes(source, typeof(RoutedEventGenerator), indent);
        source
            .Append(indent)
            .Append("public static readonly global::System.Windows.RoutedEvent @")
            .Append(eventSymbol.Name)
            .Append("Event = global::System.Windows.EventManager.RegisterRoutedEvent(")
            .Append(SymbolDisplay.FormatLiteral(eventSymbol.Name, true))
            .Append(", (global::System.Windows.RoutingStrategy)")
            .Append((int)routing!)
            .Append(", typeof(")
            .Append(typeName)
            .Append("), typeof(")
            .Append(owner.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat))
            .AppendLine("));")
            .AppendLine();
        GeneratedCodeInfo.AppendDocumentation(source, indent,
            "<summary>",
            "Occurs when the " + eventSymbol.Name + " routed event is raised on this element.",
            "</summary>");
        GeneratedCodeInfo.AppendAttribute(source, typeof(RoutedEventGenerator), indent);
        source.Append(indent).Append(string.Join(" ", syntax!.Modifiers.Select(token => token.Text))).Append(" event ").Append(annotatedTypeName).Append(" @").AppendLine(eventSymbol.Name);
        source.Append(indent).AppendLine("{");
        source.Append(indent).Append("    add => AddHandler(@").Append(eventSymbol.Name).AppendLine("Event, value);");
        source.Append(indent).Append("    remove => RemoveHandler(@").Append(eventSymbol.Name).AppendLine("Event, value);");
        source.Append(indent).AppendLine("}");
        foreach (TypeDeclarationSyntax _ in declarations)
        {
            indent = indent.Substring(0, indent.Length - 4);
            source.Append(indent).AppendLine("}");
        }
        if (!owner.ContainingNamespace.IsGlobalNamespace)
        {
            source.AppendLine("}");
        }

        return source.ToString();
    }

    private static bool DerivesFrom(INamedTypeSymbol type, INamedTypeSymbol? baseType)
    {
        for (INamedTypeSymbol? current = type; current is not null; current = current.BaseType)
        {
            if (SymbolEqualityComparer.Default.Equals(current, baseType))
            {
                return true;
            }
        }

        return false;
    }
}
