using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;

namespace DeskNest.Services;

public static class ShortcutService
{
    public static ShortcutTarget? Resolve(string shortcutPath)
    {
        object? shell = null;
        object? shortcut = null;

        try
        {
            var shellType = Type.GetTypeFromProgID("WScript.Shell");
            if (shellType is null)
            {
                return null;
            }

            shell = Activator.CreateInstance(shellType);
            if (shell is null)
            {
                return null;
            }

            shortcut = shellType.InvokeMember(
                "CreateShortcut",
                BindingFlags.InvokeMethod,
                binder: null,
                target: shell,
                args: [shortcutPath]);
            if (shortcut is null)
            {
                return null;
            }

            var targetPath = GetStringProperty(shortcut, "TargetPath");
            if (string.IsNullOrWhiteSpace(targetPath))
            {
                return null;
            }

            return new ShortcutTarget(
                Environment.ExpandEnvironmentVariables(targetPath),
                GetStringProperty(shortcut, "Arguments") ?? string.Empty);
        }
        catch (Exception exception) when (
            exception is COMException
            or TargetInvocationException
            or MissingMemberException
            or MemberAccessException
            or ArgumentException)
        {
            return null;
        }
        finally
        {
            ReleaseComObject(shortcut);
            ReleaseComObject(shell);
        }
    }

    public static bool PointsToDirectory(string shortcutPath)
    {
        var target = Resolve(shortcutPath);
        return target is not null && Directory.Exists(target.Path);
    }

    private static string? GetStringProperty(object target, string propertyName)
    {
        return target.GetType().InvokeMember(
            propertyName,
            BindingFlags.GetProperty,
            binder: null,
            target,
            args: null) as string;
    }

    private static void ReleaseComObject(object? value)
    {
        if (value is not null && Marshal.IsComObject(value))
        {
            Marshal.FinalReleaseComObject(value);
        }
    }
}

public sealed record ShortcutTarget(string Path, string Arguments);
