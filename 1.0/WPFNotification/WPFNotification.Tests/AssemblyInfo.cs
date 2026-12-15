using Xunit;

// NotifyBox is static, so its tests cannot run at the same time.
[assembly: CollectionBehavior(DisableTestParallelization = true)]

namespace WPFNotification.Tests
{
    /// <summary>
    /// Shares one fixture between the test classes, because WPF allows one Application per process.
    /// </summary>
    [CollectionDefinition("WPF")]
    public class WpfCollection : ICollectionFixture<WpfFixture>
    {
    }
}
