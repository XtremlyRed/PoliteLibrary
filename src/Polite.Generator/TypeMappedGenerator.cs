using System.Collections.Immutable;
using System.Globalization;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace Polite;

[Generator(LanguageNames.CSharp)]
public sealed class TypeMappedGenerator : IIncrementalGenerator
{
    private static readonly DiagnosticDescriptor InvalidMapping = new("POLITE005", "Cannot generate type mapping", "Cannot generate type mapping for '{0}': {1}", "Polite.Analyzer", DiagnosticSeverity.Error, true);

    private static readonly SymbolDisplayFormat TypeFormat = SymbolDisplayFormat.FullyQualifiedFormat.WithMiscellaneousOptions(
        SymbolDisplayFormat.FullyQualifiedFormat.MiscellaneousOptions | SymbolDisplayMiscellaneousOptions.IncludeNullableReferenceTypeModifier | SymbolDisplayMiscellaneousOptions.EscapeKeywordIdentifiers
    );

    private static readonly string[] InPlaceAddMethodNames = ["Add", "Enqueue", "Push", "AddLast"];

    private enum MapKind
    {
        Direct,
        Object,
        Collection,
    }

    private enum CollectionKind
    {
        Array,
        List,
        Set,
        Dictionary,
    }

    private enum CollectionConstruction
    {
        Add,
        Enqueue,
        Push,
        AddLast,
        CtorFromList,
        CtorFromArray,
        ReadOnlyObservable,
        ImmutableCreateRange,
        DictionaryIndexer,
        ReadOnlyDictionary,
        ImmutableDictionaryCreateRange,
    }

    private sealed class MappedElementInfo
    {
        public ITypeSymbol SourceType = null!;
        public ITypeSymbol TargetType = null!;
        public string Display = "";
        public string SourceDisplay = "";
        public MapKind Kind;
        public INamedTypeSymbol? ObjectTarget;
        public bool Nullable;
    }

    private sealed class CollectionShape
    {
        public CollectionKind Kind;
        public ITypeSymbol ElementType = null!;
        public ITypeSymbol? KeyType;
        public ITypeSymbol? ValueType;
        public CollectionConstruction Construction;
        public INamedTypeSymbol? Definition;
        public string? FactoryTypeDisplay;
        public bool CanUpdateInPlace;
        public string? InPlaceAddMethod;
    }

    private sealed class MappedTypeInfo
    {
        public ITypeSymbol SourceType = null!;
        public string Display = "";
        public MapKind Kind;
        public bool Nullable;
        public INamedTypeSymbol? ObjectTarget;
        public MappedElementInfo? Element;
        public MappedElementInfo? Key;
        public MappedElementInfo? Value;
        public CollectionKind CollectionKind;
        public CollectionConstruction Construction;
        public INamedTypeSymbol? CollectionDefinition;
        public string? FactoryTypeDisplay;
        public bool CanUpdateInPlace;
        public string? InPlaceAddMethod;
    }

    private sealed class MappedProperty
    {
        public IPropertySymbol Source = null!;
        public MappedTypeInfo Type = null!;
        public bool HasGetter;
        public bool HasSetter;
        public string? BackingField;
    }

    private sealed class MappingEntry
    {
        public INamedTypeSymbol Target = null!;
        public INamedTypeSymbol? Source;
        public Location Location = Location.None;
        public string? Error;
        public List<MappedProperty> Properties = [];
        public string FieldName = "";
        public string ParameterName = "source";
        public string ToMethodName = "";
    }

    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        IncrementalValuesProvider<INamedTypeSymbol> targets = context.SyntaxProvider.ForAttributeWithMetadataName("Polite.TypeMappedAttribute", static (node, _) => node is TypeDeclarationSyntax, static (attributeContext, _) => (INamedTypeSymbol)attributeContext.TargetSymbol);

        context.RegisterSourceOutput(targets.Collect().Combine(context.CompilationProvider), static (context, input) => Generate(context, input.Left, input.Right));
    }

    private static void Generate(SourceProductionContext context, ImmutableArray<INamedTypeSymbol> targets, Compilation compilation)
    {
        INamedTypeSymbol[] uniqueTargets = targets.Distinct(SymbolEqualityComparer.Default).OfType<INamedTypeSymbol>().OrderBy(target => target.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat), StringComparer.Ordinal).ToArray();
        HashSet<string> duplicateNames = new(uniqueTargets.GroupBy(GetFileName, StringComparer.OrdinalIgnoreCase).Where(group => group.Count() > 1).Select(group => group.Key), StringComparer.OrdinalIgnoreCase);
        DocumentationResolver documentation = new(compilation);

        List<MappingEntry> entries = [];
        Dictionary<INamedTypeSymbol, List<MappingEntry>> entriesBySource = new(SymbolEqualityComparer.Default);
        foreach (INamedTypeSymbol target in uniqueTargets)
        {
            AttributeData? attribute = target.GetAttributes().FirstOrDefault(a => a.AttributeClass?.ToDisplayString() == "Polite.TypeMappedAttribute");
            Location location = attribute?.ApplicationSyntaxReference?.GetSyntax().GetLocation() ?? target.Locations.FirstOrDefault() ?? Location.None;
            MappingEntry entry = new()
            {
                Target = target,
                Location = location,
            };
            entries.Add(entry);

            INamedTypeSymbol? mappedSource = attribute is not null && attribute.ConstructorArguments.Length == 1 && attribute.ConstructorArguments[0].Value is INamedTypeSymbol argument
                ? argument
                : null;
            if (mappedSource is not null)
            {
                entry.Source = mappedSource;
            }

            string? error = ValidateTarget(target);
            if (error is null)
            {
                if (mappedSource is null)
                {
                    error = "MappedType must be a closed class type";
                }
                else
                {
                    INamedTypeSymbol source = mappedSource;
                    if (source.TypeKind != TypeKind.Class || source.IsStatic || source.IsUnboundGenericType || IsFileLocal(source) || !compilation.IsSymbolAccessibleWithin(source, target))
                    {
                        error = "MappedType must be an accessible, non-static, closed class type";
                    }
                    else if (!IsAtLeastAsAccessible(source, target))
                    {
                        error = "MappedType must be at least as accessible as the target class";
                    }
                    else if (SymbolEqualityComparer.Default.Equals(source, target))
                    {
                        error = "MappedType cannot be the target class itself";
                    }
                    else if (target.InstanceConstructors.Any(c => !c.IsImplicitlyDeclared && c.Parameters.Length == 1 && c.Parameters[0].RefKind == RefKind.None && SymbolEqualityComparer.Default.Equals(c.Parameters[0].Type, source)))
                    {
                        error = "a generated constructor conflicts with an existing constructor";
                    }
                }
            }

            entry.Error = error;
            if (entry.Source is not null)
            {
                if (!entriesBySource.TryGetValue(entry.Source, out List<MappingEntry>? sourceEntries))
                {
                    entriesBySource.Add(entry.Source, sourceEntries = []);
                }

                sourceEntries.Add(entry);
            }
        }

        foreach (KeyValuePair<INamedTypeSymbol, List<MappingEntry>> pair in entriesBySource)
        {
            if (pair.Value.Count > 1)
            {
                foreach (MappingEntry entry in pair.Value)
                {
                    entry.Error ??= "MappedType '" + pair.Key.ToDisplayString() + "' is mapped by multiple target classes";
                }
            }
        }

        Dictionary<INamedTypeSymbol, MappingEntry> mappings = new(SymbolEqualityComparer.Default);
        foreach (KeyValuePair<INamedTypeSymbol, List<MappingEntry>> pair in entriesBySource)
        {
            mappings.Add(pair.Key, pair.Value[0]);
        }

        foreach (MappingEntry entry in entries)
        {
            if (entry.Error is null)
            {
                entry.Error = BuildProperties(entry, compilation, mappings);
            }
        }

        bool changed = true;
        while (changed)
        {
            changed = false;
            foreach (MappingEntry entry in entries)
            {
                if (entry.Error is not null)
                {
                    continue;
                }

                foreach (MappedProperty property in entry.Properties)
                {
                    foreach (INamedTypeSymbol? dependencyTarget in GetDependencyTargets(property.Type))
                    {
                        MappingEntry? dependency = entries.FirstOrDefault(candidate => SymbolEqualityComparer.Default.Equals(candidate.Target, dependencyTarget));
                        if (dependency?.Error is not null)
                        {
                            entry.Error = "the mapping for type '" + property.Type.SourceType.ToDisplayString() + "' is invalid";
                            changed = true;
                            break;
                        }
                    }

                    if (entry.Error is not null)
                    {
                        break;
                    }
                }
            }
        }

        foreach (MappingEntry entry in entries)
        {
            if (entry.Error is not null)
            {
                context.ReportDiagnostic(Diagnostic.Create(InvalidMapping, entry.Location, entry.Target.Name, entry.Error));
                continue;
            }

            context.AddSource(GetHintName(entry.Target, duplicateNames.Contains(GetFileName(entry.Target))), SourceText.From(Render(documentation, entry), Encoding.UTF8));
        }
    }

    private static string? BuildProperties(MappingEntry entry, Compilation compilation, Dictionary<INamedTypeSymbol, MappingEntry> mappings)
    {
        INamedTypeSymbol target = entry.Target;
        INamedTypeSymbol source = entry.Source!;
        List<MappedProperty> properties = [];
        HashSet<string> hiddenNames = new(StringComparer.Ordinal);
        for (INamedTypeSymbol? type = source; type is not null && type.SpecialType != SpecialType.System_Object; type = type.BaseType)
        {
            foreach (IPropertySymbol property in type.GetMembers().OfType<IPropertySymbol>())
            {
                if (property.IsIndexer || property.IsStatic || property.IsImplicitlyDeclared || hiddenNames.Contains(property.Name))
                {
                    continue;
                }

                bool hasGetter = property.GetMethod is not null && property.GetMethod.DeclaredAccessibility == Accessibility.Public && compilation.IsSymbolAccessibleWithin(property.GetMethod, target);
                bool hasSetter = property.SetMethod is not null && property.SetMethod.DeclaredAccessibility == Accessibility.Public && !property.SetMethod.IsInitOnly && compilation.IsSymbolAccessibleWithin(property.SetMethod, target);
                if (!hasGetter && !hasSetter)
                {
                    continue;
                }

                if (IsUnsafeProperty(property))
                {
                    continue;
                }

                string? error = TryMapType(property.Type, target, compilation, mappings, out MappedTypeInfo? mapped);
                if (error is not null)
                {
                    return "property '" + property.Name + "': " + error;
                }

                if (!IsTypeAccessibleForProperty(mapped!, target, compilation))
                {
                    return "the type of property '" + property.Name + "' is not sufficiently accessible";
                }

                if (property.Name == target.Name || TypeParameterNameExists(target, property.Name) || target.GetMembers(property.Name).Length != 0 || properties.Any(p => p.Source.Name == property.Name))
                {
                    return "the generated property '" + property.Name + "' conflicts with an existing member, the target type, or a type parameter";
                }

                properties.Add(new MappedProperty
                {
                    Source = property,
                    Type = mapped!,
                    HasGetter = hasGetter,
                    HasSetter = hasSetter,
                });
            }

            foreach (ISymbol member in type.GetMembers())
            {
                hiddenNames.Add(member.Name);
            }
        }

        entry.Properties = properties;
        entry.ToMethodName = "To" + source.Name;
        if (entry.ToMethodName == target.Name || TypeParameterNameExists(target, entry.ToMethodName) || HasMemberInHierarchy(target, entry.ToMethodName) || properties.Any(p => p.Source.Name == entry.ToMethodName))
        {
            return "the generated method '" + entry.ToMethodName + "' conflicts with an existing member, the target type, or a type parameter";
        }

        entry.ParameterName = "source";
        while (TypeParameterNameExists(target, entry.ParameterName))
        {
            entry.ParameterName += "_";
        }

        entry.FieldName = GetFieldName(source, target, entry.ToMethodName, properties);
        HashSet<string> occupied = new(StringComparer.Ordinal) { target.Name, entry.ToMethodName, entry.ParameterName };
        for (INamedTypeSymbol? type = target; type is not null; type = type.ContainingType)
        {
            foreach (ITypeParameterSymbol parameter in type.TypeParameters)
            {
                occupied.Add(parameter.Name);
            }
        }

        for (INamedTypeSymbol? type = target; type is not null; type = type.BaseType)
        {
            foreach (ISymbol member in type.GetMembers())
            {
                occupied.Add(member.Name);
            }
        }

        foreach (MappedProperty property in properties)
        {
            occupied.Add(property.Source.Name);
        }

        foreach (MappedProperty property in properties.Where(p => !p.HasGetter))
        {
            string name = "__" + property.Source.Name;
            string candidate = name;
            int suffix = 1;
            while (!occupied.Add(candidate))
            {
                candidate = name + suffix++.ToString(CultureInfo.InvariantCulture);
            }

            property.BackingField = Escape(candidate);
        }

        return null;
    }

    private static string? TryMapType(ITypeSymbol type, INamedTypeSymbol target, Compilation compilation, Dictionary<INamedTypeSymbol, MappingEntry> mappings, out MappedTypeInfo? result)
    {
        result = null;
        bool nullable = type.IsReferenceType && type.NullableAnnotation == NullableAnnotation.Annotated;
        if (TryDescribeCollection(type, target, compilation, out CollectionShape? shape))
        {
            return MapCollection(type, shape!, target, compilation, mappings, nullable, out result);
        }

        return MapNonCollection(type, target, compilation, mappings, nullable, out result);
    }

    private static string? MapCollection(ITypeSymbol type, CollectionShape shape, INamedTypeSymbol target, Compilation compilation, Dictionary<INamedTypeSymbol, MappingEntry> mappings, bool nullable, out MappedTypeInfo? result)
    {
        result = null;
        if (shape.Kind == CollectionKind.Dictionary)
        {
            if (TryDescribeCollection(shape.KeyType!, target, compilation, out _) || TryDescribeCollection(shape.ValueType!, target, compilation, out _))
            {
                return "nested collections are not supported";
            }

            string? keyError = MapElementType(shape.KeyType!, target, compilation, mappings, out MappedElementInfo? key);
            if (keyError is not null)
            {
                return keyError;
            }

            string? valueError = MapElementType(shape.ValueType!, target, compilation, mappings, out MappedElementInfo? value);
            if (valueError is not null)
            {
                return valueError;
            }

            string display = shape.Definition is not null
                ? shape.Definition.Construct(key!.TargetType, value!.TargetType).ToDisplayString(TypeFormat)
                : "global::System.Collections.Generic.Dictionary<" + key!.Display + ", " + value!.Display + ">";
            if (nullable)
            {
                display += "?";
            }

            result = new MappedTypeInfo
            {
                SourceType = type,
                Display = display,
                Kind = MapKind.Collection,
                Nullable = nullable,
                CollectionKind = shape.Kind,
                Construction = shape.Construction,
                CollectionDefinition = shape.Definition,
                FactoryTypeDisplay = shape.FactoryTypeDisplay,
                CanUpdateInPlace = shape.CanUpdateInPlace,
                InPlaceAddMethod = shape.InPlaceAddMethod,
                Key = key,
                Value = value,
            };
            return null;
        }

        if (TryDescribeCollection(shape.ElementType, target, compilation, out _))
        {
            return "nested collections are not supported";
        }

        string? elementError = MapElementType(shape.ElementType, target, compilation, mappings, out MappedElementInfo? element);
        if (elementError is not null)
        {
            return elementError;
        }

        string elementDisplay = element!.Display;
        string collectionDisplay;
        if (shape.Kind == CollectionKind.Array)
        {
            collectionDisplay = elementDisplay + "[]";
        }
        else if (shape.Definition is not null)
        {
            collectionDisplay = shape.Definition.Construct(element.TargetType).ToDisplayString(TypeFormat);
        }
        else if (shape.Kind == CollectionKind.Set)
        {
            collectionDisplay = "global::System.Collections.Generic.HashSet<" + elementDisplay + ">";
        }
        else
        {
            collectionDisplay = "global::System.Collections.Generic.List<" + elementDisplay + ">";
        }

        if (nullable)
        {
            collectionDisplay += "?";
        }

        result = new MappedTypeInfo
        {
            SourceType = type,
            Display = collectionDisplay,
            Kind = MapKind.Collection,
            Nullable = nullable,
            Element = element,
            CollectionKind = shape.Kind,
            Construction = shape.Construction,
            CollectionDefinition = shape.Definition,
            FactoryTypeDisplay = shape.FactoryTypeDisplay,
            CanUpdateInPlace = shape.CanUpdateInPlace,
            InPlaceAddMethod = shape.InPlaceAddMethod,
        };
        return null;
    }

    private static string? MapNonCollection(ITypeSymbol type, INamedTypeSymbol target, Compilation compilation, Dictionary<INamedTypeSymbol, MappingEntry> mappings, bool nullable, out MappedTypeInfo? result)
    {
        result = null;
        if (IsDirectType(type))
        {
            result = new MappedTypeInfo
            {
                SourceType = type,
                Display = type.ToDisplayString(TypeFormat),
                Kind = MapKind.Direct,
                Nullable = nullable,
            };
            return null;
        }

        if (type is INamedTypeSymbol named && named.TypeKind is TypeKind.Class or TypeKind.Interface)
        {
            INamedTypeSymbol key = (INamedTypeSymbol)named.WithNullableAnnotation(NullableAnnotation.None);
            if (mappings.TryGetValue(key, out MappingEntry? entry))
            {
                if (entry.Error is not null)
                {
                    return "the mapping for type '" + named.ToDisplayString() + "' is invalid";
                }

                if (!IsAtLeastAsAccessible(entry.Target, target))
                {
                    return "the mapping class for type '" + named.ToDisplayString() + "' is not sufficiently accessible";
                }

                result = new MappedTypeInfo
                {
                    SourceType = type,
                    Display = entry.Target.ToDisplayString(TypeFormat) + (nullable ? "?" : ""),
                    Kind = MapKind.Object,
                    Nullable = nullable,
                    ObjectTarget = entry.Target,
                };
                return null;
            }
        }

        result = new MappedTypeInfo
        {
            SourceType = type,
            Display = type.ToDisplayString(TypeFormat),
            Kind = MapKind.Direct,
            Nullable = nullable,
        };
        return null;
    }

    private static string? MapElementType(ITypeSymbol elementType, INamedTypeSymbol target, Compilation compilation, Dictionary<INamedTypeSymbol, MappingEntry> mappings, out MappedElementInfo? result)
    {
        result = null;
        bool nullable = elementType.IsReferenceType && elementType.NullableAnnotation == NullableAnnotation.Annotated;
        if (!IsDirectType(elementType) && elementType is INamedTypeSymbol named && named.TypeKind is TypeKind.Class or TypeKind.Interface)
        {
            INamedTypeSymbol key = (INamedTypeSymbol)named.WithNullableAnnotation(NullableAnnotation.None);
            if (mappings.TryGetValue(key, out MappingEntry? entry))
            {
                if (entry.Error is not null)
                {
                    return "the mapping for collection element type '" + named.ToDisplayString() + "' is invalid";
                }

                if (!IsAtLeastAsAccessible(entry.Target, target))
                {
                    return "the mapping class for collection element type '" + named.ToDisplayString() + "' is not sufficiently accessible";
                }

                result = new MappedElementInfo
                {
                    SourceType = elementType,
                    TargetType = nullable ? entry.Target.WithNullableAnnotation(NullableAnnotation.Annotated) : entry.Target,
                    Display = entry.Target.ToDisplayString(TypeFormat) + (nullable ? "?" : ""),
                    SourceDisplay = elementType.ToDisplayString(TypeFormat),
                    Kind = MapKind.Object,
                    ObjectTarget = entry.Target,
                    Nullable = nullable,
                };
                return null;
            }
        }

        result = new MappedElementInfo
        {
            SourceType = elementType,
            TargetType = elementType,
            Display = elementType.ToDisplayString(TypeFormat),
            SourceDisplay = elementType.ToDisplayString(TypeFormat),
            Kind = MapKind.Direct,
            Nullable = nullable,
        };
        return null;
    }

    private static bool IsDirectType(ITypeSymbol type)
    {
        if (type.TypeKind is TypeKind.Enum or TypeKind.Struct or TypeKind.TypeParameter or TypeKind.Dynamic or TypeKind.Delegate or TypeKind.Error)
        {
            return true;
        }

        if (type.SpecialType is SpecialType.System_String or SpecialType.System_Object)
        {
            return true;
        }

        return type is INamedTypeSymbol named && named.WithNullableAnnotation(NullableAnnotation.None).ToDisplayString() == "System.Type";
    }

    private static IEnumerable<INamedTypeSymbol?> GetDependencyTargets(MappedTypeInfo type)
    {
        if (type.Kind == MapKind.Object)
        {
            yield return type.ObjectTarget;
        }
        else if (type.Kind == MapKind.Collection)
        {
            foreach (MappedElementInfo? element in new[] { type.Element, type.Key, type.Value })
            {
                if (element?.Kind == MapKind.Object)
                {
                    yield return element.ObjectTarget;
                }
            }
        }
    }

    private static bool TryDescribeCollection(ITypeSymbol type, INamedTypeSymbol target, Compilation compilation, out CollectionShape? shape)
    {
        shape = null;
        if (type is IArrayTypeSymbol array)
        {
            shape = new CollectionShape
            {
                Kind = CollectionKind.Array,
                ElementType = array.ElementType,
                Construction = CollectionConstruction.CtorFromArray,
            };
            return true;
        }

        if (type is not INamedTypeSymbol named || !named.IsGenericType)
        {
            return false;
        }

        if (TryGetDictionaryArguments(named, out ITypeSymbol? keyType, out ITypeSymbol? valueType))
        {
            return TryDescribeDictionary(named, keyType!, valueType!, target, compilation, out shape);
        }

        if (named.TypeArguments.Length != 1)
        {
            return false;
        }

        ITypeSymbol elementType = named.TypeArguments[0];
        if (!ImplementsGeneric(named, "System.Collections.Generic.IEnumerable<T>", elementType))
        {
            return false;
        }

        CollectionKind kind = ImplementsGeneric(named, "System.Collections.Generic.ISet<T>", elementType) || ImplementsGeneric(named, "System.Collections.Generic.IReadOnlySet<T>", elementType)
            ? CollectionKind.Set
            : CollectionKind.List;
        if (named.TypeKind == TypeKind.Interface || named.IsAbstract)
        {
            string? interfaceInPlaceAdd = GetAccessibleInPlaceAddMethod(named, elementType, target, compilation);
            shape = new CollectionShape
            {
                Kind = kind,
                ElementType = elementType,
                Construction = CollectionConstruction.Add,
                InPlaceAddMethod = interfaceInPlaceAdd,
                CanUpdateInPlace = interfaceInPlaceAdd is not null && HasAccessibleClearMethod(named, target, compilation),
            };
            return true;
        }

        string definition = named.OriginalDefinition.ToDisplayString();
        string? factory = definition switch
        {
            "System.Collections.Immutable.ImmutableList<T>" => "global::System.Collections.Immutable.ImmutableList",
            "System.Collections.Immutable.ImmutableArray<T>" => "global::System.Collections.Immutable.ImmutableArray",
            "System.Collections.Immutable.ImmutableHashSet<T>" => "global::System.Collections.Immutable.ImmutableHashSet",
            "System.Collections.Immutable.ImmutableSortedSet<T>" => "global::System.Collections.Immutable.ImmutableSortedSet",
            "System.Collections.Immutable.ImmutableQueue<T>" => "global::System.Collections.Immutable.ImmutableQueue",
            "System.Collections.Immutable.ImmutableStack<T>" => "global::System.Collections.Immutable.ImmutableStack",
            _ => null,
        };
        if (factory is not null)
        {
            shape = new CollectionShape
            {
                Kind = kind,
                ElementType = elementType,
                Construction = CollectionConstruction.ImmutableCreateRange,
                Definition = named.OriginalDefinition,
                FactoryTypeDisplay = factory,
            };
            return true;
        }

        if (definition == "System.Collections.ObjectModel.ReadOnlyObservableCollection<T>")
        {
            shape = new CollectionShape
            {
                Kind = kind,
                ElementType = elementType,
                Construction = CollectionConstruction.ReadOnlyObservable,
                Definition = named.OriginalDefinition,
            };
            return true;
        }

        string? inPlaceAdd = GetAccessibleInPlaceAddMethod(named, elementType, target, compilation);
        bool canUpdateInPlace = inPlaceAdd is not null && HasAccessibleClearMethod(named, target, compilation);
        if (HasAccessibleParameterlessConstructor(named, target, compilation))
        {
            CollectionConstruction? construction =
                HasAccessibleMethod(named, elementType, "Add", target, compilation) ? CollectionConstruction.Add
                : HasAccessibleMethod(named, elementType, "Enqueue", target, compilation) ? CollectionConstruction.Enqueue
                : HasAccessibleMethod(named, elementType, "Push", target, compilation) ? CollectionConstruction.Push
                : HasAccessibleMethod(named, elementType, "AddLast", target, compilation) ? CollectionConstruction.AddLast
                : null;
            if (construction is not null)
            {
                shape = new CollectionShape
                {
                    Kind = kind,
                    ElementType = elementType,
                    Construction = construction.Value,
                    Definition = named.OriginalDefinition,
                    InPlaceAddMethod = inPlaceAdd,
                    CanUpdateInPlace = canUpdateInPlace,
                };
                return true;
            }
        }

        if (HasAccessibleListConstructor(named, elementType, target, compilation))
        {
            shape = new CollectionShape
            {
                Kind = kind,
                ElementType = elementType,
                Construction = CollectionConstruction.CtorFromList,
                Definition = named.OriginalDefinition,
                InPlaceAddMethod = inPlaceAdd,
                CanUpdateInPlace = canUpdateInPlace,
            };
            return true;
        }

        if (HasAccessibleArrayConstructor(named, elementType, target, compilation))
        {
            shape = new CollectionShape
            {
                Kind = kind,
                ElementType = elementType,
                Construction = CollectionConstruction.CtorFromArray,
                Definition = named.OriginalDefinition,
                InPlaceAddMethod = inPlaceAdd,
                CanUpdateInPlace = canUpdateInPlace,
            };
            return true;
        }

        return false;
    }

    private static bool TryGetDictionaryArguments(INamedTypeSymbol type, out ITypeSymbol? keyType, out ITypeSymbol? valueType)
    {
        keyType = null;
        valueType = null;
        if (!type.IsGenericType || type.TypeArguments.Length != 2)
        {
            return false;
        }

        string definition = type.OriginalDefinition.ToDisplayString();
        if (definition is "System.Collections.Generic.Dictionary<TKey, TValue>"
            or "System.Collections.Generic.IDictionary<TKey, TValue>"
            or "System.Collections.Generic.IReadOnlyDictionary<TKey, TValue>"
            or "System.Collections.Generic.SortedDictionary<TKey, TValue>"
            or "System.Collections.Generic.SortedList<TKey, TValue>"
            or "System.Collections.Concurrent.ConcurrentDictionary<TKey, TValue>"
            or "System.Collections.ObjectModel.ReadOnlyDictionary<TKey, TValue>"
            or "System.Collections.Immutable.ImmutableDictionary<TKey, TValue>"
            or "System.Collections.Immutable.ImmutableSortedDictionary<TKey, TValue>")
        {
            keyType = type.TypeArguments[0];
            valueType = type.TypeArguments[1];
            return true;
        }

        foreach (INamedTypeSymbol candidate in type.AllInterfaces)
        {
            if (!candidate.IsGenericType || candidate.TypeArguments.Length != 2)
            {
                continue;
            }

            string candidateDefinition = candidate.OriginalDefinition.ToDisplayString();
            if (candidateDefinition is "System.Collections.Generic.IDictionary<TKey, TValue>" or "System.Collections.Generic.IReadOnlyDictionary<TKey, TValue>"
                && SymbolEqualityComparer.Default.Equals(candidate.TypeArguments[0], type.TypeArguments[0])
                && SymbolEqualityComparer.Default.Equals(candidate.TypeArguments[1], type.TypeArguments[1]))
            {
                keyType = type.TypeArguments[0];
                valueType = type.TypeArguments[1];
                return true;
            }
        }

        return false;
    }

    private static bool TryDescribeDictionary(INamedTypeSymbol named, ITypeSymbol keyType, ITypeSymbol valueType, INamedTypeSymbol target, Compilation compilation, out CollectionShape? shape)
    {
        shape = null;
        if (named.TypeKind == TypeKind.Interface || named.IsAbstract)
        {
            shape = new CollectionShape
            {
                Kind = CollectionKind.Dictionary,
                KeyType = keyType,
                ValueType = valueType,
                Construction = CollectionConstruction.DictionaryIndexer,
                CanUpdateInPlace = HasAccessibleClearMethod(named, target, compilation) && HasAccessibleIndexerSetterInHierarchy(named, keyType, valueType, target, compilation),
            };
            return true;
        }

        string definition = named.OriginalDefinition.ToDisplayString();
        if (definition == "System.Collections.ObjectModel.ReadOnlyDictionary<TKey, TValue>")
        {
            shape = new CollectionShape
            {
                Kind = CollectionKind.Dictionary,
                KeyType = keyType,
                ValueType = valueType,
                Construction = CollectionConstruction.ReadOnlyDictionary,
                Definition = named.OriginalDefinition,
            };
            return true;
        }

        if (definition == "System.Collections.Immutable.ImmutableDictionary<TKey, TValue>")
        {
            shape = new CollectionShape
            {
                Kind = CollectionKind.Dictionary,
                KeyType = keyType,
                ValueType = valueType,
                Construction = CollectionConstruction.ImmutableDictionaryCreateRange,
                Definition = named.OriginalDefinition,
                FactoryTypeDisplay = "global::System.Collections.Immutable.ImmutableDictionary",
            };
            return true;
        }

        if (definition == "System.Collections.Immutable.ImmutableSortedDictionary<TKey, TValue>")
        {
            shape = new CollectionShape
            {
                Kind = CollectionKind.Dictionary,
                KeyType = keyType,
                ValueType = valueType,
                Construction = CollectionConstruction.ImmutableDictionaryCreateRange,
                Definition = named.OriginalDefinition,
                FactoryTypeDisplay = "global::System.Collections.Immutable.ImmutableSortedDictionary",
            };
            return true;
        }

        if (HasAccessibleParameterlessConstructor(named, target, compilation) && HasAccessibleIndexerSetterInHierarchy(named, keyType, valueType, target, compilation))
        {
            shape = new CollectionShape
            {
                Kind = CollectionKind.Dictionary,
                KeyType = keyType,
                ValueType = valueType,
                Construction = CollectionConstruction.DictionaryIndexer,
                Definition = named.OriginalDefinition,
                CanUpdateInPlace = HasAccessibleClearMethod(named, target, compilation),
            };
            return true;
        }

        return false;
    }

    private static bool ImplementsGeneric(INamedTypeSymbol type, string definitionDisplay, ITypeSymbol typeArgument)
    {
        if (IsMatchingGeneric(type, definitionDisplay, typeArgument))
        {
            return true;
        }

        foreach (INamedTypeSymbol @interface in type.AllInterfaces)
        {
            if (IsMatchingGeneric(@interface, definitionDisplay, typeArgument))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsMatchingGeneric(INamedTypeSymbol type, string definitionDisplay, ITypeSymbol typeArgument)
    {
        return type.IsGenericType
            && type.TypeArguments.Length == 1
            && type.OriginalDefinition.ToDisplayString() == definitionDisplay
            && SymbolEqualityComparer.Default.Equals(type.TypeArguments[0], typeArgument);
    }

    private static bool HasAccessibleParameterlessConstructor(INamedTypeSymbol type, INamedTypeSymbol target, Compilation compilation)
    {
        return type.InstanceConstructors.Any(constructor => constructor.Parameters.Length == 0 && compilation.IsSymbolAccessibleWithin(constructor, target));
    }

    private static bool HasAccessibleMethod(INamedTypeSymbol type, ITypeSymbol elementType, string methodName, INamedTypeSymbol target, Compilation compilation)
    {
        foreach (IMethodSymbol method in type.GetMembers(methodName).OfType<IMethodSymbol>())
        {
            if (method.IsStatic
                || method.MethodKind != MethodKind.Ordinary
                || method.Parameters.Length != 1
                || method.Parameters[0].RefKind != RefKind.None
                || !compilation.IsSymbolAccessibleWithin(method, target))
            {
                continue;
            }

            if (SymbolEqualityComparer.Default.Equals(method.Parameters[0].Type, elementType))
            {
                return true;
            }
        }

        return false;
    }

    private static bool HasAccessibleIndexerSetter(INamedTypeSymbol type, ITypeSymbol keyType, ITypeSymbol valueType, INamedTypeSymbol target, Compilation compilation)
    {
        foreach (IPropertySymbol property in type.GetMembers().OfType<IPropertySymbol>())
        {
            if (property.IsIndexer
                && property.SetMethod is not null
                && property.Parameters.Length == 1
                && SymbolEqualityComparer.Default.Equals(property.Parameters[0].Type, keyType)
                && SymbolEqualityComparer.Default.Equals(property.Type, valueType)
                && compilation.IsSymbolAccessibleWithin(property.SetMethod, target))
            {
                return true;
            }
        }

        return false;
    }

    private static bool HasAccessibleIndexerSetterInHierarchy(INamedTypeSymbol type, ITypeSymbol keyType, ITypeSymbol valueType, INamedTypeSymbol target, Compilation compilation)
    {
        return SelfAndBaseTypes(type).Any(current => HasAccessibleIndexerSetter(current, keyType, valueType, target, compilation));
    }

    private static IEnumerable<INamedTypeSymbol> SelfAndBaseTypes(INamedTypeSymbol type)
    {
        for (INamedTypeSymbol? current = type; current is not null; current = current.BaseType)
        {
            yield return current;
        }

        if (type.TypeKind == TypeKind.Interface)
        {
            foreach (INamedTypeSymbol @interface in type.AllInterfaces)
            {
                yield return @interface;
            }
        }
    }

    private static bool HasAccessibleClearMethod(INamedTypeSymbol type, INamedTypeSymbol target, Compilation compilation)
    {
        foreach (INamedTypeSymbol current in SelfAndBaseTypes(type))
        {
            foreach (IMethodSymbol method in current.GetMembers("Clear").OfType<IMethodSymbol>())
            {
                if (method.IsStatic
                    || method.MethodKind != MethodKind.Ordinary
                    || method.Parameters.Length != 0
                    || !method.ReturnsVoid
                    || !compilation.IsSymbolAccessibleWithin(method, target))
                {
                    continue;
                }

                return true;
            }
        }

        return false;
    }

    private static string? GetAccessibleInPlaceAddMethod(INamedTypeSymbol type, ITypeSymbol elementType, INamedTypeSymbol target, Compilation compilation)
    {
        foreach (string methodName in InPlaceAddMethodNames)
        {
            if (HasAccessibleInPlaceAddMethod(type, elementType, methodName, target, compilation))
            {
                return methodName;
            }
        }

        return null;
    }

    private static bool HasAccessibleInPlaceAddMethod(INamedTypeSymbol type, ITypeSymbol elementType, string methodName, INamedTypeSymbol target, Compilation compilation)
    {
        foreach (INamedTypeSymbol current in SelfAndBaseTypes(type))
        {
            foreach (IMethodSymbol method in current.GetMembers(methodName).OfType<IMethodSymbol>())
            {
                if (method.IsStatic
                    || method.MethodKind != MethodKind.Ordinary
                    || method.Parameters.Length != 1
                    || method.Parameters[0].RefKind != RefKind.None
                    || (!method.ReturnsVoid && method.ReturnType.SpecialType != SpecialType.System_Boolean)
                    || !compilation.IsSymbolAccessibleWithin(method, target))
                {
                    continue;
                }

                if (SymbolEqualityComparer.Default.Equals(method.Parameters[0].Type, elementType))
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static bool HasAccessibleListConstructor(INamedTypeSymbol type, ITypeSymbol elementType, INamedTypeSymbol target, Compilation compilation)
    {
        foreach (IMethodSymbol constructor in type.InstanceConstructors)
        {
            if (constructor.Parameters.Length != 1
                || constructor.Parameters[0].RefKind != RefKind.None
                || !compilation.IsSymbolAccessibleWithin(constructor, target))
            {
                continue;
            }

            if (constructor.Parameters[0].Type is not INamedTypeSymbol parameter
                || !parameter.IsGenericType
                || parameter.TypeArguments.Length != 1
                || !SymbolEqualityComparer.Default.Equals(parameter.TypeArguments[0], elementType))
            {
                continue;
            }

            if (parameter.OriginalDefinition.ToDisplayString() is "System.Collections.Generic.IEnumerable<T>"
                or "System.Collections.Generic.ICollection<T>"
                or "System.Collections.Generic.IList<T>"
                or "System.Collections.Generic.IReadOnlyCollection<T>"
                or "System.Collections.Generic.IReadOnlyList<T>"
                or "System.Collections.Generic.List<T>")
            {
                return true;
            }
        }

        return false;
    }

    private static bool HasAccessibleArrayConstructor(INamedTypeSymbol type, ITypeSymbol elementType, INamedTypeSymbol target, Compilation compilation)
    {
        foreach (IMethodSymbol constructor in type.InstanceConstructors)
        {
            if (constructor.Parameters.Length == 1
                && constructor.Parameters[0].RefKind == RefKind.None
                && constructor.Parameters[0].Type is IArrayTypeSymbol array
                && SymbolEqualityComparer.Default.Equals(array.ElementType, elementType)
                && compilation.IsSymbolAccessibleWithin(constructor, target))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsTypeAccessibleForProperty(MappedTypeInfo mapped, INamedTypeSymbol target, Compilation compilation)
    {
        List<ITypeSymbol> types = [];
        switch (mapped.Kind)
        {
            case MapKind.Direct:
                types.Add(mapped.SourceType);
                break;
            case MapKind.Object:
                types.Add(mapped.ObjectTarget!);
                break;
            default:
                if (mapped.CollectionDefinition is not null)
                {
                    types.Add(mapped.CollectionDefinition);
                }

                foreach (MappedElementInfo? element in new[] { mapped.Element, mapped.Key, mapped.Value })
                {
                    if (element is not null)
                    {
                        types.Add(element.Kind == MapKind.Object ? element.ObjectTarget! : element.SourceType);
                    }
                }

                break;
        }

        foreach (ITypeSymbol type in types)
        {
            if (IsExternallyVisible(target))
            {
                if (!IsPublicType(type))
                {
                    return false;
                }
            }
            else if (!compilation.IsSymbolAccessibleWithin(type, target))
            {
                return false;
            }
        }

        return true;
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

    private static string GetFieldName(INamedTypeSymbol source, INamedTypeSymbol target, string methodName, List<MappedProperty> properties)
    {
        string name = source.Name;
        int prefixLength = 0;
        while (prefixLength < name.Length && char.IsUpper(name[prefixLength]) && (prefixLength == 0 || prefixLength + 1 == name.Length || !char.IsLower(name[prefixLength + 1])))
        {
            prefixLength++;
        }

        string prefix = name.Substring(0, prefixLength).ToLowerInvariant() + name.Substring(prefixLength);
        HashSet<string> occupied = new(properties.Select(p => p.Source.Name), StringComparer.Ordinal) { methodName, target.Name };
        for (INamedTypeSymbol? type = target; type is not null; type = type.ContainingType)
        {
            foreach (ITypeParameterSymbol parameter in type.TypeParameters)
            {
                occupied.Add(parameter.Name);
            }
        }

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

    private static bool HasMemberInHierarchy(INamedTypeSymbol target, string name)
    {
        for (INamedTypeSymbol? type = target; type is not null; type = type.BaseType)
        {
            if (type.GetMembers(name).Length != 0)
            {
                return true;
            }
        }

        return false;
    }

    private static bool TypeParameterNameExists(INamedTypeSymbol target, string name)
    {
        for (INamedTypeSymbol? type = target; type is not null; type = type.ContainingType)
        {
            if (type.TypeParameters.Any(p => p.Name == name))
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

    private static bool IsUnsafeProperty(IPropertySymbol property)
    {
        if (IsUnsafe(property.Type) || property.Parameters.Any(p => IsUnsafe(p.Type)))
        {
            return true;
        }

        foreach (SyntaxReference reference in property.DeclaringSyntaxReferences)
        {
            if (reference.GetSyntax() is PropertyDeclarationSyntax declaration && declaration.Modifiers.Any(SyntaxKind.UnsafeKeyword))
            {
                return true;
            }
        }

        return false;
    }

    private static string Escape(string identifier)
    {
        return SyntaxFacts.GetKeywordKind(identifier) != SyntaxKind.None || SyntaxFacts.GetContextualKeywordKind(identifier) != SyntaxKind.None ? "@" + identifier : identifier;
    }

    private static string TypeParameters(INamedTypeSymbol type)
    {
        return type.TypeParameters.Length == 0 ? "" : "<" + string.Join(", ", type.TypeParameters.Select(parameter => Escape(parameter.Name))) + ">";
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

    private static string Render(DocumentationResolver documentation, MappingEntry entry)
    {
        INamedTypeSymbol target = entry.Target;
        INamedTypeSymbol source = entry.Source!;
        StringBuilder text = new("// <auto-generated/>\n#nullable enable\n\n");
        string generated = "[global::System.CodeDom.Compiler.GeneratedCodeAttribute(\"" + typeof(TypeMappedGenerator).FullName + "\", \"" + typeof(TypeMappedGenerator).Assembly.GetName().Version!.ToString() + "\")]\n";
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
            AppendTypeParameterConstraints(text, type.TypeParameters);
            text.Append("\n").Append(indent).Append("{\n");
            indent += "    ";
        }

        string targetIndent = indent;
        string sourceName = source.ToDisplayString(TypeFormat);
        string className = Escape(target.Name);
        string field = entry.FieldName;
        string parameter = Escape(entry.ParameterName);

        text.Append(targetIndent).Append(generated);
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
        AppendTypeParameterConstraints(text, target.TypeParameters);
        text.Append("\n").Append(targetIndent).Append("{\n");
        string memberIndent = targetIndent + "    ";

        text.Append(memberIndent).Append("/// <summary>\n");
        text.Append(memberIndent).Append("/// Stores the mapped source instance whose values are exposed by this mapping.\n");
        text.Append(memberIndent).Append("/// </summary>\n");
        text.Append(memberIndent).Append(generated);
        text.Append(memberIndent).Append("[global::System.Diagnostics.DebuggerBrowsableAttribute(global::System.Diagnostics.DebuggerBrowsableState.Never)]\n");
        text.Append(memberIndent).Append("[global::System.ComponentModel.EditorBrowsableAttribute(global::System.ComponentModel.EditorBrowsableState.Never)]\n");
        text.Append(memberIndent).Append("private readonly ").Append(sourceName).Append(' ').Append(field).Append(";\n");

        text.Append('\n');
        text.Append(memberIndent).Append("/// <summary>\n");
        text.Append(memberIndent).Append("/// Initializes a new instance of the ").Append(className).Append(" class from a mapped source instance.\n");
        text.Append(memberIndent).Append("/// </summary>\n");
        text.Append(memberIndent).Append("/// <param name=\"").Append(entry.ParameterName).Append("\">The mapped source instance.</param>\n");
        text.Append(memberIndent).Append(generated);
        text.Append(memberIndent).Append("public ").Append(className).Append('(').Append(sourceName).Append(' ').Append(parameter).Append(")\n");
        text.Append(memberIndent).Append("{\n");
        text.Append(memberIndent).Append("    this.").Append(field).Append(" = ").Append(parameter).Append(" ?? throw new global::System.ArgumentNullException(nameof(").Append(parameter).Append("));\n");
        int collectionIndex = 0;
        foreach (MappedProperty property in entry.Properties)
        {
            if (property.HasGetter)
            {
                AppendFromAssignment(text, property, parameter, memberIndent + "    ", ref collectionIndex);
            }
        }

        text.Append(memberIndent).Append("}\n");

        foreach (MappedProperty property in entry.Properties)
        {
            text.Append('\n');
            if (property.BackingField is not null)
            {
                text.Append(memberIndent).Append("/// <summary>\n");
                text.Append(memberIndent).Append("/// Stores the ").Append(property.Source.Name).Append(" value for mappings whose source property cannot be read.\n");
                text.Append(memberIndent).Append("/// </summary>\n");
                text.Append(memberIndent).Append(generated);
                text.Append(memberIndent).Append("[global::System.Diagnostics.DebuggerBrowsableAttribute(global::System.Diagnostics.DebuggerBrowsableState.Never)]\n");
                text.Append(memberIndent).Append("[global::System.ComponentModel.EditorBrowsableAttribute(global::System.ComponentModel.EditorBrowsableState.Never)]\n");
                text.Append(memberIndent).Append("private ").Append(property.Type.Display).Append(' ').Append(property.BackingField).Append(" = default!;\n");
            }

            if (string.IsNullOrWhiteSpace(documentation.GetXml(property.Source)))
            {
                string summary =
                    property.HasGetter && property.HasSetter ? "Gets or sets the mapped " + property.Source.Name + " value."
                    : property.HasGetter ? "Gets the mapped " + property.Source.Name + " value."
                    : "Sets the mapped " + property.Source.Name + " value.";
                text.Append(memberIndent).Append("/// <summary>\n");
                text.Append(memberIndent).Append("/// ").Append(summary).Append("\n");
                text.Append(memberIndent).Append("/// </summary>\n");
            }
            DocumentationResolver.AppendComments(text, property.Source, memberIndent);
            documentation.AppendDocumentation(text, property.Source, memberIndent, target);
            text.Append(memberIndent).Append(generated);
            text.Append(memberIndent).Append("public ").Append(property.Type.Display).Append(' ').Append(Escape(property.Source.Name)).Append("\n");
            text.Append(memberIndent).Append("{\n");
            if (property.HasGetter)
            {
                text.Append(memberIndent).Append("    get;\n");
                if (property.HasSetter)
                {
                    text.Append(memberIndent).Append("    set;\n");
                }
            }
            else
            {
                text.Append(memberIndent).Append("    get => ").Append(property.BackingField).Append(";\n");
                text.Append(memberIndent).Append("    set => ").Append(property.BackingField).Append(" = value;\n");
            }

            text.Append(memberIndent).Append("}\n");
        }

        text.Append('\n');
        text.Append(memberIndent).Append("/// <summary>\n");
        text.Append(memberIndent).Append("/// Converts this instance back to a mapped source instance.\n");
        text.Append(memberIndent).Append("/// </summary>\n");
        text.Append(memberIndent).Append("/// <returns>The mapped source instance.</returns>\n");
        text.Append(memberIndent).Append(generated);
        text.Append(memberIndent).Append("public ").Append(sourceName).Append(' ').Append(Escape(entry.ToMethodName)).Append("()\n");
        text.Append(memberIndent).Append("{\n");
        collectionIndex = 0;
        foreach (MappedProperty property in entry.Properties)
        {
            if (property.HasSetter)
            {
                AppendToAssignment(text, property, field, memberIndent + "    ", ref collectionIndex);
            }
            else if (property.HasGetter && property.Type.Kind == MapKind.Collection && property.Type.CanUpdateInPlace)
            {
                AppendCollectionInPlace(text, property, field, memberIndent + "    ");
            }
        }

        text.Append(memberIndent).Append("    return this.").Append(field).Append(";\n");
        text.Append(memberIndent).Append("}\n");

        text.Append(targetIndent).Append("}\n");
        for (int i = enclosing.Count - 1; i >= 0; i--)
        {
            text.Append(' ', 4 * (i + 1)).Append("}\n");
        }

        if (!ns.IsGlobalNamespace)
        {
            text.Append("}\n");
        }

        return text.ToString();
    }

    private static void AppendFromAssignment(StringBuilder text, MappedProperty property, string parameter, string indent, ref int collectionIndex)
    {
        string sourceAccess = parameter + "." + Escape(property.Source.Name);
        string targetAccess = "this." + Escape(property.Source.Name);
        switch (property.Type.Kind)
        {
            case MapKind.Direct:
                text.Append(indent).Append(targetAccess).Append(" = ").Append(sourceAccess).Append(";\n");
                break;
            case MapKind.Object:
                string create = "new " + ((INamedTypeSymbol)property.Type.ObjectTarget!).ToDisplayString(TypeFormat) + "(" + sourceAccess + ")";
                text.Append(indent).Append(targetAccess).Append(" = ").Append(property.Type.Nullable ? sourceAccess + " is null ? null : " + create : create).Append(";\n");
                break;
            case MapKind.Collection:
                AppendCollectionForward(text, property, sourceAccess, targetAccess, indent, collectionIndex++);
                break;
        }
    }

    private static void AppendToAssignment(StringBuilder text, MappedProperty property, string field, string indent, ref int collectionIndex)
    {
        string sourceAccess = "this." + Escape(property.Source.Name);
        string targetAccess = "this." + field + "." + Escape(property.Source.Name);
        switch (property.Type.Kind)
        {
            case MapKind.Direct:
                text.Append(indent).Append(targetAccess).Append(" = ").Append(sourceAccess).Append(";\n");
                break;
            case MapKind.Object:
                string call = sourceAccess + "." + Escape("To" + ((INamedTypeSymbol)property.Type.SourceType).Name) + "()";
                text.Append(indent).Append(targetAccess).Append(" = ").Append(property.Type.Nullable ? sourceAccess + " is null ? null : " + call : call).Append(";\n");
                break;
            case MapKind.Collection:
                AppendCollectionReverse(text, property, sourceAccess, targetAccess, indent, collectionIndex++);
                break;
        }
    }

    private static void AppendCollectionForward(StringBuilder text, MappedProperty property, string sourceAccess, string targetAccess, string indent, int index)
    {
        string local = "__items" + index.ToString(CultureInfo.InvariantCulture);
        string indexVariable = local + "Index";
        if (property.Type.Nullable)
        {
            text.Append(indent).Append("if (").Append(sourceAccess).Append(" is null)\n").Append(indent).Append("{\n");
            text.Append(indent).Append("    ").Append(targetAccess).Append(" = null;\n");
            text.Append(indent).Append("}\n").Append(indent).Append("else\n").Append(indent).Append("{\n");
            AppendCollectionBody(text, property.Type, reverse: false, sourceAccess, targetAccess, indent + "    ", local, indexVariable);
            text.Append(indent).Append("}\n");
        }
        else
        {
            AppendCollectionBody(text, property.Type, reverse: false, sourceAccess, targetAccess, indent, local, indexVariable);
        }
    }

    private static void AppendCollectionInPlace(StringBuilder text, MappedProperty property, string field, string indent)
    {
        string modelAccess = "this." + Escape(property.Source.Name);
        string sourceAccess = "this." + field + "." + Escape(property.Source.Name);
        if (property.Type.Nullable)
        {
            text.Append(indent).Append("if (").Append(sourceAccess).Append(" is not null)\n").Append(indent).Append("{\n");
            AppendCollectionInPlaceBody(text, property.Type, sourceAccess, modelAccess, indent + "    ", guardModel: true);
            text.Append(indent).Append("}\n");
        }
        else
        {
            AppendCollectionInPlaceBody(text, property.Type, sourceAccess, modelAccess, indent, guardModel: false);
        }
    }

    private static void AppendCollectionInPlaceBody(StringBuilder text, MappedTypeInfo type, string sourceAccess, string modelAccess, string indent, bool guardModel)
    {
        text.Append(indent).Append(sourceAccess).Append(".Clear();\n");
        string loopIndent = indent;
        if (guardModel)
        {
            text.Append(indent).Append("if (").Append(modelAccess).Append(" is not null)\n").Append(indent).Append("{\n");
            loopIndent = indent + "    ";
        }

        text.Append(loopIndent).Append("foreach (var __item in ").Append(modelAccess).Append(")\n");
        text.Append(loopIndent).Append("{\n");
        if (type.CollectionKind == CollectionKind.Dictionary)
        {
            text.Append(loopIndent).Append("    ").Append(sourceAccess).Append("[").Append(ConvertElement(type.Key!, reverse: true, "__item.Key")).Append("] = ").Append(ConvertElement(type.Value!, reverse: true, "__item.Value")).Append(";\n");
        }
        else
        {
            text.Append(loopIndent).Append("    ").Append(sourceAccess).Append(".").Append(type.InPlaceAddMethod).Append("(").Append(ConvertElement(type.Element!, reverse: true, "__item")).Append(");\n");
        }

        text.Append(loopIndent).Append("}\n");
        if (guardModel)
        {
            text.Append(indent).Append("}\n");
        }
    }

    private static void AppendCollectionReverse(StringBuilder text, MappedProperty property, string sourceAccess, string targetAccess, string indent, int index)
    {
        string local = "__items" + index.ToString(CultureInfo.InvariantCulture);
        string indexVariable = local + "Index";
        if (property.Type.Nullable)
        {
            text.Append(indent).Append("if (").Append(sourceAccess).Append(" is null)\n").Append(indent).Append("{\n");
            text.Append(indent).Append("    ").Append(targetAccess).Append(" = null;\n");
            text.Append(indent).Append("}\n").Append(indent).Append("else\n").Append(indent).Append("{\n");
            AppendCollectionBody(text, property.Type, reverse: true, sourceAccess, targetAccess, indent + "    ", local, indexVariable);
            text.Append(indent).Append("}\n");
        }
        else
        {
            AppendCollectionBody(text, property.Type, reverse: true, sourceAccess, targetAccess, indent, local, indexVariable);
        }
    }

    private static void AppendCollectionBody(StringBuilder text, MappedTypeInfo type, bool reverse, string sourceAccess, string targetAccess, string indent, string local, string indexVariable)
    {
        if (type.CollectionKind == CollectionKind.Array)
        {
            text.Append(indent).Append("var ").Append(local).Append(" = new ").Append(GetElementDisplay(type.Element!, reverse)).Append("[").Append(sourceAccess).Append(".Length];\n");
            text.Append(indent).Append("for (int ").Append(indexVariable).Append(" = 0; ").Append(indexVariable).Append(" < ").Append(sourceAccess).Append(".Length; ").Append(indexVariable).Append("++)\n");
            text.Append(indent).Append("{\n");
            text.Append(indent).Append("    ").Append(local).Append("[").Append(indexVariable).Append("] = ").Append(ConvertElement(type.Element!, reverse, sourceAccess + "[" + indexVariable + "]")).Append(";\n");
            text.Append(indent).Append("}\n");
            text.Append(indent).Append(targetAccess).Append(" = ").Append(local).Append(";\n");
            return;
        }

        if (type.CollectionKind == CollectionKind.Dictionary)
        {
            AppendDictionaryBody(text, type, reverse, sourceAccess, targetAccess, indent, local);
            return;
        }

        string display = GetCollectionDisplay(type, reverse);
        switch (type.Construction)
        {
            case CollectionConstruction.Add:
            case CollectionConstruction.Enqueue:
            case CollectionConstruction.Push:
            case CollectionConstruction.AddLast:
                {
                    string addMethod = type.Construction switch
                    {
                        CollectionConstruction.Enqueue => "Enqueue",
                        CollectionConstruction.Push => "Push",
                        CollectionConstruction.AddLast => "AddLast",
                        _ => "Add",
                    };
                    text.Append(indent).Append("var ").Append(local).Append(" = new ").Append(display).Append("();\n");
                    text.Append(indent).Append("foreach (var __item in ").Append(sourceAccess).Append(")\n");
                    text.Append(indent).Append("{\n");
                    text.Append(indent).Append("    ").Append(local).Append(".").Append(addMethod).Append("(").Append(ConvertElement(type.Element!, reverse, "__item")).Append(");\n");
                    text.Append(indent).Append("}\n");
                    text.Append(indent).Append(targetAccess).Append(" = ").Append(local).Append(";\n");
                    break;
                }

            case CollectionConstruction.CtorFromList:
                {
                    AppendListFill(text, type, reverse, sourceAccess, indent, local);
                    text.Append(indent).Append(targetAccess).Append(" = new ").Append(display).Append("(").Append(local).Append(");\n");
                    break;
                }

            case CollectionConstruction.CtorFromArray:
                {
                    AppendListFill(text, type, reverse, sourceAccess, indent, local);
                    text.Append(indent).Append(targetAccess).Append(" = new ").Append(display).Append("(").Append(local).Append(".ToArray());\n");
                    break;
                }

            case CollectionConstruction.ReadOnlyObservable:
                {
                    AppendListFill(text, type, reverse, sourceAccess, indent, local);
                    text.Append(indent).Append(targetAccess).Append(" = new ").Append(display).Append("(new global::System.Collections.ObjectModel.ObservableCollection<").Append(GetElementDisplay(type.Element!, reverse)).Append(">(").Append(local).Append("));\n");
                    break;
                }

            case CollectionConstruction.ImmutableCreateRange:
                {
                    AppendListFill(text, type, reverse, sourceAccess, indent, local);
                    text.Append(indent).Append(targetAccess).Append(" = ").Append(type.FactoryTypeDisplay).Append(".CreateRange<").Append(GetElementDisplay(type.Element!, reverse)).Append(">(").Append(local).Append(");\n");
                    break;
                }
        }
    }

    private static void AppendListFill(StringBuilder text, MappedTypeInfo type, bool reverse, string sourceAccess, string indent, string local)
    {
        text.Append(indent).Append("var ").Append(local).Append(" = new global::System.Collections.Generic.List<").Append(GetElementDisplay(type.Element!, reverse)).Append(">();\n");
        text.Append(indent).Append("foreach (var __item in ").Append(sourceAccess).Append(")\n");
        text.Append(indent).Append("{\n");
        text.Append(indent).Append("    ").Append(local).Append(".Add(").Append(ConvertElement(type.Element!, reverse, "__item")).Append(");\n");
        text.Append(indent).Append("}\n");
    }

    private static void AppendDictionaryBody(StringBuilder text, MappedTypeInfo type, bool reverse, string sourceAccess, string targetAccess, string indent, string local)
    {
        string keyDisplay = GetElementDisplay(type.Key!, reverse);
        string valueDisplay = GetElementDisplay(type.Value!, reverse);
        string dictionaryDisplay = type.CollectionDefinition is not null
            ? type.CollectionDefinition.Construct(GetElementType(type.Key!, reverse), GetElementType(type.Value!, reverse)).ToDisplayString(TypeFormat)
            : "global::System.Collections.Generic.Dictionary<" + keyDisplay + ", " + valueDisplay + ">";
        string key = ConvertElement(type.Key!, reverse, "__item.Key");
        string value = ConvertElement(type.Value!, reverse, "__item.Value");
        bool buildFromDictionary = type.Construction is CollectionConstruction.ReadOnlyDictionary or CollectionConstruction.ImmutableDictionaryCreateRange;
        if (buildFromDictionary)
        {
            text.Append(indent).Append("var ").Append(local).Append(" = new global::System.Collections.Generic.Dictionary<").Append(keyDisplay).Append(", ").Append(valueDisplay).Append(">();\n");
        }
        else
        {
            text.Append(indent).Append("var ").Append(local).Append(" = new ").Append(dictionaryDisplay).Append("();\n");
        }

        text.Append(indent).Append("foreach (var __item in ").Append(sourceAccess).Append(")\n");
        text.Append(indent).Append("{\n");
        text.Append(indent).Append("    ").Append(local).Append("[").Append(key).Append("] = ").Append(value).Append(";\n");
        text.Append(indent).Append("}\n");
        if (type.Construction == CollectionConstruction.ReadOnlyDictionary)
        {
            text.Append(indent).Append(targetAccess).Append(" = new ").Append(dictionaryDisplay).Append("(").Append(local).Append(");\n");
        }
        else if (type.Construction == CollectionConstruction.ImmutableDictionaryCreateRange)
        {
            text.Append(indent).Append(targetAccess).Append(" = ").Append(type.FactoryTypeDisplay).Append(".CreateRange<").Append(keyDisplay).Append(", ").Append(valueDisplay).Append(">(").Append(local).Append(");\n");
        }
        else
        {
            text.Append(indent).Append(targetAccess).Append(" = ").Append(local).Append(";\n");
        }
    }

    private static string GetElementDisplay(MappedElementInfo element, bool reverse)
    {
        return reverse ? element.SourceDisplay : element.Display;
    }

    private static ITypeSymbol GetElementType(MappedElementInfo element, bool reverse)
    {
        return reverse ? element.SourceType : element.TargetType;
    }

    private static string GetCollectionDisplay(MappedTypeInfo type, bool reverse)
    {
        if (type.CollectionDefinition is not null)
        {
            return type.CollectionDefinition.Construct(GetElementType(type.Element!, reverse)).ToDisplayString(TypeFormat);
        }

        return type.CollectionKind == CollectionKind.Set
            ? "global::System.Collections.Generic.HashSet<" + GetElementDisplay(type.Element!, reverse) + ">"
            : "global::System.Collections.Generic.List<" + GetElementDisplay(type.Element!, reverse) + ">";
    }

    private static string ConvertElement(MappedElementInfo element, bool reverse, string itemVariable)
    {
        return reverse ? ConvertElementReverse(element, itemVariable) : ConvertElementForward(element, itemVariable);
    }

    private static string ConvertElementForward(MappedElementInfo element, string itemVariable)
    {
        if (element.Kind != MapKind.Object)
        {
            return itemVariable;
        }

        string create = "new " + element.ObjectTarget!.ToDisplayString(TypeFormat) + "(" + itemVariable + ")";
        return element.Nullable ? itemVariable + " is null ? null : " + create : create;
    }

    private static string ConvertElementReverse(MappedElementInfo element, string itemVariable)
    {
        if (element.Kind != MapKind.Object)
        {
            return itemVariable;
        }

        string call = itemVariable + "." + Escape("To" + element.SourceType.Name) + "()";
        return element.Nullable ? itemVariable + " is null ? null : " + call : call;
    }
}
