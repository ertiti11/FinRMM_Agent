using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Management;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using Microsoft.Win32;
using System.Text.Json;

public class Inventory
{
    public static string GetDeviceType()
    {
        try
        {
            var searcher = new ManagementObjectSearcher("Select * from Win32_Battery");
            return searcher.Get().Count > 0 ? "laptop" : "desktop";
        }
        catch
        {
            return "unknown";
        }
    }

    public static List<Dictionary<string, string>> GetInstalledPrograms()
    {
        var programs = new List<Dictionary<string, string>>();

        string[] registryPaths = {
            @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall",
            @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall"
        };

        RegistryKey[] roots = { Registry.LocalMachine, Registry.CurrentUser };

        foreach (var root in roots)
        {
            foreach (var path in registryPaths)
            {
                using var key = root.OpenSubKey(path);
                if (key == null) continue;

                foreach (var subkeyName in key.GetSubKeyNames())
                {
                    using var subkey = key.OpenSubKey(subkeyName);
                    if (subkey == null) continue;

                    string displayName = subkey.GetValue("DisplayName") as string;
                    string displayVersion = subkey.GetValue("DisplayVersion") as string;

                    if (!string.IsNullOrEmpty(displayName))
                    {
                        programs.Add(new Dictionary<string, string> {
                            { "name", displayName },
                            { "version", displayVersion ?? "" }
                        });
                    }
                }
            }
        }

        return programs;
    }

    public static List<Dictionary<string, object>> GetDisksInfo()
    {
        var disks = new List<Dictionary<string, object>>();
        var searcher = new ManagementObjectSearcher("SELECT * FROM Win32_DiskDrive");

        var physicalDisks = new List<(string DeviceID, string Model, string Type)>();
        foreach (ManagementObject disk in searcher.Get())
        {
            string mediaType = (disk["MediaType"] ?? "").ToString();
            physicalDisks.Add((
                disk["DeviceID"]?.ToString() ?? "",
                disk["Model"]?.ToString() ?? "",
                mediaType.Contains("SSD", StringComparison.OrdinalIgnoreCase) ? "SSD" : "HDD"
            ));
        }

        foreach (DriveInfo drive in DriveInfo.GetDrives())
        {
            if (!drive.IsReady) continue;

            string type = "Unknown";
            foreach (var pd in physicalDisks)
            {
                if (drive.Name.Contains(pd.DeviceID))
                {
                    type = pd.Type;
                    break;
                }
            }

            disks.Add(new Dictionary<string, object> {
                { "mountpoint", drive.Name },
                { "fstype", drive.DriveFormat },
                { "total_gb", drive.TotalSize / (1024 * 1024 * 1024) },
                { "free_gb", drive.AvailableFreeSpace / (1024 * 1024 * 1024) },
                { "used_gb", (drive.TotalSize - drive.AvailableFreeSpace) / (1024 * 1024 * 1024) },
                { "type", type }
            });
        }

        return disks;
    }

    public static List<Dictionary<string, object>> GetGpuInfo()
    {
        var gpus = new List<Dictionary<string, object>>();
        var searcher = new ManagementObjectSearcher("SELECT * FROM Win32_VideoController");

        foreach (ManagementObject gpu in searcher.Get())
        {
            long vramBytes = Convert.ToInt64(gpu["AdapterRAM"] ?? 0);
            gpus.Add(new Dictionary<string, object> {
                { "name", gpu["Name"]?.ToString() ?? "Unknown" },
                { "driver_version", gpu["DriverVersion"]?.ToString() ?? "" },
                { "vram_mb", vramBytes / (1024 * 1024) }
            });
        }

        return gpus;
    }

    public static List<string> GetLocalIPAddresses()
    {
        return Dns.GetHostAddresses(Dns.GetHostName())
            .Where(ip => ip.AddressFamily == AddressFamily.InterNetwork)
            .Select(ip => ip.ToString())
            .ToList();
    }

    public static List<string> GetMacAddresses()
    {
        return NetworkInterface.GetAllNetworkInterfaces()
            .Where(nic => nic.OperationalStatus == OperationalStatus.Up)
            .Select(nic => nic.GetPhysicalAddress().ToString())
            .ToList();
    }

    public static List<Dictionary<string, string>> GetAntivirusInfo()
    {
        var antiviruses = new List<Dictionary<string, string>>();
        try
        {
            var searcher = new ManagementObjectSearcher(@"root\SecurityCenter2", "SELECT * FROM AntiVirusProduct");
            foreach (ManagementObject av in searcher.Get())
            {
                antiviruses.Add(new Dictionary<string, string> {
                    { "name", av["displayName"]?.ToString() ?? "Unknown" },
                    { "path", av["pathToSignedProductExe"]?.ToString() ?? "" },
                    { "state", av["productState"]?.ToString() ?? "" }
                });
            }
        }
        catch { }
        return antiviruses;
    }

    public static bool CheckPendingUpdates()
    {
        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = "powershell",
                Arguments = "-Command \"Get-WindowsUpdate -IsPending\"",
                RedirectStandardOutput = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };
            var process = Process.Start(psi);
            string output = process.StandardOutput.ReadToEnd();
            process.WaitForExit();

            return !output.Contains("No pending updates found");
        }
        catch
        {
            return false;
        }
    }

    public static ulong GetTotalRam()
    {
        try
        {
            ulong totalRam = 0;
            var searcher = new ManagementObjectSearcher("SELECT Capacity FROM Win32_PhysicalMemory");
            foreach (ManagementObject obj in searcher.Get())
            {
                totalRam += (ulong)obj["Capacity"];
            }
            return totalRam;
        }
        catch
        {
            return 0;
        }
    }

    public static Dictionary<string, object> GetInventoryJson()
    {
        var cpuInfo = new ManagementObjectSearcher("SELECT * FROM Win32_Processor").Get().Cast<ManagementObject>().FirstOrDefault();
        var osInfo = new ManagementObjectSearcher("SELECT * FROM Win32_OperatingSystem").Get().Cast<ManagementObject>().FirstOrDefault();
        ulong ramTotal = GetTotalRam();

        var inventory = new Dictionary<string, object>
        {
            { "hostname", Dns.GetHostName() },
            { "device_type", GetDeviceType() },
            { "os", osInfo?["Caption"]?.ToString() ?? Environment.OSVersion.ToString() },
            { "cpu_name", cpuInfo?["Name"]?.ToString() ?? "Unknown" },
            { "cpu_cores", Environment.ProcessorCount },
            { "ram_total", ramTotal / (1024 * 1024 * 1024) },
            { "disk", GetDisksInfo() },
            { "gpu", GetGpuInfo() },
            { "ip", GetLocalIPAddresses() },
            { "mac", GetMacAddresses() },
            { "anti_virus", GetAntivirusInfo() },
            { "pending_updates", CheckPendingUpdates() },
            { "installed_programs", GetInstalledPrograms() }
        };

        return inventory;
    }

    public static string GetInventoryAsJson()
    {
        return JsonSerializer.Serialize(GetInventoryJson(), new JsonSerializerOptions { WriteIndented = true });
    }
}
