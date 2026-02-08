using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using Microsoft.Win32;

namespace GameDownloader
{
    public class TorrentClientInfo
    {
        public string Name { get; set; } = string.Empty;
        public string ExecutablePath { get; set; } = string.Empty;
        public bool IsInstalled { get; set; }
    }

    public static class TorrentClientChecker
    {
        private static readonly string[] CommonTorrentClients = new[]
        {
            "qBittorrent",
            "uTorrent",
            "BitTorrent",
            "Deluge",
            "Transmission",
            "Vuze",
            "Tixati"
        };

        private static readonly string[] CommonInstallPaths = new[]
        {
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "..", "Local", "Programs")
        };

        public static TorrentClientInfo CheckForInstalledClients()
        {
            // Verifica no registro do Windows primeiro (mais rápido)
            var registryClient = CheckRegistry();
            if (registryClient != null && registryClient.IsInstalled)
            {
                return registryClient;
            }

            // Verifica em locais comuns de instalação
            foreach (var clientName in CommonTorrentClients)
            {
                var client = FindClientInCommonLocations(clientName);
                if (client != null && client.IsInstalled)
                {
                    return client;
                }
            }

            // Verifica em todas as unidades de disco
            foreach (var drive in DriveInfo.GetDrives().Where(d => d.IsReady && d.DriveType == DriveType.Fixed))
            {
                try
                {
                    var client = SearchInDrive(drive.Name);
                    if (client != null && client.IsInstalled)
                    {
                        return client;
                    }
                }
                catch
                {
                    // Ignora erros de acesso
                }
            }

            return new TorrentClientInfo { IsInstalled = false };
        }

        private static TorrentClientInfo? CheckRegistry()
        {
            try
            {
                // Verifica no registro do Windows
                var registryKeys = new[]
                {
                    @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall",
                    @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall"
                };

                foreach (var baseKeyPath in registryKeys)
                {
                    using (var baseKey = Registry.LocalMachine.OpenSubKey(baseKeyPath))
                    {
                        if (baseKey == null) continue;

                        foreach (var subKeyName in baseKey.GetSubKeyNames())
                        {
                            using (var subKey = baseKey.OpenSubKey(subKeyName))
                            {
                                if (subKey == null) continue;

                                var displayName = subKey.GetValue("DisplayName")?.ToString() ?? "";
                                var installLocation = subKey.GetValue("InstallLocation")?.ToString() ?? "";

                                foreach (var clientName in CommonTorrentClients)
                                {
                                    if (displayName.Contains(clientName, StringComparison.OrdinalIgnoreCase))
                                    {
                                        var exePath = FindExecutableInPath(installLocation, clientName);
                                        if (!string.IsNullOrEmpty(exePath))
                                        {
                                            return new TorrentClientInfo
                                            {
                                                Name = clientName,
                                                ExecutablePath = exePath,
                                                IsInstalled = true
                                            };
                                        }
                                    }
                                }
                            }
                        }
                    }
                }
            }
            catch
            {
                // Ignora erros de acesso ao registro
            }

            return null;
        }

        private static TorrentClientInfo? FindClientInCommonLocations(string clientName)
        {
            var executableNames = GetExecutableNames(clientName);

            foreach (var installPath in CommonInstallPaths)
            {
                if (!Directory.Exists(installPath)) continue;

                try
                {
                    var clientPath = Path.Combine(installPath, clientName);
                    if (Directory.Exists(clientPath))
                    {
                        foreach (var exeName in executableNames)
                        {
                            var exePath = Path.Combine(clientPath, exeName);
                            if (File.Exists(exePath))
                            {
                                return new TorrentClientInfo
                                {
                                    Name = clientName,
                                    ExecutablePath = exePath,
                                    IsInstalled = true
                                };
                            }
                        }
                    }

                    // Busca recursiva limitada (apenas 2 níveis)
                    var found = SearchInDirectory(installPath, clientName, executableNames, 2);
                    if (found != null)
                    {
                        return found;
                    }
                }
                catch
                {
                    // Ignora erros de acesso
                }
            }

            return null;
        }

        private static TorrentClientInfo? SearchInDrive(string driveRoot)
        {
            var searchPaths = new[]
            {
                Path.Combine(driveRoot, "Program Files"),
                Path.Combine(driveRoot, "Program Files (x86)"),
                Path.Combine(driveRoot, "Users")
            };

            foreach (var clientName in CommonTorrentClients)
            {
                var executableNames = GetExecutableNames(clientName);

                foreach (var searchPath in searchPaths)
                {
                    if (!Directory.Exists(searchPath)) continue;

                    try
                    {
                        var found = SearchInDirectory(searchPath, clientName, executableNames, 3);
                        if (found != null)
                        {
                            return found;
                        }
                    }
                    catch
                    {
                        // Ignora erros de acesso
                    }
                }
            }

            return null;
        }

        private static TorrentClientInfo? SearchInDirectory(string directory, string clientName, string[] executableNames, int maxDepth)
        {
            if (maxDepth <= 0) return null;

            try
            {
                // Verifica se o diretório contém o nome do cliente
                var dirName = Path.GetFileName(directory);
                if (dirName != null && dirName.Contains(clientName, StringComparison.OrdinalIgnoreCase))
                {
                    foreach (var exeName in executableNames)
                    {
                        var exePath = Path.Combine(directory, exeName);
                        if (File.Exists(exePath))
                        {
                            return new TorrentClientInfo
                            {
                                Name = clientName,
                                ExecutablePath = exePath,
                                IsInstalled = true
                            };
                        }
                    }
                }

                // Busca recursiva limitada
                if (maxDepth > 1)
                {
                    var subDirs = Directory.GetDirectories(directory);
                    foreach (var subDir in subDirs)
                    {
                        var found = SearchInDirectory(subDir, clientName, executableNames, maxDepth - 1);
                        if (found != null)
                        {
                            return found;
                        }
                    }
                }
            }
            catch
            {
                // Ignora erros de acesso
            }

            return null;
        }

        private static string? FindExecutableInPath(string path, string clientName)
        {
            if (string.IsNullOrEmpty(path) || !Directory.Exists(path))
            {
                return null;
            }

            var executableNames = GetExecutableNames(clientName);
            foreach (var exeName in executableNames)
            {
                var exePath = Path.Combine(path, exeName);
                if (File.Exists(exePath))
                {
                    return exePath;
                }
            }

            return null;
        }

        private static string[] GetExecutableNames(string clientName)
        {
            return clientName.ToLower() switch
            {
                "qbittorrent" => new[] { "qbittorrent.exe", "qbit.exe" },
                "utorrent" => new[] { "utorrent.exe", "uTorrent.exe" },
                "bittorrent" => new[] { "bittorrent.exe", "BitTorrent.exe" },
                "deluge" => new[] { "deluge.exe", "deluged.exe" },
                "transmission" => new[] { "transmission.exe", "transmission-qt.exe" },
                "vuze" => new[] { "Azureus.exe", "vuze.exe" },
                "tixati" => new[] { "tixati.exe" },
                _ => new[] { $"{clientName}.exe" }
            };
        }

        public static async Task InstallQBittorrentAsync()
        {
            const string downloadUrl = "https://sourceforge.net/projects/qbittorrent/files/qbittorrent-win32/qbittorrent-5.1.4/qbittorrent_5.1.4_x64_setup.exe/download";
            string installerPath = Path.Combine(Path.GetTempPath(), "qbittorrent_installer.exe");

            try
            {
                using (var httpClient = new HttpClient())
                {
                    var response = await httpClient.GetAsync(downloadUrl);
                    response.EnsureSuccessStatusCode();

                    using (var fileStream = new FileStream(installerPath, FileMode.Create))
                    {
                        await response.Content.CopyToAsync(fileStream);
                    }
                }

                var processInfo = new ProcessStartInfo
                {
                    FileName = installerPath,
                    Arguments = "/S",
                    UseShellExecute = true,
                    CreateNoWindow = true
                };

                Process.Start(processInfo);
            }
            catch (Exception ex)
            {
                throw new Exception($"Failed to download or install qBittorrent: {ex.Message}", ex);
            }
        }
    }
}
