using System.Collections.Immutable;
using System.Text;
using System.Xml.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace Polite.Generator;

[Generator(LanguageNames.CSharp)]
public sealed class ObservableStaticGenerator : IIncrementalGenerator
{
    private static readonly DiagnosticDescriptor InvalidResource = new("POLITE002", "Cannot generate static lenses", "Cannot generate static lenses: {0}", "Polite.Analyzer", DiagnosticSeverity.Error, true);

    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        IncrementalValuesProvider<INamedTypeSymbol> targets = context.SyntaxProvider.ForAttributeWithMetadataName("Polite.ObservableStaticAttribute", static (node, _) => node is ClassDeclarationSyntax, static (attributeContext, _) => (INamedTypeSymbol)attributeContext.TargetSymbol);
        context.RegisterSourceOutput(context.CompilationProvider.Combine(targets.Collect()), static (productionContext, input) => Generate(productionContext, input.Left, input.Right));
    }

    private sealed class GeneratedResource
    {
        public GeneratedResource(Location? location, string[] namespaceParts, string className, string enumName, string source)
        {
            Location = location;
            NamespaceParts = namespaceParts;
            ClassName = className;
            EnumName = enumName;
            Source = source;
        }

        public Location? Location { get; }
        public string[] NamespaceParts { get; }
        public string ClassName { get; }
        public string EnumName { get; }
        public string Source { get; }
    }

    private static void Generate(SourceProductionContext context, Compilation compilation, ImmutableArray<INamedTypeSymbol> targets)
    {
        List<GeneratedResource> candidates = [];
        var documentation = new DocumentationResolver(compilation);
        foreach (INamedTypeSymbol target in targets.Distinct(SymbolEqualityComparer.Default).OfType<INamedTypeSymbol>())
        {
            AttributeData[] attributes = target.GetAttributes().Where(a => a.AttributeClass?.ToDisplayString() == "Polite.ObservableStaticAttribute").ToArray();
            if (attributes.Length != 1)
            {
                Report(context, target.Locations.FirstOrDefault(), "an observable static class must have exactly one ObservableStatic attribute");
                continue;
            }
            GeneratedResource? candidate = CreateResource(context, compilation, documentation, attributes[0], target);
            if (candidate is not null)
            {
                candidates.Add(candidate);
            }
        }
        foreach (AttributeData attribute in compilation.Assembly.GetAttributes().Where(a => a.AttributeClass?.ToDisplayString() == "Polite.Wpf.LocationResourceAttribute"))
        {
            GeneratedResource? candidate = CreateResource(context, compilation, documentation, attribute, null);
            if (candidate is not null)
            {
                candidates.Add(candidate);
            }
        }

        bool[] conflicts = new bool[candidates.Count];
        for (int i = 0; i < candidates.Count; i++)
        {
            for (int j = i + 1; j < candidates.Count; j++)
            {
                if (NamesConflict(candidates[i], candidates[j]) || NamesConflict(candidates[j], candidates[i]))
                {
                    conflicts[i] = conflicts[j] = true;
                }
            }
        }

        for (int i = 0; i < candidates.Count; i++)
        {
            if (conflicts[i])
            {
                Report(context, candidates[i].Location, "generated type names or namespaces conflict with another static lens attribute");
            }
            else
            {
                context.AddSource("StaticLens_" + i + ".g.cs", SourceText.From(candidates[i].Source, Encoding.UTF8));
            }
        }
    }

    private static bool NamesConflict(GeneratedResource first, GeneratedResource second)
    {
        if (first.NamespaceParts.Length > second.NamespaceParts.Length || !first.NamespaceParts.SequenceEqual(second.NamespaceParts.Take(first.NamespaceParts.Length), System.StringComparer.Ordinal))
        {
            return false;
        }

        if (first.NamespaceParts.Length == second.NamespaceParts.Length)
        {
            string[] firstNames = { first.ClassName, first.EnumName };
            string[] secondNames = { second.ClassName, second.EnumName };
            return firstNames.Any(firstName => secondNames.Contains(firstName, System.StringComparer.Ordinal));
        }

        string segment = second.NamespaceParts[first.NamespaceParts.Length];
        return first.ClassName == segment || first.EnumName == segment;
    }

    private static GeneratedResource? CreateResource(SourceProductionContext context, Compilation compilation, DocumentationResolver documentation, AttributeData attribute, INamedTypeSymbol? target)
    {
        bool legacy = target is null;
        Location? location = attribute.ApplicationSyntaxReference?.GetSyntax().GetLocation();
        if (
            target is not null
            && (target.IsStatic || target.IsAbstract || target.IsGenericType || target.ContainingType is not null || target.IsFileLocal || target.DeclaringSyntaxReferences.Any(r => r.GetSyntax() is not ClassDeclarationSyntax declaration || !declaration.Modifiers.Any(SyntaxKind.PartialKeyword)))
        )
        {
            Report(context, location, "the lens declaration must be a non-static, non-abstract, non-file-local, non-generic, top-level partial class");
            return null;
        }
        if (target is not null && !target.InstanceConstructors.Any(c => c.Parameters.Length == 0))
        {
            Report(context, location, "the lens class must have a parameterless constructor for Instance");
            return null;
        }
        if (target is not null && (target.Name is "Instance" or "GetString" or "PropertyChanged" || target.GetMembers("Instance").Length != 0 || target.GetMembers("GetString").Length != 0 || target.GetMembers("PropertyChanged").Length != 0))
        {
            Report(context, location, "the lens declaration conflicts with the generated Instance, GetString or PropertyChanged member");
            return null;
        }
        if (attribute.ConstructorArguments.Length == 0 || attribute.ConstructorArguments[0].Value is not INamedTypeSymbol resource || resource.TypeKind == TypeKind.Error)
        {
            Report(context, location, "specify a valid source type");
            return null;
        }

        bool isResource = legacy || resource.GetAttributes().Any(a => a.AttributeClass?.ToDisplayString() == "System.CodeDom.Compiler.GeneratedCodeAttribute" && a.ConstructorArguments.Length > 0 && (a.ConstructorArguments[0].Value as string) == "System.Resources.Tools.StronglyTypedResourceBuilder");
        bool fileLocal = false;
        for (INamedTypeSymbol? current = resource; current is not null; current = current.ContainingType)
        {
            fileLocal |= current.IsFileLocal;
        }
        if (
            (resource.TypeKind != TypeKind.Class && !(legacy && resource.TypeKind == TypeKind.Struct))
            || resource.IsGenericType
            || fileLocal
            || !compilation.IsSymbolAccessibleWithin(resource, compilation.Assembly)
            || (legacy && resource.ContainingType is not null)
            || (!isResource && !resource.IsStatic)
        )
        {
            Report(context, location, "the source must be an accessible non-generic static class or strongly typed resource class");
            return null;
        }

        INamedTypeSymbol? cultureInfo = compilation.GetTypeByMetadataName("System.Globalization.CultureInfo");
        IPropertySymbol? culture = resource
            .GetMembers("Culture")
            .OfType<IPropertySymbol>()
            .SingleOrDefault(p =>
                p.IsStatic && SymbolEqualityComparer.Default.Equals(p.Type, cultureInfo) && p.GetMethod is not null && p.SetMethod is not null && compilation.IsSymbolAccessibleWithin(p.GetMethod, compilation.Assembly) && compilation.IsSymbolAccessibleWithin(p.SetMethod, compilation.Assembly)
            );
        if (isResource && culture is null)
        {
            Report(context, location, "the resource type must have an accessible static Culture property with a getter and setter");
            return null;
        }

        string? configuredNamespace = legacy && attribute.ConstructorArguments.Length > 1 ? attribute.ConstructorArguments[1].Value as string : null;
        string? configuredName = legacy && attribute.ConstructorArguments.Length > 2 ? attribute.ConstructorArguments[2].Value as string : null;
        string className = legacy ? (configuredName ?? "") + "LocationResource" : target!.Name;
        string enumName = legacy ? (configuredName ?? "") + "LocationResourceKeys" : target!.Name + "Keys";
        if ((!SyntaxFacts.IsValidIdentifier(className) && SyntaxFacts.GetKeywordKind(className) == SyntaxKind.None) || !SyntaxFacts.IsValidIdentifier(enumName))
        {
            Report(context, location, "the generated type name must be a valid C# identifier");
            return null;
        }
        if (className is "Instance" or "PropertyChanged" or "GetString" or "Refresh" || (isResource && className == "Culture"))
        {
            Report(context, location, "the generated type name conflicts with a generated member");
            return null;
        }

        List<string> namespaceParts = [];
        if (string.IsNullOrWhiteSpace(configuredNamespace))
        {
            Stack<string> parts = new();
            for (INamespaceSymbol current = (target ?? resource).ContainingNamespace; !current.IsGlobalNamespace; current = current.ContainingNamespace)
            {
                parts.Push(current.Name);
            }

            namespaceParts.AddRange(parts);
        }
        else
        {
            foreach (string? part in configuredNamespace!.Trim().Split('.'))
            {
                SyntaxToken token = SyntaxFactory.ParseToken(part);
                if (!token.IsKind(SyntaxKind.IdentifierToken) || token.ContainsDiagnostics || token.ToFullString() != part)
                {
                    Report(context, location, "the generated namespace must be a valid dot-separated C# namespace name");
                    return null;
                }
                namespaceParts.Add(token.ValueText);
            }
        }

        INamespaceSymbol? targetNamespace = compilation.GlobalNamespace;
        foreach (string part in namespaceParts)
        {
            if (targetNamespace is not null && targetNamespace.GetTypeMembers(part).Length != 0)
            {
                Report(context, location, "the generated namespace conflicts with an existing type");
                return null;
            }
            targetNamespace = targetNamespace?.GetNamespaceMembers().FirstOrDefault(n => n.Name == part);
        }
        if (targetNamespace is not null && ((legacy && targetNamespace.GetMembers(className).Any()) || targetNamespace.GetMembers(enumName).Any()))
        {
            Report(context, location, "generated type names conflict with existing members in the generated namespace");
            return null;
        }
        string generatedNamespace = string.Join(".", namespaceParts.Select(EscapeIdentifier));

        if (target is not null && (target.Name == "Refresh" || target.GetMembers("Refresh").Length != 0 || (isResource && (target.Name == "Culture" || target.GetMembers("Culture").Length != 0))))
        {
            Report(context, location, "the lens declaration conflicts with the generated Culture or Refresh member");
            return null;
        }

        ImmutableArray<ISymbol> properties = resource
            .GetMembers()
            .Where(symbol => symbol.IsStatic && (!isResource || (symbol.Name != "Culture" && symbol.Name != "ResourceManager")))
            .Where(symbol =>
                symbol switch
                {
                    IPropertySymbol p => !p.IsIndexer && p.GetMethod is not null && compilation.IsSymbolAccessibleWithin(p.GetMethod, compilation.Assembly),
                    IFieldSymbol f => !isResource && !f.IsImplicitlyDeclared && compilation.IsSymbolAccessibleWithin(f, compilation.Assembly),
                    _ => false,
                }
            )
            .ToImmutableArray();
        foreach (ISymbol property in properties)
        {
            if (
                (!SyntaxFacts.IsValidIdentifier(property.Name) && SyntaxFacts.GetKeywordKind(property.Name) == SyntaxKind.None && SyntaxFacts.GetContextualKeywordKind(property.Name) == SyntaxKind.None)
                || property.Name == className
                || property.Name == enumName
                || property.Name is "Instance" or "PropertyChanged" or "GetString" or "Refresh" or "value__"
                || (isResource && property.Name == "Culture")
                || (target is not null && target.GetMembers(property.Name).Length != 0)
            )
            {
                Report(context, location, "source member '" + property.Name + "' cannot be represented without a generated member conflict");
                return null;
            }
            if (!IsPublicType(GetMemberType(property)))
            {
                Report(context, location, "source member '" + property.Name + "' must have a publicly accessible type");
                return null;
            }
        }

        try
        {
            return new GeneratedResource(location, namespaceParts.ToArray(), className, enumName, Render(compilation, documentation, resource, properties, generatedNamespace, className, enumName, isResource, target));
        }
        catch (System.Xml.XmlException exception)
        {
            Report(context, location, "invalid resource XML documentation: " + exception.Message);
            return null;
        }
    }

    private static ITypeSymbol GetMemberType(ISymbol member)
    {
        return member is IPropertySymbol property ? property.Type : ((IFieldSymbol)member).Type;
    }

    private static bool IsPublicType(ITypeSymbol type)
    {
        if (type.TypeKind == TypeKind.Dynamic)
        {
            return true;
        }
        if (type is IArrayTypeSymbol array)
        {
            return IsPublicType(array.ElementType);
        }

        if (type is not INamedTypeSymbol named || named.IsRefLikeType)
        {
            return false;
        }

        for (INamedTypeSymbol? current = named; current is not null; current = current.ContainingType)
        {
            if (current.DeclaredAccessibility != Accessibility.Public || current.TypeArguments.Any(t => !IsPublicType(t)))
            {
                return false;
            }
        }
        return true;
    }

    private static void Report(SourceProductionContext context, Location? location, string message)
    {
        context.ReportDiagnostic(Diagnostic.Create(InvalidResource, location, message));
    }

    private static string EscapeIdentifier(string name)
    {
        return SyntaxFacts.GetKeywordKind(name) != SyntaxKind.None || SyntaxFacts.GetContextualKeywordKind(name) != SyntaxKind.None ? "@" + name : name;
    }

    private sealed class DocumentationResolver(Compilation compilation)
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
    }

    private static void AppendDocumentation(StringBuilder result, Compilation compilation, DocumentationResolver documentationResolver, ISymbol property, string indent)
    {
        string? xml = documentationResolver.GetXml(property);
        if (string.IsNullOrWhiteSpace(xml))
        {
            return;
        }

        XElement documentation = XElement.Parse(xml, LoadOptions.PreserveWhitespace);
        foreach (XAttribute? attribute in documentation.Descendants().Attributes("cref"))
        {
            ISymbol? symbol = DocumentationCommentId.GetFirstSymbolForReferenceId(attribute.Value, compilation) ?? DocumentationCommentId.GetFirstSymbolForDeclarationId(attribute.Value, compilation);
            if (symbol is not null)
            {
                SymbolDisplayFormat format = SymbolDisplayFormat.CSharpErrorMessageFormat.WithGlobalNamespaceStyle(SymbolDisplayGlobalNamespaceStyle.Included);
                attribute.Value = symbol.ToDisplayString(format);
            }
        }
        foreach (XNode? node in documentation.Nodes())
        {
            if (node is XText text && string.IsNullOrWhiteSpace(text.Value))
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

    private static string Render(Compilation compilation, DocumentationResolver documentation, INamedTypeSymbol resource, ImmutableArray<ISymbol> properties, string generatedNamespace, string className, string enumName, bool isResource, INamedTypeSymbol? target)
    {
        StringBuilder result = new("// <auto-generated/>\n#nullable enable\n\n");
        bool hasNamespace = generatedNamespace.Length != 0;
        string indent = hasNamespace ? "    " : "";
        string member = indent + "    ";
        string body = member + "    ";
        string typeName = resource.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
        className = EscapeIdentifier(className);
        string generatedCode = "[global::System.CodeDom.Compiler.GeneratedCodeAttribute(\"Polite.Generator.StaticLensGenerator\", \"" + typeof(ObservableStaticGenerator).Assembly.GetName().Version!.ToString() + "\")]\n";
        string cacheName = "__PropertyChangedEventArgs";
        while (cacheName == className || properties.Any(property => property.Name == cacheName) || (target is not null && target.GetMembers(cacheName).Length != 0))
        {
            cacheName += "_";
        }

        if (hasNamespace)
        {
            result.Append("namespace ").Append(generatedNamespace).Append("\n{\n");
        }

        result.Append(indent).Append(generatedCode).Append(indent).Append("public enum ").Append(enumName).Append('\n').Append(indent).Append("{\n");
        foreach (ISymbol property in properties)
        {
            AppendDocumentation(result, compilation, documentation, property, member);
            result.Append(member).Append(EscapeIdentifier(property.Name)).Append(",\n");
        }
        result.Append(indent).Append("}\n\n").Append(indent);
        if (target is null)
        {
            result.Append(generatedCode).Append(indent).Append("public sealed class ");
        }
        else
        {
            result.Append("partial class ");
        }
        result.Append(className).Append(" : global::System.ComponentModel.INotifyPropertyChanged\n").Append(indent).Append("{\n");
        if (isResource || properties.Length != 0)
        {
            result.Append(member).Append("private static class ").Append(cacheName).Append("\n");
            result.Append(member).Append("{\n");
            if (isResource)
            {
                result.Append(body).Append("public static global::System.ComponentModel.PropertyChangedEventArgs Culture { get; } = new global::System.ComponentModel.PropertyChangedEventArgs(nameof(").Append(className).Append(".Culture));\n");
            }
            foreach (ISymbol property in properties)
            {
                string name = EscapeIdentifier(property.Name);
                result.Append(body).Append("public static global::System.ComponentModel.PropertyChangedEventArgs ").Append(name).Append(" { get; } = new global::System.ComponentModel.PropertyChangedEventArgs(nameof(").Append(className).Append('.').Append(name).Append("));\n");
            }
            result.Append(member).Append("}\n\n");
        }
        if (target is null)
        {
            result.Append(member).Append("private ").Append(className).Append("()\n").Append(member).Append("{\n").Append(member).Append("}\n\n");
        }
        result.Append(member).Append(generatedCode).Append(member).Append("public static ").Append(className).Append(" Instance { get; } = new ").Append(className).Append("();\n\n");
        if (!isResource && properties.Length == 0)
        {
            result.Append("#pragma warning disable CS0067\n");
        }
        result.Append(member).Append("public event global::System.ComponentModel.PropertyChangedEventHandler? PropertyChanged;\n");
        if (!isResource && properties.Length == 0)
        {
            result.Append("#pragma warning restore CS0067\n");
        }
        result.Append('\n');
        if (isResource)
        {
            result.Append(member).Append(generatedCode).Append(member).Append("public global::System.Globalization.CultureInfo? Culture => ").Append(typeName).Append(".Culture;\n\n");
        }
        result.Append(member).Append(isResource ? "public void Refresh(global::System.Globalization.CultureInfo? culture)\n" : "public void Refresh()\n").Append(member).Append("{\n");
        if (isResource)
        {
            result.Append(body).Append(typeName).Append(".Culture = culture;\n\n").Append(body).Append("PropertyChanged?.Invoke(this, ").Append(cacheName).Append(".Culture);\n");
        }
        foreach (ISymbol property in properties)
        {
            result.Append(body).Append("PropertyChanged?.Invoke(this, ").Append(cacheName).Append('.').Append(EscapeIdentifier(property.Name)).Append(");\n");
        }
        result.Append(member).Append("}\n\n");

        result.Append(member).Append(generatedCode).Append(member).Append("public static string? GetString(").Append(enumName).Append(" item)\n").Append(member).Append("{\n").Append(body).Append("return item switch\n").Append(body).Append("{\n");
        foreach (ISymbol property in properties)
        {
            string name = EscapeIdentifier(property.Name);
            result.Append(body).Append("    ").Append(enumName).Append('.').Append(name).Append(" => ");
            if (GetMemberType(property).SpecialType == SpecialType.System_String)
            {
                result.Append(typeName).Append('.').Append(name);
            }
            else
            {
                result.Append("throw new global::System.InvalidOperationException(\"The selected resource is not a string.\")");
            }

            result.Append(",\n");
        }
        result.Append(body).Append("    _ => throw new global::System.ArgumentOutOfRangeException(nameof(item), item, \"Unknown resource item.\"),\n").Append(body).Append("};\n").Append(member).Append("}\n");
        SymbolDisplayFormat propertyTypeFormat = SymbolDisplayFormat.FullyQualifiedFormat.WithMiscellaneousOptions(SymbolDisplayFormat.FullyQualifiedFormat.MiscellaneousOptions | SymbolDisplayMiscellaneousOptions.IncludeNullableReferenceTypeModifier);
        foreach (ISymbol property in properties)
        {
            string name = EscapeIdentifier(property.Name);
            result.Append('\n');
            AppendDocumentation(result, compilation, documentation, property, member);
            result.Append(member).Append(generatedCode).Append(member).Append("public ").Append(GetMemberType(property).ToDisplayString(propertyTypeFormat)).Append(' ').Append(name).Append(" => ").Append(typeName).Append('.').Append(name).Append(";\n");
        }
        result.Append(indent).Append("}\n");
        if (hasNamespace)
        {
            result.Append("}\n");
        }

        return result.ToString();
    }
}
