namespace Smart.AotTests;

using System.ComponentModel;

using Smart.ComponentModel;

internal enum Status
{
    [Description("Not started")]
    None,
    Running
}

internal struct Point
{
    public int X { get; set; }

    public int Y { get; set; }
}

internal readonly struct Counter
{
    public int Value { get; }

    public Counter()
    {
        Value = 1;
    }
}

internal sealed class Entity
{
    public int Id { get; set; }

    public string? Name { get; set; }

    public Status Status { get; set; }

    public NotificationValue<int> Count { get; } = new();
}

internal sealed record Item(int Id, string Name);

internal interface IService;

internal sealed record ServiceA : IService;

internal sealed record ServiceB : IService;

internal sealed record Consumer(IEnumerable<IService> Services);
