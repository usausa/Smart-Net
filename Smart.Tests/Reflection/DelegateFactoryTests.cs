namespace Smart.Reflection;

public sealed class DelegateFactoryTests
{
    [Fact]
    public void DefaultUsesDynamicDelegateFactory()
    {
        Assert.Same(DynamicDelegateFactory.Default, DelegateFactory.Default.Factory);
        Assert.True(DelegateFactory.Default.IsCodegenRequired);
    }
}
