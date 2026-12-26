namespace Polite.Tests.Configuration;

/// <summary>
/// Runs the shared behavioral contract against the netstandard2.0 implementation loaded from the netstandard2.0 build of Polite.
/// </summary>
[TestClass]
public sealed class NetStandardJSONConfigurationTests : JSONConfigurationBehaviorTests
{
    protected override IConfiguration CreateConfiguration(FileInfo configPath, bool autoMonitor)
    {
        return NetStandardConfigurationAccessor.Create(configPath, autoMonitor);
    }
}
