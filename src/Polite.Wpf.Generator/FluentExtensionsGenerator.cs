using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Text;

namespace Polite.Wpf;

[Generator(LanguageNames.CSharp)]
public sealed class FluentExtensionsGenerator : IIncrementalGenerator
{
    private const string FluentTypeName = "Fluent";
    private const string GeneratedNamespace = "Polite.Wpf";
    private const string DependencyObjectMetadataName = "System.Windows.DependencyObject";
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
        if (!HasSourceType(compilation.Assembly, GeneratedNamespace, FluentTypeName))
        {
            return;
        }

        if (compilation.GetTypeByMetadataName(DependencyObjectMetadataName) is not INamedTypeSymbol dependencyObject)
        {
            return;
        }

        List<INamedTypeSymbol> types = [];
        CollectFromAssembly(compilation.Assembly, dependencyObject, types);
        foreach (IAssemblySymbol assembly in compilation.SourceModule.ReferencedAssemblySymbols)
        {
            if (ReferencesDependencyObject(assembly, dependencyObject.ContainingAssembly))
            {
                CollectFromAssembly(assembly, dependencyObject, types);
            }
        }

        INamedTypeSymbol[] orderedTypes = RemoveAmbiguousTypes(types, compilation.Assembly)
            .OrderBy(GetFullName, StringComparer.Ordinal)
            .ToArray();
        if (orderedTypes.Length == 0)
        {
            return;
        }

        StringBuilder source = new();
        GeneratedCodeInfo.AppendHeader(source, typeof(FluentExtensionsGenerator));
        source.AppendLine("#nullable enable");
        source.AppendLine("#pragma warning disable CS0612, CS0618").AppendLine();
        source.Append("namespace ").Append(GeneratedNamespace).AppendLine();
        source.AppendLine("{");

        bool isFirst = true;
        foreach ((INamedTypeSymbol type, string className) in GetClassNames(orderedTypes, compilation.Assembly))
        {
            if (!isFirst)
            {
                source.AppendLine();
            }

            isFirst = false;
            RenderType(source, type, className);
        }

        source.AppendLine("}");
        context.AddSource(HintName, SourceText.From(source.ToString(), Encoding.UTF8));
    }

    private static IEnumerable<INamedTypeSymbol> RemoveAmbiguousTypes(List<INamedTypeSymbol> types, IAssemblySymbol sourceAssembly)
    {
        foreach (IGrouping<string, INamedTypeSymbol> group in types.GroupBy(GetFullName, StringComparer.Ordinal))
        {
            INamedTypeSymbol[] candidates = group.Distinct<INamedTypeSymbol>(SymbolEqualityComparer.Default).ToArray();
            if (candidates.Length == 1)
            {
                yield return candidates[0];
                continue;
            }

            INamedTypeSymbol? sourceType = candidates.FirstOrDefault(type => SymbolEqualityComparer.Default.Equals(type.ContainingAssembly, sourceAssembly));
            if (sourceType is not null)
            {
                yield return sourceType;
            }
        }
    }

    private static IEnumerable<(INamedTypeSymbol Type, string Name)> GetClassNames(INamedTypeSymbol[] types, IAssemblySymbol assembly)
    {
        string[] simpleNames = types.Select(GetSimpleClassName).ToArray();
        HashSet<string> duplicates = new(
            simpleNames.GroupBy(name => name, StringComparer.OrdinalIgnoreCase).Where(group => group.Count() > 1).Select(group => group.Key),
            StringComparer.OrdinalIgnoreCase
        );
        HashSet<string> usedNames = new(StringComparer.OrdinalIgnoreCase);
        for (int index = 0; index < types.Length; index++)
        {
            INamedTypeSymbol type = types[index];
            string name = duplicates.Contains(simpleNames[index]) ? GetQualifiedClassName(type) : simpleNames[index];
            if (usedNames.Add(name) && !HasSourceType(assembly, GeneratedNamespace, name))
            {
                yield return (type, name);
            }
        }
    }

    private static string GetSimpleClassName(INamedTypeSymbol type)
    {
        List<string> names = [];
        for (INamedTypeSymbol? current = type; current is not null; current = current.ContainingType)
        {
            names.Insert(0, current.Name);
        }

        return "_" + string.Join("_", names) + "Extensions";
    }

    private static string GetQualifiedClassName(INamedTypeSymbol type)
    {
        return "_" + type.ToDisplayString().Replace('.', '_') + "Extensions";
    }

    private static void RenderType(StringBuilder source, INamedTypeSymbol type, string className)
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
        source.Append("    public static class ").Append(className).AppendLine();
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
            && !IsExperimentalOrObsoleteError(property)
            && !IsExperimentalOrObsoleteError(setter);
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
            && !IsExperimentalOrObsoleteError(@event)
            && !IsExperimentalOrObsoleteError(adder);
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
                if (IsExperimentalOrObsoleteError(named))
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
                return !IsExperimentalOrObsoleteError(type);
        }
    }

    private static bool IsExperimentalOrObsoleteError(ISymbol symbol)
    {
        for (ISymbol? current = symbol; current is not null; current = current.ContainingType)
        {
            foreach (AttributeData attribute in current.GetAttributes())
            {
                string? attributeName = attribute.AttributeClass?.ToDisplayString();
                if (attributeName == ExperimentalAttributeName)
                {
                    return true;
                }

                if (
                    attributeName == ObsoleteAttributeName
                    && attribute.ConstructorArguments.Length == 2
                    && attribute.ConstructorArguments[1].Value is true
                )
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

    private static void CollectFromAssembly(IAssemblySymbol assembly, INamedTypeSymbol dependencyObject, List<INamedTypeSymbol> types)
    {
        CollectFromNamespace(assembly.GlobalNamespace, dependencyObject, types);
    }

    private static void CollectFromNamespace(INamespaceSymbol ns, INamedTypeSymbol dependencyObject, List<INamedTypeSymbol> types)
    {
        foreach (INamespaceOrTypeSymbol member in ns.GetMembers())
        {
            if (member is INamespaceSymbol child)
            {
                CollectFromNamespace(child, dependencyObject, types);
            }
            else if (member is INamedTypeSymbol type)
            {
                CollectFromType(type, dependencyObject, types);
            }
        }
    }

    private static void CollectFromType(INamedTypeSymbol type, INamedTypeSymbol dependencyObject, List<INamedTypeSymbol> types)
    {
        foreach (INamedTypeSymbol nested in type.GetTypeMembers())
        {
            CollectFromType(nested, dependencyObject, types);
        }

        if (IsTargetType(type, dependencyObject))
        {
            types.Add(type);
        }
    }

    private static bool IsTargetType(INamedTypeSymbol type, INamedTypeSymbol dependencyObject)
    {
        if (
            type.TypeKind != TypeKind.Class
            || type.IsStatic
            || type.Arity != 0
            || type.IsFileLocal
            || !IsPubliclyAccessible(type)
            || IsExperimentalOrObsoleteError(type)
        )
        {
            return false;
        }

        for (INamedTypeSymbol? current = type.BaseType; current is not null; current = current.BaseType)
        {
            if (SymbolEqualityComparer.Default.Equals(current, dependencyObject))
            {
                return true;
            }
        }

        return false;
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

    private static bool ReferencesDependencyObject(IAssemblySymbol assembly, IAssemblySymbol dependencyObjectAssembly)
    {
        if (SymbolEqualityComparer.Default.Equals(assembly, dependencyObjectAssembly))
        {
            return true;
        }

        foreach (IModuleSymbol module in assembly.Modules)
        {
            foreach (IAssemblySymbol referenced in module.ReferencedAssemblySymbols)
            {
                if (SymbolEqualityComparer.Default.Equals(referenced, dependencyObjectAssembly))
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static string GetFullName(INamedTypeSymbol type)
    {
        return type.ToDisplayString(TypeFormat);
    }

    private static bool HasSourceType(IAssemblySymbol assembly, string namespaceName, string typeName)
    {
        INamespaceSymbol? current = assembly.GlobalNamespace;
        foreach (string segment in namespaceName.Split('.'))
        {
            current = current.GetNamespaceMembers().FirstOrDefault(candidate => string.Equals(candidate.Name, segment, StringComparison.Ordinal));
            if (current is null)
            {
                return false;
            }
        }

        return current.GetTypeMembers(typeName).Length > 0;
    }
}
