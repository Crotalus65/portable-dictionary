using System.Runtime.Versioning;
using Microsoft.Win32;

namespace PortableDictionary.Services;

// The current user's Run entry is the source of truth. Copying the portable
// settings to another PC must never register the app at sign-in there.
[SupportedOSPlatform("windows")]
internal sealed class WindowsStartup(string executablePath,
    string keyPath = @"Software\Microsoft\Windows\CurrentVersion\Run")
{
    private const string ValueName = "Portable Dictionary and Thesaurus";
    private readonly string _command = $"\"{executablePath}\"";

    public bool IsEnabled()
    {
        using var key = Registry.CurrentUser.OpenSubKey(keyPath);
        return PointsHere(key);
    }

    public void SetEnabled(bool enabled)
    {
        if (enabled)
        {
            // Windows limits commands in the Run key to 260 characters.
            if (_command.Length > 260)
                throw new PathTooLongException("Move Dictionary to a shorter path and try again.");

            using var key = Registry.CurrentUser.CreateSubKey(keyPath);
            key.SetValue(ValueName, _command, RegistryValueKind.String);
        }
        else
        {
            using var key = Registry.CurrentUser.OpenSubKey(keyPath, writable: true);
            if (key is not null && PointsHere(key))
                key.DeleteValue(ValueName, throwOnMissingValue: false);
        }
    }

    private bool PointsHere(RegistryKey? key) =>
        string.Equals(key?.GetValue(ValueName, null, RegistryValueOptions.DoNotExpandEnvironmentNames) as string,
            _command, StringComparison.OrdinalIgnoreCase);
}
