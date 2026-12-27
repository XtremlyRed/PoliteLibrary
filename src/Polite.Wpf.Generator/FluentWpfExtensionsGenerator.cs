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
public sealed class FluentWpfExtensionsGenerator : IIncrementalGenerator
{
    private const string FluentWpfTypeName = "FluentWpf";
    private const string SubVisualBuilderTypeName = "SubVisualBuilder";
    private const string GeneratedNamespace = "Polite.Wpf";
    private const string FrameworkElementMetadataName = "System.Windows.FrameworkElement";
    private const string DependencyPropertyMetadataName = "System.Windows.DependencyProperty";
    private const string ExperimentalAttributeName = "System.Diagnostics.CodeAnalysis.ExperimentalAttribute";
    private const string ObsoleteAttributeName = "System.ObsoleteAttribute";
    private const string HintName = "FluentWpfExtensions.g.cs";

    private static readonly SymbolDisplayFormat TypeFormat = SymbolDisplayFormat.FullyQualifiedFormat;

    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        context.RegisterSourceOutput(context.CompilationProvider, static (productionContext, compilation) => Generate(productionContext, compilation));
    }

    private static void Generate(SourceProductionContext context, Compilation compilation)
    {
        if (FindFluentWpfType(compilation) is not INamedTypeSymbol fluentWpfType)
        {
            return;
        }

        INamedTypeSymbol? frameworkElementType = compilation.GetTypeByMetadataName(FrameworkElementMetadataName);
        List<INamedTypeSymbol> types = [];
        CollectUsedTypes(compilation, fluentWpfType, frameworkElementType, types);

        INamedTypeSymbol[] orderedTypes = RemoveAmbiguousTypes(types, compilation.Assembly).OrderBy(GetFullName, StringComparer.Ordinal).ToArray();
        if (orderedTypes.Length == 0)
        {
            return;
        }

        StringBuilder source = new();
        GeneratedCodeInfo.AppendHeader(source, typeof(FluentWpfExtensionsGenerator));
        source.AppendLine("#nullable enable").AppendLine();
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
            RenderType(source, type, className, frameworkElementType);
        }

        source.AppendLine("}");
        context.AddSource(HintName, SourceText.From(source.ToString(), Encoding.UTF8));
    }

    private static INamedTypeSymbol[] RemoveAmbiguousTypes(List<INamedTypeSymbol> types, IAssemblySymbol sourceAssembly)
    {
        List<INamedTypeSymbol> result = [];
        foreach (IGrouping<string, INamedTypeSymbol> group in types.GroupBy(GetFullName, StringComparer.Ordinal))
        {
            INamedTypeSymbol[] candidates = group.GroupBy(type => type, (IEqualityComparer<INamedTypeSymbol>)SymbolEqualityComparer.Default).Select(candidateGroup => candidateGroup.Key).ToArray();
            if (candidates.Length == 1)
            {
                result.Add(candidates[0]);
                continue;
            }

            INamedTypeSymbol? sourceType = candidates.FirstOrDefault(type => SymbolEqualityComparer.Default.Equals(type.ContainingAssembly, sourceAssembly));
            if (sourceType is not null)
            {
                result.Add(sourceType);
            }
        }

        return result.ToArray();
    }

    private static IEnumerable<(INamedTypeSymbol Type, string Name)> GetClassNames(INamedTypeSymbol[] types, IAssemblySymbol assembly)
    {
        string[] simpleNames = types.Select(GetSimpleClassName).ToArray();
        HashSet<string> duplicates = new(simpleNames.GroupBy(name => name, StringComparer.OrdinalIgnoreCase).Where(group => group.Count() > 1).Select(group => group.Key), StringComparer.OrdinalIgnoreCase);
        HashSet<string> usedNames = [with(StringComparer.OrdinalIgnoreCase)];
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
        return type.Name + "Extensions";
    }

    private static string GetQualifiedClassName(INamedTypeSymbol type)
    {
        StringBuilder builder = new();
        string displayName = type.ToDisplayString();
        if (displayName.StartsWith("global::", StringComparison.Ordinal))
        {
            displayName = displayName.Substring("global::".Length);
        }

        foreach (char character in displayName)
        {
            builder.Append(char.IsLetterOrDigit(character) || character == '_' ? character : '_');
        }

        return builder.Append("Extensions").ToString();
    }

    private static void RenderType(StringBuilder source, INamedTypeSymbol type, string className, INamedTypeSymbol? frameworkElementType)
    {
        string typeName = type.ToDisplayString(TypeFormat);
        string constraintTypeName = GetConstraintTypeName(type, frameworkElementType);
        HashSet<string> baseMethodNames = GetBaseGeneratedMethodNames(type);
        bool requiresConcreteReceiver = type.IsSealed;
        const string receiverName = "viewLinked";
        const string receiver = receiverName;

        GeneratedCodeInfo.AppendDocumentation(source, "    ", "<summary>", $"Provides fluent extension methods for the members declared by <see cref=\"{typeName}\"/>.", "</summary>");
        GeneratedCodeInfo.AppendAttribute(source, typeof(FluentWpfExtensionsGenerator), "    ");
        source.Append("    public static class ").Append(className).AppendLine();
        source.AppendLine("    {");

        HashSet<string> signatures = [with(StringComparer.Ordinal)];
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
            RenderProperty(source, type, typeName, constraintTypeName, receiver, receiverName, property, valueType, requiresConcreteReceiver || baseMethodNames.Contains(property.Name));

            if (FindDependencyPropertyField(property) is not IFieldSymbol dependencyPropertyField)
            {
                continue;
            }

            string bindMethodName = property.Name;
            if (!signatures.Add(bindMethodName + "(Expression<" + valueType + ">)"))
            {
                continue;
            }

            source.AppendLine();
            RenderBinding(source, type, typeName, constraintTypeName, receiver, receiverName, property, valueType, dependencyPropertyField, requiresConcreteReceiver || baseMethodNames.Contains(bindMethodName));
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
            RenderEvent(source, typeName, constraintTypeName, receiver, receiverName, @event, handlerType, methodName, requiresConcreteReceiver || baseMethodNames.Contains(methodName));
        }

        source.AppendLine("    }");
    }

    private static void RenderProperty(StringBuilder source, INamedTypeSymbol type, string typeName, string constraintTypeName, string receiver, string receiverName, IPropertySymbol property, string valueType, bool useConcreteReceiver)
    {
        string valueName = ToParameterName(property.Name);
        if (string.Equals(valueName, receiverName, StringComparison.Ordinal))
        {
            valueName += "Value";
        }

        string escapedValueName = EscapeIdentifier(valueName);
        string memberName = EscapeIdentifier(property.Name);
        string receiverType = useConcreteReceiver ? GetConcreteReceiverType(type, typeName) : GetGenericReceiverType();
        string typeParameters = useConcreteReceiver ? "<TViewModel>" : "<TView, TViewModel>";
        string constraints = useConcreteReceiver ? string.Empty : $"        where TView : {constraintTypeName}";

        GeneratedCodeInfo.AppendDocumentation(
            source,
            "        ",
            "<summary>",
            $"Sets the {FormatMemberReference(typeName, property.Name)} property on the linked view and returns the same instance.",
            "</summary>",
            $"<param name=\"{receiverName}\">The linked view wrapper to update.</param>",
            $"<param name=\"{valueName}\">The value assigned to the <c>{property.Name}</c> property.</param>",
            "<returns>The same linked view wrapper.</returns>"
        );
        string viewExpression = GetViewExpression(receiver, typeName, useConcreteReceiver);

        GeneratedCodeInfo.AppendAttribute(source, typeof(FluentWpfExtensionsGenerator), "        ");
        source.Append("        public static ").Append(receiverType).Append(' ').Append(memberName).Append(typeParameters).Append("(this ").Append(receiverType).Append(' ').Append(receiver).Append(", ").Append(valueType).Append(' ').Append(escapedValueName).AppendLine(")");
        if (constraints.Length > 0)
        {
            source.AppendLine(constraints);
        }

        source.AppendLine("        {");
        source.Append("            ").Append(viewExpression).Append('.').Append(memberName).Append(" = ").Append(escapedValueName).AppendLine(";");
        source.Append("            return ").Append(receiver).AppendLine(";");
        source.AppendLine("        }");
    }

    private static void RenderBinding(StringBuilder source, INamedTypeSymbol type, string typeName, string constraintTypeName, string receiver, string receiverName, IPropertySymbol property, string valueType, IFieldSymbol dependencyPropertyField, bool useConcreteReceiver)
    {
        string methodName = EscapeIdentifier(property.Name);
        string receiverType = useConcreteReceiver ? GetConcreteReceiverType(type, typeName) : GetGenericReceiverType();
        string typeParameters = useConcreteReceiver ? "<TViewModel>" : "<TView, TViewModel>";
        string constraints = useConcreteReceiver ? string.Empty : $"        where TView : {constraintTypeName}";
        string dependencyProperty = dependencyPropertyField.ContainingType.ToDisplayString(TypeFormat) + "." + EscapeIdentifier(dependencyPropertyField.Name);
        string viewExpression = GetViewExpression(receiver, typeName, useConcreteReceiver);

        GeneratedCodeInfo.AppendDocumentation(
            source,
            "        ",
            "<summary>",
            $"Binds the {FormatMemberReference(typeName, property.Name)} property on the linked view to a view-model property selected by <paramref name=\"selector\"/> and returns the same instance.",
            "</summary>",
            $"<param name=\"{receiverName}\">The linked view wrapper to update.</param>",
            "<param name=\"selector\">An expression that selects the view-model property used as the binding path.</param>",
            "<param name=\"callback\">An optional callback that configures the created <see cref=\"global::System.Windows.Data.Binding\"/> before it is applied.</param>",
            "<returns>The same linked view wrapper.</returns>"
        );
        GeneratedCodeInfo.AppendAttribute(source, typeof(FluentWpfExtensionsGenerator), "        ");
        source
            .Append("        public static ")
            .Append(receiverType)
            .Append(' ')
            .Append(methodName)
            .Append(typeParameters)
            .Append("(this ")
            .Append(receiverType)
            .Append(' ')
            .Append(receiver)
            .Append(", global::System.Linq.Expressions.Expression<global::System.Func<TViewModel, ")
            .Append(valueType)
            .Append(">> selector")
            .Append(", global::System.Action<global::System.Windows.Data.Binding>? callback = null")
            .AppendLine(")");
        if (constraints.Length > 0)
        {
            source.AppendLine(constraints);
        }

        source.AppendLine("        {");
        source.AppendLine("            string propertyName = global::Polite.Wpf.FluentWpf.GetPropertyName(selector);");
        source.AppendLine();
        source.AppendLine("            global::System.Windows.Data.Binding binding = new global::System.Windows.Data.Binding(propertyName);");
        source.AppendLine();
        source.AppendLine("            callback?.Invoke(binding);");
        source.AppendLine();
        source.Append("            ").Append(viewExpression).Append(".SetBinding(").Append(dependencyProperty).AppendLine(", binding);");
        source.AppendLine();
        source.Append("            return ").Append(receiver).AppendLine(";");
        source.AppendLine("        }");
    }

    private static void RenderEvent(StringBuilder source, string typeName, string constraintTypeName, string receiver, string receiverName, IEventSymbol @event, string handlerType, string methodName, bool useConcreteReceiver)
    {
        string handlerName = string.Equals(receiverName, "eventHandler", StringComparison.Ordinal) ? "handler" : "eventHandler";
        string memberName = EscapeIdentifier(@event.Name);
        string viewExpression = GetViewExpression(receiver, typeName, useConcreteReceiver);
        string receiverType = useConcreteReceiver ? GetConcreteReceiverType(@event.ContainingType, typeName) : GetGenericReceiverType();
        string typeParameters = useConcreteReceiver ? "<TViewModel>" : "<TView, TViewModel>";
        string constraints = useConcreteReceiver ? string.Empty : $"        where TView : {constraintTypeName}";

        GeneratedCodeInfo.AppendDocumentation(
            source,
            "        ",
            "<summary>",
            $"Subscribes to the {FormatMemberReference(typeName, @event.Name)} event and returns the same instance.",
            "</summary>",
            $"<param name=\"{receiverName}\">The linked view wrapper to update.</param>",
            $"<param name=\"{handlerName}\">The handler attached to the <c>{@event.Name}</c> event.</param>",
            "<returns>The same linked view wrapper.</returns>"
        );
        GeneratedCodeInfo.AppendAttribute(source, typeof(FluentWpfExtensionsGenerator), "        ");
        source.Append("        public static ").Append(receiverType).Append(' ').Append(EscapeIdentifier(methodName)).Append(typeParameters).Append("(this ").Append(receiverType).Append(' ').Append(receiver).Append(", ").Append(handlerType).Append(' ').Append(handlerName).AppendLine(")");
        if (constraints.Length > 0)
        {
            source.AppendLine(constraints);
        }

        source.AppendLine("        {");
        source.Append("            ").Append(viewExpression).Append('.').Append(memberName).Append(" += ").Append(handlerName).AppendLine(";");
        source.Append("            return ").Append(receiver).AppendLine(";");
        source.AppendLine("        }");
    }

    private static string GetViewExpression(string receiver, string typeName, bool useConcreteReceiver)
    {
        string viewType = useConcreteReceiver ? typeName : "TView";
        return "((" + viewType + ")((global::Polite.Wpf.IVisualBuilder)" + receiver + ").View)";
    }

    private static string GetGenericReceiverType()
    {
        return "global::Polite.Wpf.VisualBuilder<TView, TViewModel>";
    }

    private static string GetConcreteReceiverType(INamedTypeSymbol type, string typeName)
    {
        return "global::Polite.Wpf.VisualBuilder<" + typeName + ", TViewModel>";
    }

    private static string GetConstraintTypeName(INamedTypeSymbol type, INamedTypeSymbol? frameworkElementType)
    {
        return frameworkElementType is not null && IsFrameworkElementOrBase(type, frameworkElementType) ? frameworkElementType.ToDisplayString(TypeFormat) : type.ToDisplayString(TypeFormat);
    }

    private static bool IsFrameworkElementOrBase(INamedTypeSymbol type, INamedTypeSymbol frameworkElementType)
    {
        for (INamedTypeSymbol? current = frameworkElementType; current is not null; current = current.BaseType)
        {
            if (SymbolEqualityComparer.Default.Equals(current, type))
            {
                return true;
            }
        }

        return false;
    }

    private static HashSet<string> GetBaseGeneratedMethodNames(INamedTypeSymbol type)
    {
        HashSet<string> names = [with(StringComparer.Ordinal)];
        for (INamedTypeSymbol? current = type.BaseType; current is not null; current = current.BaseType)
        {
            if (current.SpecialType == SpecialType.System_Object)
            {
                break;
            }

            if (!IsTargetType(current))
            {
                continue;
            }

            foreach (IPropertySymbol property in current.GetMembers().OfType<IPropertySymbol>().Where(IsFluentProperty))
            {
                names.Add(property.Name);
            }

            foreach (IEventSymbol @event in current.GetMembers().OfType<IEventSymbol>().Where(IsFluentEvent))
            {
                names.Add("On" + @event.Name);
            }
        }

        return names;
    }

    private static bool IsFluentProperty(IPropertySymbol property)
    {
        if (property.IsStatic || property.IsOverride || property.IsIndexer || property.ExplicitInterfaceImplementations.Length != 0 || property.DeclaredAccessibility != Accessibility.Public || property.ReturnsByRef || property.ReturnsByRefReadonly)
        {
            return false;
        }

        IMethodSymbol? setter = property.SetMethod;
        return setter is not null && !setter.IsStatic && !setter.IsInitOnly && setter.DeclaredAccessibility == Accessibility.Public && IsSupportedValueType(property.Type) && !IsExperimentalOrObsolete(property) && !IsExperimentalOrObsolete(setter);
    }

    private static bool IsFluentEvent(IEventSymbol @event)
    {
        if (@event.IsStatic || @event.IsOverride || @event.ExplicitInterfaceImplementations.Length != 0 || @event.DeclaredAccessibility != Accessibility.Public)
        {
            return false;
        }

        IMethodSymbol? adder = @event.AddMethod;
        return adder is not null && !adder.IsStatic && adder.DeclaredAccessibility == Accessibility.Public && IsSupportedValueType(@event.Type) && !IsExperimentalOrObsolete(@event) && !IsExperimentalOrObsolete(adder);
    }

    private static IFieldSymbol? FindDependencyPropertyField(IPropertySymbol property)
    {
        string fieldName = property.Name + "Property";
        for (INamedTypeSymbol? current = property.ContainingType; current is not null; current = current.BaseType)
        {
            foreach (IFieldSymbol field in current.GetMembers(fieldName).OfType<IFieldSymbol>())
            {
                if (field.IsStatic && field.DeclaredAccessibility == Accessibility.Public && string.Equals(field.Type.ToDisplayString(TypeFormat), "global::" + DependencyPropertyMetadataName, StringComparison.Ordinal) && !IsExperimentalOrObsolete(field))
                {
                    return field;
                }
            }
        }

        return null;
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
                if (attributeName is ExperimentalAttributeName or ObsoleteAttributeName)
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static string FormatMemberReference(string typeName, string memberName)
    {
        return SyntaxFacts.GetKeywordKind(memberName) == SyntaxKind.None ? $"<see cref=\"{typeName}.{memberName}\"/>" : $"<c>{EscapeIdentifier(memberName)}</c>";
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

        return index == 1 ? char.ToLowerInvariant(name[0]) + name.Substring(1)
            : index == name.Length ? name.ToLowerInvariant()
            : name.Substring(0, index - 1).ToLowerInvariant() + name.Substring(index - 1);
    }

    private static string EscapeIdentifier(string name)
    {
        return SyntaxFacts.GetKeywordKind(name) == SyntaxKind.None ? name : "@" + name;
    }

    private static void CollectUsedTypes(Compilation compilation, INamedTypeSymbol fluentWpfType, INamedTypeSymbol? frameworkElementType, List<INamedTypeSymbol> types)
    {
        foreach (SyntaxTree tree in compilation.SyntaxTrees)
        {
            SemanticModel model = compilation.GetSemanticModel(tree);
            foreach (InvocationExpressionSyntax invocation in tree.GetRoot().DescendantNodes().OfType<InvocationExpressionSyntax>())
            {
                if (!IsRegistrationInvocation(invocation))
                {
                    continue;
                }

                INamedTypeSymbol? viewType = model.GetSymbolInfo(invocation).Symbol is IMethodSymbol method ? GetRegisteredViewType(method, fluentWpfType, frameworkElementType) : GetRegisteredViewTypeFromSyntax(model, invocation, frameworkElementType);

                if (viewType is null)
                {
                    continue;
                }

                CollectTypeAndBaseTypes(viewType, types);
            }
        }
    }

    private static INamedTypeSymbol? GetRegisteredViewTypeFromSyntax(SemanticModel model, InvocationExpressionSyntax invocation, INamedTypeSymbol? frameworkElementType)
    {
        if (invocation.Expression is not MemberAccessExpressionSyntax memberAccess)
        {
            return null;
        }

        string name = memberAccess.Name.Identifier.ValueText;
        if (string.Equals(name, "Build", StringComparison.Ordinal))
        {
            if (memberAccess.Name is GenericNameSyntax builderName && builderName.TypeArgumentList.Arguments.Count >= 1)
            {
                INamedTypeSymbol? builderViewType = ResolveType(model, builderName.TypeArgumentList.Arguments[0]);
                return IsFrameworkElementType(builderViewType, frameworkElementType) ? builderViewType : null;
            }

            if (invocation.ArgumentList.Arguments.Count >= 1)
            {
                INamedTypeSymbol? inferredViewType = model.GetTypeInfo(invocation.ArgumentList.Arguments[0].Expression).Type as INamedTypeSymbol;
                return IsFrameworkElementType(inferredViewType, frameworkElementType) ? inferredViewType : null;
            }

            return null;
        }

        return null;
    }

    private static INamedTypeSymbol? ResolveType(SemanticModel model, TypeSyntax typeSyntax)
    {
        return model.GetTypeInfo(typeSyntax).Type is INamedTypeSymbol type ? type : model.GetSymbolInfo(typeSyntax).Symbol as INamedTypeSymbol;
    }

    private static bool IsFrameworkElementType(INamedTypeSymbol? type, INamedTypeSymbol? frameworkElementType)
    {
        if (type is null || frameworkElementType is null)
        {
            return false;
        }

        for (INamedTypeSymbol? current = type; current is not null; current = current.BaseType)
        {
            if (SymbolEqualityComparer.Default.Equals(current, frameworkElementType))
            {
                return true;
            }
        }

        return false;
    }

    private static INamedTypeSymbol? GetRegisteredViewType(IMethodSymbol method, INamedTypeSymbol fluentWpfType, INamedTypeSymbol? frameworkElementType)
    {
        if (
            string.Equals(method.Name, "Build", StringComparison.Ordinal)
            && SymbolEqualityComparer.Default.Equals(method.ContainingType, fluentWpfType)
            && method.TypeArguments.Length >= 1
            && method.TypeArguments[0] is INamedTypeSymbol builderViewType
            && builderViewType.TypeKind == TypeKind.Class
            && IsFrameworkElementType(builderViewType, frameworkElementType)
        )
        {
            return builderViewType;
        }

        return
            string.Equals(method.Name, "Build", StringComparison.Ordinal)
            && IsSubVisualBuilderType(method.ContainingType)
            && method.TypeArguments.Length >= 1
            && method.TypeArguments[0] is INamedTypeSymbol subViewType
            && subViewType.TypeKind == TypeKind.Class
            && IsFrameworkElementType(subViewType, frameworkElementType)
            ? subViewType
            : null;
    }

    private static bool IsSubVisualBuilderType(INamedTypeSymbol type)
    {
        INamedTypeSymbol definition = type.OriginalDefinition;
        return string.Equals(definition.Name, SubVisualBuilderTypeName, StringComparison.Ordinal) && definition.Arity == 2 && string.Equals(definition.ContainingNamespace.ToDisplayString(), GeneratedNamespace, StringComparison.Ordinal);
    }

    private static bool IsRegistrationInvocation(InvocationExpressionSyntax invocation)
    {
        string? name = invocation.Expression switch
        {
            MemberAccessExpressionSyntax memberAccess => memberAccess.Name.Identifier.ValueText,
            MemberBindingExpressionSyntax memberBinding => memberBinding.Name.Identifier.ValueText,
            SimpleNameSyntax simpleName => simpleName.Identifier.ValueText,
            _ => null,
        };

        return string.Equals(name, "Build", StringComparison.Ordinal);
    }

    private static void CollectTypeAndBaseTypes(INamedTypeSymbol type, List<INamedTypeSymbol> types)
    {
        for (INamedTypeSymbol? current = type; current is not null; current = current.BaseType)
        {
            if (current.SpecialType == SpecialType.System_Object)
            {
                break;
            }

            if (IsTargetType(current))
            {
                types.Add(current);
            }
        }
    }

    private static INamedTypeSymbol? FindFluentWpfType(Compilation compilation)
    {
        if (FindTypeInAssembly(compilation.Assembly, GeneratedNamespace, FluentWpfTypeName) is { } sourceType)
        {
            return sourceType;
        }

        if (compilation.GetTypeByMetadataName(GeneratedNamespace + "." + FluentWpfTypeName) is { } referencedType)
        {
            return referencedType;
        }

        foreach (IAssemblySymbol assembly in compilation.SourceModule.ReferencedAssemblySymbols)
        {
            if (FindTypeInAssembly(assembly, GeneratedNamespace, FluentWpfTypeName) is { } candidate)
            {
                return candidate;
            }
        }

        return null;
    }

    private static bool IsTargetType(INamedTypeSymbol type)
    {
        return type.TypeKind == TypeKind.Class && !type.IsStatic && type.Arity == 0 && !type.IsFileLocal && IsPubliclyAccessible(type) && !IsExperimentalOrObsolete(type);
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
