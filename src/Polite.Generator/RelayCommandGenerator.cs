using System.Collections.Immutable;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace Polite;

[Generator(LanguageNames.CSharp)]
public sealed class RelayCommandGenerator : IIncrementalGenerator
{
    private static readonly DiagnosticDescriptor InvalidCommand = new("POLITE001", "Cannot generate binding command", "Cannot generate command for '{0}': {1}", "Polite.Analyzer", DiagnosticSeverity.Error, true);

    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        IncrementalValuesProvider<IMethodSymbol> methods = context.SyntaxProvider.ForAttributeWithMetadataName("Polite.RelayCommandAttribute", static (node, _) => node is MethodDeclarationSyntax, static (ctx, _) => (IMethodSymbol)ctx.TargetSymbol);

        context.RegisterSourceOutput(methods.Collect(), Generate);
    }

    private static void Generate(SourceProductionContext context, ImmutableArray<IMethodSymbol> methods)
    {
        Dictionary<INamedTypeSymbol, HashSet<string>> names = [with(SymbolEqualityComparer.Default)];
        Dictionary<INamedTypeSymbol, List<(IMethodSymbol Method, string Property, string? Predicate)>> commands = [with(SymbolEqualityComparer.Default)];
        foreach (IMethodSymbol method in methods.Distinct(SymbolEqualityComparer.Default).OfType<IMethodSymbol>())
        {
            AttributeData attribute = method.GetAttributes().First(a => a.AttributeClass?.ToDisplayString() == "Polite.RelayCommandAttribute");
            string? property = attribute.ConstructorArguments.Length > 0 ? attribute.ConstructorArguments[0].Value as string : null;
            string? predicate = attribute.ConstructorArguments.Length > 1 ? attribute.ConstructorArguments[1].Value as string : null;
            if (property is null && attribute.ConstructorArguments.Length == 0)
            {
                string name = method.Name;
                if (name.EndsWith("Async", System.StringComparison.Ordinal))
                {
                    name = name.Substring(0, name.Length - 5);
                }

                property = name.EndsWith("Command", System.StringComparison.Ordinal) ? name : name + "Command";
            }

            string? error = Validate(method, property, predicate);
            if (error is null)
            {
                if (!names.TryGetValue(method.ContainingType, out HashSet<string>? used))
                {
                    names.Add(method.ContainingType, used = [with(StringComparer.Ordinal)]);
                }

                string field = "__RelayCommand_" + property;
                if (used.Contains(property!) || used.Contains(field) || method.ContainingType.GetMembers(property!).Length != 0 || method.ContainingType.GetMembers(field).Length != 0 || method.ContainingType.Name == field || method.ContainingType.TypeParameters.Any(p => p.Name == field))
                {
                    error = "the generated property or backing field conflicts with another member";
                }
                else
                {
                    used.Add(property!);
                    used.Add(field);
                }
            }

            if (error is not null)
            {
                context.ReportDiagnostic(Diagnostic.Create(InvalidCommand, method.Locations.FirstOrDefault(), method.Name, error));
                continue;
            }
            if (!commands.TryGetValue(method.ContainingType, out var typeCommands))
            {
                commands.Add(method.ContainingType, typeCommands = []);
            }
            typeCommands.Add((method, property!, predicate));
        }

        int index = 0;
        foreach (var group in commands)
        {
            context.AddSource("RelayCommand_" + index++ + ".g.cs", SourceText.From(Render(group.Key, group.Value), Encoding.UTF8));
        }
    }

    private static string? Validate(IMethodSymbol method, string? property, string? predicate)
    {
        if (property is null || !IsIdentifier(property))
        {
            return "the command name must be a valid C# identifier";
        }

        if (method.ContainingType.TypeKind != TypeKind.Class)
        {
            return "the command must be declared in a class";
        }

        if (property == method.ContainingType.Name || method.ContainingType.TypeParameters.Any(p => p.Name == property))
        {
            return "the command name conflicts with the containing type or a type parameter";
        }

        if (method.IsStatic || method.IsGenericMethod || method.IsAbstract || method.MethodKind != MethodKind.Ordinary || method.ReturnsByRef || method.ReturnsByRefReadonly || (method.IsPartialDefinition && method.PartialImplementationPart is null))
        {
            return "the method must be a non-static, non-generic instance method with an implementation and a by-value return";
        }

        if (method.Parameters.Length > 1 || method.Parameters.Any(p => p.RefKind != RefKind.None || IsInvalidParameterType(p.Type)))
        {
            return "the method must have zero or one by-value parameter usable as a generic type argument";
        }

        if (method.ReturnsVoid && method.IsAsync)
        {
            return "async void methods are not supported; return Task or ValueTask";
        }

        if (!method.ReturnsVoid && !IsAwaitableReturn(method.ReturnType))
        {
            return "the method must return void, Task, ValueTask, Task<T>, or ValueTask<T>";
        }

        for (INamedTypeSymbol? type = method.ContainingType; type is not null; type = type.ContainingType)
        {
            if (type.DeclaringSyntaxReferences.Length == 0 || type.DeclaringSyntaxReferences.Any(r => r.GetSyntax() is not TypeDeclarationSyntax declaration || !declaration.Modifiers.Any(SyntaxKind.PartialKeyword) || declaration.Modifiers.Any(SyntaxKind.FileKeyword)))
            {
                return "the containing type and all enclosing types must be non-file-local partial types";
            }
        }
        if (predicate is not null)
        {
            if (!IsIdentifier(predicate))
            {
                return "the CanExecute method name must be a valid C# identifier";
            }

            IMethodSymbol[] matches = method
                .ContainingType.GetMembers(predicate)
                .OfType<IMethodSymbol>()
                .Where(m =>
                    !m.IsStatic
                    && !m.IsGenericMethod
                    && !m.ReturnsByRef
                    && !m.ReturnsByRefReadonly
                    && (!m.IsPartialDefinition || m.PartialImplementationPart is not null)
                    && m.ReturnType.SpecialType == SpecialType.System_Boolean
                    && m.Parameters.Length == method.Parameters.Length
                    && m.Parameters.All(p => p.RefKind == RefKind.None)
                    && (m.Parameters.Length == 0 || SymbolEqualityComparer.Default.Equals(m.Parameters[0].Type, method.Parameters[0].Type))
                )
                .ToArray();
            if (matches.Length != 1)
            {
                return "the CanExecute method must be an instance method returning bool with the same parameters";
            }
        }
        return null;
    }

    private static bool IsAwaitableReturn(ITypeSymbol type)
    {
        return type is INamedTypeSymbol named && named.ContainingNamespace.ToDisplayString() == "System.Threading.Tasks" && (named.Name == "Task" || named.Name == "ValueTask") && named.Arity <= 1;
    }

    private static bool IsIdentifier(string name)
    {
        return !name.StartsWith("@", StringComparison.Ordinal) && (SyntaxFacts.IsValidIdentifier(name) || SyntaxFacts.GetKeywordKind(name) != SyntaxKind.None);
    }

    private static bool IsInvalidParameterType(ITypeSymbol type)
    {
        return type.IsRefLikeType || type.TypeKind == TypeKind.Pointer || type.TypeKind == TypeKind.FunctionPointer || (type is ITypeParameterSymbol parameter && parameter.AllowsRefLikeType) || (type is IArrayTypeSymbol array && IsInvalidParameterType(array.ElementType));
    }

    private static string Escape(string identifier)
    {
        return SyntaxFacts.GetKeywordKind(identifier) != SyntaxKind.None || SyntaxFacts.GetContextualKeywordKind(identifier) != SyntaxKind.None ? "@" + identifier : identifier;
    }

    private static string Render(INamedTypeSymbol containingType, List<(IMethodSymbol Method, string Property, string? Predicate)> commands)
    {
        StringBuilder result = new("// <auto-generated/>\n#nullable enable\n\n");
        INamespaceSymbol ns = containingType.ContainingNamespace;
        string indent = "";
        if (!ns.IsGlobalNamespace)
        {
            result.Append("namespace ").Append(ns.ToDisplayString()).Append("\n{\n");
            indent = "    ";
        }
        Stack<INamedTypeSymbol> types = new();
        for (INamedTypeSymbol? type = containingType; type is not null; type = type.ContainingType)
        {
            types.Push(type);
        }

        foreach (INamedTypeSymbol type in types)
        {
            string kind =
                type.IsRecord ? (type.TypeKind == TypeKind.Struct ? "record struct" : "record class")
                : type.TypeKind == TypeKind.Struct ? "struct"
                : type.TypeKind == TypeKind.Interface ? "interface"
                : "class";
            result.Append(indent).Append("partial ").Append(kind).Append(' ').Append(Escape(type.Name));
            if (type.TypeParameters.Length > 0)
            {
                result
                    .Append('<')
                    .Append(
                        string.Join(
                            ", ",
                            type.TypeParameters.Select(p =>
                                (
                                    p.Variance == VarianceKind.In ? "in "
                                    : p.Variance == VarianceKind.Out ? "out "
                                    : ""
                                ) + Escape(p.Name)
                            )
                        )
                    )
                    .Append('>');
            }

            result.Append('\n').Append(indent).Append("{\n");
            indent += "    ";
        }

        foreach (var command in commands)
        {
            RenderCommand(result, indent, command.Method, command.Property, command.Predicate);
        }

        foreach (INamedTypeSymbol _ in types)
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

    private static void RenderCommand(StringBuilder result, string indent, IMethodSymbol method, string property, string? predicate)
    {
        bool async = !method.ReturnsVoid;
        bool generic = method.Parameters.Length == 1;
        var typeFormat = SymbolDisplayFormat.FullyQualifiedFormat.WithMiscellaneousOptions(SymbolDisplayFormat.FullyQualifiedFormat.MiscellaneousOptions | SymbolDisplayMiscellaneousOptions.IncludeNullableReferenceTypeModifier);
        string parameterType = generic ? "<" + method.Parameters[0].Type.ToDisplayString(typeFormat) + ">" : "";
        string commandInterface = "global::Polite.IRelayCommand" + (async ? "Async" : "") + parameterType;
        string commandImplementation = "global::Polite.RelayCommand" + (async ? "Async" : "") + parameterType;
        string field = "__RelayCommand_" + property;
        string execute = "this." + Escape(method.Name);
        string generatedCode = "[global::System.CodeDom.Compiler.GeneratedCodeAttribute(\"Polite.Generator.RelayCommandGenerator\", \"" + typeof(RelayCommandGenerator).Assembly.GetName().Version!.ToString() + "\")]\n";
        result
            .Append(indent)
            .Append("/// <summary>\n")
            .Append(indent)
            .Append("/// Stores the command instance backing the ")
            .Append(property)
            .Append(" property. The value is created lazily on first access.\n")
            .Append(indent)
            .Append("/// </summary>\n")
            .Append(indent)
            .Append(generatedCode)
            .Append(indent)
            .Append("[global::System.Diagnostics.DebuggerBrowsableAttribute(global::System.Diagnostics.DebuggerBrowsableState.Never)]\n")
            .Append(indent)
            .Append("private ")
            .Append(commandInterface)
            .Append("? ")
            .Append(Escape(field))
            .Append(";\n\n")
            .Append(indent)
            .Append("/// <summary>\n")
            .Append(indent)
            .Append("/// Gets the command that invokes the ")
            .Append(method.Name)
            .Append(" method.\n")
            .Append(indent)
            .Append("/// </summary>\n")
            .Append(indent)
            .Append("/// <remarks>\n")
            .Append(indent)
            .Append("/// The command is created on first access and the same instance is returned on subsequent calls.\n")
            .Append(indent)
            .Append("/// Its Owner property is set to the current instance.\n")
            .Append(indent)
            .Append("/// </remarks>\n")
            .Append(indent)
            .Append(generatedCode)
            .Append(indent)
            .Append("public ")
            .Append(commandInterface)
            .Append(' ')
            .Append(Escape(property))
            .Append(" => ")
            .Append(Escape(field))
            .Append(" ??= new ")
            .Append(commandImplementation)
            .Append('(');
        if (async)
        {
            result.Append('\n').Append(indent).Append("    ").Append(generic ? "async __parameter =>\n" : "async () =>\n").Append(indent).Append("    {\n").Append(indent).Append("        await ").Append(execute).Append(generic ? "(__parameter);\n" : "();\n").Append(indent).Append("    }");
            if (predicate is not null)
            {
                result.Append(",\n").Append(indent).Append("    this.").Append(Escape(predicate));
            }
        }
        else
        {
            result.Append(execute);
            if (predicate is not null)
            {
                result.Append(", this.").Append(Escape(predicate));
            }
        }
        result.Append(") { Owner = (object)this };\n\n");
    }
}
