namespace Polite.Tests.Configuration;

/// <summary>
/// Runs the shared behavioral contract against the System.Text.Json implementation used by net6.0 and later targets.
/// </summary>
[TestClass]
public sealed class ModernJSONConfigurationTests : JSONConfigurationBehaviorTests
{
    protected override IConfiguration CreateConfiguration(FileInfo configPath, bool autoMonitor)
    {
        return ModernConfigurationAccessor.Create(configPath, autoMonitor);
    }
}
