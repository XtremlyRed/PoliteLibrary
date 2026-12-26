using System.Collections.Immutable;
using System.Globalization;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace Polite;

[Generator(LanguageNames.CSharp)]
public sealed class TypeWrapperGenerator : IIncrementalGenerator
{
    private static readonly DiagnosticDescriptor InvalidWrapper = new("POLITE004", "Cannot generate type wrapper", "Cannot generate type wrapper for '{0}': {1}", "Polite.Analyzer", DiagnosticSeverity.Error, true);

    private static readonly SymbolDisplayFormat TypeFormat = SymbolDisplayFormat.FullyQualifiedFormat.WithMiscellaneousOptions(
        SymbolDisplayFormat.FullyQualifiedFormat.MiscellaneousOptions | SymbolDisplayMiscellaneousOptions.IncludeNullableReferenceTypeModifier | SymbolDisplayMiscellaneousOptions.EscapeKeywordIdentifiers
    );

    private static readonly SymbolDisplayFormat ParameterFormat = new(
        globalNamespaceStyle: SymbolDisplayGlobalNamespaceStyle.Included,
        typeQualificationStyle: SymbolDisplayTypeQualificationStyle.NameAndContainingTypesAndNamespaces,
        genericsOptions: SymbolDisplayGenericsOptions.IncludeTypeParameters,
        parameterOptions: SymbolDisplayParameterOptions.IncludeType | SymbolDisplayParameterOptions.IncludeName | SymbolDisplayParameterOptions.IncludeParamsRefOut | SymbolDisplayParameterOptions.IncludeDefaultValue,
        miscellaneousOptions: SymbolDisplayMiscellaneousOptions.EscapeKeywordIdentifiers | SymbolDisplayMiscellaneousOptions.IncludeNullableReferenceTypeModifier | SymbolDisplayMiscellaneousOptions.UseSpecialTypes
    );

    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        IncrementalValuesProvider<INamedTypeSymbol> targets = context.SyntaxProvider.ForAttributeWithMetadataName("Polite.TypeWrapperAttribute", static (node, _) => node is TypeDeclarationSyntax, static (attributeContext, _) => (INamedTypeSymbol)attributeContext.TargetSymbol);

        context.RegisterSourceOutput(targets.Collect().Combine(context.CompilationProvider), static (context, input) => Generate(context, input.Left, input.Right));
    }

    private static void Generate(SourceProductionContext context, ImmutableArray<INamedTypeSymbol> targets, Compilation compilation)
    {
        INamedTypeSymbol[] uniqueTargets = targets.Distinct(SymbolEqualityComparer.Default).OfType<INamedTypeSymbol>().ToArray();
        HashSet<string> duplicateNames = new(uniqueTargets.GroupBy(GetFileName, StringComparer.OrdinalIgnoreCase).Where(group => group.Count() > 1).Select(group => group.Key), StringComparer.OrdinalIgnoreCase);
        DocumentationResolver documentation = new(compilation);
        foreach (INamedTypeSymbol target in uniqueTargets)
        {
            AttributeData? attribute = target.GetAttributes().FirstOrDefault(a => a.AttributeClass?.ToDisplayString() == "Polite.TypeWrapperAttribute");
            Location location = attribute?.ApplicationSyntaxReference?.GetSyntax().GetLocation() ?? target.Locations.FirstOrDefault() ?? Location.None;
            void Report(string message)
            {
                context.ReportDiagnostic(Diagnostic.Create(InvalidWrapper, location, target.Name, message));
            }

            string? error = ValidateTarget(target);
            if (error is not null)
            {
                Report(error);
                continue;
            }

            if (attribute is null || attribute.ConstructorArguments.Length == 0 || attribute.ConstructorArguments[0].Value is not INamedTypeSymbol source)
            {
                Report("WrapperType must be a closed class type");
                continue;
            }

            if (source.TypeKind != TypeKind.Class || source.IsStatic || source.IsUnboundGenericType || IsFileLocal(source) || !compilation.IsSymbolAccessibleWithin(source, target))
            {
                Report("WrapperType must be an accessible, non-static, closed class type");
                continue;
            }

            if (!IsAtLeastAsAccessible(source, target))
            {
                Report("WrapperType must be at least as accessible as the target class");
                continue;
            }

            if (SymbolEqualityComparer.Default.Equals(source, target))
            {
                Report("WrapperType cannot be the target class itself");
                continue;
            }

            bool hasPublicParameterlessConstructor = CanConstructParameterless(source);
            if (target.InstanceConstructors.Any(c => !c.IsImplicitlyDeclared && ((c.Parameters.Length == 1 && c.Parameters[0].RefKind == RefKind.None && SymbolEqualityComparer.Default.Equals(c.Parameters[0].Type, source)) || (hasPublicParameterlessConstructor && c.Parameters.Length == 0))))
            {
                Report("a generated constructor conflicts with an existing constructor");
                continue;
            }

            List<IMethodSymbol> methods = [];
            HashSet<string> signatures = new(StringComparer.Ordinal);
            string? conflict = null;
            for (INamedTypeSymbol? type = source; type is not null && type.SpecialType != SpecialType.System_Object; type = type.BaseType)
            {
                foreach (IMethodSymbol method in type.GetMembers().OfType<IMethodSymbol>())
                {
                    if (method.MethodKind != MethodKind.Ordinary || method.DeclaredAccessibility != Accessibility.Public || method.IsImplicitlyDeclared)
                    {
                        continue;
                    }

                    string signature = method.Name + "`" + method.Arity.ToString(CultureInfo.InvariantCulture) + "(" + string.Join(",", method.Parameters.Select(p => (p.RefKind == RefKind.None ? "" : "ref ") + SignatureType(p.Type))) + ")";
                    if (!signatures.Add(signature))
                    {
                        continue;
                    }

                    if ((method.IsPartialDefinition && method.PartialImplementationPart is null) || IsUnsafeMethod(method) || method.IsVararg || method.Parameters.Any(p => p.RefKind == RefKind.RefReadOnlyParameter))
                    {
                        continue;
                    }

                    if (ReturnsSource(method, source) && (method.ReturnsByRef || method.ReturnsByRefReadonly || (method.IsStatic && (target.IsAbstract || HasRequiredMembers(target))) || HasShadowedTypeParameter(method, target)))
                    {
                        continue;
                    }

                    if (method.Name == target.Name || TypeParameterNameExists(target, method.Name) || target.GetMembers(method.Name).Length != 0)
                    {
                        conflict = "source method '" + method.Name + "' conflicts with a wrapper member or type parameter";
                        break;
                    }

                    methods.Add(method);
                }

                if (conflict is not null)
                {
                    break;
                }
            }

            if (conflict is not null)
            {
                Report(conflict);
                continue;
            }

            List<IPropertySymbol> properties = [];
            HashSet<string> hiddenNames = new(StringComparer.Ordinal);
            HashSet<string> indexerSignatures = new(StringComparer.Ordinal);
            for (INamedTypeSymbol? type = source; type is not null && type.SpecialType != SpecialType.System_Object; type = type.BaseType)
            {
                foreach (IPropertySymbol property in type.GetMembers().OfType<IPropertySymbol>())
                {
                    if (property.DeclaredAccessibility != Accessibility.Public || property.IsImplicitlyDeclared)
                    {
                        continue;
                    }

                    if (property.IsIndexer)
                    {
                        string indexerSignature = string.Join(",", property.Parameters.Select(p => SignatureType(p.Type)));
                        if (!indexerSignatures.Add(indexerSignature))
                        {
                            continue;
                        }
                    }
                    else if (hiddenNames.Contains(property.Name))
                    {
                        continue;
                    }

                    bool get = property.GetMethod?.DeclaredAccessibility == Accessibility.Public;
                    bool set = property.SetMethod?.DeclaredAccessibility == Accessibility.Public && !property.SetMethod.IsInitOnly;
                    if (!get && !set)
                    {
                        continue;
                    }

                    if (IsUnsafeProperty(property))
                    {
                        continue;
                    }

                    if (!property.IsIndexer)
                    {
                        for (int i = methods.Count - 1; i >= 0; i--)
                        {
                            IMethodSymbol method = methods[i];
                            if (method.Name != property.Name)
                            {
                                continue;
                            }

                            if (IsBaseTypeOf(method.ContainingType, property.ContainingType))
                            {
                                methods.RemoveAt(i);
                            }
                            else if (IsBaseTypeOf(property.ContainingType, method.ContainingType))
                            {
                                get = set = false;
                            }
                        }

                        if (!get && !set)
                        {
                            continue;
                        }
                    }

                    if (property.IsIndexer)
                    {
                        if (target.GetMembers().OfType<IPropertySymbol>().Any(p => p.IsIndexer))
                        {
                            conflict = "source indexer conflicts with an existing wrapper indexer";
                            break;
                        }
                    }
                    else if (property.Name == target.Name || TypeParameterNameExists(target, property.Name) || target.GetMembers(property.Name).Length != 0 || methods.Any(m => m.Name == property.Name))
                    {
                        conflict = "source property '" + property.Name + "' conflicts with a wrapper member or type parameter";
                        break;
                    }

                    properties.Add(property);
                }

                if (conflict is not null)
                {
                    break;
                }

                foreach (ISymbol member in type.GetMembers())
                {
                    if (member is not IPropertySymbol { IsIndexer: true })
                    {
                        hiddenNames.Add(member.Name);
                    }
                }
            }

            if (conflict is not null)
            {
                Report(conflict);
                continue;
            }

            string field = GetFieldName(source, target, methods, properties);
            context.AddSource(GetHintName(target, duplicateNames.Contains(GetFileName(target))), SourceText.From(Render(documentation, target, source, methods, properties, hasPublicParameterlessConstructor, field), Encoding.UTF8));
        }
    }

    private static string? ValidateTarget(INamedTypeSymbol target)
    {
        if (target.TypeKind != TypeKind.Class || target.IsStatic || target.IsRecord)
        {
            return "the target must be a non-static, non-record partial class";
        }

        if (target.DeclaringSyntaxReferences.Any(r => r.GetSyntax() is ClassDeclarationSyntax { ParameterList: not null }))
        {
            return "the target class cannot declare a primary constructor";
        }

        for (INamedTypeSymbol? type = target; type is not null; type = type.ContainingType)
        {
            if (
                type.TypeKind != TypeKind.Class
                || type.IsRecord
                || type.DeclaringSyntaxReferences.Length == 0
                || type.DeclaringSyntaxReferences.Any(r => r.GetSyntax() is not TypeDeclarationSyntax declaration || !declaration.Modifiers.Any(SyntaxKind.PartialKeyword) || declaration.Modifiers.Any(SyntaxKind.FileKeyword))
            )
            {
                return "the target and all containing types must be non-record, non-file-local partial classes";
            }
        }

        return null;
    }

    private static bool CanConstructParameterless(INamedTypeSymbol source)
    {
        if (source.IsAbstract)
        {
            return false;
        }

        bool hasRequiredMembers = HasRequiredMembers(source);
        return source.InstanceConstructors.Any(c => c.Parameters.Length == 0 && c.DeclaredAccessibility == Accessibility.Public && (!hasRequiredMembers || c.GetAttributes().Any(a => a.AttributeClass?.ToDisplayString() == "System.Diagnostics.CodeAnalysis.SetsRequiredMembersAttribute")));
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

    private static bool IsAtLeastAsAccessible(INamedTypeSymbol source, INamedTypeSymbol target)
    {
        if (AccessibilityRank(source) < AccessibilityRank(target))
        {
            return false;
        }

        return !IsExternallyVisible(target) || IsExternallyVisible(source);
    }

    private static int AccessibilityRank(INamedTypeSymbol type)
    {
        int rank = 6;
        for (INamedTypeSymbol? current = type; current is not null; current = current.ContainingType)
        {
            rank = Math.Min(
                rank,
                current.DeclaredAccessibility switch
                {
                    Accessibility.Public => 6,
                    Accessibility.ProtectedOrInternal => 5,
                    Accessibility.Internal or Accessibility.Protected => 4,
                    Accessibility.ProtectedAndInternal => 3,
                    Accessibility.Private => 2,
                    _ => 0,
                }
            );
        }

        return rank;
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

    private static string GetFieldName(INamedTypeSymbol source, INamedTypeSymbol target, List<IMethodSymbol> methods, List<IPropertySymbol> properties)
    {
        string name = source.Name;
        int prefixLength = 0;
        while (prefixLength < name.Length && char.IsUpper(name[prefixLength]) && (prefixLength == 0 || prefixLength + 1 == name.Length || !char.IsLower(name[prefixLength + 1])))
        {
            prefixLength++;
        }

        string prefix = name.Substring(0, prefixLength).ToLowerInvariant() + name.Substring(prefixLength);
        HashSet<string> occupied = new(methods.Select(m => m.Name), StringComparer.Ordinal);
        foreach (IPropertySymbol property in properties)
        {
            occupied.Add(property.Name);
        }

        for (INamedTypeSymbol? type = target; type is not null; type = type.ContainingType)
        {
            foreach (ITypeParameterSymbol parameter in type.TypeParameters)
            {
                occupied.Add(parameter.Name);
            }
        }

        occupied.Add(target.Name);
        for (INamedTypeSymbol? type = target; type is not null; type = type.BaseType)
        {
            foreach (ISymbol member in type.GetMembers())
            {
                occupied.Add(member.Name);
            }
        }

        string field = prefix;
        int suffix = 1;
        while (occupied.Contains(field))
        {
            field = prefix + suffix++.ToString(CultureInfo.InvariantCulture);
        }

        return Escape(field);
    }

    private static string SignatureType(ITypeSymbol type)
    {
        if (type is ITypeParameterSymbol parameter && parameter.TypeParameterKind == TypeParameterKind.Method)
        {
            return "!!" + parameter.Ordinal.ToString(CultureInfo.InvariantCulture);
        }

        if (type is IArrayTypeSymbol array)
        {
            return SignatureType(array.ElementType) + "[" + new string(',', array.Rank - 1) + "]";
        }

        if (type.TypeKind == TypeKind.Dynamic || type.SpecialType == SpecialType.System_Object)
        {
            return "global::System.Object";
        }

        if (type is INamedTypeSymbol named && named.IsGenericType)
        {
            named = named.TupleUnderlyingType ?? named;
            return named.OriginalDefinition.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat) + "<" + string.Join(",", named.TypeArguments.Select(SignatureType)) + ">";
        }

        return type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
    }

    private static bool IsBaseTypeOf(INamedTypeSymbol possibleBase, INamedTypeSymbol type)
    {
        for (INamedTypeSymbol? current = type.BaseType; current is not null; current = current.BaseType)
        {
            if (SymbolEqualityComparer.Default.Equals(current, possibleBase))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsUnsafe(ITypeSymbol type)
    {
        if (type.TypeKind is TypeKind.Pointer or TypeKind.FunctionPointer)
        {
            return true;
        }

        if (type is IArrayTypeSymbol array)
        {
            return IsUnsafe(array.ElementType);
        }

        if (type is INamedTypeSymbol named)
        {
            return named.TypeArguments.Any(IsUnsafe);
        }

        return false;
    }

    private static bool IsUnsafeMethod(IMethodSymbol method)
    {
        if (IsUnsafe(method.ReturnType) || method.Parameters.Any(p => IsUnsafe(p.Type)))
        {
            return true;
        }

        foreach (SyntaxReference reference in method.DeclaringSyntaxReferences)
        {
            if (reference.GetSyntax() is MethodDeclarationSyntax declaration && declaration.Modifiers.Any(SyntaxKind.UnsafeKeyword))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsUnsafeProperty(IPropertySymbol property)
    {
        if (IsUnsafe(property.Type) || property.Parameters.Any(p => IsUnsafe(p.Type)))
        {
            return true;
        }

        foreach (SyntaxReference reference in property.DeclaringSyntaxReferences)
        {
            if (reference.GetSyntax() is BasePropertyDeclarationSyntax declaration)
            {
                if (declaration.Modifiers.Any(SyntaxKind.UnsafeKeyword) || declaration.AccessorList?.Accessors.Any(accessor => accessor.Modifiers.Any(SyntaxKind.UnsafeKeyword)) == true)
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static bool ReturnsSource(IMethodSymbol method, INamedTypeSymbol source)
    {
        return SymbolEqualityComparer.Default.Equals(method.ReturnType, source);
    }

    private static bool HasRequiredMembers(INamedTypeSymbol type)
    {
        for (INamedTypeSymbol? current = type; current is not null; current = current.BaseType)
        {
            if (current.GetMembers().Any(m => (m is IPropertySymbol property && property.IsRequired) || (m is IFieldSymbol field && field.IsRequired)))
            {
                return true;
            }
        }

        return false;
    }

    private static bool HasShadowedTypeParameter(IMethodSymbol method, INamedTypeSymbol target)
    {
        for (INamedTypeSymbol? current = target; current is not null; current = current.ContainingType)
        {
            if (current.TypeParameters.Any(t => method.TypeParameters.Any(p => p.Name == t.Name)))
            {
                return true;
            }
        }

        return false;
    }

    private static bool TypeParameterNameExists(INamedTypeSymbol type, string name)
    {
        for (INamedTypeSymbol? current = type; current is not null; current = current.ContainingType)
        {
            if (current.TypeParameters.Any(p => p.Name == name))
            {
                return true;
            }
        }

        return false;
    }

    private static string MethodSignature(IMethodSymbol method, INamedTypeSymbol source, INamedTypeSymbol target)
    {
        StringBuilder result = new();
        if (method.ReturnsByRefReadonly)
        {
            result.Append("ref readonly ");
        }
        else if (method.ReturnsByRef)
        {
            result.Append("ref ");
        }

        if (ReturnsSource(method, source))
        {
            result.Append(target.ToDisplayString(TypeFormat));
            if (method.ReturnNullableAnnotation == NullableAnnotation.Annotated)
            {
                result.Append('?');
            }
        }
        else
        {
            result.Append(method.ReturnType.ToDisplayString(TypeFormat));
        }

        result.Append(' ').Append(Escape(method.Name));
        if (method.TypeParameters.Length > 0)
        {
            result.Append('<').Append(string.Join(", ", method.TypeParameters.Select(parameter => Escape(parameter.Name)))).Append('>');
        }

        result.Append('(').Append(string.Join(", ", method.Parameters.Select(parameter => parameter.ToDisplayString(ParameterFormat)))).Append(')');
        AppendTypeParameterConstraints(result, method.TypeParameters);
        return result.ToString();
    }

    private static string Escape(string identifier)
    {
        return SyntaxFacts.GetKeywordKind(identifier) != SyntaxKind.None || SyntaxFacts.GetContextualKeywordKind(identifier) != SyntaxKind.None ? "@" + identifier : identifier;
    }

    private static string TypeParameters(INamedTypeSymbol type)
    {
        return type.TypeParameters.Length == 0 ? "" : "<" + string.Join(", ", type.TypeParameters.Select(parameter => Escape(parameter.Name))) + ">";
    }

    private static string CrefTypeName(INamedTypeSymbol type)
    {
        return type.OriginalDefinition.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat).Replace('<', '{').Replace('>', '}');
    }

    private static string CrefPropertyName(INamedTypeSymbol type, IPropertySymbol property)
    {
        return CrefTypeName(type) + "." + Escape(property.Name);
    }

    private static void AppendTypeParameterConstraints(StringBuilder result, ImmutableArray<ITypeParameterSymbol> typeParameters)
    {
        foreach (ITypeParameterSymbol parameter in typeParameters)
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

            constraints.AddRange(parameter.ConstraintTypes.Select(type => type.ToDisplayString(TypeFormat)));
            if (parameter.HasConstructorConstraint && !parameter.HasValueTypeConstraint && !parameter.HasUnmanagedTypeConstraint)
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
            directory.Append('_').Append(((int)character).ToString("X4", CultureInfo.InvariantCulture));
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

    private static bool IsObjectMethod(IMethodSymbol method)
    {
        if (method.Name == "ToString" && method.Parameters.Length == 0 && method.ReturnType.SpecialType == SpecialType.System_String)
        {
            return true;
        }

        if (method.Name == "GetHashCode" && method.Parameters.Length == 0 && method.ReturnType.SpecialType == SpecialType.System_Int32)
        {
            return true;
        }

        if (method.Name == "GetType" && method.Parameters.Length == 0 && method.ReturnType.ToDisplayString() == "System.Type")
        {
            return true;
        }

        if (method.Name == "MemberwiseClone" && method.Parameters.Length == 0 && method.ReturnType.SpecialType == SpecialType.System_Object)
        {
            return true;
        }

        if (method.ReturnType.SpecialType != SpecialType.System_Boolean)
        {
            return false;
        }

        if (method.Name == "Equals")
        {
            if (method.IsStatic)
            {
                return method.Parameters.Length == 2 && method.Parameters.All(parameter => parameter.Type.SpecialType == SpecialType.System_Object);
            }

            return method.Parameters.Length == 1 && method.Parameters[0].Type.SpecialType == SpecialType.System_Object;
        }

        return method.IsStatic
            && method.Name == "ReferenceEquals"
            && method.Parameters.Length == 2
            && method.Parameters.All(parameter => parameter.Type.SpecialType == SpecialType.System_Object);
    }

    private static bool IsObjectMemberName(string name)
    {
        return name is "ToString" or "GetHashCode" or "GetType" or "MemberwiseClone" or "Equals" or "ReferenceEquals";
    }

    private static string IndexerParameters(IPropertySymbol property, out List<string> names)
    {
        names = [];
        List<string> parts = [];
        foreach (IParameterSymbol parameter in property.Parameters)
        {
            string name = parameter.Name == "value" ? "__value" : parameter.Name;
            while (names.Contains(name))
            {
                name += "_";
            }

            names.Add(name);
            parts.Add(parameter.Type.ToDisplayString(TypeFormat) + " " + Escape(name));
        }

        return string.Join(", ", parts);
    }

    private static string Render(DocumentationResolver documentation, INamedTypeSymbol target, INamedTypeSymbol source, List<IMethodSymbol> methods, List<IPropertySymbol> properties, bool hasPublicParameterlessConstructor, string field)
    {
        StringBuilder text = new("// <auto-generated/>\n#nullable enable\n\n");
        string generated = "[global::System.CodeDom.Compiler.GeneratedCodeAttribute(\"" + typeof(TypeWrapperGenerator).FullName + "\", \"" + typeof(TypeWrapperGenerator).Assembly.GetName().Version!.ToString() + "\")]\n";
        string indent = "";
        INamespaceSymbol ns = target.ContainingNamespace;
        if (!ns.IsGlobalNamespace)
        {
            text.Append("namespace ").Append(EscapeNamespace(ns)).Append("\n{\n");
            indent = "    ";
        }

        Stack<INamedTypeSymbol> enclosing = new();
        for (INamedTypeSymbol? type = target.ContainingType; type is not null; type = type.ContainingType)
        {
            enclosing.Push(type);
        }

        foreach (INamedTypeSymbol type in enclosing)
        {
            text.Append(indent).Append(AccessibilityText(type.DeclaredAccessibility));
            if (type.IsStatic)
            {
                text.Append("static ");
            }
            else if (type.IsAbstract)
            {
                text.Append("abstract ");
            }
            else if (type.IsSealed)
            {
                text.Append("sealed ");
            }

            text.Append("partial class ").Append(Escape(type.Name)).Append(TypeParameters(type));
            StringBuilder constraints = new();
            AppendTypeParameterConstraints(constraints, type.TypeParameters);
            text.Append(constraints).Append("\n").Append(indent).Append("{\n");
            indent += "    ";
        }

        string sourceName = source.ToDisplayString(TypeFormat);
        string targetName = target.ToDisplayString(TypeFormat);
        string className = Escape(target.Name);
        string targetIndent = indent;
        DocumentationResolver.AppendComments(text, source, targetIndent);
        if (string.IsNullOrWhiteSpace(documentation.GetXml(target)))
        {
            documentation.AppendDocumentation(text, source, targetIndent, target);
        }

        if (!target.GetAttributes().Any(a => a.AttributeClass?.ToDisplayString() == "System.CodeDom.Compiler.GeneratedCodeAttribute"))
        {
            text.Append(targetIndent).Append(generated);
        }

        text.Append(targetIndent).Append(AccessibilityText(target.DeclaredAccessibility));
        if (target.IsAbstract)
        {
            text.Append("abstract ");
        }
        else if (target.IsSealed)
        {
            text.Append("sealed ");
        }

        text.Append("partial class ").Append(className).Append(TypeParameters(target));
        StringBuilder targetConstraints = new();
        AppendTypeParameterConstraints(targetConstraints, target.TypeParameters);
        text.Append(targetConstraints).Append("\n").Append(targetIndent).Append("{\n");
        indent = targetIndent + "    ";
        string memberIndent = indent;

        string sourceParameter = "source";
        while (TypeParameterNameExists(target, sourceParameter))
        {
            sourceParameter += "_";
        }

        text.Append(memberIndent)
            .Append("/// <summary>\n")
            .Append(memberIndent)
            .Append("/// Stores the wrapped ")
            .Append(source.Name)
            .Append(" instance that the generated members forward to.\n")
            .Append(memberIndent)
            .Append("/// </summary>\n")
            .Append(memberIndent)
            .Append(generated)
            .Append(memberIndent)
            .Append("[global::System.Diagnostics.DebuggerBrowsableAttribute(global::System.Diagnostics.DebuggerBrowsableState.Never)]\n")
            .Append(memberIndent)
            .Append("[global::System.ComponentModel.EditorBrowsableAttribute(global::System.ComponentModel.EditorBrowsableState.Never)]\n")
            .Append(memberIndent)
            .Append("private readonly ")
            .Append(sourceName)
            .Append("? ")
            .Append(field)
            .Append(";\n");

        if (hasPublicParameterlessConstructor)
        {
            text.Append('\n')
                .Append(memberIndent)
                .Append("/// <summary>\n")
                .Append(memberIndent)
                .Append("/// Initializes a new instance of the ")
                .Append(className)
                .Append(" class that wraps a new ")
                .Append(source.Name)
                .Append(" instance.\n")
                .Append(memberIndent)
                .Append("/// </summary>\n")
                .Append(memberIndent)
                .Append(generated)
                .Append(memberIndent)
                .Append("public ")
                .Append(className)
                .Append("()\n")
                .Append(memberIndent)
                .Append("{\n")
                .Append(memberIndent)
                .Append("    this.")
                .Append(field)
                .Append(" = new ")
                .Append(sourceName)
                .Append("();\n")
                .Append(memberIndent)
                .Append("}\n");
        }

        text.Append('\n')
            .Append(memberIndent)
            .Append("/// <summary>\n")
            .Append(memberIndent)
            .Append("/// Initializes a new instance of the ")
            .Append(className)
            .Append(" class that forwards members to the specified ")
            .Append(source.Name)
            .Append(" instance.\n")
            .Append(memberIndent)
            .Append("/// </summary>\n")
            .Append(memberIndent)
            .Append("/// <param name=\"")
            .Append(sourceParameter)
            .Append("\">The ")
            .Append(source.Name)
            .Append(" instance to wrap.</param>\n")
            .Append(memberIndent)
            .Append(generated)
            .Append(memberIndent)
            .Append("public ")
            .Append(className)
            .Append('(')
            .Append(sourceName)
            .Append(' ')
            .Append(sourceParameter)
            .Append(")\n")
            .Append(memberIndent)
            .Append("{\n")
            .Append(memberIndent)
            .Append("    this.")
            .Append(field)
            .Append(" = ")
            .Append(sourceParameter)
            .Append(" ?? throw new global::System.ArgumentNullException(nameof(")
            .Append(sourceParameter)
            .Append("));\n")
            .Append(memberIndent)
            .Append("}\n");

        foreach (IPropertySymbol property in properties)
        {
            text.Append('\n');
            if (string.IsNullOrWhiteSpace(documentation.GetXml(property)))
            {
                bool hasPublicGet = property.GetMethod?.DeclaredAccessibility == Accessibility.Public;
                bool hasPublicSet = property.SetMethod?.DeclaredAccessibility == Accessibility.Public && !property.SetMethod.IsInitOnly;
                string member = property.IsIndexer ? "indexer" : property.Name + " property";
                string cref = property.IsIndexer ? CrefTypeName(source) : CrefPropertyName(property.ContainingType ?? source, property);
                string summary =
                    hasPublicGet && hasPublicSet ? "Gets or sets the " + member + " value forwarded to the <see cref=\"" + cref + "\"/>."
                    : hasPublicGet ? "Gets the " + member + " value forwarded to the <see cref=\"" + cref + "\"/>."
                    : "Sets the " + member + " value forwarded to the <see cref=\"" + cref + "\"/>.";
                text.Append(memberIndent).Append("/// <summary>\n");
                text.Append(memberIndent).Append("/// ").Append(summary).Append("\n");
                text.Append(memberIndent).Append("/// </summary>\n");
            }
            DocumentationResolver.AppendComments(text, property, memberIndent);
            documentation.AppendDocumentation(text, property, memberIndent);
            text.Append(memberIndent).Append(generated).Append(memberIndent).Append("public ");
            if (IsObjectMemberName(property.Name))
            {
                text.Append("new ");
            }
            if (property.IsStatic)
            {
                text.Append("static ");
            }

            text.Append(property.Type.ToDisplayString(TypeFormat)).Append(' ');
            List<string> indexerNames = [];
            if (property.IsIndexer)
            {
                text.Append("this[").Append(IndexerParameters(property, out indexerNames)).Append("]\n");
            }
            else
            {
                text.Append(Escape(property.Name)).Append('\n');
            }

            text.Append(memberIndent).Append("{\n");
            string receiver =
                property.IsStatic ? property.ContainingType.ToDisplayString(TypeFormat)
                : SymbolEqualityComparer.Default.Equals(property.ContainingType, source) ? "this." + field + "!"
                : "((" + property.ContainingType.ToDisplayString(TypeFormat) + ")this." + field + "!)";
            string access = property.IsIndexer ? receiver + "[" + string.Join(", ", indexerNames.Select(Escape)) + "]" : receiver + "." + Escape(property.Name);
            if (property.GetMethod?.DeclaredAccessibility == Accessibility.Public)
            {
                text.Append(memberIndent).Append("    get => ").Append(access).Append(";\n");
            }
            if (property.SetMethod?.DeclaredAccessibility == Accessibility.Public && !property.SetMethod.IsInitOnly)
            {
                text.Append(memberIndent).Append("    set => ").Append(access).Append(" = value;\n");
            }
            text.Append(memberIndent).Append("}\n");
        }

        foreach (IMethodSymbol method in methods)
        {
            text.Append('\n');
            if (string.IsNullOrWhiteSpace(documentation.GetXml(method)))
            {
                text.Append(memberIndent).Append("/// <summary>\n");
                text.Append(memberIndent).Append("/// ").Append(method.ReturnsVoid ? "Invokes the " + method.Name + " method on the wrapped source." : "Invokes the " + method.Name + " method on the wrapped source and returns its result.").Append("\n");
                text.Append(memberIndent).Append("/// </summary>\n");
                foreach (ITypeParameterSymbol typeParameter in method.TypeParameters)
                {
                    text.Append(memberIndent).Append("/// <typeparam name=\"").Append(typeParameter.Name).Append("\">The type argument passed to the wrapped source method.</typeparam>\n");
                }
                foreach (IParameterSymbol parameter in method.Parameters)
                {
                    text.Append(memberIndent).Append("/// <param name=\"").Append(parameter.Name).Append("\">").Append(parameter.RefKind == RefKind.Out ? "Receives the value produced by the wrapped source method." : "The value passed to the wrapped source method.").Append("</param>\n");
                }
                if (!method.ReturnsVoid)
                {
                    text.Append(memberIndent).Append("/// <returns>The value returned by the wrapped source method.</returns>\n");
                }
            }
            DocumentationResolver.AppendComments(text, method, memberIndent);
            documentation.AppendDocumentation(text, method, memberIndent);
            bool wrapReturn = ReturnsSource(method, source);
            string resultName = "__typeWrapperResult";
            while (method.Parameters.Any(p => p.Name == resultName) || method.TypeParameters.Any(p => p.Name == resultName) || TypeParameterNameExists(target, resultName))
            {
                resultName += "_";
            }

            text.Append(memberIndent).Append(generated).Append(memberIndent).Append("public ");
            if (IsObjectMethod(method))
            {
                text.Append("new ");
            }
            if (method.IsStatic)
            {
                text.Append("static ");
            }

            text.Append(MethodSignature(method, source, target));
            string receiver =
                method.IsStatic ? method.ContainingType.ToDisplayString(TypeFormat)
                : SymbolEqualityComparer.Default.Equals(method.ContainingType, source) ? "this." + field + "!"
                : "((" + method.ContainingType.ToDisplayString(TypeFormat) + ")this." + field + "!)";
            string invocation = receiver + "." + Escape(method.Name);
            if (method.IsGenericMethod)
            {
                invocation += "<" + string.Join(", ", method.TypeParameters.Select(p => Escape(p.Name))) + ">";
            }
            invocation +=
                "("
                + string.Join(
                    ", ",
                    method.Parameters.Select(p =>
                        (
                            p.RefKind == RefKind.Ref ? "ref "
                            : p.RefKind == RefKind.Out ? "out "
                            : p.RefKind == RefKind.In ? "in "
                            : ""
                        ) + Escape(p.Name)
                    )
                )
                + ")";
            if (wrapReturn)
            {
                text.Append("\n").Append(memberIndent).Append("{\n").Append(memberIndent).Append("    ");
                if (method.IsStatic)
                {
                    text.Append("var ").Append(resultName).Append(" = ");
                }
                text.Append(invocation).Append(";\n");
                if (method.IsStatic)
                {
                    text.Append(memberIndent).Append("    if (").Append(resultName).Append(" is null) return null!;\n").Append(memberIndent).Append("    return new ").Append(targetName).Append('(').Append(resultName).Append(");\n");
                }
                else
                {
                    text.Append(memberIndent).Append("    return this;\n");
                }
                text.Append(memberIndent).Append("}\n");
            }
            else
            {
                text.Append(" => ");
                if (method.ReturnsByRef || method.ReturnsByRefReadonly)
                {
                    text.Append("ref ");
                }
                text.Append(invocation).Append(";\n");
            }
        }

        indent = targetIndent;
        text.Append(indent).Append("}\n");
        for (int i = 0; i < enclosing.Count; i++)
        {
            indent = indent.Substring(0, indent.Length - 4);
            text.Append(indent).Append("}\n");
        }
        if (!ns.IsGlobalNamespace)
        {
            text.Append("}\n");
        }
        return text.ToString();
    }
}
