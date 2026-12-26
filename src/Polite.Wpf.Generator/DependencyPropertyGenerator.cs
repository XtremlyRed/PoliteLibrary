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
public sealed class DependencyPropertyGenerator : IIncrementalGenerator
{
    private static readonly DiagnosticDescriptor InvalidProperty = new("POLITE003", "Invalid dependency property declaration", "Cannot generate dependency property '{0}': {1}", "Polite.Wpf.Analyzer", DiagnosticSeverity.Error, true);

    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        IncrementalValuesProvider<(IPropertySymbol Property, AttributeData Attribute)> properties = context.SyntaxProvider.ForAttributeWithMetadataName(
            "Polite.Wpf.DependencyPropertyAttribute",
            static (node, _) => node is PropertyDeclarationSyntax,
            static (syntaxContext, _) => (Property: (IPropertySymbol)syntaxContext.TargetSymbol, Attribute: syntaxContext.Attributes[0])
        );

        context.RegisterSourceOutput(properties.Combine(context.CompilationProvider), static (productionContext, input) => Generate(productionContext, input.Right, input.Left.Property, input.Left.Attribute));
    }

    private static void Generate(SourceProductionContext context, Compilation compilation, IPropertySymbol property, AttributeData attribute)
    {
        INamedTypeSymbol owner = property.ContainingType;
        INamedTypeSymbol? dependencyObject = compilation.GetTypeByMetadataName("System.Windows.DependencyObject");
        if (property.DeclaringSyntaxReferences.FirstOrDefault()?.GetSyntax() is not PropertyDeclarationSyntax syntax || dependencyObject is null)
        {
            return;
        }

        TypedConstant Value(string name)
        {
            foreach (KeyValuePair<string, TypedConstant> pair in attribute.NamedArguments)
            {
                if (pair.Key == name)
                {
                    return pair.Value;
                }
            }

            ImmutableArray<IParameterSymbol>? parameters = attribute.AttributeConstructor?.Parameters;
            if (parameters.HasValue)
            {
                for (int i = 0; i < parameters.Value.Length && i < attribute.ConstructorArguments.Length; i++)
                {
                    if (string.Equals(parameters.Value[i].Name, name, StringComparison.OrdinalIgnoreCase))
                    {
                        return attribute.ConstructorArguments[i];
                    }
                }
            }

            return default;
        }
        bool readOnly = Value("IsReadOnly").Value is true || syntax.AccessorList?.Accessors.All(accessor => accessor.IsKind(SyntaxKind.GetAccessorDeclaration)) is true;
        string? error = null;
        if (
            !syntax.Modifiers.Any(SyntaxKind.PartialKeyword)
            || syntax.AccessorList is null
            || syntax.AccessorList.Accessors.Any(accessor => accessor.Body is not null || accessor.ExpressionBody is not null)
            || property.GetMethod is null
            || property.IsStatic
            || property.IsIndexer
            || property.ReturnsByRef
            || property.ReturnsByRefReadonly
            || (
                readOnly
                    ? syntax.AccessorList.Accessors.Count is < 1 or > 2 || (property.SetMethod is not null && (property.SetMethod.IsInitOnly || property.SetMethod.DeclaredAccessibility != Accessibility.Private))
                    : syntax.AccessorList.Accessors.Count != 2 || property.SetMethod is null || property.SetMethod.IsInitOnly
            )
        )
        {
            error = readOnly ? "declare an instance partial property with a getter and an optional private setter" : "declare an instance partial property with get and set accessors";
        }
        else if (property.IsAbstract || property.IsOverride || property.IsVirtual || property.IsRequired)
        {
            error = "abstract, virtual, override, and required properties are not supported";
        }
        else if (!DerivesFrom(owner, dependencyObject))
        {
            error = "the containing type must derive from DependencyObject";
        }
        else if (owner.GetMembers(property.Name + "Property").Length != 0)
        {
            error = "the dependency property field already exists";
        }
        else if (readOnly && owner.GetMembers(property.Name + "PropertyKey").Length != 0)
        {
            error = "the dependency property key field already exists";
        }
        else if (property.Type.TypeKind is TypeKind.Pointer or TypeKind.FunctionPointer || property.Type.IsRefLikeType)
        {
            error = "the property type cannot be stored in the WPF property system";
        }

        Stack<TypeDeclarationSyntax> declarations = new();
        for (INamedTypeSymbol? current = owner; current is not null; current = current.ContainingType)
        {
            TypeDeclarationSyntax? declaration = current.DeclaringSyntaxReferences.Select(reference => reference.GetSyntax()).OfType<TypeDeclarationSyntax>().FirstOrDefault();
            if (declaration is null || !declaration.Modifiers.Any(SyntaxKind.PartialKeyword) || (declaration is not ClassDeclarationSyntax && declaration is not RecordDeclarationSyntax { ClassOrStructKeyword.RawKind: 0 or (int)SyntaxKind.ClassKeyword }))
            {
                error = "the containing type and all enclosing types must be partial classes";
                break;
            }
            declarations.Push(declaration);
        }

        TypedConstant defaultValue = Value("DefaultValue");
        bool hasExplicitReadOnlySetting = attribute.NamedArguments.Any(pair => pair.Key == "IsReadOnly");
        bool isReadOnlyMarker = readOnly && !hasExplicitReadOnlySetting && attribute.ConstructorArguments.Length == 1 && defaultValue.Value is true;
        bool isDefaultValueExpression = Value("IsDefaultValueExpression").Value is true;
        string? defaultValueExpression = isDefaultValueExpression ? defaultValue.Value as string : null;
        string? changed = Value("PropertyChangedCallbackMethodName").Value as string;
        string? coerce = Value("CoerceValueCallbackMethodName").Value as string;
        object? options = Value("MetadataOptions").Value;
        object? trigger = Value("UpdateSourceTrigger").Value;
        if (isDefaultValueExpression && (string.IsNullOrWhiteSpace(defaultValueExpression) || SyntaxFactory.ParseExpression(defaultValueExpression).ContainsDiagnostics))
        {
            error = "when IsDefaultValueExpression is true, DefaultValue must contain a valid C# expression string";
        }

        if ((changed is not null && !SyntaxFacts.IsValidIdentifier(changed)) || (coerce is not null && !SyntaxFacts.IsValidIdentifier(coerce)))
        {
            error = "callback names must be valid method identifiers";
        }

        if (trigger is not null && Convert.ToInt32(trigger) is < 0 or > 3)
        {
            error = "UpdateSourceTrigger must be Default, PropertyChanged, LostFocus, or Explicit";
        }

        if (error is not null)
        {
            context.ReportDiagnostic(Diagnostic.Create(InvalidProperty, syntax.GetLocation(), property.Name, error));
            return;
        }

        string typeName = property.Type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
        string annotatedTypeName = property.Type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat.WithMiscellaneousOptions(SymbolDisplayFormat.FullyQualifiedFormat.MiscellaneousOptions | SymbolDisplayMiscellaneousOptions.IncludeNullableReferenceTypeModifier));
        string propertyName = "@" + property.Name;
        string ownerName = owner.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
        string defaultExpression =
            isDefaultValueExpression ? "(" + typeName + ")(" + defaultValueExpression + ")"
            : isReadOnlyMarker || defaultValue.IsNull ? "default(" + typeName + ")"
            : "(" + typeName + ")(" + ConstantExpression(defaultValue) + ")";
        string metadata = "new global::System.Windows.FrameworkPropertyMetadata(" + defaultExpression + ", (global::System.Windows.FrameworkPropertyMetadataOptions)" + Convert.ToInt32(options ?? 0) + ", " + (changed is null ? "null" : "@" + changed) + ", " + (coerce is null ? "null" : "@" + coerce);
        if (trigger is not null && Convert.ToInt32(trigger) != 0)
        {
            metadata += ", false, (global::System.Windows.Data.UpdateSourceTrigger)" + Convert.ToInt32(trigger);
        }

        metadata += ")";

        StringBuilder source = new();
        GeneratedCodeInfo.AppendHeader(source, typeof(DependencyPropertyGenerator));
        source.AppendLine("#nullable enable").AppendLine();
        CompilationUnitSyntax? syntaxRoot = syntax.SyntaxTree.GetRoot() as CompilationUnitSyntax;
        if (syntaxRoot is not null)
        {
            foreach (UsingDirectiveSyntax usingDirective in syntaxRoot.Usings)
            {
                source.AppendLine(usingDirective.ToString());
            }
        }

        string indent = "";
        if (!owner.ContainingNamespace.IsGlobalNamespace)
        {
            source.Append("namespace ").AppendLine(owner.ContainingNamespace.ToDisplayString());
            source.AppendLine("{");
            indent += "    ";
            foreach (BaseNamespaceDeclarationSyntax? namespaceSyntax in syntax.AncestorsAndSelf().OfType<BaseNamespaceDeclarationSyntax>().Reverse())
            {
                foreach (UsingDirectiveSyntax usingDirective in namespaceSyntax.Usings)
                {
                    source.Append(indent).AppendLine(usingDirective.ToString());
                }
            }
        }
        foreach (TypeDeclarationSyntax declaration in declarations)
        {
            source.Append(indent).Append("partial ").Append(declaration is RecordDeclarationSyntax ? "record class " : "class ").Append(declaration.Identifier.Text).AppendLine(GeneratedCodeInfo.FormatTypeParameters(declaration.TypeParameterList));
            source.Append(indent).AppendLine("{");
            indent += "    ";
        }
        if (readOnly)
        {
            GeneratedCodeInfo.AppendDocumentation(source, indent,
                "<summary>",
                "Stores the read-only dependency property key used to register the " + property.Name + " property and to update its value internally.",
                "</summary>");
            GeneratedCodeInfo.AppendPrivateFieldAttributes(source, typeof(DependencyPropertyGenerator), indent);
            source
                .Append(indent)
                .Append("private static readonly global::System.Windows.DependencyPropertyKey @")
                .Append(property.Name)
                .Append("PropertyKey = global::System.Windows.DependencyProperty.RegisterReadOnly(")
                .Append(SymbolDisplay.FormatLiteral(property.Name, true))
                .Append(", typeof(")
                .Append(typeName)
                .Append("), typeof(")
                .Append(ownerName)
                .Append("), ")
                .Append(metadata)
                .AppendLine(");")
                .AppendLine();
            GeneratedCodeInfo.AppendDocumentation(source, indent,
                "<summary>",
                "Identifies the " + property.Name + " dependency property.",
                "</summary>");
            GeneratedCodeInfo.AppendFieldAttributes(source, typeof(DependencyPropertyGenerator), indent);
            source.Append(indent).Append("public static readonly global::System.Windows.DependencyProperty @").Append(property.Name).Append("Property = @").Append(property.Name).AppendLine("PropertyKey.DependencyProperty;");
        }
        else
        {
            GeneratedCodeInfo.AppendDocumentation(source, indent,
                "<summary>",
                "Identifies the " + property.Name + " dependency property.",
                "</summary>");
            GeneratedCodeInfo.AppendFieldAttributes(source, typeof(DependencyPropertyGenerator), indent);
            source
                .Append(indent)
                .Append("public static readonly global::System.Windows.DependencyProperty @")
                .Append(property.Name)
                .Append("Property = global::System.Windows.DependencyProperty.Register(")
                .Append(SymbolDisplay.FormatLiteral(property.Name, true))
                .Append(", typeof(")
                .Append(typeName)
                .Append("), typeof(")
                .Append(ownerName)
                .Append("), ")
                .Append(metadata)
                .AppendLine(");");
        }
        source.AppendLine();
        GeneratedCodeInfo.AppendDocumentation(source, indent,
            "<summary>",
            "Gets or sets the value of the " + property.Name + " dependency property.",
            "</summary>");
        GeneratedCodeInfo.AppendAttribute(source, typeof(DependencyPropertyGenerator), indent);
        source.Append(indent).Append(string.Join(" ", syntax.Modifiers.Select(token => token.Text))).Append(' ').Append(annotatedTypeName).Append(' ').AppendLine(propertyName);
        source.Append(indent).AppendLine("{");
        foreach (AccessorDeclarationSyntax accessor in syntax.AccessorList!.Accessors)
        {
            source.Append(indent).Append("    ").Append(string.Join(" ", accessor.Modifiers.Select(token => token.Text)));
            if (accessor.Modifiers.Count > 0)
            {
                source.Append(' ');
            }

            source.AppendLine(accessor.IsKind(SyntaxKind.GetAccessorDeclaration) ? "get => (" + annotatedTypeName + ")GetValue(@" + property.Name + "Property)!;" : "set => SetValue(@" + property.Name + (readOnly ? "PropertyKey" : "Property") + ", value);");
        }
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

        string hint = owner.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat) + "." + property.Name + ".DependencyProperty.g.cs";
        context.AddSource(hint.Replace('<', '_').Replace('>', '_').Replace(',', '_').Replace(' ', '_').Replace(':', '_'), SourceText.From(source.ToString(), Encoding.UTF8));
    }

    private static string ConstantExpression(TypedConstant value)
    {
        return value.IsNull ? "null"
            : value.Kind == TypedConstantKind.Array ? "new " + value.Type!.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat) + " { " + string.Join(", ", value.Values.Select(ConstantExpression)) + " }"
            : value.ToCSharpString();
    }

    private static bool DerivesFrom(INamedTypeSymbol type, INamedTypeSymbol baseType)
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
