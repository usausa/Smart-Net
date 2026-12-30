namespace Smart;

using System.Collections;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Runtime.CompilerServices;

using Smart.Collections.Concurrent;
using Smart.ComponentModel;

public static class TypeExtensions
{
    private static readonly ThreadsafeTypeHashArrayMap<object?> DefaultValues = new();

    private static readonly object NotShared = new();

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static object? GetDefaultValue(this Type type)
    {
        if (!type.IsValueType)
        {
            return null;
        }

        if (!DefaultValues.TryGetValue(type, out var value))
        {
            value = DefaultValues.AddIfNotExist(type, CreateSharedValue);
        }

        return value == NotShared ? CreateDefaultValue(type) : value;
    }

    private static object? CreateSharedValue(Type type)
    {
        if (type.IsNullableType())
        {
            return null;
        }

        return type.IsEnum || type.IsDefined(typeof(IsReadOnlyAttribute), false) ? CreateDefaultValue(type) : NotShared;
    }

    [UnconditionalSuppressMessage("Trimming", "IL2067", Justification = "CreateDefaultValue only calls RuntimeHelpers.GetUninitializedObject for value types. No constructor is called, but the application must keep the type itself.")]
    private static object CreateDefaultValue(Type type)
    {
        return RuntimeHelpers.GetUninitializedObject(type);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool IsNullableType(this Type type)
    {
        return type.IsGenericType && (type.GetGenericTypeDefinition() == typeof(Nullable<>));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool IsAnonymous(this Type type)
    {
        return type.IsDefined(typeof(CompilerGeneratedAttribute), false) &&
            type.IsGenericType &&
            type.Name.Contains("AnonymousType", StringComparison.Ordinal) &&
            (type.Name.StartsWith("<>", StringComparison.Ordinal) || type.Name.StartsWith("VB$", StringComparison.Ordinal)) &&
            ((type.Attributes & TypeAttributes.Sealed) == TypeAttributes.Sealed);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Type? GetCollectionElementType([DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.Interfaces)] this Type type)
    {
        if (type.HasElementType)
        {
            return type.GetElementType();
        }

        if (type.IsGenericType && (type.GetGenericTypeDefinition() == typeof(IEnumerable<>)))
        {
            return type.GenericTypeArguments[0];
        }

        var enumerableType = type.GetInterfaces()
            .FirstOrDefault(static t => t.IsGenericType && (t.GetGenericTypeDefinition() == typeof(IEnumerable<>)));
        if (enumerableType is not null)
        {
            return enumerableType.GenericTypeArguments[0];
        }

        if (typeof(IEnumerable).IsAssignableFrom(type.GetTypeInfo()))
        {
            return typeof(object);
        }

        return null;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Type? GetEnumType(this Type type)
    {
        if (type.IsEnum)
        {
            return type;
        }

        var genericType = Nullable.GetUnderlyingType(type);
        return (genericType is not null) && genericType.IsEnum ? genericType : null;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool IsValueHolderType([DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.Interfaces)] this Type type)
    {
        if (type.IsGenericType && (type.GetGenericTypeDefinition() == typeof(IValueHolder<>)))
        {
            return true;
        }

        return type.GetInterfaces().Any(static it => it.IsGenericType && (it.GetGenericTypeDefinition() == typeof(IValueHolder<>)));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Type? GetValueHolderType([DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.Interfaces)] this Type type)
    {
        if (type.IsGenericType && (type.GetGenericTypeDefinition() == typeof(IValueHolder<>)))
        {
            return type;
        }

        return type.GetInterfaces().FirstOrDefault(static it => it.IsGenericType && (it.GetGenericTypeDefinition() == typeof(IValueHolder<>)));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    [UnconditionalSuppressMessage("Trimming", "IL2072", Justification = "PropertyInfo.PropertyType cannot be annotated; only the IValueHolder<> implementation is looked up, and it is kept for constructed holder types.")]
    public static Type? GetValueHolderType(this PropertyInfo pi)
    {
        return pi.PropertyType.GetValueHolderType();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static PropertyInfo? GetValueHolderProperty([DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.Interfaces)] this Type type)
    {
        var holderType = type.GetValueHolderType();
        return holderType is null ? null : GetValueProperty(holderType);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static PropertyInfo? GetValueHolderProperty(this PropertyInfo pi)
    {
        var holderType = pi.GetValueHolderType();
        return holderType is null ? null : GetValueProperty(holderType);
    }

    private static PropertyInfo GetValueProperty(Type holderType)
    {
        return (PropertyInfo)holderType.GetMemberWithSameMetadataDefinitionAs(typeof(IValueHolder<>).GetProperty(nameof(IValueHolder<>.Value))!);
    }
}
