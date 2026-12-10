using DriverPlatform.Infrastructure.Site;
using Microsoft.Extensions.Logging.Abstractions;

namespace DriverPlatform.Tests.Content;

/// <summary>The flag file the web server checks to serve the separate maintenance page.</summary>
public sealed class MaintenanceFlagFileTests
{
    [Fact]
    public void The_file_is_there_exactly_while_maintenance_is_on()
    {
        var dir = Directory.CreateTempSubdirectory("flags-");
        try
        {
            var path = Path.Combine(dir.FullName, "maintenance");
            var flag = new MaintenanceFlagFile(path, NullLogger<MaintenanceFlagFile>.Instance);

            flag.Set(true);
            Assert.True(File.Exists(path));
            flag.Set(true);
            Assert.True(File.Exists(path));

            flag.Set(false);
            Assert.False(File.Exists(path));
            flag.Set(false);
            Assert.False(File.Exists(path));
        }
        finally
        {
            dir.Delete(true);
        }
    }

    [Fact]
    public void Without_a_path_or_a_writable_folder_nothing_breaks()
    {
        new MaintenanceFlagFile(null, NullLogger<MaintenanceFlagFile>.Instance).Set(true);
        var missing = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"), "maintenance");
        new MaintenanceFlagFile(missing, NullLogger<MaintenanceFlagFile>.Instance).Set(true);
        Assert.False(File.Exists(missing));
    }
}
