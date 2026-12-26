using System;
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
public sealed class ResourceTypeMarkupGenerator : IIncrementalGenerator
{
    private const string XmlnsHintName = "ResourceTypeMarkupXmlns.g.cs";
    private const string PresentationXmlNamespace = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";
    private const string XmlnsPrefixValue = "polite";

    private static readonly DiagnosticDescriptor InvalidMarkup = new("POLITE002", "Cannot generate resource type markup extension", "Cannot generate markup extension for '{0}': {1}", "Polite.Wpf.Analyzer", DiagnosticSeverity.Error, true);

    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        IncrementalValuesProvider<INamedTypeSymbol> targets = context.SyntaxProvider.ForAttributeWithMetadataName(
            "Polite.Wpf.ResourceTypeMarkupAttribute",
            static (node, _) => node is TypeDeclarationSyntax,
            static (attributeContext, _) => (INamedTypeSymbol)attributeContext.TargetSymbol
        );

        context.RegisterSourceOutput(targets.Collect().Combine(context.CompilationProvider), static (productionContext, input) => Generate(productionContext, input.Left, input.Right));
    }

    private static void Generate(SourceProductionContext context, ImmutableArray<INamedTypeSymbol> targets, Compilation compilation)
    {
        INamedTypeSymbol[] uniqueTargets = targets.Distinct(SymbolEqualityComparer.Default).OfType<INamedTypeSymbol>().ToArray();
        HashSet<string> duplicateExtensionNames = new(uniqueTargets.GroupBy(GetExtensionKey, StringComparer.Ordinal).Where(group => group.Count() > 1).Select(group => group.Key), StringComparer.Ordinal);
        HashSet<string> duplicateFileNames = new(uniqueTargets.GroupBy(GetFileName, StringComparer.OrdinalIgnoreCase).Where(group => group.Count() > 1).Select(group => group.Key), StringComparer.OrdinalIgnoreCase);
        HashSet<string> xmlnsNamespaces = new(StringComparer.Ordinal);
        foreach (INamedTypeSymbol target in uniqueTargets)
        {
            AttributeData? attribute = target.GetAttributes().FirstOrDefault(candidate => candidate.AttributeClass?.ToDisplayString() == "Polite.Wpf.ResourceTypeMarkupAttribute");
            Location location = attribute?.ApplicationSyntaxReference?.GetSyntax().GetLocation() ?? target.Locations.FirstOrDefault() ?? Location.None;
            string? error = ValidateTarget(target, attribute, duplicateExtensionNames, compilation);
            if (error is not null)
            {
                context.ReportDiagnostic(Diagnostic.Create(InvalidMarkup, location, target.Name, error));
                continue;
            }

            string? xmlnsNamespace = GetXmlnsNamespace(target, attribute);
            if (xmlnsNamespace is not null)
            {
                xmlnsNamespaces.Add(xmlnsNamespace);
            }

            INamedTypeSymbol? wrapperSource = GetWrapperSource(target);
            bool generateInstance = !HasAccessibleInstance(target, compilation) && CanGenerateInstance(target, wrapperSource, compilation);
            bool generateKeys = NeedsKeysEnum(target);
            context.AddSource(GetHintName(target, duplicateFileNames.Contains(GetFileName(target))), SourceText.From(Render(target, generateInstance, generateKeys, GetMarkupSource(attribute)), Encoding.UTF8));
        }

        if (xmlnsNamespaces.Count > 0)
        {
            context.AddSource(XmlnsHintName, SourceText.From(RenderXmlns(xmlnsNamespaces), Encoding.UTF8));
        }
    }

    private static string? GetXmlnsNamespace(INamedTypeSymbol target, AttributeData? attribute)
    {
        INamespaceSymbol ns = GetMarkupSource(attribute)?.ContainingNamespace ?? target.ContainingNamespace;
        return ns.IsGlobalNamespace ? null : ns.ToDisplayString();
    }

    private static INamedTypeSymbol? GetMarkupSource(AttributeData? attribute)
    {
        return attribute?.ConstructorArguments.FirstOrDefault().Value as INamedTypeSymbol;
    }

    private static string RenderXmlns(IEnumerable<string> namespaces)
    {
        StringBuilder source = new();
        GeneratedCodeInfo.AppendHeader(source, typeof(ResourceTypeMarkupGenerator));
        source.AppendLine();
        foreach (string ns in namespaces.OrderBy(name => name, StringComparer.Ordinal))
        {
            string literal = SymbolDisplay.FormatLiteral(ns, true);
            source.Append("[assembly: global::System.Windows.Markup.XmlnsDefinitionAttribute(\"").Append(PresentationXmlNamespace).Append("\", ").Append(literal).AppendLine(")]");
            source.Append("[assembly: global::System.Windows.Markup.XmlnsPrefixAttribute(").Append(literal).Append(", \"").Append(XmlnsPrefixValue).AppendLine("\")]");
        }

        return source.ToString();
    }

    private static string? ValidateTarget(INamedTypeSymbol target, AttributeData? attribute, HashSet<string> duplicateExtensionNames, Compilation compilation)
    {
        if (target.TypeKind != TypeKind.Class || target.IsStatic)
        {
            return "the target must be a non-static partial class";
        }

        for (INamedTypeSymbol? type = target; type is not null; type = type.ContainingType)
        {
            if (
                type.TypeKind != TypeKind.Class
                || type.DeclaringSyntaxReferences.Length == 0
                || type.DeclaringSyntaxReferences.Any(reference => reference.GetSyntax() is not TypeDeclarationSyntax declaration || !declaration.Modifiers.Any(SyntaxKind.PartialKeyword) || declaration.Modifiers.Any(SyntaxKind.FileKeyword))
            )
            {
                return "the target and all containing types must be non-file-local partial classes";
            }

            if (type.DeclaredAccessibility is not (Accessibility.Public or Accessibility.Internal or Accessibility.ProtectedOrInternal))
            {
                return "the target and all containing types must be accessible from the generated markup extension";
            }
        }

        INamedTypeSymbol? wrapperSource = GetWrapperSource(target);
        if (HasWrapperAttribute(target) && (wrapperSource is null || wrapperSource.TypeKind != TypeKind.Class || wrapperSource.IsUnboundGenericType || IsFileLocal(wrapperSource) || !compilation.IsSymbolAccessibleWithin(wrapperSource, target)))
        {
            return "the target class must also be annotated with a valid ResourceTypeWrapperAttribute";
        }

        string extensionName = target.Name + "Extension";
        if (duplicateExtensionNames.Contains(GetExtensionKey(target)))
        {
            return "the generated markup extension '" + extensionName + "' conflicts with another target";
        }

        if (target.ContainingNamespace.GetTypeMembers(extensionName).Any())
        {
            return "the generated markup extension '" + extensionName + "' conflicts with an existing type";
        }

        List<ITypeParameterSymbol> typeParameters = GetTypeParameters(target);
        if (typeParameters.GroupBy(parameter => parameter.Name, StringComparer.Ordinal).Any(group => group.Count() > 1))
        {
            return "type parameter names must be unique across the target and its containing types";
        }

        if (typeParameters.Any(parameter => parameter.Name == "field"))
        {
            return "type parameter names must not be 'field' because it conflicts with the generated property backing field";
        }

        if (NeedsKeysEnum(target))
        {
            INamedTypeSymbol? markupSource = GetMarkupSource(attribute);
            if (markupSource is not null && (markupSource.TypeKind != TypeKind.Class || markupSource.IsUnboundGenericType || IsFileLocal(markupSource) || !compilation.IsSymbolAccessibleWithin(markupSource, target)))
            {
                return "MarkupType must be an accessible closed class type";
            }

            if (markupSource is not null && GetKeyProperties(markupSource).Any(property => property.Name == target.Name + "Keys" || property.Name == "value__"))
            {
                return "a source property conflicts with the generated enum name or its underlying value";
            }
        }

        if (!HasAccessibleInstance(target, compilation) && !CanGenerateInstance(target, wrapperSource, compilation))
        {
            return "the target class must be non-abstract with a parameterless constructor so Instance can be generated, or declare an accessible static Instance member";
        }

        return null;
    }

    private static INamedTypeSymbol? GetWrapperSource(INamedTypeSymbol target)
    {
        AttributeData? attribute = target.GetAttributes().FirstOrDefault(candidate => candidate.AttributeClass?.ToDisplayString() == "Polite.ResourceTypeWrapperAttribute");
        return attribute?.ConstructorArguments.FirstOrDefault().Value as INamedTypeSymbol;
    }

    private static bool HasWrapperAttribute(INamedTypeSymbol target)
    {
        return target.GetAttributes().Any(candidate => candidate.AttributeClass?.ToDisplayString() == "Polite.ResourceTypeWrapperAttribute");
    }

    private static bool NeedsKeysEnum(INamedTypeSymbol target)
    {
        return !HasWrapperAttribute(target) && !target.ContainingNamespace.GetTypeMembers(target.Name + "Keys").Any();
    }

    private static List<IPropertySymbol> GetKeyProperties(INamedTypeSymbol source)
    {
        return source.GetMembers().OfType<IPropertySymbol>().Where(property => property.IsStatic && !property.IsIndexer).OrderBy(property => property.Name, StringComparer.Ordinal).ToList();
    }

    private static bool IsFileLocal(INamedTypeSymbol type)
    {
        for (INamedTypeSymbol? current = type; current is not null; current = current.ContainingType)
        {
            if (current.IsFileLocal)
            {
                return true;
            }
        }
        return false;
    }

    private static bool HasAccessibleInstance(INamedTypeSymbol target, Compilation compilation)
    {
        for (INamedTypeSymbol? declaringType = target; declaringType is not null; declaringType = declaringType.BaseType)
        {
            foreach (ISymbol member in declaringType.GetMembers("Instance"))
            {
                ITypeSymbol? instanceType = member switch
                {
                    IPropertySymbol property when property.IsStatic && property.GetMethod is not null && IsAccessibleFromGeneratedCode(property.GetMethod) => property.Type,
                    IFieldSymbol field when field.IsStatic && IsAccessibleFromGeneratedCode(field) => field.Type,
                    _ => null,
                };
                if (instanceType is not null && IsTargetOrDerived(instanceType, target))
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static bool CanGenerateInstance(INamedTypeSymbol target, INamedTypeSymbol? wrapperSource, Compilation compilation)
    {
        if (target.IsAbstract || target.IsStatic || HasInstanceMember(target))
        {
            return false;
        }

        if (target.Name == "Instance" || GetTypeParameters(target).Any(parameter => parameter.Name == "Instance"))
        {
            return false;
        }

        if (wrapperSource is not null && wrapperSource.GetMembers("Instance").OfType<IPropertySymbol>().Any(property => property.IsStatic && !property.IsIndexer && property.GetMethod is not null && compilation.IsSymbolAccessibleWithin(property.GetMethod, target)))
        {
            return false;
        }

        bool hasRequiredMembers = HasRequiredMembers(target);
        return target.InstanceConstructors.Any(constructor =>
            constructor.Parameters.All(parameter => parameter.IsOptional)
            && (!hasRequiredMembers || constructor.GetAttributes().Any(attribute => attribute.AttributeClass?.ToDisplayString() == "System.Diagnostics.CodeAnalysis.SetsRequiredMembersAttribute"))
        );
    }

    private static bool HasInstanceMember(INamedTypeSymbol target)
    {
        for (INamedTypeSymbol? type = target; type is not null; type = type.BaseType)
        {
            if (type.GetMembers("Instance").Length != 0)
            {
                return true;
            }
        }
        return false;
    }

    private static bool HasRequiredMembers(INamedTypeSymbol target)
    {
        for (INamedTypeSymbol? type = target; type is not null; type = type.BaseType)
        {
            if (type.GetMembers().Any(member => member is IPropertySymbol { IsRequired: true } or IFieldSymbol { IsRequired: true }))
            {
                return true;
            }
        }
        return false;
    }

    private static bool IsAccessibleFromGeneratedCode(ISymbol symbol)
    {
        for (ISymbol? current = symbol; current is not null and not INamespaceSymbol; current = current.ContainingSymbol)
        {
            if (current.DeclaredAccessibility is not (Accessibility.Public or Accessibility.Internal or Accessibility.ProtectedOrInternal))
            {
                return false;
            }

            if (current is INamedTypeSymbol { IsFileLocal: true })
            {
                return false;
            }
        }

        return true;
    }

    private static bool IsTargetOrDerived(ITypeSymbol type, INamedTypeSymbol target)
    {
        for (ITypeSymbol? current = type; current is not null; current = current.BaseType)
        {
            if (SymbolEqualityComparer.Default.Equals(current, target))
            {
                return true;
            }
        }

        return false;
    }

    private static string Render(INamedTypeSymbol target, bool generateInstance, bool generateKeys, INamedTypeSymbol? markupSource)
    {
        StringBuilder source = new();
        GeneratedCodeInfo.AppendHeader(source, typeof(ResourceTypeMarkupGenerator));
        source.AppendLine("#nullable enable").AppendLine();
        INamespaceSymbol ns = target.ContainingNamespace;
        string indent = "";
        if (!ns.IsGlobalNamespace)
        {
            source.Append("namespace ").Append(EscapeNamespace(ns)).AppendLine();
            source.AppendLine("{");
            indent = "    ";
        }

        List<ITypeParameterSymbol> typeParameters = GetTypeParameters(target);
        string extensionName = Escape(target.Name + "Extension");
        string keysTypeName = GetKeysTypeName(target);
        string targetTypeName = target.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
        string displayName = target.Name + "Extension";
        GeneratedCodeInfo.AppendDocumentation(source, indent,
            "<summary>",
            "Provides a markup extension that binds a target property to a member of the " + target.Name + " resource wrapper instance.",
            "</summary>",
            "<remarks>",
            "The extension owns a single binding whose source is the wrapper's Instance singleton and whose path is derived from",
            "the selected <see cref=\"Key\"/> value. Apply it in XAML such as {" + target.Name + " Key=Greeting} or construct it from code with a generated keys value.",
            "</remarks>");
        source.Append(indent).AppendLine("[global::System.Windows.Markup.MarkupExtensionReturnType(typeof(global::System.Windows.Data.Binding))]");
        GeneratedCodeInfo.AppendAttribute(source, typeof(ResourceTypeMarkupGenerator), indent);
        source.Append(indent).Append("public sealed class ").Append(extensionName);
        if (typeParameters.Count > 0)
        {
            source.Append('<').Append(string.Join(", ", typeParameters.Select(parameter => Escape(parameter.Name)))).Append('>');
        }

        source.Append(" : global::System.Windows.Markup.MarkupExtension");
        AppendTypeConstraints(source, typeParameters);
        source.AppendLine();
        source.Append(indent).AppendLine("{");
        string bodyIndent = indent + "    ";
        GeneratedCodeInfo.AppendDocumentation(source, bodyIndent,
            "<summary>",
            "Stores the binding to the resource wrapper instance whose path is kept in sync with <see cref=\"Key\"/>.",
            "</summary>");
        source.Append(bodyIndent).AppendLine("[global::System.Diagnostics.DebuggerBrowsable(global::System.Diagnostics.DebuggerBrowsableState.Never)]");
        source.Append(bodyIndent).Append("private readonly global::System.Windows.Data.Binding binding = new global::System.Windows.Data.Binding(\".\") { Source = ").Append(targetTypeName).AppendLine(".Instance };");
        source.AppendLine();
        GeneratedCodeInfo.AppendDocumentation(source, bodyIndent,
            "<summary>",
            "Initializes a new instance of the " + displayName + " class.",
            "</summary>");
        source.Append(bodyIndent).Append("public ").Append(extensionName).AppendLine("()");
        source.Append(bodyIndent).AppendLine("{");
        source.Append(bodyIndent).AppendLine("}");
        source.AppendLine();
        GeneratedCodeInfo.AppendDocumentation(source, bodyIndent,
            "<summary>",
            "Gets or sets the resource key that selects the binding path on the resource wrapper instance.",
            "</summary>");
        source.Append(bodyIndent).Append("public ").Append(keysTypeName).AppendLine(" Key");
        source.Append(bodyIndent).AppendLine("{");
        source.Append(bodyIndent).AppendLine("    get;");
        source.Append(bodyIndent).AppendLine("    set => binding.Path.Path = (field = value).ToString();");
        source.Append(bodyIndent).AppendLine("}");
        source.AppendLine();
        GeneratedCodeInfo.AppendDocumentation(source, bodyIndent,
            "<summary>",
            "Initializes a new instance of the " + displayName + " class with the specified resource key.",
            "</summary>",
            "<param name=\"keys\">The resource key that selects the binding path on the resource wrapper instance.</param>");
        source.Append(bodyIndent).Append("public ").Append(extensionName).Append('(').Append(keysTypeName).AppendLine(" keys)");
        source.Append(bodyIndent).AppendLine("{");
        source.Append(bodyIndent).AppendLine("    Key = keys;");
        source.Append(bodyIndent).AppendLine("}");
        source.AppendLine();
        GeneratedCodeInfo.AppendDocumentation(source, bodyIndent,
            "<summary>",
            "Returns the binding to the resource wrapper instance for the property where this markup extension is applied.",
            "</summary>",
            "<param name=\"serviceProvider\">An object that can provide services for the markup extension.</param>",
            "<returns>The binding configured for the current <see cref=\"Key\"/> value.</returns>");
        source.Append(bodyIndent).AppendLine("public override object ProvideValue(global::System.IServiceProvider serviceProvider)");
        source.Append(bodyIndent).AppendLine("{");
        source.Append(bodyIndent).AppendLine("    return binding.ProvideValue(serviceProvider);");
        source.Append(bodyIndent).AppendLine("}");
        source.Append(indent).AppendLine("}");
        if (generateInstance)
        {
            source.AppendLine();
            AppendInstance(source, target, indent);
        }

        if (generateKeys)
        {
            source.AppendLine();
            AppendKeys(source, target, markupSource, indent);
        }

        if (!ns.IsGlobalNamespace)
        {
            source.AppendLine("}");
        }

        return source.ToString();
    }

    private static void AppendInstance(StringBuilder source, INamedTypeSymbol target, string indent)
    {
        Stack<INamedTypeSymbol> containingTypes = new();
        for (INamedTypeSymbol? type = target; type is not null; type = type.ContainingType)
        {
            containingTypes.Push(type);
        }

        string currentIndent = indent;
        foreach (INamedTypeSymbol type in containingTypes)
        {
            source.Append(currentIndent).Append(AccessibilityText(type.DeclaredAccessibility));
            if (type.IsStatic)
            {
                source.Append("static ");
            }
            else if (type.IsAbstract)
            {
                source.Append("abstract ");
            }
            else if (type.IsSealed)
            {
                source.Append("sealed ");
            }

            source.Append(type.IsRecord ? "partial record class " : "partial class ").Append(Escape(type.Name));
            AppendTypeParameters(source, type);
            AppendTypeConstraints(source, type.TypeParameters);
            source.AppendLine();
            source.Append(currentIndent).AppendLine("{");
            currentIndent += "    ";
        }

        GeneratedCodeInfo.AppendDocumentation(source, currentIndent,
            "<summary>",
            "Gets the shared singleton instance used as the binding source for the generated markup extension.",
            "</summary>");
        source.Append(currentIndent).Append("public static ").Append(TypeName(target)).Append(" Instance { get; } = new ").Append(TypeName(target)).AppendLine("();");
        for (int index = containingTypes.Count - 1; index >= 0; index--)
        {
            currentIndent = currentIndent.Substring(0, currentIndent.Length - 4);
            source.Append(currentIndent).AppendLine("}");
        }
    }

    private static void AppendKeys(StringBuilder source, INamedTypeSymbol target, INamedTypeSymbol? markupSource, string indent)
    {
        GeneratedCodeInfo.AppendDocumentation(source, indent,
            "<summary>",
            "Identifies the values exposed by the " + target.Name + " wrapper.",
            "</summary>");
        source.Append(indent).Append("public enum ").Append(Escape(target.Name + "Keys")).AppendLine();
        source.Append(indent).AppendLine("{");
        if (markupSource is not null)
        {
            foreach (IPropertySymbol property in GetKeyProperties(markupSource))
            {
                GeneratedCodeInfo.AppendDocumentation(source, indent + "    ",
                    "<summary>",
                    "Identifies the " + property.Name + " value exposed by <see cref=\"" + CrefPropertyName(markupSource, property) + "\"/>.",
                    "</summary>");
                source.Append(indent).Append("    ").Append(Escape(property.Name)).AppendLine(",");
            }
        }

        source.Append(indent).AppendLine("}");
    }

    private static void AppendTypeParameters(StringBuilder source, INamedTypeSymbol type)
    {
        if (type.TypeParameters.Length > 0)
        {
            source.Append('<').Append(string.Join(", ", type.TypeParameters.Select(parameter => Escape(parameter.Name)))).Append('>');
        }
    }

    private static string AccessibilityText(Accessibility accessibility)
    {
        return accessibility switch
        {
            Accessibility.Public => "public ",
            Accessibility.Internal => "internal ",
            Accessibility.Protected => "protected ",
            Accessibility.Private => "private ",
            Accessibility.ProtectedOrInternal => "protected internal ",
            Accessibility.ProtectedAndInternal => "private protected ",
            _ => "",
        };
    }

    private static List<ITypeParameterSymbol> GetTypeParameters(INamedTypeSymbol target)
    {
        List<ITypeParameterSymbol> parameters = [];
        for (INamedTypeSymbol? type = target; type is not null; type = type.ContainingType)
        {
            parameters.InsertRange(0, type.TypeParameters);
        }

        return parameters;
    }

    private static void AppendTypeConstraints(StringBuilder source, IEnumerable<ITypeParameterSymbol> parameters)
    {
        foreach (ITypeParameterSymbol parameter in parameters)
        {
            List<string> constraints = [];
            if (parameter.HasUnmanagedTypeConstraint)
            {
                constraints.Add("unmanaged");
            }
            else if (parameter.HasValueTypeConstraint)
            {
                constraints.Add("struct");
            }
            else if (parameter.HasReferenceTypeConstraint)
            {
                constraints.Add(parameter.ReferenceTypeConstraintNullableAnnotation == NullableAnnotation.Annotated ? "class?" : "class");
            }
            else if (parameter.HasNotNullConstraint)
            {
                constraints.Add("notnull");
            }

            constraints.AddRange(parameter.ConstraintTypes.Select(TypeName));
            if (parameter.HasConstructorConstraint)
            {
                constraints.Add("new()");
            }

            if (parameter.AllowsRefLikeType)
            {
                constraints.Add("allows ref struct");
            }

            if (constraints.Count > 0)
            {
                source.Append(" where ").Append(Escape(parameter.Name)).Append(" : ").Append(string.Join(", ", constraints));
            }
        }
    }

    private static string GetKeysTypeName(INamedTypeSymbol target)
    {
        INamespaceSymbol ns = target.ContainingNamespace;
        string name = Escape(target.Name + "Keys");
        return ns.IsGlobalNamespace ? "global::" + name : "global::" + EscapeNamespace(ns) + "." + name;
    }

    private static string GetExtensionKey(INamedTypeSymbol target)
    {
        return target.ContainingNamespace.ToDisplayString() + "|" + target.Name;
    }

    private static string GetHintName(INamedTypeSymbol target, bool hasDuplicateName)
    {
        string fileName = GetFileName(target);
        if (!hasDuplicateName)
        {
            return fileName;
        }

        StringBuilder directory = new();
        foreach (char character in target.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat))
        {
            directory.Append('_').Append(((int)character).ToString("X4"));
        }
        return directory.Append('\\').Append(fileName).ToString();
    }

    private static string GetFileName(INamedTypeSymbol target)
    {
        return target.Name + "Extension.g.cs";
    }

    private static string TypeName(ITypeSymbol type)
    {
        SymbolDisplayFormat format = SymbolDisplayFormat.FullyQualifiedFormat.WithMiscellaneousOptions(SymbolDisplayFormat.FullyQualifiedFormat.MiscellaneousOptions | SymbolDisplayMiscellaneousOptions.IncludeNullableReferenceTypeModifier);
        return type.ToDisplayString(format);
    }

    private static string CrefPropertyName(INamedTypeSymbol source, IPropertySymbol property)
    {
        string typeName = source.OriginalDefinition.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat).Replace('<', '{').Replace('>', '}');
        return typeName + "." + Escape(property.Name);
    }

    private static string EscapeNamespace(INamespaceSymbol ns)
    {
        return string.Join(".", ns.ToDisplayString().Split('.').Select(Escape));
    }

    private static string Escape(string identifier)
    {
        return SyntaxFacts.GetKeywordKind(identifier) != SyntaxKind.None || SyntaxFacts.GetContextualKeywordKind(identifier) != SyntaxKind.None ? "@" + identifier : identifier;
    }
}
