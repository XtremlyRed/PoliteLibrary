using System.Collections;
using System.Collections.Concurrent;
using System.ComponentModel;
using System.Linq.Expressions;
using System.Reflection;

namespace System.Reflection;

/// <summary>
/// Provides reflection helpers for reading and writing properties, fields, and collection elements through member paths,
/// along with helpers for invoking methods, formatting type names, locating assembly resources, and inspecting attributes.
/// </summary>
/// <remarks>
/// Path-based helpers support nested members, collection indexers, and case-insensitive member lookup where exposed by
/// an <c>ignoreCase</c> parameter.
/// </remarks>
public static class ReflectionExtensions
{
    #region get set path

    /// <summary>
    /// Reads the value located at a dot-separated member or collection-index path.
    /// </summary>
    /// <param name="obj">The root object to inspect. When it is <see langword="null"/>, <paramref name="obj"/> is returned unchanged.</param>
    /// <param name="propertyOrFieldPath">A dot-separated path whose segments are either case-insensitive member names or bracketed collection indices such as <c>[0]</c>. When this argument is null or whitespace, <paramref name="obj"/> is returned unchanged.</param>
    /// <returns>The resolved value, or <see langword="null"/> when an intermediate value is <see langword="null"/>.</returns>
    /// <exception cref="ArgumentException">Thrown when a path segment does not match a property or field on the current object.</exception>
    /// <exception cref="IndexOutOfRangeException">Thrown when a collection index segment cannot be parsed as a non-negative integer.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when an index is outside the bounds of an <see cref="IList"/>.</exception>
    public static object? GetValue(object? obj, string propertyOrFieldPath)
    {
        if (obj is null || string.IsNullOrWhiteSpace(propertyOrFieldPath))
        {
            return obj;
        }

        string[] parts = propertyOrFieldPath.Split('.');
        object? currentObj = obj;

        foreach (string part in parts)
        {
            if (currentObj == null)
            {
                return null;
            }

            Type currentType = currentObj.GetType();

            if (currentType.IsCollectionType())
            {
                int index = GetCollectionIndex(part);
                currentObj = GetCollectionItem(currentObj, index);
                continue;
            }

            currentObj = FindMemberValueIgnoreCase(currentObj, part);
        }

        return currentObj;
    }

    /// <summary>
    /// Assigns a value to the property, field, or collection element located at a dot-separated path.
    /// </summary>
    /// <param name="obj">The root object to modify.</param>
    /// <param name="propertyOrFieldPath">A dot-separated path whose intermediate segments resolve members or collection indices and whose final segment identifies the target member or collection index.</param>
    /// <param name="value">The value to assign.</param>
    /// <returns><see langword="true"/> when the assignment was performed; <see langword="false"/> when <paramref name="obj"/> is <see langword="null"/>, the path is empty, or an intermediate value is <see langword="null"/>.</returns>
    /// <exception cref="ArgumentException">Thrown when a member segment does not exist on the current object.</exception>
    /// <exception cref="IndexOutOfRangeException">Thrown when the final collection index is outside the bounds of the target list.</exception>
    /// <exception cref="InvalidOperationException">Thrown when the final target is a collection that does not implement <see cref="IList"/>.</exception>
    public static bool SetValue(object? obj, string propertyOrFieldPath, object? value)
    {
        if (obj is null || string.IsNullOrWhiteSpace(propertyOrFieldPath))
        {
            return false;
        }

        string[] parts = propertyOrFieldPath.Split('.');
        object? currentObj = obj;

        for (int i = 0; i < parts.Length - 1; i++)
        {
            if (currentObj == null)
            {
                return false;
            }

            Type currentType = currentObj.GetType();

            if (currentType.IsCollectionType())
            {
                int index = GetCollectionIndex(parts[i]);
                currentObj = GetCollectionItem(currentObj, index);
                continue;
            }

            currentObj = FindMemberValueIgnoreCase(currentObj, parts[i]);
        }

        if (currentObj != null)
        {
            string lastPropertyName = parts[parts.Length - 1];

            Type currentType = currentObj.GetType();

            if (currentType.IsCollectionType())
            {
                int index = GetCollectionIndex(lastPropertyName);
                SetCollectionItem(currentObj, index, value);

                return true;
            }

            FindMemberValueIgnoreCase(currentObj, lastPropertyName, true, value);

            return true;
        }

        return false;
    }

    /// <summary>
    /// Extracts the integer index from a path segment that ends with a closing bracket.
    /// </summary>
    /// <param name="part">The path segment to parse, for example <c>[2]</c> or <c>Items[2]</c>.</param>
    /// <returns>The parsed index when a bracketed integer is present; otherwise -1.</returns>
    private static int GetCollectionIndex(string part)
    {
        if (part.EndsWith("]"))
        {
            int startIndex = part.IndexOf("[");
            int endIndex = part.IndexOf("]");
            if (startIndex >= 0 && endIndex >= 0 && startIndex < endIndex)
            {
                string indexStr = part.Substring(startIndex + 1, endIndex - startIndex - 1);
                if (int.TryParse(indexStr, out int index))
                {
                    return index;
                }
            }
        }
        return -1;
    }

    /// <summary>
    /// Reads an element from a collection by position.
    /// </summary>
    /// <param name="collection">The collection to read from; <see langword="null"/> produces <see langword="null"/>.</param>
    /// <param name="index">The zero-based element index.</param>
    /// <returns>The element at <paramref name="index"/>, or <see langword="null"/> when a non-list enumerable has fewer elements.</returns>
    /// <exception cref="IndexOutOfRangeException">Thrown when <paramref name="index"/> is negative.</exception>
    private static object? GetCollectionItem(object? collection, int index)
    {
        if (index < 0)
        {
            throw new IndexOutOfRangeException("invalid index");
        }

        if (collection is IList list)
        {
            return list[index];
        }

        if (collection is IEnumerable enumerable)
        {
            return enumerable.Cast<object>().ElementAtOrDefault(index);
        }

        return null;
    }

    /// <summary>
    /// Assigns an element in an <see cref="IList"/> by position.
    /// </summary>
    /// <param name="collection">The target list.</param>
    /// <param name="index">The zero-based index to replace.</param>
    /// <param name="value">The value to store at <paramref name="index"/>.</param>
    /// <exception cref="IndexOutOfRangeException">Thrown when <paramref name="index"/> is outside the bounds of <paramref name="collection"/>.</exception>
    /// <exception cref="InvalidOperationException">Thrown when <paramref name="collection"/> does not implement <see cref="IList"/>.</exception>
    private static void SetCollectionItem(object? collection, int index, object? value)
    {
        if (collection is IList list)
        {
            if (index >= 0 && index < list.Count)
            {
                list[index] = value;
                return;
            }
            throw new IndexOutOfRangeException();
        }

        throw new InvalidOperationException($"The data type must be {typeof(IList)}");
    }

    /// <summary>
    /// Reads or writes a public or non-public instance property or field using case-insensitive name matching.
    /// </summary>
    /// <param name="instance">The object that owns the member.</param>
    /// <param name="memberName">The case-insensitive member name to resolve.</param>
    /// <param name="isSetValue"><see langword="true"/> to assign <paramref name="setValue"/>; <see langword="false"/> to read the current value.</param>
    /// <param name="setValue">The value assigned when <paramref name="isSetValue"/> is <see langword="true"/>.</param>
    /// <returns>The member value when reading, or <paramref name="setValue"/> when writing.</returns>
    /// <exception cref="ArgumentException">Thrown when no matching property or field exists.</exception>
    private static object? FindMemberValueIgnoreCase(object instance, string memberName, bool isSetValue = false, object? setValue = null)
    {
        const BindingFlags bindingFlags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.IgnoreCase;

        Type type = instance.GetType();

        PropertyInfo? property = type.GetProperty(memberName, bindingFlags);
        if (property != null)
        {
            if (isSetValue)
            {
                property.SetValue(instance, setValue);
                return setValue;
            }

            return property.GetValue(instance);
        }

        FieldInfo? field = type.GetField(memberName, bindingFlags);
        if (field != null)
        {
            if (isSetValue)
            {
                field.SetValue(instance, setValue);
                return setValue;
            }

            return field.GetValue(instance);
        }

        throw new ArgumentException($"Property or Field '{memberName}' does not exist in object type '{type}'.");
    }

    /// <summary>
    /// Determines whether a type implements <see cref="IEnumerable"/>.
    /// </summary>
    /// <param name="type">The type to inspect.</param>
    /// <param name="containsStringType">When <see langword="true"/>, <see cref="string"/> is excluded from the result; otherwise strings are treated as enumerable.</param>
    /// <returns><see langword="true"/> when <paramref name="type"/> is assignable to <see cref="IEnumerable"/> and is not excluded by <paramref name="containsStringType"/>; otherwise <see langword="false"/>.</returns>
    private static bool IsCollectionType(this Type type, bool containsStringType = false)
    {
        if (containsStringType && type == typeof(string))
        {
            return false;
        }

        return typeof(IEnumerable).IsAssignableFrom(type);
    }

    #endregion

    #region get/set member value

    /// <summary>
    /// Reads a member value using a compact member path that supports nested properties, fields, and numeric collection indices.
    /// </summary>
    /// <param name="source">The root object to inspect.</param>
    /// <param name="memberPath">A path such as <c>Customer.Orders[0].Total</c>. Dots and opening brackets separate member names, and brackets enclose zero-based collection indices.</param>
    /// <param name="ignoreCase">When <see langword="true"/>, member names are matched without regard to case.</param>
    /// <returns>The resolved value. Collection traversal uses <see cref="IEnumerable"/> iteration and may yield <see langword="null"/> for missing elements of non-list sequences.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="source"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">Thrown when <paramref name="memberPath"/> is null or whitespace.</exception>
    /// <exception cref="InvalidOperationException">Thrown when a member name cannot be found on the current object.</exception>
    /// <exception cref="FormatException">Thrown when a bracketed index is not a valid integer.</exception>
    /// <exception cref="IndexOutOfRangeException">Thrown when a collection index is beyond the end of the sequence.</exception>
    public static object GetMemberValue(object source, string memberPath, bool ignoreCase = false)
    {
        if (source is null)
        {
            throw new ArgumentNullException(nameof(source));
        }

        if (string.IsNullOrWhiteSpace(memberPath))
        {
            throw new ArgumentException("Member path cannot be null or empty.", nameof(memberPath));
        }

        return InnerGetValue(source, memberPath.ToCharArray(), 0, ignoreCase);

        static object InnerGetValue(object source, char[] chars, int index = 0, bool ignoreCase = false)
        {
            int last = chars.Length - 1;

            for (int i = index, length = chars.Length; i < length; i++)
            {
                if (chars[i] is '.' or '[')
                {
                    string memberName = new string(chars, index, i - index);

                    object currentValue = GetValue(source, memberName, ignoreCase);

                    return InnerGetValue(currentValue, chars, i + 1, ignoreCase);
                }

                if (chars[i] == ']')
                {
                    string memberName = new string(chars, index, i - index);
                    int offset = int.Parse(memberName);

                    object currentValue = GetCollectionValue(source as IEnumerable, offset);

                    offset = i + 1;

                    if (offset < length && (chars[offset] is '[' or '.'))
                    {
                        offset += 1;
                    }

                    return InnerGetValue(currentValue, chars, offset, ignoreCase);
                }

                if (i == last)
                {
                    string memberName = new string(chars, index, i - index + 1);

                    object currentValue = GetValue(source, memberName, ignoreCase);

                    return currentValue;
                }
            }

            return source;
        }
    }

    /// <summary>
    /// Assigns a value using a compact member path that supports nested properties, fields, and numeric collection indices.
    /// </summary>
    /// <param name="source">The root object to modify.</param>
    /// <param name="memberPath">A path such as <c>Customer.Orders[0].Total</c>. The final segment must identify a writable member or an index into an <see cref="IList"/>.</param>
    /// <param name="value">The value to assign at the resolved location.</param>
    /// <param name="ignoreCase">When <see langword="true"/>, member names are matched without regard to case.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="source"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">Thrown when <paramref name="memberPath"/> is null or whitespace.</exception>
    /// <exception cref="InvalidOperationException">Thrown when a member cannot be found or a final collection target does not implement <see cref="IList"/>.</exception>
    /// <exception cref="FormatException">Thrown when a bracketed index is not a valid integer.</exception>
    /// <exception cref="IndexOutOfRangeException">Thrown when a collection index is beyond the end of the sequence.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when a final index is outside the bounds of the target <see cref="IList"/>.</exception>
    public static void SetMemberValue(object source, string memberPath, object value, bool ignoreCase = false)
    {
        if (source is null)
        {
            throw new ArgumentNullException(nameof(source));
        }

        if (string.IsNullOrWhiteSpace(memberPath))
        {
            throw new ArgumentException("Member path cannot be null or empty.", nameof(memberPath));
        }

        InnerSetValue(source, memberPath.ToCharArray(), 0, value, ignoreCase);

        static void InnerSetValue(object source, char[] chars, int index, object value, bool ignoreCase)
        {
            int last = chars.Length - 1;

            for (int i = index, length = chars.Length; i < length; i++)
            {
                if (chars[i] is '.' or '[')
                {
                    string memberName = new string(chars, index, i - index);

                    object currentValue = GetValue(source, memberName, ignoreCase);

                    InnerSetValue(currentValue, chars, i + 1, value, ignoreCase);

                    return;
                }

                if (chars[i] == ']')
                {
                    string memberName = new string(chars, index, i - index);
                    int offset = int.Parse(memberName);

                    if (i == last)
                    {
                        if (source is IList list)
                        {
                            list[offset] = value;
                            return;
                        }

                        throw new InvalidOperationException($"object type must be {typeof(IList).FullName}");
                    }

                    object currentValue = GetCollectionValue(source as IEnumerable, offset);

                    offset = i + 1;

                    if (offset < length && (chars[offset] is '[' or '.'))
                    {
                        offset += 1;
                    }

                    InnerSetValue(currentValue, chars, offset, value, ignoreCase);

                    return;
                }

                if (i == last)
                {
                    string memberName = new string(chars, index, i - index + 1);

                    SetValue(source, memberName, value, ignoreCase);

                    return;
                }
            }
        }
    }

    /// <summary>
    /// Assigns a public or non-public instance property or field on an object.
    /// </summary>
    /// <param name="obj">The object whose member will be modified.</param>
    /// <param name="memberName">The property or field name to resolve.</param>
    /// <param name="value">The value to assign.</param>
    /// <param name="ignoreCase">When <see langword="true"/>, the member name is matched without regard to case.</param>
    /// <exception cref="InvalidOperationException">Thrown when no matching property or field exists.</exception>
    private static void SetValue(object obj, string memberName, object value, bool ignoreCase = false)
    {
        BindingFlags bindingFlag = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        if (ignoreCase)
        {
            bindingFlag |= BindingFlags.IgnoreCase;
        }

        Type dataType = obj.GetType();

        PropertyInfo? property = dataType.GetProperty(memberName, bindingFlag);

        if (property is not null)
        {
            property.SetValue(obj, value);
            return;
        }

        FieldInfo? field = dataType.GetField(memberName, bindingFlag);

        if (field is not null)
        {
            field.SetValue(obj, value);
            return;
        }

        throw new InvalidOperationException($"Member variable '{memberName}' not found.");
    }

    /// <summary>
    /// Enumerates a sequence and returns the element at a zero-based position.
    /// </summary>
    /// <param name="objects">The sequence to enumerate; <see langword="null"/> produces <see langword="null"/>.</param>
    /// <param name="offset">The zero-based position to return.</param>
    /// <returns>The element at <paramref name="offset"/>.</returns>
    /// <exception cref="IndexOutOfRangeException">Thrown when the sequence ends before <paramref name="offset"/> is reached.</exception>
    private static object GetCollectionValue(IEnumerable? objects, int offset)
    {
        if (objects is null)
        {
            return null!;
        }

        int index = 0;
        foreach (object? item in objects)
        {
            if (index == offset)
            {
                return item!;
            }
            index++;
        }

        throw new IndexOutOfRangeException($"{offset}: out of range");
    }

    /// <summary>
    /// Reads a public or non-public instance property or field from an object.
    /// </summary>
    /// <param name="obj">The object to inspect.</param>
    /// <param name="memberName">The property or field name to resolve.</param>
    /// <param name="ignoreCase">When <see langword="true"/>, the member name is matched without regard to case.</param>
    /// <returns>The value stored in the resolved property or field.</returns>
    /// <exception cref="InvalidOperationException">Thrown when no matching property or field exists.</exception>
    private static object GetValue(object obj, string memberName, bool ignoreCase = false)
    {
        BindingFlags bindingFlag = Instance | Public | NonPublic;

        if (ignoreCase)
        {
            bindingFlag |= IgnoreCase;
        }

        Type dataType = obj.GetType();

        PropertyInfo? property = dataType.GetProperty(memberName, bindingFlag);

        if (property is not null)
        {
            return property.GetValue(obj)!;
        }

        FieldInfo? field = dataType.GetField(memberName, bindingFlag);

        if (field is not null)
        {
            return field.GetValue(obj)!;
        }

        throw new InvalidOperationException($"member variable:{memberName} not found");
    }

    #endregion

    /// <summary>
    /// Builds a readable type name that expands generic arguments recursively.
    /// </summary>
    /// <param name="type">The type whose display name is requested.</param>
    /// <returns>The simple type name for non-generic types, or a name such as <c>Dictionary&lt;String,Int32&gt;</c> for generic types.</returns>
    public static string GetExplicitName(this Type type)
    {
        string typeName = type.Name;

        Type[] typeArguments = type.GenericTypeArguments;

        if (typeArguments != null && typeArguments.Length > 0)
        {
            typeName = type.Name.Replace($"`{typeArguments.Length}", "");

            string typeArgumentString = string.Join(",", typeArguments.Select(genericType => GetExplicitName(genericType)));

            return $"{typeName}<{typeArgumentString}>";
        }

        return typeName;
    }

    /// <summary>
    /// Opens a manifest resource stream whose resource name contains a supplied substring.
    /// </summary>
    /// <param name="assembly">The assembly that contains the manifest resource.</param>
    /// <param name="resourceName">The substring to locate inside manifest resource names. A match at index 0 is not considered.</param>
    /// <param name="stringComparison">The comparison mode used when searching manifest resource names.</param>
    /// <returns>A readable stream positioned at its beginning when seekable, or <see langword="null"/> when no resource matches.</returns>
    /// <exception cref="InvalidOperationException">Thrown when more than one manifest resource name contains <paramref name="resourceName"/>.</exception>
    public static Stream? GetAssemblyResource(Assembly assembly, string resourceName, StringComparison stringComparison = StringComparison.OrdinalIgnoreCase)
    {
        string? resourceFullName = assembly.GetManifestResourceNames().Where(i => i.IndexOf(resourceName, stringComparison) > 0).SingleOrDefault();

        if (string.IsNullOrWhiteSpace(resourceFullName))
        {
            return null;
        }

        Stream? stream = assembly.GetManifestResourceStream(resourceFullName);

        if (stream?.CanSeek ?? false)
        {
            stream.Seek(0, SeekOrigin.Begin);
        }

        return stream;
    }

    /// <summary>
    /// Invokes a public or non-public instance or static method by name using exact runtime parameter types.
    /// </summary>
    /// <typeparam name="Target">The declared type of the target object.</typeparam>
    /// <param name="target">The object on which to invoke the method; when <see langword="null"/>, no call is made.</param>
    /// <param name="methodName">The name of the method to locate.</param>
    /// <param name="params">The arguments passed to the method. Their runtime types are used to select the overload.</param>
    /// <returns>The value returned by the method, or <see langword="null"/> when <paramref name="target"/> is <see langword="null"/> or the method is not found on the runtime type or its base types before <see cref="object"/>.</returns>
    /// <exception cref="TargetInvocationException">Thrown when the invoked method throws an exception.</exception>
    public static object? InvokeMethod<Target>(Target target, string methodName, params object[] @params)
        where Target : class
    {
        if (target is null)
        {
            return default;
        }

        Type[]? types = @params?.Select(i => i.GetType()).ToArray();

        BindingFlags binf = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static;

        Type type = target.GetType()!;

        Type baseType = typeof(object);

        do
        {
            if (type!.GetMethod(methodName, binf, null, types!, null) is not MethodInfo methodInfo)
            {
                type = type.BaseType!;

                if (type == baseType)
                {
                    break;
                }

                continue;
            }

            object? value = methodInfo.Invoke(target, @params);

            return value;
        } while (true);

        return default;
    }

    /// <summary>
    /// Invokes a public or non-public instance or static method asynchronously by name using exact runtime parameter types.
    /// </summary>
    /// <typeparam name="Target">The declared type of the target object.</typeparam>
    /// <param name="target">The object on which to invoke the method; when <see langword="null"/>, the returned task completes without invoking anything.</param>
    /// <param name="methodName">The name of the method to locate on the runtime type of <paramref name="target"/>.</param>
    /// <param name="params">The arguments passed to the method. Their runtime types are used to select the overload.</param>
    /// <returns>A task that completes after the invoked method finishes. Methods returning a <see cref="Task"/> are awaited; for other return types the result is discarded.</returns>
    /// <exception cref="TargetInvocationException">Thrown when the invoked method throws an exception.</exception>
    public static async Task InvokeMethodAsync<Target>(Target target, string methodName, params object[] @params)
        where Target : class
    {
        if (target is null)
        {
            return;
        }

        Type[]? types = @params?.Select(i => i.GetType()).ToArray();

        BindingFlags binf = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static;

        System.Reflection.MethodInfo? methodInfo = target.GetType().GetMethod(methodName, binf, null, types!, null);
        if (methodInfo is null)
        {
            return;
        }

        if (typeof(Task).IsAssignableFrom(methodInfo.ReturnType))
        {
            await (methodInfo.Invoke(target, @params) as Task)!;
            return;
        }

#if NET451
        await Task.FromResult(0);
#else
        await Task.CompletedTask;
#endif

        _ = methodInfo.Invoke(target, @params);
    }

    /// <summary>
    /// Reads a public or non-public instance property and returns it only when its value is compatible with <typeparamref name="Target"/>.
    /// </summary>
    /// <typeparam name="Target">The expected property value type.</typeparam>
    /// <param name="target">The object to inspect.</param>
    /// <param name="propertyName">The case-sensitive property name to locate.</param>
    /// <returns>The property value when it is a <typeparamref name="Target"/>; otherwise <see langword="default"/>.</returns>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public static Target? GetPropertyValue<Target>(object target, string propertyName)
    {
        if (target is null)
        {
            return default;
        }

        BindingFlags binf = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;

        PropertyInfo? propertyInfo = target.GetType().GetProperty(propertyName, binf);

        if (propertyInfo is null)
        {
            return default;
        }

        object? propertyValue = propertyInfo.GetValue(target);

        return propertyValue is Target @switch ? @switch : default;
    }

    /// <summary>
    /// Assigns a public or non-public instance property when the target object and property exist.
    /// </summary>
    /// <typeparam name="Target">The type of the value being assigned.</typeparam>
    /// <param name="target">The object whose property will be modified.</param>
    /// <param name="propertyName">The case-sensitive property name to locate.</param>
    /// <param name="value">The value to assign.</param>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public static void SetPropertyValue<Target>(object target, string propertyName, Target value)
    {
        if (target is null)
        {
            return;
        }

        BindingFlags binf = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;

        PropertyInfo? propertyInfo = target.GetType().GetProperty(propertyName, binf);

        propertyInfo?.SetValue(target, value);
    }

    /// <summary>
    /// Assigns a public or non-public instance property identified by a selector expression.
    /// </summary>
    /// <typeparam name="TObject">The type of the target object.</typeparam>
    /// <typeparam name="TProperty">The type of the property value.</typeparam>
    /// <param name="target">The object whose property will be modified; when <see langword="null"/>, no action is taken.</param>
    /// <param name="filter">An expression selecting the property to assign; when <see langword="null"/>, no action is taken.</param>
    /// <param name="value">The value to assign.</param>
    public static void SetPropertyValue<TObject, TProperty>(TObject target, Expression<Func<TObject, TProperty>> filter, TProperty value)
    {
        if (target is null || filter is null)
        {
            return;
        }

        string propertyName = ReflectionExtensions.GetPropertyName(filter);

        BindingFlags binf = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;

        PropertyInfo? propertyInfo = target.GetType().GetProperty(propertyName, binf);

        propertyInfo?.SetValue(target, value);
    }

    /// <summary>
    /// Extracts the member name selected by a property selector expression.
    /// </summary>
    /// <typeparam name="TSource">The type of the object containing the selected member.</typeparam>
    /// <typeparam name="TPropertyType">The type of the selected member.</typeparam>
    /// <param name="propertySelector">An expression that selects a property or field, optionally wrapped in a conversion expression.</param>
    /// <returns>The selected member name, or <see cref="string.Empty"/> when the expression body is not a member access or a converted member access.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="propertySelector"/> is <see langword="null"/>.</exception>
    public static string GetPropertyName<TSource, TPropertyType>(Expression<Func<TSource, TPropertyType>> propertySelector)
    {
        if (propertySelector is null)
        {
            throw new ArgumentNullException(nameof(propertySelector));
        }

        if (propertySelector.Body is MemberExpression memberExpression)
        {
            return memberExpression.Member.Name;
        }

        UnaryExpression? unaryExpression = propertySelector.Body as UnaryExpression;

        return unaryExpression?.Operand is MemberExpression memberExpression2 ? memberExpression2.Member.Name : string.Empty;
    }

    /// <summary>
    /// Caches, per enum type, each member name mapped to the custom attributes declared on that member.
    /// </summary>
    private static readonly ConcurrentDictionary<Type, Dictionary<string, Attribute[]>> attributeMapper = new();

    /// <summary>
    /// Reads the first custom attribute of a requested type from an enum member.
    /// </summary>
    /// <typeparam name="TAttribute">The attribute type to find.</typeparam>
    /// <param name="enumValue">The enum value whose declared member is inspected.</param>
    /// <returns>The first matching attribute, or <see langword="null"/> when the member has no attribute of type <typeparamref name="TAttribute"/>.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="enumValue"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">Thrown when the runtime type of <paramref name="enumValue"/> is not an enum.</exception>
    /// <exception cref="KeyNotFoundException">Thrown when the member name produced by <c>ToString()</c> is not a defined enum member name, such as for an undefined combination of flags.</exception>
    public static TAttribute GetEnumAttribute<TAttribute>(Enum enumValue)
        where TAttribute : Attribute
    {
        _ = enumValue ?? throw new ArgumentNullException(nameof(enumValue));

        Type enumType = enumValue.GetType();

        if (enumType.IsEnum == false)
        {
            throw new InvalidOperationException("invalid data type");
        }

        if (attributeMapper.TryGetValue(enumType, out Dictionary<string, Attribute[]>? mapper) == false)
        {
            Type type = enumValue.GetType();
            string[] allNames = Enum.GetNames(type);

            Dictionary<string, Attribute[]> valueAttributes = new();

            foreach (string item in allNames)
            {
                FieldInfo field = type.GetField(item)!;
                string currentLongValue = field.GetValue(null)!.ToString()!;

                valueAttributes[currentLongValue] = field.GetCustomAttributes().OfType<Attribute>().ToArray();
            }

            attributeMapper[enumType] = mapper = valueAttributes;
        }
        string longValue = enumValue.ToString()!;
        return mapper[longValue].OfType<TAttribute>().FirstOrDefault()!;
    }

    /// <summary>
    /// Maps each public instance property of a type to its custom attribute of type <typeparamref name="TAttribute"/>.
    /// </summary>
    /// <typeparam name="TObjectType">The class type whose properties are inspected.</typeparam>
    /// <typeparam name="TAttribute">The attribute type to read from each property.</typeparam>
    /// <param name="removeNull">When <see langword="true"/>, properties without the attribute are omitted; otherwise they are included with a <see langword="null"/> value.</param>
    /// <returns>A dictionary keyed by property metadata.</returns>
    public static IDictionary<PropertyInfo, TAttribute> GetPropertyAttributes<TObjectType, TAttribute>(bool removeNull = false)
        where TAttribute : Attribute
        where TObjectType : class
    {
        PropertyInfo[] fields = typeof(TObjectType).GetProperties(BindingFlags.Instance | BindingFlags.Public).ToArray();

        Dictionary<PropertyInfo, TAttribute> dict = fields.Select(i => new { Mode = i, Attribute = i.GetCustomAttribute<TAttribute>() }).ToDictionary(i => i.Mode, i => i.Attribute!);

        if (removeNull == false)
        {
            return dict;
        }

        return dict.Where(i => i.Value != null).ToDictionary(i => i.Key, i => i.Value);
    }

    /// <summary>
    /// Maps each public instance field of a type to its custom attribute of type <typeparamref name="TAttribute"/>.
    /// </summary>
    /// <typeparam name="TObjectType">The class type whose fields are inspected.</typeparam>
    /// <typeparam name="TAttribute">The attribute type to read from each field.</typeparam>
    /// <returns>A dictionary keyed by field metadata; fields without the attribute have a <see langword="null"/> value.</returns>
    public static IDictionary<FieldInfo, TAttribute> GetFieldAttributes<TObjectType, TAttribute>()
        where TAttribute : Attribute
        where TObjectType : class
    {
        FieldInfo[] fields = typeof(TObjectType).GetFields(BindingFlags.Instance | BindingFlags.Public).ToArray();

        return fields.Select(i => new { Mode = i, Attribute = i.GetCustomAttribute<TAttribute>() }).ToDictionary(i => i.Mode, i => i.Attribute!);
    }

    /// <summary>
    /// Maps each static enum member to its custom attribute of type <typeparamref name="TAttribute"/>.
    /// </summary>
    /// <typeparam name="TEnum">The enum type to inspect.</typeparam>
    /// <typeparam name="TAttribute">The attribute type to read from each enum member.</typeparam>
    /// <returns>A dictionary keyed by enum value; members without the attribute have a <see langword="null"/> value.</returns>
    public static IDictionary<TEnum, TAttribute> GetEnumAttributes<TEnum, TAttribute>()
        where TAttribute : Attribute
        where TEnum : struct, Enum
    {
        FieldInfo[] fields = typeof(TEnum).GetFields().Where(i => i.IsStatic).ToArray();

        return fields.Select(i => new { Mode = (TEnum)i.GetValue(null)!, Attribute = i.GetCustomAttribute<TAttribute>() }).ToDictionary(i => i.Mode, i => i.Attribute!);
    }

    /// <summary>
    /// Maps each static enum member to a value produced from its custom attribute by a selector.
    /// </summary>
    /// <typeparam name="TEnum">The enum type to inspect.</typeparam>
    /// <typeparam name="TAttribute">The attribute type passed to <paramref name="selector"/>.</typeparam>
    /// <typeparam name="TResult">The type produced by <paramref name="selector"/>.</typeparam>
    /// <param name="selector">A function invoked with each enum member's attribute, which may be <see langword="null"/> when the attribute is absent.</param>
    /// <returns>A dictionary keyed by enum value containing the selector results.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="selector"/> is <see langword="null"/>.</exception>
    public static IDictionary<TEnum, TResult> GetEnumAttributes<TEnum, TAttribute, TResult>(Func<TAttribute, TResult> selector)
        where TAttribute : Attribute
        where TEnum : struct, Enum
    {
        if (selector is null)
        {
            throw new ArgumentNullException(nameof(selector));
        }

        FieldInfo[] fields = typeof(TEnum).GetFields().Where(i => i.IsStatic).ToArray();

        return fields.Select(i => new { Mode = (TEnum)i.GetValue(null)!, Attribute = i.GetCustomAttribute<TAttribute>() }).ToDictionary(i => i.Mode, i => selector(i.Attribute!));
    }

    /// <summary>
    /// Determines whether the runtime type of an object matches or is assignable to a specified type.
    /// </summary>
    /// <typeparam name="T">The compile-time type of the object being checked.</typeparam>
    /// <param name="target">The object whose runtime type is tested.</param>
    /// <param name="type">The type that the runtime type must equal or derive from or implement.</param>
    /// <returns><see langword="true"/> when the runtime type of <paramref name="target"/> is exactly <paramref name="type"/> or is assignable to <paramref name="type"/>; otherwise <see langword="false"/>.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="target"/> or <paramref name="type"/> is <see langword="null"/>.</exception>
    public static bool IsAssignableFrom<T>(this T target, Type type)
    {
        _ = target ?? throw new ArgumentNullException(nameof(target));
        _ = type ?? throw new ArgumentNullException(nameof(type));

        var targetType = target.GetType();

        return targetType == type || type.IsAssignableFrom(targetType);
    }
}
