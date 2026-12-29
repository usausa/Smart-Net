namespace Smart.Reflection;

using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;

using Smart.Reflection.Emit;

[RequiresDynamicCode("DynamicDelegateFactory uses Reflection.Emit which is not supported in AOT environments.")]
[RequiresUnreferencedCode("DynamicDelegateFactory uses reflection that may be incompatible with trimming.")]
public sealed partial class DynamicDelegateFactory : IDelegateFactory
{
    // Array cache

    private readonly ConcurrentDictionary<Type, Func<int, Array>> arrayAllocatorCache = new();

    // Factory cache

    private readonly ConcurrentDictionary<ConstructorInfo, Func<object?[]?, object>> factoryCache = new();

    private readonly ConcurrentDictionary<ConstructorInfo, Delegate> factoryDelegateCache = new();

    // Typed factory cache

    private readonly ConcurrentDictionary<(ConstructorInfo Constructor, Type DelegateType), Delegate> typedFactoryCache = new();

    private readonly ConcurrentDictionary<Type, Delegate> typedFactoryTypeCache = new();

    // Default structure cache

    private readonly ConcurrentDictionary<Type, Func<object?[]?, object>> defaultStructFactoryCache = new();

    private readonly ConcurrentDictionary<Type, Delegate> defaultStructDelegateCache = new();

    private readonly ConcurrentDictionary<Type, Delegate> typedDefaultStructDelegateCache = new();

    // Property cache

    private readonly ConcurrentDictionary<PropertyInfo, Func<object?, object?>?> getterCache = new();

    private readonly ConcurrentDictionary<PropertyInfo, Func<object?, object?>?> extensionGetterCache = new();

    private readonly ConcurrentDictionary<PropertyInfo, Action<object?, object?>?> setterCache = new();

    private readonly ConcurrentDictionary<PropertyInfo, Action<object?, object?>?> extensionSetterCache = new();

    // Typed Property cache

    private readonly ConcurrentDictionary<(PropertyInfo Property, Type TargetType), Delegate?> typedGetterCache = new();

    private readonly ConcurrentDictionary<(PropertyInfo Property, Type TargetType), Delegate?> typedExtensionGetterCache = new();

    private readonly ConcurrentDictionary<(PropertyInfo Property, Type TargetType), Delegate?> typedSetterCache = new();

    private readonly ConcurrentDictionary<(PropertyInfo Property, Type TargetType), Delegate?> typedExtensionSetterCache = new();

    // Property

    public static DynamicDelegateFactory Default { get; } = new();

    public bool IsCodegenRequired => true;

    // Constructor

    private DynamicDelegateFactory()
    {
    }

    //--------------------------------------------------------------------------------
    // Array
    //--------------------------------------------------------------------------------

    public Func<int, Array> CreateArrayAllocator(Type type)
    {
        return arrayAllocatorCache.GetOrAdd(type, CreateArrayAllocatorInternal);
    }

    private static Func<int, Array> CreateArrayAllocatorInternal(Type type)
    {
        var dynamicMethod = new DynamicMethod(string.Empty, typeof(Array), [typeof(object), typeof(int)], true);
        var il = dynamicMethod.GetILGenerator();

        il.Emit(OpCodes.Ldarg_1);
        il.Emit(OpCodes.Newarr, type);
        il.Emit(OpCodes.Ret);

        return (Func<int, Array>)dynamicMethod.CreateDelegate(typeof(Func<int, Array>), null);
    }

    //--------------------------------------------------------------------------------
    // Factory
    //--------------------------------------------------------------------------------

    public Func<object> CreateFactory([DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] Type type)
    {
        if (type.IsValueType)
        {
            return Unsafe.As<Func<object>>(defaultStructDelegateCache.GetOrAdd(type, static x => CreateDefaultStructFactoryInternal(false, x, Type.EmptyTypes)));
        }

        var ci = type.GetConstructor(Type.EmptyTypes);
        if (ci is null)
        {
            throw new ArgumentException($"Constructor not found. type=[{type}]", nameof(type));
        }

        return Unsafe.As<Func<object>>(factoryDelegateCache.GetOrAdd(ci, static x => CreateFactoryInternal(x, typeof(object), Type.EmptyTypes)));
    }

    public Func<object?[]?, object> CreateFactory([DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] Type type, Type[] argumentTypes)
    {
        if (type.IsValueType && (argumentTypes.Length == 0))
        {
            return defaultStructFactoryCache.GetOrAdd(type, static x => Unsafe.As<Func<object?[]?, object>>(CreateDefaultStructFactoryInternal(false, x, [typeof(object?[])])));
        }

        var ci = type.GetConstructor(argumentTypes);
        if (ci?.DeclaringType is null)
        {
            throw new ArgumentException($"Constructor not found. type=[{type}]", nameof(type));
        }

        return CreateFactory(ci);
    }

    public Func<object?[]?, object> CreateFactory(ConstructorInfo ci)
    {
        return factoryCache.GetOrAdd(ci, CreateFactoryInternal);
    }

    public Func<T> CreateFactory<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] T>()
    {
        var type = typeof(T);
        if (type.IsValueType)
        {
            return Unsafe.As<Func<T>>(typedDefaultStructDelegateCache.GetOrAdd(type, static x => CreateDefaultStructFactoryInternal(true, x, Type.EmptyTypes)));
        }

        if (typedFactoryTypeCache.TryGetValue(typeof(Func<T>), out var cached))
        {
            return Unsafe.As<Func<T>>(cached);
        }

        var ci = type.GetConstructor(Type.EmptyTypes);
        if (ci?.DeclaringType is null)
        {
            throw new ArgumentException($"Constructor not found. type=[{type}]", nameof(type));
        }

        var factory = typedFactoryCache.GetOrAdd((ci, typeof(Func<T>)), static x => CreateFactoryInternal(x.Constructor, x.Constructor.DeclaringType!, Type.EmptyTypes));
        typedFactoryTypeCache.TryAdd(typeof(Func<T>), factory);
        return Unsafe.As<Func<T>>(factory);
    }

    // Factory Helper

    private static Delegate CreateDefaultStructFactoryInternal(bool typed, Type type, Type[] argumentTypes)
    {
        var delegateOpenType = FactoryDelegateTypes[argumentTypes.Length];
        var returnType = typed ? type : typeof(object);

        var parameterTypes = new Type[argumentTypes.Length + 1];
        parameterTypes[0] = typeof(object);
        Array.Copy(argumentTypes, 0, parameterTypes, 1, argumentTypes.Length);

        var typeArguments = new Type[argumentTypes.Length + 1];
        Array.Copy(argumentTypes, 0, typeArguments, 0, argumentTypes.Length);
        typeArguments[^1] = returnType;

        var delegateType = delegateOpenType.MakeGenericType(typeArguments);

        var dynamicMethod = new DynamicMethod(string.Empty, returnType, parameterTypes, true);
        var il = dynamicMethod.GetILGenerator();

        var ci = type.GetConstructor(Type.EmptyTypes);
        if (ci is null)
        {
            var local = il.DeclareLocal(type);
            il.Emit(OpCodes.Ldloca_S, local);
            il.Emit(OpCodes.Initobj, type);
            il.Emit(OpCodes.Ldloc_0);
        }
        else
        {
            il.Emit(OpCodes.Newobj, ci);
        }

        if (!typed)
        {
            il.Emit(OpCodes.Box, type);
        }

        il.Emit(OpCodes.Ret);

        return dynamicMethod.CreateDelegate(delegateType, null);
    }

    private static Func<object?[]?, object> CreateFactoryInternal(ConstructorInfo ci)
    {
        var returnType = ci.DeclaringType!.IsValueType ? typeof(object) : ci.DeclaringType;

        var dynamicMethod = new DynamicMethod(string.Empty, returnType, [typeof(object), typeof(object?[])], true);
        var il = dynamicMethod.GetILGenerator();

        for (var i = 0; i < ci.GetParameters().Length; i++)
        {
            il.Emit(OpCodes.Ldarg_1);
            il.EmitLdcI4(i);
            il.Emit(OpCodes.Ldelem_Ref);
            il.EmitTypeConversion(ci.GetParameters()[i].ParameterType);
        }

        il.Emit(OpCodes.Newobj, ci);
        if (ci.DeclaringType.IsValueType)
        {
            il.Emit(OpCodes.Box, ci.DeclaringType);
        }
        il.Emit(OpCodes.Ret);

        var delegateType = typeof(Func<,>).MakeGenericType(typeof(object?[]), returnType);
        return (Func<object?[]?, object>)dynamicMethod.CreateDelegate(delegateType, null);
    }

    private static readonly Dictionary<int, Type> FactoryDelegateTypes = new()
    {
        { 0, typeof(Func<>) },
        { 1, typeof(Func<,>) },
        { 2, typeof(Func<,,>) },
        { 3, typeof(Func<,,,>) },
        { 4, typeof(Func<,,,,>) },
        { 5, typeof(Func<,,,,,>) },
        { 6, typeof(Func<,,,,,,>) },
        { 7, typeof(Func<,,,,,,,>) },
        { 8, typeof(Func<,,,,,,,,>) },
        { 9, typeof(Func<,,,,,,,,,>) },
        { 10, typeof(Func<,,,,,,,,,,>) },
        { 11, typeof(Func<,,,,,,,,,,,>) },
        { 12, typeof(Func<,,,,,,,,,,,,>) },
        { 13, typeof(Func<,,,,,,,,,,,,,>) },
        { 14, typeof(Func<,,,,,,,,,,,,,,>) },
        { 15, typeof(Func<,,,,,,,,,,,,,,,>) },
        { 16, typeof(Func<,,,,,,,,,,,,,,,,>) }
    };

    private static Delegate CreateFactoryInternal(ConstructorInfo ci, Type returnType, Type[] argumentTypes)
    {
        var delegateOpenType = FactoryDelegateTypes[argumentTypes.Length];

        var parameterTypes = new Type[argumentTypes.Length + 1];
        parameterTypes[0] = typeof(object);
        Array.Copy(argumentTypes, 0, parameterTypes, 1, argumentTypes.Length);

        var typeArguments = new Type[argumentTypes.Length + 1];
        Array.Copy(argumentTypes, 0, typeArguments, 0, argumentTypes.Length);
        typeArguments[^1] = returnType;

        var delegateType = delegateOpenType.MakeGenericType(typeArguments);

        var dynamicMethod = new DynamicMethod(string.Empty, returnType, parameterTypes, true);
        var il = dynamicMethod.GetILGenerator();

        var parameters = ci.GetParameters();
        for (var i = 0; i < parameters.Length; i++)
        {
            var parameterType = parameters[i].ParameterType;
            il.EmitLdarg(i + 1);
            if (argumentTypes[i] == typeof(object))
            {
                il.EmitTypeConversion(parameterType);
            }
            else if (parameterType.IsNullableType() && !argumentTypes[i].IsNullableType())
            {
                var underlyingType = Nullable.GetUnderlyingType(parameterType);
                var nullableCtor = parameterType.GetConstructor([underlyingType!])!;
                il.Emit(OpCodes.Newobj, nullableCtor);
            }
            else if (argumentTypes[i].IsValueType && !parameterType.IsValueType)
            {
                il.Emit(OpCodes.Box, argumentTypes[i]);
            }
            else if (parameterType.IsPrimitive)
            {
                var sourceType = argumentTypes[i].IsEnum ? Enum.GetUnderlyingType(argumentTypes[i]) : argumentTypes[i];
                var convertMethod = PrimitiveConvert.GetMethod(sourceType, parameterType);
                if (convertMethod is not null)
                {
                    il.Emit(OpCodes.Call, convertMethod);
                }
            }
        }

        il.Emit(OpCodes.Newobj, ci);
        if ((returnType == typeof(object)) && ci.DeclaringType!.IsValueType)
        {
            il.Emit(OpCodes.Box, ci.DeclaringType);
        }
        il.Emit(OpCodes.Ret);

        return dynamicMethod.CreateDelegate(delegateType, null);
    }

    //--------------------------------------------------------------------------------
    // Accessor
    //--------------------------------------------------------------------------------

    public Func<object?, object?>? CreateGetter(PropertyInfo pi)
    {
        return CreateGetter(pi, true);
    }

    public Func<object?, object?>? CreateGetter(PropertyInfo pi, bool extension)
    {
        if ((pi.DeclaringType is null) || pi.DeclaringType.IsValueType)
        {
            throw new ArgumentException($"Invalid type parameter. name=[{pi.Name}]", nameof(pi));
        }

        if ((extension ? extensionGetterCache : getterCache).TryGetValue(pi, out var cached))
        {
            return cached;
        }

        var vpi = !extension ? null : pi.GetValueHolderProperty();
        var isValueHolder = vpi is not null;
        var tpi = vpi ?? pi;
        var memberType = tpi.PropertyType.IsValueType ? typeof(object) : tpi.PropertyType;

        return extension
            ? extensionGetterCache.GetOrAdd(pi, static (x, s) => Unsafe.As<Func<object?, object?>?>(CreateGetterInternal(x, s.Property, s.IsValueHolder, typeof(object), s.MemberType)), (Property: tpi, IsValueHolder: isValueHolder, MemberType: memberType))
            : getterCache.GetOrAdd(pi, static (x, s) => Unsafe.As<Func<object?, object?>?>(CreateGetterInternal(x, s.Property, false, typeof(object), s.MemberType)), (Property: tpi, MemberType: memberType));
    }

    public Action<object?, object?>? CreateSetter(PropertyInfo pi)
    {
        return CreateSetter(pi, true);
    }

    public Action<object?, object?>? CreateSetter(PropertyInfo pi, bool extension)
    {
        if ((pi.DeclaringType is null) || pi.DeclaringType.IsValueType)
        {
            throw new ArgumentException($"Invalid type parameter. name=[{pi.Name}]", nameof(pi));
        }

        if ((extension ? extensionSetterCache : setterCache).TryGetValue(pi, out var cached))
        {
            return cached;
        }

        var vpi = !extension ? null : pi.GetValueHolderProperty();
        var isValueHolder = vpi is not null;
        var tpi = vpi ?? pi;

        return extension
            ? extensionSetterCache.GetOrAdd(pi, static (x, s) => Unsafe.As<Action<object?, object?>?>(CreateSetterInternal(x, s.Property, s.IsValueHolder, typeof(object), typeof(object))), (Property: tpi, IsValueHolder: isValueHolder))
            : setterCache.GetOrAdd(pi, static (x, s) => Unsafe.As<Action<object?, object?>?>(CreateSetterInternal(x, s, false, typeof(object), typeof(object))), tpi);
    }

    // Accessor

    public Func<T?, TMember?>? CreateGetter<T, TMember>(PropertyInfo pi)
    {
        return CreateGetter<T, TMember>(pi, true);
    }

    public Func<T?, TMember?>? CreateGetter<T, TMember>(PropertyInfo pi, bool extension)
    {
        if ((pi.DeclaringType is null) || pi.DeclaringType.IsValueType)
        {
            throw new ArgumentException($"Invalid type parameter. name=[{pi.Name}]", nameof(pi));
        }

        if ((extension ? typedExtensionGetterCache : typedGetterCache).TryGetValue((pi, typeof(T)), out var cached) && (cached is not null))
        {
            return cached.GetType() == typeof(Func<T?, TMember?>)
                ? Unsafe.As<Func<T?, TMember?>>(cached)
                : throw new ArgumentException($"Invalid type parameter. name=[{pi.Name}]", nameof(pi));
        }

        var vpi = !extension ? null : pi.GetValueHolderProperty();
        var isValueHolder = vpi is not null;
        var tpi = vpi ?? pi;

        if (tpi.PropertyType != typeof(TMember))
        {
            throw new ArgumentException($"Invalid type parameter. name=[{pi.Name}]", nameof(pi));
        }

        return Unsafe.As<Func<T?, TMember?>?>(extension
            ? typedExtensionGetterCache.GetOrAdd((pi, typeof(T)), static (x, s) => CreateGetterInternal(x.Property, s.Property, s.IsValueHolder, typeof(T), typeof(TMember)), (Property: tpi, IsValueHolder: isValueHolder))
            : typedGetterCache.GetOrAdd((pi, typeof(T)), static (x, s) => CreateGetterInternal(x.Property, s, false, typeof(T), typeof(TMember)), tpi));
    }

    public Action<T?, TMember?>? CreateSetter<T, TMember>(PropertyInfo pi)
    {
        return CreateSetter<T, TMember>(pi, true);
    }

    public Action<T?, TMember?>? CreateSetter<T, TMember>(PropertyInfo pi, bool extension)
    {
        if ((pi.DeclaringType is null) || pi.DeclaringType.IsValueType)
        {
            throw new ArgumentException($"Invalid type parameter. name=[{pi.Name}]", nameof(pi));
        }

        if ((extension ? typedExtensionSetterCache : typedSetterCache).TryGetValue((pi, typeof(T)), out var cached) && (cached is not null))
        {
            return cached.GetType() == typeof(Action<T?, TMember?>)
                ? Unsafe.As<Action<T?, TMember?>>(cached)
                : throw new ArgumentException($"Invalid type parameter. name=[{pi.Name}]", nameof(pi));
        }

        var vpi = !extension ? null : pi.GetValueHolderProperty();
        var isValueHolder = vpi is not null;
        var tpi = vpi ?? pi;

        if (tpi.PropertyType != typeof(TMember))
        {
            throw new ArgumentException($"Invalid type parameter. name=[{pi.Name}]", nameof(pi));
        }

        return Unsafe.As<Action<T?, TMember?>?>(extension
            ? typedExtensionSetterCache.GetOrAdd((pi, typeof(T)), static (x, s) => CreateSetterInternal(x.Property, s.Property, s.IsValueHolder, typeof(T), typeof(TMember)), (Property: tpi, IsValueHolder: isValueHolder))
            : typedSetterCache.GetOrAdd((pi, typeof(T)), static (x, s) => CreateSetterInternal(x.Property, s, false, typeof(T), typeof(TMember)), tpi));
    }

    // Accessor helper

    private static Delegate? CreateGetterInternal(PropertyInfo pi, PropertyInfo tpi, bool isValueHolder, Type targetType, Type memberType)
    {
        if (isValueHolder && !pi.CanRead)
        {
            throw new ArgumentException($"Value holder is not readable. name=[{pi.Name}]", nameof(pi));
        }

        if (!tpi.CanRead)
        {
            return null;
        }

        var dynamicMethod = new DynamicMethod(string.Empty, memberType, [typeof(object), targetType], true);
        var il = dynamicMethod.GetILGenerator();

        if (!pi.GetMethod!.IsStatic)
        {
            il.Emit(OpCodes.Ldarg_1);
            if (!pi.DeclaringType!.IsAssignableFrom(targetType))
            {
                il.Emit(OpCodes.Castclass, pi.DeclaringType!);
            }
        }

        il.EmitCallMethod(pi.GetMethod!);

        if (isValueHolder)
        {
            il.Emit(OpCodes.Callvirt, tpi.GetMethod!);
        }

        if ((memberType == typeof(object)) && tpi.PropertyType.IsValueType)
        {
            il.Emit(OpCodes.Box, tpi.PropertyType);
        }

        il.Emit(OpCodes.Ret);

        var delegateType = typeof(Func<,>).MakeGenericType(targetType, memberType);
        return dynamicMethod.CreateDelegate(delegateType, null);
    }

    private static readonly Dictionary<Type, Action<ILGenerator>> LdcDictionary = new()
    {
        { typeof(bool), static il => il.Emit(OpCodes.Ldc_I4_0) },
        { typeof(byte), static il => il.Emit(OpCodes.Ldc_I4_0) },
        { typeof(char), static il => il.Emit(OpCodes.Ldc_I4_0) },
        { typeof(short), static il => il.Emit(OpCodes.Ldc_I4_0) },
        { typeof(int), static il => il.Emit(OpCodes.Ldc_I4_0) },
        { typeof(sbyte), static il => il.Emit(OpCodes.Ldc_I4_0) },
        { typeof(ushort), static il => il.Emit(OpCodes.Ldc_I4_0) },
        { typeof(uint), static il => il.Emit(OpCodes.Ldc_I4_0) },      // Simplicity
        { typeof(long), static il => il.Emit(OpCodes.Ldc_I8, 0L) },
        { typeof(ulong), static il => il.Emit(OpCodes.Ldc_I8, 0L) },   // Simplicity
        { typeof(float), static il => il.Emit(OpCodes.Ldc_R4, 0f) },
        { typeof(double), static il => il.Emit(OpCodes.Ldc_R8, 0d) },
        { typeof(nint), static il => il.Emit(OpCodes.Ldc_I4_0) },      // Simplicity
        { typeof(nuint), static il => il.Emit(OpCodes.Ldc_I4_0) }      // Simplicity
    };

    private static Delegate? CreateSetterInternal(PropertyInfo pi, PropertyInfo tpi, bool isValueHolder, Type targetType, Type memberType)
    {
        if (isValueHolder && !pi.CanRead)
        {
            throw new ArgumentException($"Value holder is not readable. name=[{pi.Name}]", nameof(pi));
        }

        if (!tpi.CanWrite)
        {
            return null;
        }

        var isStatic = isValueHolder ? pi.GetMethod!.IsStatic : pi.SetMethod!.IsStatic;

        var dynamicMethod = new DynamicMethod(string.Empty, typeof(void), [typeof(object), targetType, memberType], true);
        var il = dynamicMethod.GetILGenerator();

        if ((memberType == typeof(object)) && tpi.PropertyType.IsValueType)
        {
            var hasValue = il.DefineLabel();

            il.Emit(OpCodes.Ldarg_2);
            il.Emit(OpCodes.Brtrue_S, hasValue);

            // null
            if (!isStatic)
            {
                il.Emit(OpCodes.Ldarg_1);
                if (!pi.DeclaringType!.IsAssignableFrom(targetType))
                {
                    il.Emit(OpCodes.Castclass, pi.DeclaringType!);
                }
            }

            if (isValueHolder)
            {
                il.EmitCallMethod(pi.GetMethod!);
            }

            var type = tpi.PropertyType.IsEnum ? tpi.PropertyType.GetEnumUnderlyingType() : tpi.PropertyType;
            if (LdcDictionary.TryGetValue(type, out var action))
            {
                action(il);
            }
            else
            {
                var local = il.DeclareLocal(tpi.PropertyType);
                il.Emit(OpCodes.Ldloca_S, local);
                il.Emit(OpCodes.Initobj, tpi.PropertyType);
                il.Emit(OpCodes.Ldloc_0);
            }

            il.EmitCallMethod(tpi.SetMethod!);

            il.Emit(OpCodes.Ret);

            // not null
            il.MarkLabel(hasValue);

            if (!isStatic)
            {
                il.Emit(OpCodes.Ldarg_1);
                if (!pi.DeclaringType!.IsAssignableFrom(targetType))
                {
                    il.Emit(OpCodes.Castclass, pi.DeclaringType!);
                }
            }

            if (isValueHolder)
            {
                il.EmitCallMethod(pi.GetMethod!);
            }

            il.Emit(OpCodes.Ldarg_2);
            il.Emit(OpCodes.Unbox_Any, tpi.PropertyType);

            il.EmitCallMethod(tpi.SetMethod!);

            il.Emit(OpCodes.Ret);
        }
        else
        {
            if (!isStatic)
            {
                il.Emit(OpCodes.Ldarg_1);
                if (!pi.DeclaringType!.IsAssignableFrom(targetType))
                {
                    il.Emit(OpCodes.Castclass, pi.DeclaringType!);
                }
            }

            if (isValueHolder)
            {
                il.EmitCallMethod(pi.GetMethod!);
            }

            il.Emit(OpCodes.Ldarg_2);
            if (memberType == typeof(object))
            {
                il.Emit(OpCodes.Castclass, tpi.PropertyType);
            }

            il.EmitCallMethod(tpi.SetMethod!);

            il.Emit(OpCodes.Ret);
        }

        var delegateType = typeof(Action<,>).MakeGenericType(targetType, memberType);
        return dynamicMethod.CreateDelegate(delegateType, null);
    }

    //--------------------------------------------------------------------------------
    // Etc
    //--------------------------------------------------------------------------------

    public Type GetExtendedPropertyType(PropertyInfo pi)
    {
        var tpi = pi.GetValueHolderProperty() ?? pi;
        return tpi.PropertyType;
    }
}
