using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace Polite.Generator;

[Generator(LanguageNames.CSharp)]
public sealed class TypeDecoratorGenerator : IIncrementalGenerator
{
    private static readonly DiagnosticDescriptor InvalidWrapper = new("POLITE004", "Cannot generate type decorator", "Cannot generate type decorator for '{0}': {1}", "Polite.Analyzer", DiagnosticSeverity.Error, true);
    private static readonly SymbolDisplayFormat TypeFormat = SymbolDisplayFormat.FullyQualifiedFormat.WithMiscellaneousOptions(
        SymbolDisplayFormat.FullyQualifiedFormat.MiscellaneousOptions | SymbolDisplayMiscellaneousOptions.IncludeNullableReferenceTypeModifier | SymbolDisplayMiscellaneousOptions.EscapeKeywordIdentifiers
    );
    private static readonly SymbolDisplayFormat MethodFormat = new(
        globalNamespaceStyle: SymbolDisplayGlobalNamespaceStyle.Included,
        typeQualificationStyle: SymbolDisplayTypeQualificationStyle.NameAndContainingTypesAndNamespaces,
        genericsOptions: SymbolDisplayGenericsOptions.IncludeTypeParameters | SymbolDisplayGenericsOptions.IncludeTypeConstraints,
        memberOptions: SymbolDisplayMemberOptions.IncludeType | SymbolDisplayMemberOptions.IncludeParameters | SymbolDisplayMemberOptions.IncludeRef,
        parameterOptions: SymbolDisplayParameterOptions.IncludeType | SymbolDisplayParameterOptions.IncludeName | SymbolDisplayParameterOptions.IncludeParamsRefOut | SymbolDisplayParameterOptions.IncludeDefaultValue,
        miscellaneousOptions: SymbolDisplayMiscellaneousOptions.EscapeKeywordIdentifiers | SymbolDisplayMiscellaneousOptions.IncludeNullableReferenceTypeModifier | SymbolDisplayMiscellaneousOptions.UseSpecialTypes
    );

    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        IncrementalValuesProvider<INamedTypeSymbol> wrappers = context.SyntaxProvider.ForAttributeWithMetadataName("Polite.TypeDecoratorAttribute", static (node, _) => node is TypeDeclarationSyntax, static (ctx, _) => (INamedTypeSymbol)ctx.TargetSymbol);
        context.RegisterSourceOutput(context.CompilationProvider.Combine(wrappers.Collect()), static (ctx, input) =>
        {
            var documentation = new DocumentationResolver(input.Left);
            int index = 0;
            foreach (INamedTypeSymbol target in input.Right.Distinct(SymbolEqualityComparer.Default).OfType<INamedTypeSymbol>())
            {
                Generate(ctx, input.Left, documentation, target, index++);
            }
        });
    }

    private static void Generate(SourceProductionContext context, Compilation compilation, DocumentationResolver documentation, INamedTypeSymbol target, int index)
    {
        AttributeData attribute = target.GetAttributes().First(a => a.AttributeClass?.ToDisplayString() == "Polite.TypeDecoratorAttribute");
        void Report(string message)
        {
            context.ReportDiagnostic(Diagnostic.Create(InvalidWrapper, attribute.ApplicationSyntaxReference?.GetSyntax().GetLocation() ?? target.Locations.FirstOrDefault(), target.Name, message));
        }

        if ((target.TypeKind != TypeKind.Class && target.TypeKind != TypeKind.Interface) || target.IsStatic || target.IsRecord)
        {
            Report("the target must be a non-static partial class or partial interface");
            return;
        }
        for (INamedTypeSymbol? type = target; type is not null; type = type.ContainingType)
        {
            if (type.IsFileLocal || type.DeclaringSyntaxReferences.Any(r => r.GetSyntax() is not TypeDeclarationSyntax d || !d.Modifiers.Any(SyntaxKind.PartialKeyword)))
            {
                Report("the target and every enclosing type must be non-file-local partial types");
                return;
            }
        }
        if (target.DeclaringSyntaxReferences.Any(r => r.GetSyntax() is ClassDeclarationSyntax d && d.ParameterList is not null))
        {
            Report("the wrapper class cannot declare a primary constructor");
            return;
        }
        if (attribute.ConstructorArguments.Length == 0 || attribute.ConstructorArguments[0].Value is not INamedTypeSymbol source || source.TypeKind != TypeKind.Class || source.IsStatic || source.IsUnboundGenericType || !compilation.IsSymbolAccessibleWithin(source, target))
        {
            Report("the source must be an accessible, non-static, closed class");
            return;
        }
        for (INamedTypeSymbol? type = source; type is not null; type = type.ContainingType)
        {
            if (type.IsFileLocal)
            {
                Report("the source cannot be file-local");
                return;
            }
        }
        bool isInterface = target.TypeKind == TypeKind.Interface;
        bool functionDecorator = attribute.ConstructorArguments.Length <= 1 || attribute.ConstructorArguments[1].Value is true;
        bool canConvertBack = !isInterface && attribute.ConstructorArguments.Length > 2 && attribute.ConstructorArguments[2].Value is true;
        string conversionMethod = "To" + target.Name;
        if (canConvertBack && (target.GetMembers(conversionMethod).Length != 0 || target.TypeParameters.Any(p => p.Name == conversionMethod)))
        {
            Report("the conversion method '" + conversionMethod + "' conflicts with an existing member or type parameter");
            return;
        }
        if (isInterface && (!target.Name.StartsWith("I", StringComparison.Ordinal) || target.Name.Length == 1))
        {
            Report("the interface name must start with I and contain an implementation name after it");
            return;
        }
        string implementation = isInterface ? target.Name.Substring(1) : target.Name;
        ISymbol[] implementationMembers = target.ContainingType is null ? target.ContainingNamespace.GetMembers(implementation).Cast<ISymbol>().ToArray() : target.ContainingType.GetMembers(implementation).ToArray();
        INamedTypeSymbol? existingImplementation = isInterface && implementationMembers.Length == 1 ? implementationMembers[0] as INamedTypeSymbol : null;
        bool validImplementation =
            implementationMembers.Length == 0
            || (
                existingImplementation is not null
                && existingImplementation.TypeKind == TypeKind.Class
                && !existingImplementation.IsRecord
                && !existingImplementation.IsStatic
                && !existingImplementation.IsAbstract
                && !existingImplementation.IsFileLocal
                && existingImplementation.Arity == target.Arity
                && existingImplementation.DeclaredAccessibility == target.DeclaredAccessibility
                && existingImplementation.DeclaringSyntaxReferences.Length > 0
                && existingImplementation.DeclaringSyntaxReferences.All(r => r.GetSyntax() is ClassDeclarationSyntax d && d.Modifiers.Any(SyntaxKind.PartialKeyword) && d.ParameterList is null)
            );
        if (isInterface && (!validImplementation || target.GetMembers().Length != 0 || target.AllInterfaces.Any(i => i.GetMembers().Any())))
        {
            Report("the interface must not have existing members or inherited interface members, and its implementation name must be available or be a matching partial class");
            return;
        }
        INamedTypeSymbol? classTarget = isInterface ? existingImplementation : target;
        if (
            (isInterface && target.TypeParameters.Any(p => p.Name == implementation))
            || (classTarget is not null && classTarget.InstanceConstructors.Any(c => !c.IsImplicitlyDeclared && c.Parameters.Length == 1 && c.Parameters[0].RefKind == RefKind.None && SymbolEqualityComparer.Default.Equals(c.Parameters[0].Type, source)))
        )
        {
            Report("the implementation type or constructor conflicts with an existing member or type parameter");
            return;
        }
        List<IMethodSymbol> methods = [];
        HashSet<string> signatures = [with(StringComparer.Ordinal)];
        for (INamedTypeSymbol? type = source; functionDecorator && type is not null && type.SpecialType != SpecialType.System_Object; type = type.BaseType)
        {
            foreach (IMethodSymbol method in type.GetMembers().OfType<IMethodSymbol>())
            {
                if (method.MethodKind != MethodKind.Ordinary || method.DeclaredAccessibility != Accessibility.Public || method.IsImplicitlyDeclared)
                {
                    continue;
                }

                string signature = method.Name + "`" + method.Arity + "(" + string.Join(",", method.Parameters.Select(p => (p.RefKind == RefKind.None ? "" : "ref ") + SignatureType(p.Type))) + ")";
                if (!signatures.Add(signature))
                {
                    continue;
                }

                if (IsUnsafeMethod(method) || method.IsVararg || method.Parameters.Any(p => p.RefKind == RefKind.RefReadOnlyParameter))
                {
                    continue;
                }
                if (ReturnsSource(method, source) && (method.ReturnsByRef || method.ReturnsByRefReadonly || (method.IsStatic && ((!isInterface && target.IsAbstract) || (classTarget is not null && HasRequiredMembers(classTarget)))) || HasShadowedTypeParameter(method, target)))
                {
                    continue;
                }

                if (method.Name == target.Name || target.TypeParameters.Any(p => p.Name == method.Name) || (isInterface && method.Name == implementation) || (classTarget is not null && classTarget.GetMembers(method.Name).Length != 0))
                {
                    Report("source method '" + method.Name + "' conflicts with a wrapper member or type parameter");
                    return;
                }
                methods.Add(method);
            }
        }
        List<IPropertySymbol> properties = [];
        HashSet<string> hiddenNames = new(StringComparer.Ordinal);
        HashSet<string> indexerSignatures = new(StringComparer.Ordinal);
        for (INamedTypeSymbol? type = source; type is not null && type.SpecialType != SpecialType.System_Object; type = type.BaseType)
        {
            foreach (IPropertySymbol property in type.GetMembers().OfType<IPropertySymbol>())
            {
                if (property.DeclaredAccessibility != Accessibility.Public || property.IsImplicitlyDeclared) continue;
                if (property.IsIndexer)
                {
                    string signature = string.Join(",", property.Parameters.Select(p => SignatureType(p.Type)));
                    if (!indexerSignatures.Add(signature)) continue;
                }
                else if (hiddenNames.Contains(property.Name)) continue;
                bool get = property.GetMethod?.DeclaredAccessibility == Accessibility.Public;
                bool set = property.SetMethod?.DeclaredAccessibility == Accessibility.Public && !property.SetMethod.IsInitOnly;
                if (!get && !set) continue;
                if (IsUnsafe(property.Type) || property.Parameters.Any(p => IsUnsafe(p.Type)))
                {
                    continue;
                }
                if (!property.IsIndexer)
                {
                    for (int i = methods.Count - 1; i >= 0; i--)
                    {
                        IMethodSymbol method = methods[i];
                        if (method.Name != property.Name) continue;
                        if (IsBaseTypeOf(method.ContainingType, property.ContainingType)) methods.RemoveAt(i);
                        else if (IsBaseTypeOf(property.ContainingType, method.ContainingType)) get = set = false;
                    }
                    if (!get && !set) continue;
                }
                if (property.Name == target.Name || isInterface && property.Name == implementation || target.TypeParameters.Any(p => p.Name == property.Name) || classTarget is not null && classTarget.GetMembers(property.Name).Length != 0 || !property.IsIndexer && methods.Any(m => m.Name == property.Name))
                {
                    Report("source property '" + property.Name + "' conflicts with a wrapper member or type parameter");
                    return;
                }
                if (property.IsIndexer && classTarget is not null && classTarget.GetMembers().OfType<IPropertySymbol>().Any(p => p.IsIndexer))
                {
                    Report("source indexer conflicts with an existing wrapper indexer");
                    return;
                }
                properties.Add(property);
            }
            foreach (ISymbol member in type.GetMembers())
                if (member is not IPropertySymbol { IsIndexer: true }) hiddenNames.Add(member.Name);
        }
        if (canConvertBack && (methods.Any(m => m.Name == conversionMethod) || properties.Any(p => p.Name == conversionMethod)))
        {
            Report("the conversion method '" + conversionMethod + "' conflicts with a source member");
            return;
        }
        string field = GetFieldName(source, target, classTarget, implementation, methods, properties, canConvertBack ? conversionMethod : null);
        context.AddSource("TypeDecorator_" + index + ".g.cs", SourceText.From(Render(documentation, target, source, methods, properties, isInterface, implementation, existingImplementation, field, canConvertBack ? conversionMethod : null), Encoding.UTF8));
    }

    private static string GetFieldName(INamedTypeSymbol source, INamedTypeSymbol target, INamedTypeSymbol? classTarget, string implementation, List<IMethodSymbol> methods, List<IPropertySymbol> properties, string? conversionMethod)
    {
        string name = source.Name;
        int prefixLength = 0;
        while (prefixLength < name.Length && char.IsUpper(name[prefixLength]) && (prefixLength == 0 || prefixLength + 1 == name.Length || !char.IsLower(name[prefixLength + 1])))
        {
            prefixLength++;
        }

        string prefix = name.Substring(0, prefixLength).ToLowerInvariant() + name.Substring(prefixLength);
        HashSet<string> occupied = new(methods.Select(m => m.Name), StringComparer.Ordinal) { implementation };
        foreach (IPropertySymbol property in properties) occupied.Add(property.Name);
        if (conversionMethod is not null) occupied.Add(conversionMethod);
        for (INamedTypeSymbol? type = target; type is not null; type = type.ContainingType)
        {
            foreach (ITypeParameterSymbol parameter in type.TypeParameters)
            {
                occupied.Add(parameter.Name);
            }
        }

        for (INamedTypeSymbol? type = classTarget; type is not null; type = type.BaseType)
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
            field = prefix + suffix++.ToString(System.Globalization.CultureInfo.InvariantCulture);
        }

        return Escape(field);
    }

    private static string SignatureType(ITypeSymbol type)
    {
        if (type is ITypeParameterSymbol parameter && parameter.TypeParameterKind == TypeParameterKind.Method)
        {
            return "!!" + parameter.Ordinal;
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
            if (SymbolEqualityComparer.Default.Equals(current, possibleBase)) return true;
        return false;
    }

    private static bool IsUnsafe(ITypeSymbol type)
    {
        return type.TypeKind == TypeKind.Pointer || type.TypeKind == TypeKind.FunctionPointer || (type is IArrayTypeSymbol array && IsUnsafe(array.ElementType));
    }

    private static bool IsUnsafeMethod(IMethodSymbol method)
    {
        return IsUnsafe(method.ReturnType) || method.Parameters.Any(p => IsUnsafe(p.Type));
    }

    private static bool ReturnsSource(IMethodSymbol method, INamedTypeSymbol source)
    {
        return SymbolEqualityComparer.Default.Equals(method.ReturnType, source);
    }

    private static bool HasRequiredMembers(INamedTypeSymbol type)
    {
        for (INamedTypeSymbol? current = type; current is not null; current = current.BaseType)
        {
            if (current.GetMembers().Any(m => (m is IPropertySymbol p && p.IsRequired) || (m is IFieldSymbol f && f.IsRequired)))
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
        if (!ReturnsSource(method, source))
        {
            return method.ToDisplayString(MethodFormat);
        }

        string returnType = target.ToDisplayString(TypeFormat) + (method.ReturnNullableAnnotation == NullableAnnotation.Annotated ? "?" : "");
        return returnType + " " + method.ToDisplayString(MethodFormat.WithMemberOptions(MethodFormat.MemberOptions & ~SymbolDisplayMemberOptions.IncludeType));
    }

    private static string Escape(string name)
    {
        return SyntaxFacts.GetKeywordKind(name) != SyntaxKind.None || SyntaxFacts.GetContextualKeywordKind(name) != SyntaxKind.None ? "@" + name : name;
    }

    private static string TypeParameters(INamedTypeSymbol type, bool variance = false)
    {
        return type.TypeParameters.Length == 0
            ? ""
            : "<"
                + string.Join(
                    ", ",
                    type.TypeParameters.Select(p =>
                        (
                            variance && p.Variance == VarianceKind.In ? "in "
                            : variance && p.Variance == VarianceKind.Out ? "out "
                            : ""
                        ) + Escape(p.Name)
                    )
                )
                + ">";
    }

    private static string Constraints(INamedTypeSymbol type)
    {
        StringBuilder result = new();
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

            constraints.AddRange(parameter.ConstraintTypes.Select(t => t.ToDisplayString(TypeFormat)));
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
        return result.ToString();
    }

    private static string Render(DocumentationResolver documentation, INamedTypeSymbol target, INamedTypeSymbol source, List<IMethodSymbol> methods, List<IPropertySymbol> properties, bool isInterface, string implementation, INamedTypeSymbol? existingImplementation, string field, string? conversionMethod)
    {
        StringBuilder text = new("// <auto-generated/>\n#nullable enable\n\n");
        string generated = "[global::System.CodeDom.Compiler.GeneratedCodeAttribute(\"Polite.Generator.TypeDecoratorGenerator\", \"" + typeof(TypeDecoratorGenerator).Assembly.GetName().Version!.ToString() + "\")]\n";
        string indent = "";
        if (!target.ContainingNamespace.IsGlobalNamespace)
        {
            text.Append("namespace ").Append(target.ContainingNamespace.ToDisplayString()).Append("\n{\n");
            indent = "    ";
        }
        Stack<INamedTypeSymbol> enclosing = new();
        for (INamedTypeSymbol? type = target.ContainingType; type is not null; type = type.ContainingType)
        {
            enclosing.Push(type);
        }

        foreach (INamedTypeSymbol type in enclosing)
        {
            string kind =
                type.IsRecord ? (type.TypeKind == TypeKind.Struct ? "record struct" : "record class")
                : type.TypeKind == TypeKind.Struct ? "struct"
                : type.TypeKind == TypeKind.Interface ? "interface"
                : "class";
            text.Append(indent).Append("partial ").Append(kind).Append(' ').Append(Escape(type.Name)).Append(TypeParameters(type, true)).Append("\n").Append(indent).Append("{\n");
            indent += "    ";
        }
        string sourceName = source.ToDisplayString(TypeFormat);
        string targetName = Escape(target.Name);
        string className = isInterface ? Escape(implementation) : targetName;
        string implementationName = isInterface
            ? (
                target.ContainingType is not null ? target.ContainingType.ToDisplayString(TypeFormat) + "."
                : target.ContainingNamespace.IsGlobalNamespace ? "global::"
                : "global::" + target.ContainingNamespace.ToDisplayString() + "."
            )
                + className
                + TypeParameters(target)
            : target.ToDisplayString(TypeFormat);
        DocumentationResolver.AppendComments(text, source, indent);
        if (string.IsNullOrWhiteSpace(documentation.GetXml(target)))
        {
            documentation.AppendDocumentation(text, source, indent, target);
        }
        if (isInterface)
        {
            text.Append(indent).Append("partial interface ").Append(targetName).Append(TypeParameters(target, true)).Append("\n").Append(indent).Append("{\n");
            foreach (IMethodSymbol method in methods)
            {
                AppendMethodDocumentation(text, documentation, method, indent + "    ");
                text.Append(indent).Append("    ").Append(generated).Append(indent).Append("    ").Append(MethodSignature(method, source, target)).Append(";\n");
            }
            foreach (IPropertySymbol property in properties)
            {
                AppendProperty(text, documentation, property, source, field, generated, indent + "    ", true);
            }
            text.Append(indent).Append("}\n\n");
            DocumentationResolver.AppendComments(text, source, indent);
            if (existingImplementation is null || string.IsNullOrWhiteSpace(documentation.GetXml(existingImplementation)))
            {
                documentation.AppendDocumentation(text, source, indent, target);
            }

            string accessibility = target.DeclaredAccessibility switch
            {
                Accessibility.Public => "public ",
                Accessibility.Private => "private ",
                Accessibility.Protected => "protected ",
                Accessibility.ProtectedOrInternal => "protected internal ",
                Accessibility.ProtectedAndInternal => "private protected ",
                _ => "internal ",
            };
            if (existingImplementation is null || !existingImplementation.GetAttributes().Any(a => a.AttributeClass?.ToDisplayString() == "System.CodeDom.Compiler.GeneratedCodeAttribute"))
            {
                text.Append(indent).Append(generated);
            }

            text.Append(indent).Append(accessibility).Append("sealed partial class ").Append(className).Append(TypeParameters(target)).Append(" : ").Append(targetName).Append(TypeParameters(target)).Append(Constraints(target)).Append('\n');
        }
        else
        {
            if (!target.GetAttributes().Any(a => a.AttributeClass?.ToDisplayString() == "System.CodeDom.Compiler.GeneratedCodeAttribute"))
            {
                text.Append(indent).Append(generated);
            }

            text.Append(indent).Append("partial class ").Append(className).Append(TypeParameters(target)).Append('\n');
        }
        text.Append(indent).Append("{\n");
        string memberIndent = indent + "    ";
        text.Append(memberIndent)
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
            .Append(";\n\n")
            .Append(memberIndent)
            .Append(generated)
            .Append(memberIndent)
            .Append("public ")
            .Append(className)
            .Append('(')
            .Append(sourceName)
            .Append(" source)\n")
            .Append(memberIndent)
            .Append("{\n")
            .Append(memberIndent)
            .Append("    this.")
            .Append(field)
            .Append(" = source ?? throw new global::System.ArgumentNullException(nameof(source));\n")
            .Append(memberIndent)
            .Append("}\n");
        if (conversionMethod is not null)
        {
            text.Append('\n').Append(memberIndent).Append(generated).Append(memberIndent)
                .Append("public ").Append(sourceName).Append(' ').Append(Escape(conversionMethod)).Append("() => this.").Append(field).Append("!;\n");
        }
        foreach (IPropertySymbol property in properties)
        {
            text.Append('\n');
            AppendProperty(text, documentation, property, source, field, generated, memberIndent, false);
        }
        foreach (IMethodSymbol method in methods)
        {
            text.Append('\n');
            AppendMethodDocumentation(text, documentation, method, memberIndent);
            bool wrapReturn = ReturnsSource(method, source);
            bool overridesObject = method.IsOverride && method.OverriddenMethod?.ContainingType.SpecialType == SpecialType.System_Object;
            text.Append(memberIndent)
                .Append(generated)
                .Append(memberIndent)
                .Append("public ")
                .Append(
                    overridesObject && wrapReturn ? "new "
                    : overridesObject && isInterface ? "override "
                    : ""
                )
                .Append(MethodSignature(method, source, target));
            string resultName = "__typeDecoratorResult";
            while (method.Parameters.Any(p => p.Name == resultName) || method.TypeParameters.Any(p => p.Name == resultName) || TypeParameterNameExists(target, resultName))
            {
                resultName += "_";
            }

            if (wrapReturn)
            {
                text.Append("\n").Append(memberIndent).Append("{\n").Append(memberIndent).Append("    ");
                if (method.IsStatic)
                {
                    text.Append("var ").Append(resultName).Append(" = ");
                }
            }
            else
            {
                text.Append(" => ");
            }

            if (method.ReturnsByRef || method.ReturnsByRefReadonly)
            {
                text.Append("ref ");
            }

            if (method.IsStatic)
            {
                text.Append(method.ContainingType.ToDisplayString(TypeFormat));
            }
            else if (SymbolEqualityComparer.Default.Equals(method.ContainingType, source))
            {
                text.Append("this.").Append(field).Append('!');
            }
            else
            {
                text.Append("((").Append(method.ContainingType.ToDisplayString(TypeFormat)).Append(")this.").Append(field).Append("!)");
            }

            text.Append('.').Append(Escape(method.Name));
            if (method.IsGenericMethod)
            {
                text.Append('<').Append(string.Join(", ", method.TypeParameters.Select(p => Escape(p.Name)))).Append('>');
            }

            text.Append('(')
                .Append(
                    string.Join(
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
                )
                .Append(");\n");
            if (wrapReturn)
            {
                if (method.IsStatic)
                {
                    text.Append(memberIndent).Append("    if (").Append(resultName).Append(" is null) return null!;\n").Append(memberIndent).Append("    return new ").Append(implementationName).Append('(').Append(resultName).Append(");\n");
                }
                else
                {
                    text.Append(memberIndent).Append("    return this;\n");
                }

                text.Append(memberIndent).Append("}\n");
            }
        }
        text.Append(indent).Append("}\n");
        foreach (INamedTypeSymbol _ in enclosing)
        {
            indent = indent.Substring(0, indent.Length - 4);
            text.Append(indent).Append("}\n");
        }
        if (!target.ContainingNamespace.IsGlobalNamespace)
        {
            text.Append("}\n");
        }

        return text.ToString();
    }

    private static void AppendProperty(StringBuilder text, DocumentationResolver documentation, IPropertySymbol property, INamedTypeSymbol source, string field, string generated, string indent, bool declarationOnly)
    {
        DocumentationResolver.AppendComments(text, property, indent);
        documentation.AppendDocumentation(text, property, indent);
        text.Append(indent).Append(generated).Append(indent);
        if (!declarationOnly) text.Append("public ");
        if (property.ReturnsByRefReadonly) text.Append("ref readonly ");
        else if (property.ReturnsByRef) text.Append("ref ");
        text.Append(property.Type.ToDisplayString(TypeFormat)).Append(' ');
        if (property.IsIndexer)
            text.Append("this[").Append(string.Join(", ", property.Parameters.Select(p => p.ToDisplayString(MethodFormat)))).Append(']');
        else
            text.Append(Escape(property.Name));
        text.Append(" { ");
        string receiver = property.IsStatic ? property.ContainingType.ToDisplayString(TypeFormat) : SymbolEqualityComparer.Default.Equals(property.ContainingType, source) ? "this." + field + "!" : "((" + property.ContainingType.ToDisplayString(TypeFormat) + ")this." + field + "!)";
        string access = property.IsIndexer ? receiver + "[" + string.Join(", ", property.Parameters.Select(p => Escape(p.Name))) + "]" : receiver + "." + Escape(property.Name);
        if (property.GetMethod?.DeclaredAccessibility == Accessibility.Public)
        {
            if (declarationOnly) text.Append("get; ");
            else text.Append("get => ").Append(property.ReturnsByRef || property.ReturnsByRefReadonly ? "ref " : "").Append(access).Append("; ");
        }
        if (property.SetMethod?.DeclaredAccessibility == Accessibility.Public && !property.SetMethod.IsInitOnly)
        {
            if (declarationOnly) text.Append("set; ");
            else text.Append("set => ").Append(access).Append(" = value; ");
        }
        text.Append("}\n");
    }

    private static void AppendMethodDocumentation(StringBuilder text, DocumentationResolver documentation, IMethodSymbol method, string indent)
    {
        DocumentationResolver.AppendComments(text, method, indent);
        documentation.AppendDocumentation(text, method, indent);
    }
}
