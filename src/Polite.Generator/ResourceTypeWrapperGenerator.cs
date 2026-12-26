using System.Collections.Immutable;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace Polite;

[Generator(LanguageNames.CSharp)]
public sealed class ResourceTypeWrapperGenerator : IIncrementalGenerator
{
    private const string EventArgsCacheName = "__ResourceTypeWrapperPropertyChangedEventArgsCache";

    private static readonly DiagnosticDescriptor InvalidWrapper = new("POLITE003", "Cannot generate resource type wrapper", "Cannot generate resource type wrapper for '{0}': {1}", "Polite.Analyzer", DiagnosticSeverity.Error, true);

    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        IncrementalValuesProvider<INamedTypeSymbol> targets = context.SyntaxProvider.ForAttributeWithMetadataName("Polite.ResourceTypeWrapperAttribute", static (node, _) => node is TypeDeclarationSyntax, static (attributeContext, _) => (INamedTypeSymbol)attributeContext.TargetSymbol);

        context.RegisterSourceOutput(targets.Collect().Combine(context.CompilationProvider), static (context, input) => Generate(context, input.Left, input.Right));
    }

    private static void Generate(SourceProductionContext context, ImmutableArray<INamedTypeSymbol> targets, Compilation compilation)
    {
        INamedTypeSymbol[] uniqueTargets = targets.Distinct(SymbolEqualityComparer.Default).OfType<INamedTypeSymbol>().ToArray();
        HashSet<string> duplicateNames = new(uniqueTargets.GroupBy(GetFileName, StringComparer.OrdinalIgnoreCase).Where(group => group.Count() > 1).Select(group => group.Key), StringComparer.OrdinalIgnoreCase);
        DocumentationResolver documentation = new(compilation);
        HashSet<string> duplicateEnumNames = new(uniqueTargets.GroupBy(GetEnumKey, StringComparer.Ordinal).Where(group => group.Count() > 1).Select(group => group.Key), StringComparer.Ordinal);
        foreach (INamedTypeSymbol target in uniqueTargets)
        {
            AttributeData? attribute = target.GetAttributes().FirstOrDefault(a => a.AttributeClass?.ToDisplayString() == "Polite.ResourceTypeWrapperAttribute");
            if (attribute?.ConstructorArguments.FirstOrDefault().Value is not INamedTypeSymbol source)
            {
                context.ReportDiagnostic(Diagnostic.Create(InvalidWrapper, target.Locations.FirstOrDefault(), target.Name, "WrapperType must be a closed class type"));
                continue;
            }

            string? error = ValidateTarget(target);
            if (error is null && (source.TypeKind != TypeKind.Class || source.IsUnboundGenericType || IsFileLocal(source) || !compilation.IsSymbolAccessibleWithin(source, target)))
            {
                error = "WrapperType must be an accessible closed class type";
            }
            List<IPropertySymbol> properties = GetWrappedProperties(source, target, compilation, out bool isResource, out ISymbol? cultureMember);
            List<IPropertySymbol> keyProperties = source.GetMembers().OfType<IPropertySymbol>().Where(property => property.IsStatic && !property.IsIndexer).OrderBy(property => property.Name, StringComparer.Ordinal).ToList();
            bool generateInstance = HasMarkupAttribute(target) && CanGenerateInstance(target);
            string enumName = target.Name + "Keys";
            if (error is null && (target.ContainingNamespace.GetMembers(enumName).Any() || duplicateEnumNames.Contains(GetEnumKey(target))))
            {
                error = "the generated enum '" + enumName + "' conflicts with another type or target";
            }
            if (error is null && keyProperties.Any(property => property.Name == enumName || property.Name == "value__"))
            {
                error = "a source property conflicts with the generated enum name or its underlying value";
            }
            if (error is null && isResource && !CanAssignCulture(cultureMember, target, compilation))
            {
                error = "the resource Culture member must be an accessible writable static CultureInfo property or field";
            }
            if (error is null)
            {
                error = FindPropertyConflict(target, properties, generateInstance) ?? FindInvalidProperty(target, properties, compilation);
            }

            if (error is not null)
            {
                context.ReportDiagnostic(Diagnostic.Create(InvalidWrapper, target.Locations.FirstOrDefault(), target.Name, error));
                continue;
            }

            context.AddSource(GetHintName(target, duplicateNames.Contains(GetFileName(target))), SourceText.From(Render(target, source, properties, keyProperties, isResource, cultureMember, compilation, documentation, generateInstance), Encoding.UTF8));
        }
    }

    private static string GetEnumKey(INamedTypeSymbol target)
    {
        return target.ContainingNamespace.ToDisplayString() + "|" + target.Name + "Keys";
    }

    private static string? ValidateTarget(INamedTypeSymbol target)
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
                || type.DeclaringSyntaxReferences.Any(r => r.GetSyntax() is not TypeDeclarationSyntax declaration || !declaration.Modifiers.Any(SyntaxKind.PartialKeyword) || declaration.Modifiers.Any(SyntaxKind.FileKeyword))
            )
            {
                return "the target and all containing types must be non-file-local partial classes";
            }
        }

        return null;
    }

    private static List<IPropertySymbol> GetWrappedProperties(INamedTypeSymbol source, INamedTypeSymbol target, Compilation compilation, out bool isResource, out ISymbol? cultureMember)
    {
        ISymbol? resourceManager = FindResourceMember(source, "ResourceManager", "System.Resources.ResourceManager");
        cultureMember = FindResourceMember(source, "Culture", "System.Globalization.CultureInfo");
        isResource = resourceManager is not null && cultureMember is not null;
        bool resourceSource = isResource;

        return source
            .GetMembers()
            .OfType<IPropertySymbol>()
            .Where(property => property.IsStatic && !property.IsIndexer && property.GetMethod is not null && compilation.IsSymbolAccessibleWithin(property.GetMethod, target) && (!resourceSource || property.Name is not ("ResourceManager" or "Culture")))
            .OrderBy(property => property.Name, StringComparer.Ordinal)
            .ToList();
    }

    private static ISymbol? FindResourceMember(INamedTypeSymbol source, string name, string fullTypeName)
    {
        foreach (ISymbol member in source.GetMembers(name))
        {
            ITypeSymbol? type = member switch
            {
                IPropertySymbol property when property.IsStatic => property.Type,
                IFieldSymbol field when field.IsStatic => field.Type,
                _ => null,
            };
            if (type?.WithNullableAnnotation(NullableAnnotation.None).ToDisplayString() == fullTypeName)
            {
                return member;
            }
        }
        return null;
    }

    private static bool CanAssignCulture(ISymbol? member, INamedTypeSymbol target, Compilation compilation)
    {
        return member switch
        {
            IPropertySymbol property => property.SetMethod is not null && !property.SetMethod.IsInitOnly && compilation.IsSymbolAccessibleWithin(property.SetMethod, target),
            IFieldSymbol field => !field.IsReadOnly && !field.IsConst && compilation.IsSymbolAccessibleWithin(field, target),
            _ => false,
        };
    }

    private static string? FindInvalidProperty(INamedTypeSymbol target, List<IPropertySymbol> properties, Compilation compilation)
    {
        foreach (IPropertySymbol property in properties)
        {
            if (property.Name == target.Name || target.TypeParameters.Any(parameter => parameter.Name == property.Name))
            {
                return "the generated property '" + property.Name + "' conflicts with the target type or a type parameter";
            }
            if (property.Type.TypeKind is TypeKind.Pointer or TypeKind.FunctionPointer || !compilation.IsSymbolAccessibleWithin(property.Type, target.ContainingAssembly) || (IsExternallyVisible(target) && !IsPublicType(property.Type)))
            {
                return "the type of property '" + property.Name + "' is not sufficiently accessible or requires unsafe code";
            }
        }
        return null;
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

    private static bool IsExternallyVisible(INamedTypeSymbol type)
    {
        for (INamedTypeSymbol? current = type; current is not null; current = current.ContainingType)
        {
            if (current.DeclaredAccessibility is not (Accessibility.Public or Accessibility.Protected or Accessibility.ProtectedOrInternal))
            {
                return false;
            }
        }
        return true;
    }

    private static bool IsPublicType(ITypeSymbol type)
    {
        if (type is IArrayTypeSymbol array)
        {
            return IsPublicType(array.ElementType);
        }
        if (type is INamedTypeSymbol named)
        {
            for (INamedTypeSymbol? current = named; current is not null; current = current.ContainingType)
            {
                if (current.DeclaredAccessibility != Accessibility.Public || !current.TypeArguments.All(IsPublicType))
                {
                    return false;
                }
            }
            return true;
        }
        return type.TypeKind is not (TypeKind.Pointer or TypeKind.FunctionPointer);
    }

    private static bool HasMarkupAttribute(INamedTypeSymbol target)
    {
        return target.GetAttributes().Any(attribute => attribute.AttributeClass?.ToDisplayString() == "Polite.Wpf.ResourceTypeMarkupAttribute");
    }

    private static bool CanGenerateInstance(INamedTypeSymbol target)
    {
        if (target.IsAbstract || target.IsStatic || HasInstanceMember(target))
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

    private static string? FindPropertyConflict(INamedTypeSymbol target, List<IPropertySymbol> properties, bool generateInstance)
    {
        if (
            target.Name is "PropertyChanged" or "Refresh" or "GetString"
            || target.TypeParameters.Any(parameter => parameter.Name is "PropertyChanged" or "Refresh" or "GetString" or EventArgsCacheName)
            || target.GetMembers("PropertyChanged").Length != 0
            || target.GetMembers("Refresh").Length != 0
            || target.GetMembers("GetString").Length != 0
        )
        {
            return "the generated PropertyChanged event or Refresh method conflicts with an existing member, type, or type parameter";
        }

        if (target.Name == EventArgsCacheName || target.GetMembers(EventArgsCacheName).Length != 0)
        {
            return "the generated PropertyChangedEventArgs cache conflicts with an existing nested type";
        }

        bool hasInstanceTypeParameter = false;
        for (INamedTypeSymbol? type = target; type is not null; type = type.ContainingType)
        {
            if (type.TypeParameters.Any(parameter => parameter.Name == "Instance"))
            {
                hasInstanceTypeParameter = true;
                break;
            }
        }
        if (generateInstance && (target.Name == "Instance" || hasInstanceTypeParameter || properties.Any(property => property.Name == "Instance")))
        {
            return "the generated Instance property conflicts with the target type, a type parameter, or a generated property";
        }

        if (properties.Any(property => property.Name is "PropertyChanged" or "Refresh" or "GetString" or EventArgsCacheName))
        {
            return "a generated property conflicts with the generated event, Refresh method, or PropertyChangedEventArgs cache";
        }

        foreach (IPropertySymbol property in properties)
        {
            if (target.GetMembers(property.Name).Length != 0)
            {
                return "the generated property '" + property.Name + "' conflicts with an existing member";
            }
        }

        return null;
    }

    private static string Render(INamedTypeSymbol target, INamedTypeSymbol source, List<IPropertySymbol> properties, List<IPropertySymbol> keyProperties, bool isResource, ISymbol? cultureMember, Compilation compilation, DocumentationResolver documentation, bool generateInstance)
    {
        StringBuilder result = new("// <auto-generated/>\n#nullable enable\n\n");
        INamespaceSymbol ns = target.ContainingNamespace;
        string indent = "";
        if (!ns.IsGlobalNamespace)
        {
            result.Append("namespace ").Append(EscapeNamespace(ns)).Append("\n{\n");
            indent = "    ";
        }

        string enumName = Escape(target.Name + "Keys");
        string enumType = (ns.IsGlobalNamespace ? "global::" : "global::" + EscapeNamespace(ns) + ".") + enumName;
        result.Append(indent).Append("/// <summary>\n");
        result.Append(indent).Append("/// Identifies the values exposed by the ").Append(target.Name).Append(" wrapper.\n");
        result.Append(indent).Append("/// </summary>\n");
        result.Append(indent).Append("public enum ").Append(enumName).Append("\n").Append(indent).Append("{\n");
        foreach (IPropertySymbol property in keyProperties)
        {
            if (string.IsNullOrWhiteSpace(documentation.GetXml(property)))
            {
                result.Append(indent).Append("    /// <summary>\n");
                result.Append(indent).Append("    /// Identifies the ").Append(property.Name).Append(" value exposed by the wrapper.\n");
                result.Append(indent).Append("    /// </summary>\n");
            }
            DocumentationResolver.AppendComments(result, property, indent + "    ");
            documentation.AppendDocumentation(result, property, indent + "    ");
            result.Append(indent).Append("    ").Append(Escape(property.Name)).Append(",\n");
        }
        result.Append(indent).Append("}\n\n");

        Stack<INamedTypeSymbol> containingTypes = new();
        for (INamedTypeSymbol? type = target; type is not null; type = type.ContainingType)
        {
            containingTypes.Push(type);
        }

        foreach (INamedTypeSymbol type in containingTypes)
        {
            result.Append(indent).Append(AccessibilityText(type.DeclaredAccessibility));
            if (type.IsStatic)
            {
                result.Append("static ");
            }
            else if (type.IsAbstract)
            {
                result.Append("abstract ");
            }
            else if (type.IsSealed)
            {
                result.Append("sealed ");
            }
            result.Append(type.IsRecord ? "partial record class " : "partial class ").Append(Escape(type.Name));
            AppendTypeParameters(result, type);
            if (SymbolEqualityComparer.Default.Equals(type, target))
            {
                result.Append(" : global::System.ComponentModel.INotifyPropertyChanged");
            }
            AppendTypeConstraints(result, type);
            result.Append("\n").Append(indent).Append("{\n");
            indent += "    ";
        }

        if (generateInstance)
        {
            result.Append(indent).Append("/// <summary>\n");
            result.Append(indent).Append("/// Gets the shared singleton instance of the wrapper.\n");
            result.Append(indent).Append("/// </summary>\n");
            result.Append(indent).Append("public static ").Append(TypeName(target)).Append(" Instance { get; } = new ").Append(TypeName(target)).Append("();\n\n");
        }

        result.Append(indent).Append("/// <summary>\n");
        result.Append(indent).Append("/// Occurs when the wrapped values change, for example after the wrapper is refreshed.\n");
        result.Append(indent).Append("/// </summary>\n");
        result.Append(indent).Append("public event global::System.ComponentModel.PropertyChangedEventHandler? PropertyChanged;\n\n");
        result.Append(indent).Append("/// <summary>\n");
        result.Append(indent).Append("/// Caches the property changed event arguments raised for each wrapped property.\n");
        result.Append(indent).Append("/// </summary>\n");
        result.Append(indent).Append("private static class ").Append(EventArgsCacheName).Append("\n").Append(indent).Append("{\n");
        foreach (IPropertySymbol property in properties)
        {
            result.Append(indent).Append("    /// <summary>\n");
            result.Append(indent).Append("    /// Provides the event arguments raised when the ").Append(property.Name).Append(" value changes.\n");
            result.Append(indent).Append("    /// </summary>\n");
            result.Append(indent).Append("    internal static readonly global::System.ComponentModel.PropertyChangedEventArgs ").Append(Escape(property.Name)).Append(" = new(nameof(").Append(TypeName(source)).Append('.').Append(Escape(property.Name)).Append("));\n");
        }
        result.Append(indent).Append("}\n\n");
        foreach (IPropertySymbol property in properties)
        {
            if (string.IsNullOrWhiteSpace(documentation.GetXml(property)))
            {
                result.Append(indent).Append("/// <summary>\n");
                result.Append(indent).Append("/// Gets the ").Append(property.Name).Append(" value from the wrapped source.\n");
                result.Append(indent).Append("/// </summary>\n");
            }
            DocumentationResolver.AppendComments(result, property, indent);
            documentation.AppendDocumentation(result, property, indent);
            result.Append(indent).Append("public ").Append(TypeName(property.Type)).Append(' ').Append(Escape(property.Name)).Append(" => ").Append(TypeName(source)).Append('.').Append(Escape(property.Name)).Append(";\n");
        }

        result.Append('\n').Append(indent).Append("/// <summary>\n");
        result.Append(indent).Append("/// Returns the string value associated with the specified key.\n");
        result.Append(indent).Append("/// </summary>\n");
        result.Append(indent).Append("/// <param name=\"item\">The key that identifies the requested value.</param>\n");
        result.Append(indent).Append("/// <returns>The string value exposed by the wrapped source.</returns>\n");
        result.Append(indent).Append("/// <remarks>Throws when the key does not map to an accessible string property of the wrapped source.</remarks>\n");
        result.Append(indent).Append("public static string? GetString(").Append(enumType).Append(" item)\n").Append(indent).Append("{\n");
        result.Append(indent).Append("    return item switch\n").Append(indent).Append("    {\n");
        foreach (IPropertySymbol property in keyProperties)
        {
            result.Append(indent).Append("        ").Append(enumType).Append('.').Append(Escape(property.Name)).Append(" => ");
            if (property.Type.SpecialType == SpecialType.System_String && property.GetMethod is not null && compilation.IsSymbolAccessibleWithin(property.GetMethod, target))
            {
                result.Append(TypeName(source)).Append('.').Append(Escape(property.Name));
            }
            else
            {
                result.Append("throw new global::System.InvalidOperationException(\"The selected property is not an accessible string property.\")");
            }
            result.Append(",\n");
        }
        result.Append(indent).Append("        _ => throw new global::System.ArgumentOutOfRangeException(nameof(item), item, \"Unknown resource item.\"),\n").Append(indent).Append("    };\n").Append(indent).Append("}\n");

        result.Append('\n').Append(indent).Append("/// <summary>\n");
        result.Append(indent).Append("/// Raises the change notification for every wrapped property so that bindings re-read their values.\n");
        result.Append(indent).Append("/// </summary>\n");
        if (isResource)
        {
            result.Append(indent).Append("/// <param name=\"Culture\">The culture applied to the wrapped source, or null to use the current UI culture.</param>\n");
        }
        result.Append(indent).Append("public void Refresh(");
        if (isResource)
        {
            result.Append("global::System.Globalization.CultureInfo? Culture");
        }
        result.Append(")\n").Append(indent).Append("{\n");
        string bodyIndent = indent + "    ";
        if (isResource)
        {
            result.Append(bodyIndent).Append(TypeName(source)).Append('.').Append(Escape(cultureMember!.Name)).Append(" = Culture;\n");
        }
        foreach (IPropertySymbol property in properties)
        {
            result.Append(bodyIndent).Append("PropertyChanged?.Invoke(this, ").Append(EventArgsCacheName).Append('.').Append(Escape(property.Name)).Append(");\n");
        }
        result.Append(indent).Append("}\n");

        foreach (INamedTypeSymbol _ in containingTypes)
        {
            indent = indent.Substring(0, indent.Length - 4);
            result.Append(indent).Append("}\n");
        }
        if (!ns.IsGlobalNamespace)
        {
            result.Append("}\n");
        }
        return result.ToString();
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
        string name = target.Name;
        string upperName = name.ToUpperInvariant();
        bool reserved = upperName is "CON" or "PRN" or "AUX" or "NUL" || (upperName.Length == 4 && (upperName.StartsWith("COM", StringComparison.Ordinal) || upperName.StartsWith("LPT", StringComparison.Ordinal)) && upperName[3] is >= '1' and <= '9');
        return (reserved ? "_" : "") + name + ".g.cs";
    }

    private static string TypeName(ITypeSymbol type)
    {
        SymbolDisplayFormat format = SymbolDisplayFormat.FullyQualifiedFormat.WithMiscellaneousOptions(SymbolDisplayFormat.FullyQualifiedFormat.MiscellaneousOptions | SymbolDisplayMiscellaneousOptions.IncludeNullableReferenceTypeModifier);
        return type.ToDisplayString(format);
    }

    private static void AppendTypeParameters(StringBuilder result, INamedTypeSymbol type)
    {
        if (type.TypeParameters.Length > 0)
        {
            result.Append('<').Append(string.Join(", ", type.TypeParameters.Select(parameter => Escape(parameter.Name)))).Append('>');
        }
    }

    private static void AppendTypeConstraints(StringBuilder result, INamedTypeSymbol type)
    {
        foreach (ITypeParameterSymbol parameter in type.TypeParameters)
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
                result.Append(" where ").Append(Escape(parameter.Name)).Append(" : ").Append(string.Join(", ", constraints));
            }
        }
    }

    private static string EscapeNamespace(INamespaceSymbol ns)
    {
        return string.Join(".", ns.ToDisplayString().Split('.').Select(Escape));
    }

    private static string AccessibilityText(Accessibility accessibility)
    {
        return accessibility switch
        {
            Accessibility.Public => "public ",
            Accessibility.Protected => "protected ",
            Accessibility.Internal => "internal ",
            Accessibility.Private => "private ",
            Accessibility.ProtectedAndInternal => "private protected ",
            Accessibility.ProtectedOrInternal => "protected internal ",
            _ => "",
        };
    }

    private static string Escape(string identifier)
    {
        return SyntaxFacts.GetKeywordKind(identifier) != SyntaxKind.None || SyntaxFacts.GetContextualKeywordKind(identifier) != SyntaxKind.None ? "@" + identifier : identifier;
    }
}
