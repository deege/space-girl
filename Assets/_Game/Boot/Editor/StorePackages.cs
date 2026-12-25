using System;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace SpaceGirl.Editor
{
    /// <summary>Stages local SteamPipe scripts and itch.io downloads from the same clean players.</summary>
    internal static class StorePackages
    {
        /// <summary>Refreshes Steam IDs and paths without rebuilding or advancing the version.</summary>
        [MenuItem("Build/Steam/Prepare Latest Full")]
        public static void PrepareFull() => Refresh("Full");

        /// <summary>Refreshes the separate demo application and depot mappings.</summary>
        [MenuItem("Build/Steam/Prepare Latest Demo")]
        public static void PrepareDemo() => Refresh("Demo");

        /// <summary>Uses only the last completed pair, ignoring newer single-platform builds.</summary>
        private static void Refresh(string variant)
        {
            string root = Path.GetFullPath(Path.Combine("Builds", variant));
            string version = File.ReadAllText(Path.Combine(root, "latest.txt")).Trim();
            if (!Version.TryParse(version, out _)) throw new InvalidDataException("Invalid latest build version.");
            string folder = Path.Combine(root, "v" + version);
            WriteSteam(folder, folder, variant, version);
        }

        /// <summary>Creates two independent ZIPs, preserving bundle permissions and symlinks on macOS.</summary>
        internal static void Prepare(string work, string destination, string variant, string version)
        {
            WriteSteam(work, destination, variant, version);
            string itch = Directory.CreateDirectory(Path.Combine(work, "Itch")).FullName;
            string prefix = Path.Combine(itch, $"UltravioletChrome-{variant}-v{version}-");
            ZipFile.CreateFromDirectory(Path.Combine(work, "Windows"), prefix + "Windows.zip");
            Run("/usr/bin/ditto", $"-c -k --norsrc --noextattr \"{Path.Combine(work, "Mac")}\" \"{prefix}Mac.zip\"");
        }

        /// <summary>Shortens the Apple launcher label while keeping the full product name for save paths.</summary>
        internal static void SetAppleDisplayName(string plist) =>
            Run("/usr/bin/plutil", $"-replace CFBundleDisplayName -string \"UV Chrome\" \"{plist}\"");

        /// <summary>Advertise the game's own localization tables to Apple without duplicating them in .lproj folders.</summary>
        internal static void SetAppleLocalizations(string plist)
        {
            string languages = string.Concat(GameText.Supported.Select(tag => $"<string>{tag}</string>"));
            Run("/usr/bin/plutil", $"-replace CFBundleLocalizations -xml \"<array>{languages}</array>\" \"{plist}\"");
        }

        /// <summary>Re-signs the combined Intel and ARM libraries locally and verifies the finished bundle.</summary>
        internal static void SignMac(string app, int buildNumber)
        {
            SetAppleLocalizations(Path.Combine(app, "Contents", "Info.plist"));
            if (Path.GetFileName(app) == "UltravioletChrome.app")
                SetAppleDisplayName(Path.Combine(app, "Contents", "Info.plist"));
            Run("/usr/bin/plutil", $"-replace CFBundleVersion -string {buildNumber} \"{app}/Contents/Info.plist\"");
            Run("/usr/bin/codesign", $"--force --deep --sign - --timestamp=none \"{app}\"");
            Run("/usr/bin/codesign", $"--verify --deep --strict \"{app}\"");
        }

        /// <summary>Fails the build before promotion if a macOS packaging step fails.</summary>
        private static void Run(string tool, string arguments)
        {
            var start = new System.Diagnostics.ProcessStartInfo(tool, arguments) { UseShellExecute = false };
            using var process = System.Diagnostics.Process.Start(start);
            process.WaitForExit();
            if (process.ExitCode != 0) throw new IOException($"{tool} failed with exit code {process.ExitCode}.");
        }

        /// <summary>Accepts an app ID and two different depot IDs, or emits clearly marked templates.</summary>
        internal static (string app, string windows, string mac) SteamIds(string configuration)
        {
            if (configuration == null) return ("APP_ID", "WINDOWS_DEPOT_ID", "MAC_DEPOT_ID");
            string[] ids = configuration.Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
            if (ids.Length != 3 || ids[1] == ids[2] || Array.Exists(ids, value => value[0] == '0' ||
                !uint.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out _)))
                throw new InvalidDataException("Expected a Steam app ID followed by distinct Windows and Mac depot IDs.");
            return (ids[0], ids[1], ids[2]);
        }

        /// <summary>Points SteamPipe at the final versioned players only, excluding archives and receipts.</summary>
        private static void WriteSteam(string work, string destination, string variant, string version)
        {
            Directory.CreateDirectory(Path.Combine("Builds", "Steam"));
            string config = Path.Combine("Builds", "Steam", variant + ".txt");
            string settings = File.Exists(config) ? File.ReadAllText(config) : null;
            WriteScripts(work, destination, variant, version, settings);
            Debug.Log(settings == null ? $"Steam templates created. Set IDs in {config} and run Prepare Latest {variant}."
                : $"Steam scripts prepared for {variant} {version}.");
        }

        /// <summary>Generates the app script and its two depot definitions without contacting Steam.</summary>
        internal static void WriteScripts(string work, string destination, string variant, string version, string settings)
        {
            var ids = SteamIds(settings);
            string suffix = settings == null ? ".template" : "";
            if (!Directory.Exists(Path.Combine(work, "Windows")) || !Directory.Exists(Path.Combine(work, "Mac")))
                throw new DirectoryNotFoundException("Steam requires both players from a completed Build All.");
            string launcher = variant == "Demo" ? "UltravioletChromeDemo" : "UltravioletChrome";
            if (!File.Exists(Path.Combine(work, "Windows", launcher + ".exe")) ||
                !Directory.Exists(Path.Combine(work, "Mac", launcher + ".app")))
                throw new InvalidDataException($"Missing or mismatched {variant} players.");
            ValidateContents(Path.Combine(work, "Windows"));
            ValidateContents(Path.Combine(work, "Mac"));
            string folder = Directory.CreateDirectory(Path.Combine(work, "Steam")).FullName;
            string root = destination.Replace('\\', '/').Replace("\"", "\\\"");
            File.WriteAllText(Path.Combine(folder, "app_build.vdf" + suffix),
                $"\"AppBuild\"\n{{\n    \"AppID\" \"{ids.app}\"\n    \"Desc\" \"Ultraviolet Chrome {variant} {version}\"\n" +
                $"    \"ContentRoot\" \"{root}\"\n    \"BuildOutput\" \"{root}/Steam/output\"\n" +
                $"    \"Depots\"\n    {{\n        \"{ids.windows}\" \"depot_windows.vdf\"\n" +
                $"        \"{ids.mac}\" \"depot_mac.vdf\"\n    }}\n}}\n");
            WriteDepot(folder, "windows", suffix, ids.windows, root + "/Windows");
            WriteDepot(folder, "mac", suffix, ids.mac, root + "/Mac");
        }

        /// <summary>Reject loose development files before recursively mapping or archiving either installation.</summary>
        private static void ValidateContents(string player)
        {
            foreach (string path in Directory.EnumerateFileSystemEntries(player, "*", SearchOption.AllDirectories))
            {
                string name = Path.GetFileName(path);
                if (name.EndsWith("_DoNotShip", StringComparison.OrdinalIgnoreCase) ||
                    name.EndsWith("_ButDontShipItWithYourGame", StringComparison.OrdinalIgnoreCase) ||
                    name.Equals("steam_appid.txt", StringComparison.OrdinalIgnoreCase) ||
                    name.Equals("SpaceGirl.PlayModeTests.dll", StringComparison.OrdinalIgnoreCase) ||
                    name.Equals("SpaceGirl.EditorTests.dll", StringComparison.OrdinalIgnoreCase) ||
                    name == ".DS_Store" || Path.GetExtension(name).ToLowerInvariant() is
                        ".pdb" or ".dsym" or ".log" or ".cs" or ".csproj" or ".meta" or ".unity" or ".zip" or ".vdf")
                    throw new InvalidDataException($"Remove the non-player file or directory before packaging: {path}");
            }
        }

        /// <summary>Maps a single platform's installation directory recursively to the depot root.</summary>
        private static void WriteDepot(string folder, string platform, string suffix, string id, string root)
        {
            File.WriteAllText(Path.Combine(folder, "depot_" + platform + ".vdf" + suffix),
                $"\"DepotBuild\"\n{{\n    \"DepotID\" \"{id}\"\n    \"ContentRoot\" \"{root}\"\n" +
                "    \"FileMapping\"\n    {\n        \"LocalPath\" \"*\"\n        \"DepotPath\" \".\"\n" +
                "        \"Recursive\" \"1\"\n    }\n}\n");
        }
    }
}
