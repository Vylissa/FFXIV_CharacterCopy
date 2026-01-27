// See https://aka.ms/new-console-template for more information
using FFXIV_CharacterCopy.Models;
using System.Text.Json;

public class Program
{
    /*
        ToDo:
            *.) Implement arguments
                - Selected source character.
                - Selected target character(s).
            *.) Automatic setup of Settings file.
    */

    static int Main(string[] args)
    {
        //Arguments? arguments = getArguments(args);
        //if (arguments == null) { return 1; }

        Settings? settings = GetSettings();
        if (settings == null || !settings.characters.Any() || settings.documentSettings == null || settings.pluginSettings == null) { return 1; }

        Character sourceCharacter = settings.characters.Where(a => a.isPrimary)?.FirstOrDefault();
        if (sourceCharacter == null || string.IsNullOrWhiteSpace(sourceCharacter.documentsDirectory)) { return 1; }

        List<Character> targetCharacters = settings.characters.Where(a => !a.isPrimary).ToList();
        if (targetCharacters == null || !targetCharacters.Any()) { return 1; }

        CopyDocumentSettings(settings.documentSettings, sourceCharacter.documentsDirectory, targetCharacters.Where(a => !string.IsNullOrWhiteSpace(a.documentsDirectory)).Select(a => a.documentsDirectory)?.ToList());

        CopyPluginSettings(settings.pluginSettings, sourceCharacter, targetCharacters);

        return 0;
    }

    static Settings? GetSettings()
    {
        string settingsFilePath = Path.Combine(AppContext.BaseDirectory, "Settings.json");

        if (!File.Exists(settingsFilePath))
        {
            Console.Error.WriteLine($"Settings file not found: {settingsFilePath}");
            return null;
        }

        try
        {
            string json = File.ReadAllText(settingsFilePath);

            var options = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true, // allows "Characters" vs "characters"
                ReadCommentHandling = JsonCommentHandling.Skip,
                AllowTrailingCommas = true
            };

            Settings? settings = JsonSerializer.Deserialize<Settings>(json, options);

            if (settings == null)
            {
                Console.Error.WriteLine("Failed to deserialize Settings.json (result was null).");
                return null;
            }

            NormalizeSettingsPaths(settings);

            return settings;
        }
        catch (JsonException ex)
        {
            Console.Error.WriteLine($"Settings.json is not valid JSON: {ex.Message}");
            return null;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"Failed to read Settings.json: {ex.Message}");
            return null;
        }
    }

    static void NormalizeSettingsPaths(Settings settings)
    {
        if (settings.characters != null)
        {
            foreach (var c in settings.characters)
            {
                c.documentsDirectory = ExpandPath(c.documentsDirectory);
                c.xivLauncherRoamingDirectory = ExpandPath(c.xivLauncherRoamingDirectory);
                c.xivLauncherLocalDirectory = ExpandPath(c.xivLauncherLocalDirectory);
                c.gameDirectory = ExpandPath(c.gameDirectory);
            }
        }

        if (settings.pluginSettings != null)
        {
            foreach (var p in settings.pluginSettings)
            {
                p.pluginDirectory = ExpandPath(p.pluginDirectory);
                p.pluginConfigFolder = ExpandPath(p.pluginConfigFolder);
                p.pluginConfigJson = ExpandPath(p.pluginConfigJson);
            }
        }
    }

    static string? ExpandPath(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
            return path;

        if (path.StartsWith("~"))
        {
            var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            path = Path.Combine(home, path.TrimStart('~', '\\', '/'));
        }

        return Environment.ExpandEnvironmentVariables(path);
    }

    static Arguments? GetArguments(string[] args)
    {
        if (args.Length == 0)
        {
            Console.WriteLine("No arguments found.");
            return null;
        }

        Arguments arguments = new Arguments();

        foreach (var arg in args)
        {

        }

        return arguments;
    }

    static void CopyDocumentSettings(DocumentSettings settings, string sourceCharacterDirectory, List<string?> targetCharacterDirectories, bool overwrite = true, bool backupExistingTargetFiles = true)
    {
        if (settings == null) throw new ArgumentNullException(nameof(settings));
        if (string.IsNullOrWhiteSpace(sourceCharacterDirectory))
            throw new ArgumentException("Source character directory is required.", nameof(sourceCharacterDirectory));

        if (!Directory.Exists(sourceCharacterDirectory))
            throw new DirectoryNotFoundException($"Source character directory not found: {sourceCharacterDirectory}");

        var filesToCopy = GetEnabledDocumentFiles(settings);
        if (filesToCopy.Count == 0)
        {
            Console.WriteLine("No document settings files are enabled to copy.");
            return;
        }

        foreach (var targetDirRaw in targetCharacterDirectories ?? new List<string?>())
        {
            var targetDir = targetDirRaw?.Trim();
            if (string.IsNullOrWhiteSpace(targetDir))
                continue;

            // Avoid copying onto itself
            if (Path.GetFullPath(targetDir)
                .TrimEnd(Path.DirectorySeparatorChar)
                .Equals(Path.GetFullPath(sourceCharacterDirectory).TrimEnd(Path.DirectorySeparatorChar),
                    StringComparison.OrdinalIgnoreCase))
            {
                Console.WriteLine($"Skipping target (same as source): {targetDir}");
                continue;
            }

            Directory.CreateDirectory(targetDir);

            Console.WriteLine($"Copying to target: {targetDir}");

            foreach (var fileName in filesToCopy)
            {
                var sourcePath = Path.Combine(sourceCharacterDirectory, fileName);
                var targetPath = Path.Combine(targetDir, fileName);

                if (!File.Exists(sourcePath))
                {
                    Console.WriteLine($"  - Missing in source, skipping: {fileName}");
                    continue;
                }

                try
                {
                    if (backupExistingTargetFiles && File.Exists(targetPath))
                    {
                        // Example backup: HOTBAR.DAT.bak_20251228_173501
                        var stamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
                        var backupPath = targetPath + $".bak_{stamp}";
                        File.Copy(targetPath, backupPath, overwrite: false);
                    }

                    File.Copy(sourcePath, targetPath, overwrite: overwrite);
                    Console.WriteLine($"  - Copied: {fileName}");
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"  - FAILED: {fileName} ({ex.Message})");
                }
            }
        }
    }

    static void CopyPluginSettings(List<PluginSettings> settings, Character sourceCharacter, List<Character> targetCharacters)
    {
        if (sourceCharacter == null) throw new ArgumentNullException(nameof(sourceCharacter));
        if (targetCharacters == null) throw new ArgumentNullException(nameof(targetCharacters));
        if (settings == null || settings.Count == 0) return;

        if (string.IsNullOrWhiteSpace(sourceCharacter.xivLauncherRoamingDirectory))
            throw new Exception("Source character xivLauncherRoamingDirectory is missing.");

        foreach (var targetCharacter in targetCharacters)
        {
            if (targetCharacter == null) continue;

            if (string.IsNullOrWhiteSpace(targetCharacter.xivLauncherRoamingDirectory))
                throw new Exception($"Target character xivLauncherRoamingDirectory is missing ({targetCharacter.characterId}).");
        }

        // Only enabled plugin entries
        var enabled = settings.Where(s => s != null && s.isEnabled).ToList();
        if (enabled.Count == 0)
        {
            Console.WriteLine("No plugins are enabled to copy.");
            return;
        }

        CopyPluginFileToAllTargets(
            sourceRoot: sourceCharacter.xivLauncherRoamingDirectory,
            targetCharacters: targetCharacters,
            relativePath: "dalamudConfig.json",
            description: "dalamud config json");


        foreach (var plugin in enabled)
        {
            // 1) Installation folder copy (required for enabled plugin)
            CopyPluginDirectoryToAllTargets(
                sourceRoot: sourceCharacter.xivLauncherRoamingDirectory,
                targetCharacters: targetCharacters,
                relativePath: plugin.pluginDirectory,
                description: "plugin install directory");

            // 2) Optional config folder
            if (!string.IsNullOrWhiteSpace(plugin.pluginConfigFolder))
            {
                CopyPluginDirectoryToAllTargets(
                    sourceRoot: sourceCharacter.xivLauncherRoamingDirectory,
                    targetCharacters: targetCharacters,
                    relativePath: plugin.pluginConfigFolder,
                    description: "plugin config folder");
            }

            // 3) Optional config json file
            if (!string.IsNullOrWhiteSpace(plugin.pluginConfigJson))
            {
                CopyPluginFileToAllTargets(
                    sourceRoot: sourceCharacter.xivLauncherRoamingDirectory,
                    targetCharacters: targetCharacters,
                    relativePath: plugin.pluginConfigJson,
                    description: "plugin config json");
            }
        }
    }

    static void CopyPluginDirectoryToAllTargets(string sourceRoot, List<Character> targetCharacters, string relativePath, string description, bool overwrite = true, bool backupExistingTargets = true)
    {
        if (string.IsNullOrWhiteSpace(relativePath)) return;

        string sourcePath = CombineRootAndRelative(sourceRoot, relativePath);

        if (!Directory.Exists(sourcePath))
        {
            Console.WriteLine($"Source {description} not found, skipping: {sourcePath}");
            return;
        }

        foreach (var target in targetCharacters)
        {
            string targetPath = CombineRootAndRelative(target.xivLauncherRoamingDirectory, relativePath);

            try
            {
                if (backupExistingTargets && Directory.Exists(targetPath))
                {
                    string stamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
                    string backupPath = targetPath.TrimEnd(Path.DirectorySeparatorChar) + $".bak_{stamp}";
                    // Directory.Move requires destination not to exist
                    Directory.Move(targetPath, backupPath);
                }

                CopyDirectoryRecursive(sourcePath, targetPath, overwrite);
                Console.WriteLine($"Copied {description}: {relativePath} -> {target.characterName} ({target.characterId})");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"FAILED copying {description} '{relativePath}' to {target.characterName} ({target.characterId}): {ex.Message}");
            }
        }
    }

    static void CopyPluginFileToAllTargets(string sourceRoot, List<Character> targetCharacters, string relativePath, string description, bool overwrite = true, bool backupExistingTargets = true)
    {
        if (string.IsNullOrWhiteSpace(relativePath)) return;

        string sourcePath = CombineRootAndRelative(sourceRoot, relativePath);

        if (!File.Exists(sourcePath))
        {
            Console.WriteLine($"Source {description} not found, skipping: {sourcePath}");
            return;
        }

        foreach (var target in targetCharacters)
        {
            string targetPath = CombineRootAndRelative(target.xivLauncherRoamingDirectory, relativePath);

            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(targetPath)!);

                if (backupExistingTargets && File.Exists(targetPath))
                {
                    string stamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
                    string backupPath = targetPath + $".bak_{stamp}";
                    File.Copy(targetPath, backupPath, overwrite: false);
                }

                File.Copy(sourcePath, targetPath, overwrite);
                Console.WriteLine($"Copied {description}: {relativePath} -> {target.characterName} ({target.characterId})");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"FAILED copying {description} '{relativePath}' to {target.characterName} ({target.characterId}): {ex.Message}");
            }
        }
    }

    static string CombineRootAndRelative(string root, string relativePath)
    {
        // Handles "installedPlugins/Artisan" style paths reliably on Windows.
        // Also safe if the JSON uses "\".
        string normalizedRelative = relativePath
            .Replace('/', Path.DirectorySeparatorChar)
            .Replace('\\', Path.DirectorySeparatorChar)
            .TrimStart(Path.DirectorySeparatorChar);

        return Path.Combine(root, normalizedRelative);
    }

    static void CopyDirectoryRecursive(string sourceDir, string targetDir, bool overwrite)
    {
        Directory.CreateDirectory(targetDir);

        foreach (var filePath in Directory.GetFiles(sourceDir))
        {
            string fileName = Path.GetFileName(filePath);
            string destFile = Path.Combine(targetDir, fileName);
            File.Copy(filePath, destFile, overwrite);
        }

        foreach (var dirPath in Directory.GetDirectories(sourceDir))
        {
            string dirName = Path.GetFileName(dirPath);
            string destSubDir = Path.Combine(targetDir, dirName);
            CopyDirectoryRecursive(dirPath, destSubDir, overwrite);
        }
    }

    static List<string> GetEnabledDocumentFiles(DocumentSettings s)
    {
        var files = new List<string>();

        if (s.acqEnabled) files.Add("ACQ.DAT");
        if (s.addonEnabled) files.Add("ADDON.DAT");
        if (s.commonEnabled) files.Add("COMMON.DAT");
        if (s.control0Enabled) files.Add("CONTROL0.DAT");
        if (s.control1Enabled) files.Add("CONTROL1.DAT");
        if (s.gearsetEnabled) files.Add("GEARSET.DAT");
        if (s.gsEnabled) files.Add("GS.DAT");
        if (s.hotbarEnabled) files.Add("HOTBAR.DAT");
        if (s.itemFdrEnabled) files.Add("ITEMFDR.DAT");
        if (s.itemOdrEnabled) files.Add("ITEMODR.DAT");
        if (s.keybindEnabled) files.Add("KEYBIND.DAT");
        if (s.logFltrEnabled) files.Add("LOGFLTR.DAT");
        if (s.macroEnabled) files.Add("MACRO.DAT");
        if (s.uiSaveEnabled) files.Add("UISAVE.DAT");

        return files;
    }
}