using System.Runtime.Versioning;
using Microsoft.Win32;
using PortableDictionary.Services;
using Xunit;

namespace Dictionary.Tests;

[SupportedOSPlatform("windows")]
public sealed class WindowsStartupTests
{
    private sealed class RegistryFactAttribute : FactAttribute
    {
        public RegistryFactAttribute()
        {
            if (!OperatingSystem.IsWindows()) Skip = "Requires the Windows registry.";
        }
    }

    [RegistryFact]
    public void StartupRegistrationFollowsTheChosenCopyAndPreservesOtherEntries()
    {
        var keyPath = $@"Software\PortableDictionaryTest-{Guid.NewGuid():N}";
        const string firstPath = @"C:\My portable apps\Dictionary.exe";
        var first = new WindowsStartup(firstPath, keyPath);
        var second = new WindowsStartup(@"D:\Updated copy\Dictionary.exe", keyPath);
        try
        {
            Assert.False(first.IsEnabled());
            Assert.Null(Registry.CurrentUser.OpenSubKey(keyPath));
            using var key = Registry.CurrentUser.CreateSubKey(keyPath);
            key.SetValue("Unrelated", "Keep");
            first.SetEnabled(true);
            Assert.True(first.IsEnabled());
            Assert.False(second.IsEnabled());
            var name = Assert.Single(key.GetValueNames(), n => n != "Unrelated");
            Assert.Equal($"\"{firstPath}\"", key.GetValue(name));

            second.SetEnabled(true);
            Assert.False(first.IsEnabled());
            first.SetEnabled(false);
            Assert.True(second.IsEnabled());
            second.SetEnabled(false);
            Assert.False(second.IsEnabled());
            Assert.Equal("Unrelated", Assert.Single(key.GetValueNames()));
            Assert.Equal("Keep", key.GetValue("Unrelated"));
        }
        finally
        {
            Registry.CurrentUser.DeleteSubKeyTree(keyPath, throwOnMissingSubKey: false);
        }
    }
}
