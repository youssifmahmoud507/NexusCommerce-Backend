using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace NexusCommerce.ArchitectureTests.Rules;

/// <summary>
/// Repository-level security hygiene checks (SEC-M01-001, -002, -003). They read files only; no database is needed.
/// Local, git-ignored files such as local.runsettings are deliberately NOT scanned for secrets.
/// </summary>
[Trait("Layer", "Architecture")]
[Trait("Module", "Foundation")]
public class RepositoryHygieneRules
{
    private static readonly string[] SkippedDirectories = { ".git", ".vs", "bin", "obj", "TestResults", "node_modules" };

    private static readonly string[] ScannedExtensions =
    {
        ".cs", ".json", ".md", ".props", ".targets", ".csproj", ".slnx", ".xml", ".yml", ".yaml", ".ps1", ".http", ".example", ".config"
    };

    /// <summary>Test-only values already used by the unit and host tests. Anything else after the key is treated as a real secret.</summary>
    private static readonly string[] AllowedValuePrefixes = { "unit-test-only-", "host-test-only-", "secret-password-" };

    // Built from two parts so that this file never matches its own pattern.
    private static readonly Regex ConnectionStringSecret =
        new("(?<![&?])\\b" + "pass" + "word=([^;\"'\\s<&]+)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    private static string RepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "NexusCommerce.slnx")))
        {
            directory = directory.Parent;
        }

        Assert.True(directory is not null, "NexusCommerce.slnx was not found above " + AppContext.BaseDirectory);
        return directory!.FullName;
    }

    private static IEnumerable<string> Files(string root, Func<string, bool> include)
    {
        var pending = new Stack<string>();
        pending.Push(root);

        while (pending.Count > 0)
        {
            var directory = pending.Pop();

            foreach (var file in Directory.EnumerateFiles(directory))
            {
                if (include(file)) yield return file;
            }

            foreach (var child in Directory.EnumerateDirectories(directory))
            {
                if (!SkippedDirectories.Contains(Path.GetFileName(child), StringComparer.OrdinalIgnoreCase))
                {
                    pending.Push(child);
                }
            }
        }
    }

    internal static IEnumerable<string> SecretsIn(string text) =>
        ConnectionStringSecret.Matches(text)
            .Select(m => m.Groups[1].Value)
            .Where(value => value != "x" && !AllowedValuePrefixes.Any(p => value.StartsWith(p, StringComparison.Ordinal)));

    // SEC-M01-001
    [Fact]
    public void GitIgnore_ExcludesRunSettings_AndKeepsOnlyTheExampleTemplate()
    {
        var lines = File.ReadAllLines(Path.Combine(RepositoryRoot(), ".gitignore")).Select(l => l.Trim()).ToList();

        Assert.Contains("*.runsettings", lines);
        Assert.Contains("!*.runsettings.example", lines);
    }

    // SEC-M01-001
    [Fact]
    public void LocalSetupGuide_NamesAnExistingRunSettingsTemplate()
    {
        var root = RepositoryRoot();

        Assert.True(File.Exists(Path.Combine(root, "local.runsettings.example")), "local.runsettings.example must exist.");
        Assert.Contains("local.runsettings.example", File.ReadAllText(Path.Combine(root, "LocalSetup.md")));
    }

    // SEC-M01-001
    [Fact]
    public void TrackedFiles_ContainNoRealConnectionStringSecrets()
    {
        var root = RepositoryRoot();
        var violations = new List<string>();

        var candidates = Files(root, f =>
            ScannedExtensions.Contains(Path.GetExtension(f), StringComparer.OrdinalIgnoreCase) &&
            !f.EndsWith(".runsettings", StringComparison.OrdinalIgnoreCase));

        foreach (var file in candidates)
        {
            // only the file name goes into the failure message, never the value
            if (SecretsIn(File.ReadAllText(file)).Any())
            {
                violations.Add(Path.GetRelativePath(root, file));
            }
        }

        Assert.True(violations.Count == 0, "Possible committed secret in: " + string.Join("; ", violations.Distinct()));
    }

    // negative control: a scanner that finds nothing would make the check above worthless
    [Fact]
    public void SecretScan_DetectsARealLookingValue_AndIgnoresPlaceholders()
    {
        var key = "Pass" + "word=";

        Assert.Single(SecretsIn("Server=db;User ID=sa;" + key + "Hunter2!;Encrypt=True"));
        Assert.Empty(SecretsIn("Server=db;" + key + "unit-test-only-1"));
        Assert.Empty(SecretsIn("Server=db;" + key + "<strong-password-1>"));
        Assert.Empty(SecretsIn("Server=db;" + key + "&lt;placeholder&gt;"));

        // URL query strings are not connection strings: tests that prove the logger drops them must not trip the scan
        Assert.Empty(SecretsIn("?token=abc&" + key + "hunter2"));
        Assert.Empty(SecretsIn("/test-api/open?" + key + "hunter2"));
    }

    // SEC-M01-003
    [Fact]
    public void EveryCentralPackageVersion_IsReferencedByAProject()
    {
        var root = RepositoryRoot();

        var declared = XDocument.Load(Path.Combine(root, "Directory.Packages.props"))
            .Descendants("PackageVersion")
            .Select(e => (string?)e.Attribute("Include"))
            .Where(name => !string.IsNullOrEmpty(name))
            .Select(name => name!)
            .ToList();

        var referenced = Files(root, f => f.EndsWith(".csproj", StringComparison.OrdinalIgnoreCase))
            .SelectMany(f => XDocument.Load(f).Descendants("PackageReference"))
            .Select(e => (string?)e.Attribute("Include"))
            .Where(name => !string.IsNullOrEmpty(name))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var unused = declared.Where(name => !referenced.Contains(name)).ToList();

        Assert.True(unused.Count == 0, "Declared in Directory.Packages.props but referenced by no project: " + string.Join(", ", unused));
    }

    // SEC-M01-013: the delivery notes must not name packages or versions that Directory.Packages.props does not pin.
    [Fact]
    public void DeliveryNotesPackageList_MatchesDirectoryPackagesProps()
    {
        var root = RepositoryRoot();
        var notes = File.ReadAllText(Path.Combine(root, "Module_01_Delivery_Notes_and_Amendment.md"));

        var start = notes.IndexOf("## 5. Packages", StringComparison.Ordinal);
        Assert.True(start >= 0, "Section '## 5. Packages' was not found in the delivery notes.");
        var end = notes.IndexOf("\n## ", start + 1, StringComparison.Ordinal);
        var section = end < 0 ? notes[start..] : notes[start..end];

        var pinned = XDocument.Load(Path.Combine(root, "Directory.Packages.props"))
            .Descendants("PackageVersion")
            .ToDictionary(
                e => (string?)e.Attribute("Include") ?? string.Empty,
                e => (string?)e.Attribute("Version") ?? string.Empty,
                StringComparer.OrdinalIgnoreCase);

        var listed = Regex.Matches(section, @"([A-Za-z][A-Za-z0-9.]+) (\d+\.\d+\.\d+)")
            .Select(m => (Name: m.Groups[1].Value, Version: m.Groups[2].Value))
            .ToList();

        Assert.NotEmpty(listed);
        var mismatches = listed
            .Where(p => !pinned.TryGetValue(p.Name, out var version) || version != p.Version)
            .Select(p => $"{p.Name} {p.Version}")
            .ToList();

        Assert.True(mismatches.Count == 0, "Delivery notes list packages that are not pinned as stated: " + string.Join(", ", mismatches));
    }

    // SEC-M01-003
    [Fact]
    public void UnapprovedMediaPackage_IsNotReferenced()
    {
        var root = RepositoryRoot();

        var offenders = Files(root, f => f.EndsWith(".csproj", StringComparison.OrdinalIgnoreCase) ||
                                         f.EndsWith("Directory.Packages.props", StringComparison.OrdinalIgnoreCase))
            .Where(f => File.ReadAllText(f).Contains("Magick.NET", StringComparison.OrdinalIgnoreCase))
            .Select(f => Path.GetRelativePath(root, f))
            .ToList();

        Assert.True(offenders.Count == 0, "Magick.NET needs owner approval and the media module: " + string.Join("; ", offenders));
    }

    // SEC-M01-002 (source-order guard; the behavioral test is in the host tests)
    [Fact]
    public void Program_RunsAuthentication_BeforeTheRateLimiter_AndTheLimiterBeforeAuthorization()
    {
        var program = File.ReadAllText(Path.Combine(RepositoryRoot(), "NexusCommerce.Api", "Program.cs"));

        var authentication = program.IndexOf("app.UseAuthentication();", StringComparison.Ordinal);
        var limiter = program.IndexOf("app.UseRateLimiter();", StringComparison.Ordinal);
        var authorization = program.IndexOf("app.UseAuthorization();", StringComparison.Ordinal);

        Assert.True(authentication >= 0 && limiter >= 0 && authorization >= 0, "Program.cs no longer contains the expected middleware calls.");
        Assert.True(authentication < limiter, "The rate limiter must run after authentication so it can see the user.");
        Assert.True(limiter < authorization, "The rate limiter should still run before authorization.");
    }
}
