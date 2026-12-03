using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using FmTacticalAssistant.Core;
using Microsoft.Win32.SafeHandles;

namespace FmTacticalAssistant.Reader;

// Adapted from the external Windows reader in FMSuperScout core/MemScan.Win.cs (MIT).
internal sealed class WindowsMemory : IReadMemory, IDisposable
{
    private const uint ProcessVmRead = 0x0010;
    private const uint ProcessQueryInformation = 0x0400;
    private const uint MemCommit = 0x1000;
    private const uint MemPrivate = 0x20000;
    private const uint PageGuard = 0x100;
    private const uint PageReadWrite = 0x04;
    private const uint PageWriteCopy = 0x08;

    private readonly SafeProcessHandle handle;
    internal ProcessIdentity Identity { get; }
    public ulong ModuleBase { get; }
    public ulong ModuleEnd { get; }

    private WindowsMemory(SafeProcessHandle handle, ProcessIdentity identity, ulong moduleBase, int moduleSize)
    {
        this.handle = handle;
        Identity = identity;
        ModuleBase = moduleBase;
        ModuleEnd = moduleBase + (ulong)moduleSize;
    }

    internal static (ConnectionState State, WindowsMemory? Memory) Connect()
    {
        if (!OperatingSystem.IsWindows() || RuntimeInformation.ProcessArchitecture != Architecture.X64)
            return (ConnectionState.UnsupportedPlatform, null);

        var matches = Process.GetProcessesByName("fm");
        try
        {
            if (matches.Length == 0)
                return (ConnectionState.GameClosed, null);
            if (matches.Length != 1)
                return (ConnectionState.AmbiguousClub, null);

            Process process = matches[0];
            var main = process.MainModule;
            if (main is null || !string.Equals(main.ModuleName, "fm.exe", StringComparison.OrdinalIgnoreCase))
                return (ConnectionState.UnsupportedBuild, null);
            DateTime startedAt = process.StartTime.ToUniversalTime();
            var install = new FileInfo(main.FileName).Directory;
            var common = install?.Parent;
            var steamApps = common?.Parent;
            if (install is null || common is null || steamApps is null ||
                !string.Equals(common.Name, "common", StringComparison.OrdinalIgnoreCase) ||
                !string.Equals(steamApps.Name, "steamapps", StringComparison.OrdinalIgnoreCase))
                return (ConnectionState.UnsupportedBuild, null);

            var manifest = new FileInfo(Path.Combine(steamApps.FullName, $"appmanifest_{BuildIdentity.AppId}.acf"));
            if (!manifest.Exists || manifest.Length > 256 * 1024 ||
                !BuildIdentity.MatchesSteam(File.ReadAllText(manifest.FullName), install.Name))
                return (ConnectionState.UnsupportedBuild, null);

            var plugins = process.Modules.Cast<ProcessModule>().Where(module =>
                string.Equals(module.ModuleName, "game_plugin.dll", StringComparison.OrdinalIgnoreCase)).ToArray();
            if (plugins.Length == 0)
                return (ConnectionState.Loading, null);
            if (plugins.Length != 1)
                return (ConnectionState.UnsupportedBuild, null);
            var plugin = plugins[0];
            string relative = Path.GetRelativePath(install.FullName, plugin.FileName);
            if (Path.IsPathRooted(relative) || relative == ".." ||
                relative.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal) ||
                plugin.FileVersionInfo.ProductVersion != BuildIdentity.ProductVersion ||
                plugin.ModuleMemorySize != BuildIdentity.ImageSize)
                return (ConnectionState.UnsupportedBuild, null);

            SafeProcessHandle handle = OpenProcess(ProcessVmRead | ProcessQueryInformation, false, process.Id);
            if (handle.IsInvalid)
            {
                int error = Marshal.GetLastPInvokeError();
                handle.Dispose();
                return (error == 5 ? ConnectionState.AccessDenied : ConnectionState.GameClosed, null);
            }

            var memory = new WindowsMemory(handle, new(process.Id, startedAt, (ulong)plugin.BaseAddress.ToInt64()),
                (ulong)plugin.BaseAddress.ToInt64(), plugin.ModuleMemorySize);
            bool confirmed = false;
            try
            {
                Span<byte> header = stackalloc byte[4096];
                if (!GetProcessTimes(handle, out long creation, out _, out _, out _) ||
                    creation != startedAt.ToFileTimeUtc())
                    return (ConnectionState.SessionChanged, null);
                if (!memory.Read(memory.ModuleBase, header))
                    return (ConnectionState.IncompleteRead, null);
                if (!BuildIdentity.MatchesImage(plugin.FileVersionInfo.ProductVersion, plugin.ModuleMemorySize, header))
                    return (ConnectionState.UnsupportedBuild, null);

                confirmed = true;
                return (ConnectionState.Ready, memory);
            }
            finally
            {
                if (!confirmed)
                    memory.Dispose();
            }
        }
        catch (MemoryReadException error)
        {
            return (error.State, null);
        }
        catch (Win32Exception error)
        {
            return (error.NativeErrorCode == 5 ? ConnectionState.AccessDenied : ConnectionState.IncompleteRead, null);
        }
        catch (UnauthorizedAccessException)
        {
            return (ConnectionState.AccessDenied, null);
        }
        catch (InvalidOperationException)
        {
            return (ConnectionState.GameClosed, null);
        }
        catch (IOException)
        {
            return (ConnectionState.IncompleteRead, null);
        }
        finally
        {
            foreach (var process in matches)
                process.Dispose();
        }
    }

    public unsafe bool Read(ulong address, Span<byte> destination)
    {
        if (!ReadMemory.IsAddress(address) || destination.IsEmpty ||
            !ReadMemory.IsAddress(address + (ulong)destination.Length - 1))
            return false;
        fixed (byte* buffer = destination)
        {
            if (ReadProcessMemory(handle, address, buffer, (nuint)destination.Length, out nuint count))
                return count == (nuint)destination.Length;
            if (Marshal.GetLastPInvokeError() == 5)
                throw new MemoryReadException(ConnectionState.AccessDenied);
            return false;
        }
    }

    public IEnumerable<(ulong Address, ulong Size)> Regions()
    {
        ulong address = 0x10000;
        while (ReadMemory.IsAddress(address))
        {
            if (VirtualQueryEx(handle, address, out var region, (nuint)Marshal.SizeOf<MemoryRegion>()) == 0)
            {
                // ERROR_INVALID_PARAMETER marks the end of the user address space.
                int error = Marshal.GetLastPInvokeError();
                if (error == 87)
                    yield break;
                throw new MemoryReadException(error == 5 ? ConnectionState.AccessDenied : ConnectionState.IncompleteRead);
            }

            ulong next = region.BaseAddress + region.RegionSize;
            if (next <= address)
                throw new MemoryReadException();
            if (region.State == MemCommit && region.Type == MemPrivate && (region.Protect & PageGuard) == 0 &&
                (region.Protect & 0xFF) is PageReadWrite or PageWriteCopy)
                yield return (region.BaseAddress, region.RegionSize);
            address = next;
        }
    }

    public void Dispose() => handle.Dispose();

    [StructLayout(LayoutKind.Sequential)]
    private struct MemoryRegion
    {
        internal ulong BaseAddress;
        internal ulong AllocationBase;
        internal uint AllocationProtect;
        internal uint Alignment1;
        internal ulong RegionSize;
        internal uint State;
        internal uint Protect;
        internal uint Type;
        internal uint Alignment2;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern SafeProcessHandle OpenProcess(uint access, [MarshalAs(UnmanagedType.Bool)] bool inherit, int processId);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern unsafe bool ReadProcessMemory(SafeProcessHandle process, ulong address, byte* buffer,
        nuint size, out nuint bytesRead);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern nuint VirtualQueryEx(SafeProcessHandle process, ulong address, out MemoryRegion region,
        nuint size);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetProcessTimes(SafeProcessHandle process, out long creation, out long exit,
        out long kernel, out long user);
}

internal sealed record ProcessIdentity(int Pid, DateTime StartedAt, ulong ModuleBase);
internal sealed class MemoryReadException(ConnectionState state = ConnectionState.IncompleteRead) : Exception
{
    internal ConnectionState State { get; } = state;
}
