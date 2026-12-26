using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace Polite.Wpf;

[Generator(LanguageNames.CSharp)]
public sealed class FluentExtensionsGenerator : IIncrementalGenerator
{
    private const string FluentTypeName = "Fluent";
    private const string GeneratedNamespace = "Polite.Wpf";
    private const string ExperimentalAttributeName = "System.Diagnostics.CodeAnalysis.ExperimentalAttribute";
    private const string ObsoleteAttributeName = "System.ObsoleteAttribute";
    private const string HintName = "FluentExtensions.g.cs";

    private static readonly SymbolDisplayFormat TypeFormat = SymbolDisplayFormat.FullyQualifiedFormat;

    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        context.RegisterSourceOutput(context.CompilationProvider, static (productionContext, compilation) => Generate(productionContext, compilation));
    }

    private static void Generate(SourceProductionContext context, Compilation compilation)
    {
        if (FindFluentType(compilation) is not INamedTypeSymbol fluentType)
        {
            return;
        }

        List<(INamedTypeSymbol Type, bool IsPublic)> types = [];
        CollectUsedTypes(compilation, fluentType, types);

        (INamedTypeSymbol Type, bool IsPublic)[] orderedTypes = RemoveAmbiguousTypes(types, compilation.Assembly)
            .OrderBy(item => GetFullName(item.Type), StringComparer.Ordinal)
            .ToArray();
        if (orderedTypes.Length == 0)
        {
            return;
        }

        StringBuilder source = new();
        GeneratedCodeInfo.AppendHeader(source, typeof(FluentExtensionsGenerator));
        source.AppendLine("#nullable enable").AppendLine();
        source.Append("namespace ").Append(GeneratedNamespace).AppendLine();
        source.AppendLine("{");

        bool isFirst = true;
        foreach ((INamedTypeSymbol type, string className, bool isPublic) in GetClassNames(orderedTypes, compilation.Assembly))
        {
            if (!isFirst)
            {
                source.AppendLine();
            }

            isFirst = false;
            RenderType(source, type, className, isPublic);
        }

        source.AppendLine("}");
        context.AddSource(HintName, SourceText.From(source.ToString(), Encoding.UTF8));
    }

    private static IEnumerable<(INamedTypeSymbol Type, bool IsPublic)> RemoveAmbiguousTypes(List<(INamedTypeSymbol Type, bool IsPublic)> types, IAssemblySymbol sourceAssembly)
    {
        foreach (IGrouping<string, (INamedTypeSymbol Type, bool IsPublic)> group in types.GroupBy(item => GetFullName(item.Type), StringComparer.Ordinal))
        {
            (INamedTypeSymbol Type, bool IsPublic)[] candidates = group
                .GroupBy(item => item.Type, (IEqualityComparer<INamedTypeSymbol>)SymbolEqualityComparer.Default)
                .Select(candidateGroup => (Type: candidateGroup.Key, IsPublic: candidateGroup.Any(item => item.IsPublic)))
                .ToArray();
            if (candidates.Length == 1)
            {
                yield return candidates[0];
                continue;
            }

            foreach ((INamedTypeSymbol type, bool isPublic) in candidates)
            {
                if (SymbolEqualityComparer.Default.Equals(type.ContainingAssembly, sourceAssembly))
                {
                    yield return (type, isPublic);
                    break;
                }
            }
        }
    }

    private static IEnumerable<(INamedTypeSymbol Type, string Name, bool IsPublic)> GetClassNames((INamedTypeSymbol Type, bool IsPublic)[] types, IAssemblySymbol assembly)
    {
        string[] simpleNames = types.Select(item => GetSimpleClassName(item.Type, item.IsPublic)).ToArray();
        HashSet<string> duplicates = new(
            simpleNames.GroupBy(name => name, StringComparer.OrdinalIgnoreCase).Where(group => group.Count() > 1).Select(group => group.Key),
            StringComparer.OrdinalIgnoreCase
        );
        HashSet<string> usedNames = new(StringComparer.OrdinalIgnoreCase);
        for (int index = 0; index < types.Length; index++)
        {
            INamedTypeSymbol type = types[index].Type;
            string name = duplicates.Contains(simpleNames[index]) ? GetQualifiedClassName(type, types[index].IsPublic) : simpleNames[index];
            if (usedNames.Add(name) && !HasSourceType(assembly, GeneratedNamespace, name))
            {
                yield return (type, name, types[index].IsPublic);
            }
        }
    }

    private static string GetSimpleClassName(INamedTypeSymbol type, bool isPublic)
    {
        List<string> names = [];
        for (INamedTypeSymbol? current = type; current is not null; current = current.ContainingType)
        {
            names.Insert(0, current.Name);
        }

        return "_" + string.Join("_", names) + (isPublic ? "PublicExtension" : "InternalExtension");
    }

    private static string GetQualifiedClassName(INamedTypeSymbol type, bool isPublic)
    {
        return "_" + type.ToDisplayString().Replace('.', '_') + (isPublic ? "PublicExtension" : "InternalExtension");
    }

    private static void RenderType(StringBuilder source, INamedTypeSymbol type, string className, bool isPublic)
    {
        string typeName = type.ToDisplayString(TypeFormat);
        string receiverName = ToParameterName(type.Name);
        string receiver = EscapeIdentifier(receiverName);

        GeneratedCodeInfo.AppendDocumentation(source, "    ",
            "<summary>",
            $"Provides fluent extension methods for the members declared by <see cref=\"{typeName}\"/>.",
            "</summary>"
        );
        GeneratedCodeInfo.AppendAttribute(source, typeof(FluentExtensionsGenerator), "    ");
        source.Append(isPublic ? "    public static class " : "    internal static class ").Append(className).AppendLine();
        source.AppendLine("    {");

        HashSet<string> signatures = new(StringComparer.Ordinal);
        bool hasMembers = false;

        foreach (IPropertySymbol property in type.GetMembers().OfType<IPropertySymbol>().Where(IsFluentProperty).OrderBy(property => property.Name, StringComparer.Ordinal))
        {
            string valueType = property.Type.ToDisplayString(TypeFormat);
            if (!signatures.Add(property.Name + "(" + valueType + ")"))
            {
                continue;
            }

            if (hasMembers)
            {
                source.AppendLine();
            }

            hasMembers = true;
            RenderProperty(source, typeName, receiver, receiverName, property, valueType);
        }

        foreach (IEventSymbol @event in type.GetMembers().OfType<IEventSymbol>().Where(IsFluentEvent).OrderBy(@event => @event.Name, StringComparer.Ordinal))
        {
            string handlerType = @event.Type.ToDisplayString(TypeFormat);
            string methodName = "On" + @event.Name;
            if (!signatures.Add(methodName + "(" + handlerType + ")"))
            {
                continue;
            }

            if (hasMembers)
            {
                source.AppendLine();
            }

            hasMembers = true;
            RenderEvent(source, typeName, receiver, receiverName, @event, handlerType, methodName);
        }

        source.AppendLine("    }");
    }

    private static void RenderProperty(StringBuilder source, string typeName, string receiver, string receiverName, IPropertySymbol property, string valueType)
    {
        string valueName = ToParameterName(property.Name);
        if (string.Equals(valueName, receiverName, StringComparison.Ordinal))
        {
            valueName += "Value";
        }

        string escapedValueName = EscapeIdentifier(valueName);
        string memberName = EscapeIdentifier(property.Name);
        GeneratedCodeInfo.AppendDocumentation(source, "        ",
            "<summary>",
            $"Sets the {FormatMemberReference(typeName, property.Name)} property and returns the same instance.",
            "</summary>",
            $"<param name=\"{receiverName}\">The <see cref=\"{typeName}\"/> instance to update.</param>",
            $"<param name=\"{valueName}\">The value assigned to the <c>{property.Name}</c> property.</param>",
            $"<returns>The same <see cref=\"{typeName}\"/> instance.</returns>"
        );
        GeneratedCodeInfo.AppendAttribute(source, typeof(FluentExtensionsGenerator), "        ");
        source.Append("        public static ").Append(typeName).Append(' ').Append(memberName)
            .Append("(this ").Append(typeName).Append(' ').Append(receiver)
            .Append(", ").Append(valueType).Append(' ').Append(escapedValueName).AppendLine(")");
        source.AppendLine("        {");
        source.Append("            ").Append(receiver).Append('.').Append(memberName).Append(" = ").Append(escapedValueName).AppendLine(";");
        source.Append("            return ").Append(receiver).AppendLine(";");
        source.AppendLine("        }");
    }

    private static void RenderEvent(StringBuilder source, string typeName, string receiver, string receiverName, IEventSymbol @event, string handlerType, string methodName)
    {
        string handlerName = string.Equals(receiverName, "eventHandler", StringComparison.Ordinal) ? "handler" : "eventHandler";
        string memberName = EscapeIdentifier(@event.Name);
        GeneratedCodeInfo.AppendDocumentation(source, "        ",
            "<summary>",
            $"Subscribes to the {FormatMemberReference(typeName, @event.Name)} event and returns the same instance.",
            "</summary>",
            $"<param name=\"{receiverName}\">The <see cref=\"{typeName}\"/> instance to update.</param>",
            $"<param name=\"{handlerName}\">The handler attached to the <c>{@event.Name}</c> event.</param>",
            $"<returns>The same <see cref=\"{typeName}\"/> instance.</returns>"
        );
        GeneratedCodeInfo.AppendAttribute(source, typeof(FluentExtensionsGenerator), "        ");
        source.Append("        public static ").Append(typeName).Append(' ').Append(EscapeIdentifier(methodName))
            .Append("(this ").Append(typeName).Append(' ').Append(receiver)
            .Append(", ").Append(handlerType).Append(' ').Append(handlerName).AppendLine(")");
        source.AppendLine("        {");
        source.Append("            ").Append(receiver).Append('.').Append(memberName).Append(" += ").Append(handlerName).AppendLine(";");
        source.Append("            return ").Append(receiver).AppendLine(";");
        source.AppendLine("        }");
    }

    private static bool IsFluentProperty(IPropertySymbol property)
    {
        if (
            property.IsStatic
            || property.IsIndexer
            || property.ExplicitInterfaceImplementations.Length != 0
            || property.DeclaredAccessibility != Accessibility.Public
            || property.ReturnsByRef
            || property.ReturnsByRefReadonly
        )
        {
            return false;
        }

        IMethodSymbol? setter = property.SetMethod;
        return setter is not null
            && !setter.IsStatic
            && !setter.IsInitOnly
            && setter.DeclaredAccessibility == Accessibility.Public
            && IsSupportedValueType(property.Type)
            && !IsExperimentalOrObsolete(property)
            && !IsExperimentalOrObsolete(setter);
    }

    private static bool IsFluentEvent(IEventSymbol @event)
    {
        if (@event.IsStatic || @event.ExplicitInterfaceImplementations.Length != 0 || @event.DeclaredAccessibility != Accessibility.Public)
        {
            return false;
        }

        IMethodSymbol? adder = @event.AddMethod;
        return adder is not null
            && !adder.IsStatic
            && adder.DeclaredAccessibility == Accessibility.Public
            && IsSupportedValueType(@event.Type)
            && !IsExperimentalOrObsolete(@event)
            && !IsExperimentalOrObsolete(adder);
    }

    private static bool IsSupportedValueType(ITypeSymbol type)
    {
        if (type.TypeKind is TypeKind.Error or TypeKind.Pointer or TypeKind.FunctionPointer || type.IsRefLikeType)
        {
            return false;
        }

        switch (type)
        {
            case IArrayTypeSymbol array:
                return IsSupportedValueType(array.ElementType);
            case INamedTypeSymbol named:
                if (IsExperimentalOrObsolete(named))
                {
                    return false;
                }

                foreach (ITypeSymbol argument in named.TypeArguments)
                {
                    if (!IsSupportedValueType(argument))
                    {
                        return false;
                    }
                }

                return true;
            default:
                return !IsExperimentalOrObsolete(type);
        }
    }

    private static bool IsExperimentalOrObsolete(ISymbol symbol)
    {
        for (ISymbol? current = symbol; current is not null; current = current.ContainingType)
        {
            foreach (AttributeData attribute in current.GetAttributes())
            {
                string? attributeName = attribute.AttributeClass?.ToDisplayString();
                if (attributeName == ExperimentalAttributeName || attributeName == ObsoleteAttributeName)
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static string FormatMemberReference(string typeName, string memberName)
    {
        return SyntaxFacts.GetKeywordKind(memberName) == SyntaxKind.None
            ? $"<see cref=\"{typeName}.{memberName}\"/>"
            : $"<c>{EscapeIdentifier(memberName)}</c>";
    }

    private static string ToParameterName(string name)
    {
        if (name.Length == 0)
        {
            return "value";
        }

        int index = 0;
        while (index < name.Length && char.IsUpper(name[index]))
        {
            index++;
        }

        if (index == 0)
        {
            return name;
        }

        if (index == 1)
        {
            return char.ToLowerInvariant(name[0]) + name.Substring(1);
        }

        return index == name.Length
            ? name.ToLowerInvariant()
            : name.Substring(0, index - 1).ToLowerInvariant() + name.Substring(index - 1);
    }

    private static string EscapeIdentifier(string name)
    {
        return SyntaxFacts.GetKeywordKind(name) == SyntaxKind.None ? name : "@" + name;
    }

    private static void CollectUsedTypes(Compilation compilation, INamedTypeSymbol fluentType, List<(INamedTypeSymbol Type, bool IsPublic)> types)
    {
        foreach (SyntaxTree tree in compilation.SyntaxTrees)
        {
            SemanticModel model = compilation.GetSemanticModel(tree);
            foreach (InvocationExpressionSyntax invocation in tree.GetRoot().DescendantNodes().OfType<InvocationExpressionSyntax>())
            {
                if (!IsWithInvocation(invocation))
                {
                    continue;
                }

                if (model.GetSymbolInfo(invocation).Symbol is not IMethodSymbol method
                    || !string.Equals(method.Name, "With", StringComparison.Ordinal)
                    || !SymbolEqualityComparer.Default.Equals(method.ContainingType, fluentType))
                {
                    continue;
                }

                bool isPublic = IsPublicGeneration(method, invocation, model);
                foreach (ITypeSymbol typeArgument in method.TypeArguments)
                {
                    if (typeArgument is INamedTypeSymbol namedType && namedType.TypeKind == TypeKind.Class)
                    {
                        CollectTypeAndBaseTypes(namedType, isPublic, types);
                    }
                }
            }
        }
    }

    private static bool IsPublicGeneration(IMethodSymbol method, InvocationExpressionSyntax invocation, SemanticModel model)
    {
        IParameterSymbol? internalGenerationParameter = method.Parameters.FirstOrDefault(parameter =>
            string.Equals(parameter.Name, "internalGeneration", StringComparison.Ordinal)
        );
        if (internalGenerationParameter is null)
        {
            return true;
        }

        bool defaultValue = internalGenerationParameter.HasExplicitDefaultValue
            && internalGenerationParameter.ExplicitDefaultValue is bool defaultInternalGeneration
            ? defaultInternalGeneration
            : true;

        for (int index = 0; index < invocation.ArgumentList.Arguments.Count; index++)
        {
            ArgumentSyntax argument = invocation.ArgumentList.Arguments[index];
            IParameterSymbol? parameter = null;
            if (argument.NameColon is not null)
            {
                string parameterName = argument.NameColon.Name.Identifier.ValueText;
                parameter = method.Parameters.FirstOrDefault(candidate => string.Equals(candidate.Name, parameterName, StringComparison.Ordinal));
            }
            else if (index < method.Parameters.Length)
            {
                parameter = method.Parameters[index];
            }

            if (!SymbolEqualityComparer.Default.Equals(parameter, internalGenerationParameter))
            {
                continue;
            }

            Optional<object?> constant = model.GetConstantValue(argument.Expression);
            return constant.HasValue && constant.Value is bool value ? value : defaultValue;
        }

        return defaultValue;
    }

    private static bool IsWithInvocation(InvocationExpressionSyntax invocation)
    {
        string? name = invocation.Expression switch
        {
            MemberAccessExpressionSyntax memberAccess => memberAccess.Name.Identifier.ValueText,
            MemberBindingExpressionSyntax memberBinding => memberBinding.Name.Identifier.ValueText,
            SimpleNameSyntax simpleName => simpleName.Identifier.ValueText,
            _ => null,
        };

        return string.Equals(name, "With", StringComparison.Ordinal);
    }

    private static void CollectTypeAndBaseTypes(INamedTypeSymbol type, bool isPublic, List<(INamedTypeSymbol Type, bool IsPublic)> types)
    {
        for (INamedTypeSymbol? current = type; current is not null; current = current.BaseType)
        {
            if (current.SpecialType == SpecialType.System_Object)
            {
                break;
            }

            if (IsTargetType(current))
            {
                types.Add((current, isPublic));
            }
        }
    }

    private static INamedTypeSymbol? FindFluentType(Compilation compilation)
    {
        if (FindTypeInAssembly(compilation.Assembly, GeneratedNamespace, FluentTypeName) is { } sourceType)
        {
            return sourceType;
        }

        if (compilation.GetTypeByMetadataName(GeneratedNamespace + "." + FluentTypeName) is { } referencedType)
        {
            return referencedType;
        }

        foreach (IAssemblySymbol assembly in compilation.SourceModule.ReferencedAssemblySymbols)
        {
            if (FindTypeInAssembly(assembly, GeneratedNamespace, FluentTypeName) is { } candidate)
            {
                return candidate;
            }
        }

        return null;
    }

    private static bool IsTargetType(INamedTypeSymbol type)
    {
        return type.TypeKind == TypeKind.Class
            && !type.IsStatic
            && type.Arity == 0
            && !type.IsFileLocal
            && IsPubliclyAccessible(type)
            && !IsExperimentalOrObsolete(type);
    }

    private static bool IsPubliclyAccessible(INamedTypeSymbol type)
    {
        for (INamedTypeSymbol? current = type; current is not null; current = current.ContainingType)
        {
            if (current.DeclaredAccessibility != Accessibility.Public || current.IsFileLocal)
            {
                return false;
            }
        }

        return true;
    }

    private static string GetFullName(INamedTypeSymbol type)
    {
        return type.ToDisplayString(TypeFormat);
    }

    private static bool HasSourceType(IAssemblySymbol assembly, string namespaceName, string typeName)
    {
        return FindTypeInAssembly(assembly, namespaceName, typeName) is not null;
    }

    private static INamedTypeSymbol? FindTypeInAssembly(IAssemblySymbol assembly, string namespaceName, string typeName)
    {
        INamespaceSymbol? current = assembly.GlobalNamespace;
        foreach (string segment in namespaceName.Split('.'))
        {
            current = current.GetNamespaceMembers().FirstOrDefault(candidate => string.Equals(candidate.Name, segment, StringComparison.Ordinal));
            if (current is null)
            {
                return null;
            }
        }

        return current.GetTypeMembers(typeName).FirstOrDefault();
    }
}
