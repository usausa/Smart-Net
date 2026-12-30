using Smart;
using Smart.AotTests;
using Smart.ComponentModel;
using Smart.IO;
using Smart.Reflection;

static void Assert(bool condition, string message)
{
    if (!condition)
    {
        Console.Error.WriteLine($"FAIL: {message}");
        Environment.Exit(1);
    }
}

Console.WriteLine("Smart AOT smoke tests starting...");

//--------------------------------------------------------------------------------
// DelegateFactory
//--------------------------------------------------------------------------------
{
    var factory = DelegateFactory.Default;
    Assert(!factory.IsCodegenRequired, "IsCodegenRequired");

    Assert(factory.CreateFactory<Entity>()().Id == 0, "CreateFactory class");
    Assert(factory.CreateFactory(typeof(Point))() is Point { X: 0, Y: 0 }, "CreateFactory struct");
    Assert(factory.CreateFactory(typeof(Counter))() is Counter { Value: 1 }, "CreateFactory struct with constructor");
    Assert(factory.CreateFactory(typeof(Item), [typeof(int), typeof(string)])([1, "a"]).Equals(new Item(1, "a")), "CreateFactory with arguments");
    Assert(factory.CreateFactory2(typeof(Item).GetConstructor([typeof(int), typeof(string)])!)(1, "a").Equals(new Item(1, "a")), "CreateFactory2");
    Assert(factory.CreateFactory<Counter>()().Value == 1, "CreateFactory<T>");
    Assert(factory.CreateFactory<int, string, Item>()(1, "a") == new Item(1, "a"), "CreateFactory<TP1, TP2, T>");
    Assert(factory.CreateArrayAllocator(typeof(Entity))(2) is Entity[] { Length: 2 }, "CreateArrayAllocator");
    Console.WriteLine("  [OK] DelegateFactory factory");
}

{
    var factory = DelegateFactory.Default;
    var entity = new Entity();

    var id = typeof(Entity).GetProperty(nameof(Entity.Id))!;
    factory.CreateSetter(id)!(entity, 1);
    Assert(factory.CreateGetter(id)!(entity) is 1, "Id");
    factory.CreateSetter(id)!(entity, null);
    Assert(entity.Id == 0, "Id null");

    var status = typeof(Entity).GetProperty(nameof(Entity.Status))!;
    factory.CreateSetter<Entity, Status>(status)!(entity, Status.Running);
    Assert(factory.CreateGetter<Entity, Status>(status)!(entity) == Status.Running, "Status");

    var count = typeof(Entity).GetProperty(nameof(Entity.Count))!;
    factory.CreateSetter(count)!(entity, 2);
    Assert(factory.CreateGetter(count)!(entity) is 2, "Count");
    Assert(entity.Count.Value == 2, "Count holder");
    Assert(factory.GetExtendedPropertyType(count) == typeof(int), "GetExtendedPropertyType");
    Console.WriteLine("  [OK] DelegateFactory accessor");
}

//--------------------------------------------------------------------------------
// PrimitiveConvert
//--------------------------------------------------------------------------------
{
    Type[] types =
    [
        typeof(byte), typeof(sbyte), typeof(char), typeof(short), typeof(ushort), typeof(int), typeof(uint),
        typeof(long), typeof(ulong), typeof(IntPtr), typeof(UIntPtr), typeof(float), typeof(double), typeof(decimal)
    ];
    var methods = types.SelectMany(_ => types, PrimitiveConvert.GetMethod).Where(static x => x is not null).ToList();
    Assert(methods.Count == types.Length * (types.Length - 1), $"GetMethod: count=[{methods.Count}]");
    Assert(PrimitiveConvert.GetMethod(typeof(byte), typeof(sbyte))?.Invoke(null, [(byte)200]) is (sbyte)-56, "ByteToSByte");
    Console.WriteLine("  [OK] PrimitiveConvert");
}

//--------------------------------------------------------------------------------
// TypeExtensions
//--------------------------------------------------------------------------------
{
    Assert(typeof(Point).GetDefaultValue() is Point { X: 0, Y: 0 }, "GetDefaultValue struct");
    Assert(typeof(int?).GetDefaultValue() is null, "GetDefaultValue nullable");
    var defaultGuid = typeof(Guid).GetDefaultValue();
    Assert((defaultGuid is Guid) && ReferenceEquals(defaultGuid, typeof(Guid).GetDefaultValue()), "GetDefaultValue shared");
    var defaultStatus = typeof(Status).GetDefaultValue();
    Assert((defaultStatus is Status.None) && ReferenceEquals(defaultStatus, typeof(Status).GetDefaultValue()), "GetDefaultValue shared enum");
    Assert(typeof(List<string>).GetCollectionElementType() == typeof(string), "GetCollectionElementType");
    Assert(typeof(NotificationValue<int>).GetValueHolderType() == typeof(IValueHolder<int>), "GetValueHolderType");
    Console.WriteLine("  [OK] TypeExtensions");
}

//--------------------------------------------------------------------------------
// Enums
//--------------------------------------------------------------------------------
{
    Assert(Enums<Status>.Values.Count == 2, "Values");
    Assert(Enums<Status>.ParseValue("Running") == Status.Running, "ParseValue");
    Assert(Enums<Status>.GetName(Status.Running) == "Running", "GetName");
    Assert(Enums.GetDescription(Status.None) == "Not started", "GetDescription");
    Console.WriteLine("  [OK] Enums");
}

//--------------------------------------------------------------------------------
// ComponentContainer
//--------------------------------------------------------------------------------
{
    var config = new ComponentConfig();
    config.Add<IService, ServiceA>();
    config.Add<IService, ServiceB>();
    config.Add<Consumer>();
    using var container = config.ToContainer();

    var expected = new Consumer([new ServiceA(), new ServiceB()]);
    Assert(container.Get<Consumer>().Services.SequenceEqual(expected.Services), "Constructor injection");
    Assert(container.GetAll<IService>().SequenceEqual(expected.Services), "GetAll");
    Console.WriteLine("  [OK] ComponentContainer");
}

//--------------------------------------------------------------------------------
// StreamExtensions
//--------------------------------------------------------------------------------
{
    using var stream = new BufferedStream(new MemoryStream([1, 2, 3]));
    Assert(stream.ReadAllBytes() is [1, 2, 3], "ReadAllBytes");
    Console.WriteLine("  [OK] StreamExtensions");
}

Console.WriteLine("All AOT smoke tests passed.");
