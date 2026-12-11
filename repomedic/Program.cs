
using Octokit;
using repomedic.Services;
using System.Text.Json;

namespace repomedic
{
    public class RepoMedicConfig
    {
        public bool SkipReadme { get; set; } = false;
        public bool SkipLicense { get; set; } = false;
        public bool SkipGitignore { get; set; } = false;
        public bool SkipActions { get; set; } = false;
        public bool SkipContributing { get; set; } = false;
        public bool SkipDescription { get; set; } = false;
        public bool SkipSecurity { get; set; } = false;
        public bool SkipCodeOfConduct { get; set; } = false;

        public string? LicenseType { get; set; } = null;
        public string? ReadmeTemplate { get; set; } = null;

        public List<string> SearchPaths { get; set; } =
            new() { "", ".github", "docs" };

        public string ConsoleColor { get; set; } = "Cyan";
        public string CommitMessage { get; set; } = "Add license";
    }

    internal class Program
    {
        private static string achievementsPath = "achievements.txt";

        private static List<string> defaultPaths =
            new() { "", ".github", "docs" };

        private static ConsoleColor themeColor = ConsoleColor.Cyan;

        private static readonly string[] allowedReadmeTemplates =
        {
            "Basic",
            "OpenSource",
            "Professional"
        };

        private static ConsoleColor GetCustomColor(RepoMedicConfig config)
        {
            if (Enum.TryParse<ConsoleColor>(
                config.ConsoleColor,
                true,
                out var color)
                && Enum.IsDefined(typeof(ConsoleColor), color))
            {
                return color;
            }

            return ConsoleColor.Cyan;
        }

        private static void ShowBanner()
        {
            Console.ForegroundColor = themeColor;

            Console.WriteLine(@"
    ____                  __  __          __ _
   |  _ \ ___ _ __   ___ |  \/  | ___  __| (_) ___
   | |_) / _ \ '_ \ / _ \| |\/| |/ _ \/ _` | |/ __|
   |  _ <  __/ |_) | (_) | |  | |  __/ (_| | | (__
   |_| \_\___| .__/ \___/|_|  |_|\___|\__,_|_|\___|
            |_|
");

            Console.ForegroundColor = themeColor;
            Console.WriteLine("         RepoMedic v1.4.0 \"Nebula\"");

            Console.ForegroundColor = ConsoleColor.DarkGray;
            Console.WriteLine("       GitHub Repository Health Checker");
            Console.WriteLine("==============================================");

            Console.ResetColor();
        }

        private static void ShowHelp()
        {
            Console.ForegroundColor = themeColor;
            Console.WriteLine("\nRepoMedic - GitHub Repository Health Checker");
            Console.ResetColor();

            Console.WriteLine("\nUsage:");
            Console.WriteLine("  RepoMedic <owner/repo> [options]");
            Console.WriteLine("  Or enter a command directly.");

            Console.WriteLine("\nCommands:");
            Console.WriteLine("  --help, -h              Show help");
            Console.WriteLine("  --achievements, -a       Show achievements");
            Console.WriteLine("  saturn                   Secret");

            Console.WriteLine("\nOptions:");
            Console.WriteLine("  --pro                    Silent mode");
            Console.WriteLine("  --silent, --quiet        Silent mode aliases");
            Console.WriteLine("  --skip-readme            Skip README check");
            Console.WriteLine("  --skip-license           Skip LICENSE check");

            Console.WriteLine("\nExamples:");
            Console.WriteLine("  RepoMedic octocat/hello-world");
            Console.WriteLine("  RepoMedic octocat/hello-world --pro");
            Console.WriteLine("  RepoMedic octocat/hello-world --skip-license\n");
        }

        private static void ShowAchievements()
        {
            Console.ForegroundColor = themeColor;
            Console.WriteLine("\n==============================================");
            Console.WriteLine("              REPOMEDIC ACHIEVEMENTS");
            Console.WriteLine("==============================================\n");
            Console.ResetColor();

            if (!File.Exists(achievementsPath))
            {
                Console.WriteLine(
                    "No achievements yet. Go check some repos!");

                return;
            }

            string[] unlocked = File.ReadAllLines(achievementsPath);

            if (unlocked.Length == 0)
            {
                Console.WriteLine(
                    "No achievements yet. Go check some repos!");

                return;
            }

            foreach (var item in unlocked)
                Console.WriteLine($"[Unlocked] {item}");
        }

        private static void ShowEasterEgg()
        {
            Console.ForegroundColor = themeColor;

            Console.WriteLine(@"
                 .         .
            .       .         .
              .-'''''''-.
            .'           '.
           /               \
          |      NEBULA     |
          |   *  .  *  .     |
           \               /
            '.           .'
              '-.......-'
            .    *    .   *
");

            Console.ForegroundColor = themeColor;
            Console.WriteLine("  You found the Nebula.");
            Console.WriteLine("  Some things are hidden in the stars.");
            Console.WriteLine("  Keep exploring.\n");

            Console.ResetColor();
        }

        private static string? SelectLicense()
        {
            string[] licenses =
            {
                 "MIT",
                "Apache-2.0",
                "GPL-3.0",
                "BSD-3-Clause",
                "ISC"
            };

            while (true)
            {
                Console.WriteLine("\nAvailable licenses:");

                for (int i = 0; i < licenses.Length; i++)
                {
                    Console.WriteLine($"[{i + 1}] {licenses[i]}");
                }

                Console.Write("\nChoose license [1-5] (Enter to cancel): ");

                string? input = Console.ReadLine()?.Trim();

                if (string.IsNullOrWhiteSpace(input))
                    return null;

                if (int.TryParse(input, out int choice)
                    && choice >= 1
                    && choice <= licenses.Length)
                {
                    return licenses[choice - 1];
                }

                Console.WriteLine(
                    "[WARNING] Invalid selection. Please choose a number from 1 to 5.");
            }
        }

        private static string SelectReadmeTemplate()
        {
            while (true)
            {
                Console.WriteLine("\nSelect README template:");
                Console.WriteLine("[1] Basic");
                Console.WriteLine("[2] OpenSource");
                Console.WriteLine("[3] Professional");

                Console.Write("Your choice [1-3, default: 1]: ");

                string? choice = Console.ReadLine()?.Trim();

                switch (choice)
                {
                    case "":
                    case "1":
                        return "Basic";

                    case "2":
                        return "OpenSource";

                    case "3":
                        return "Professional";

                    default:
                        Console.WriteLine(
                            "[WARNING] Invalid selection. Please choose 1, 2 or 3.");
                        break;
                }
            }
        }

        private static string? ValidateReadmeTemplate(string? template)
        {
            if (string.IsNullOrWhiteSpace(template))
                return null;

            return allowedReadmeTemplates.FirstOrDefault(
                allowed => string.Equals(
                    allowed,
                    template.Trim(),
                    StringComparison.OrdinalIgnoreCase));
        }

        private static async Task<bool> FileExists(
            GitHubClient github,
            string owner,
            string repo,
            string filename,
            List<string> searchPaths)
        {
            foreach (var prefix in searchPaths)
            {
                string path = string.IsNullOrEmpty(prefix)
                    ? filename
                    : $"{prefix.TrimEnd('/')}/{filename}";

                try
                {
                    await github.Repository.Content.GetAllContents(
                        owner, repo, path);

                    return true;
                }
                catch (NotFoundException)
                {
                    continue;
                }
                catch (RateLimitExceededException)
                {
                    Console.WriteLine(
                        "Error: The limit of requests has expired!");

                    return false;
                }
            }

            return false;
        }

        private static async Task<bool> HasWorkflows(
            GitHubClient github,
            string owner,
            string repo)
        {
            try
            {
                var files = await github.Repository.Content.GetAllContents(
                    owner,
                    repo,
                    ".github/workflows");

                return files.Count > 0;
            }
            catch (NotFoundException)
            {
                return false;
            }
            catch (RateLimitExceededException)
            {
                Console.WriteLine(
                    "Error: The limit of requests has expired!");

                return false;
            }
        }

        private static void PrintResult(
            string checkName,
            bool isSuccess,
            string tip,
            bool isPro)
        {
            if (isSuccess)
            {
                if (!isPro)
                    Console.ForegroundColor = ConsoleColor.Green;

                Console.WriteLine(
                    isPro
                        ? $"[OK] {checkName}"
                        : $"[OK] {checkName} found!\n");
            }
            else
            {
                if (!isPro)
                    Console.ForegroundColor = ConsoleColor.Red;

                Console.WriteLine(
                    isPro
                        ? $"[X] {checkName}"
                        : $"[X] {checkName} not found.");

                if (!isPro)
                {
                    Console.ForegroundColor = ConsoleColor.Yellow;
                    Console.WriteLine($"    Tip: {tip}\n");
                }
            }

            Console.ResetColor();
        }

        private static void UnlockAchievement(
            string achievement,
            bool isPro)
        {
            List<string> achievements = File.Exists(achievementsPath)
                ? File.ReadAllLines(achievementsPath).ToList()
                : new List<string>();

            if (!achievements.Contains(achievement))
            {
                achievements.Add(achievement);

                File.WriteAllLines(
                    achievementsPath,
                    achievements);

                if (!isPro)
                {
                    Console.ForegroundColor = themeColor;
                    Console.WriteLine(
                        $"\n[NEW ACHIEVEMENT] {achievement}");

                    Console.ResetColor();
                }
            }
        }

        static async Task Main(string[] args)
        {
            Console.OutputEncoding = System.Text.Encoding.UTF8;

            if (args.Contains("--test-license-template"))
            {
                var licenseService = new LicenseTemplateService();

                string[] availableLicenses =
                    licenseService.GetAvailableLicenses();

                foreach (var licenseType in availableLicenses)
                {
                    bool requiresCopyrightHolder =
                        licenseService.RequiresCopyrightHolder(licenseType);

                    string? copyrightHolder =
                        requiresCopyrightHolder ? "2bytes" : null;

                    string licenseContent =
                        licenseService.GenerateLicense(
                            licenseType,
                            copyrightHolder);

                    if (string.IsNullOrWhiteSpace(licenseContent))
                    {
                        Console.WriteLine(
                            $"FAIL: Generate license: {licenseType}");
                    }
                    else
                    {
                        Console.WriteLine($"[OK] {licenseType}");
                    }
                }

                return;
            }

            bool isPro =
                args.Contains("--pro")
                || args.Contains("--silent")
                || args.Contains("--quiet");

            bool skipReadmeArg = args.Contains("--skip-readme");
            bool skipLicenceArg = args.Contains("--skip-license");

            string? startupRepo =
                args.FirstOrDefault(a => !a.StartsWith("--"));

            RepoMedicConfig config = new RepoMedicConfig();

            string configPath = ".repomedic.json";

            if (File.Exists(configPath))
            {
                try
                {
                    string jsonString = File.ReadAllText(configPath);

                    config =
                        JsonSerializer.Deserialize<RepoMedicConfig>(
                            jsonString,
                            new JsonSerializerOptions
                            {
                                PropertyNameCaseInsensitive = true
                            })
                        ?? new RepoMedicConfig();

                    config.SearchPaths ??= new List<string>(defaultPaths);

                    if (config.SearchPaths.Count == 0)
                    {
                        config.SearchPaths =
                            new List<string>(defaultPaths);
                    }

                    if (!isPro)
                    {
                        Console.ForegroundColor = ConsoleColor.DarkGray;
                        Console.WriteLine(
                            "[INFO] Loaded settings from .repomedic.json\n");

                        Console.ResetColor();
                    }
                }
                catch (JsonException)
                {
                    Console.ForegroundColor = ConsoleColor.Red;

                    Console.WriteLine(
                        "[ERROR] Invalid .repomedic.json. Using defaults.\n");

                    Console.ResetColor();

                    config = new RepoMedicConfig();
                }
            }

            themeColor = GetCustomColor(config);

            // Validate README template from configuration.
            string? configuredReadmeTemplate =
                ValidateReadmeTemplate(config.ReadmeTemplate);

            if (!string.IsNullOrWhiteSpace(config.ReadmeTemplate)
                && configuredReadmeTemplate == null)
            {
                Console.ForegroundColor = ConsoleColor.Yellow;

                Console.WriteLine(
                    $"[WARNING] Unknown README template: {config.ReadmeTemplate}");

                Console.WriteLine(
                    "[WARNING] Interactive selection will be used instead.");

                Console.ResetColor();
            }

            if (args.Contains("--help") || args.Contains("-h"))
            {
                ShowHelp();
                return;
            }

            if (args.Contains("--achievements") || args.Contains("-a"))
            {
                ShowAchievements();
                return;
            }

            while (true)
            {
                if (!isPro)
                    ShowBanner();

                string? input = startupRepo;
                startupRepo = null;

                if (string.IsNullOrWhiteSpace(input))
                {
                    Console.ForegroundColor = themeColor;
                    Console.Write("> ");
                    Console.ResetColor();

                    input = Console.ReadLine();
                }

                if (string.IsNullOrWhiteSpace(input))
                    continue;

                input = input.Trim();

                if (input == "--help" || input == "-h")
                {
                    ShowHelp();
                    continue;
                }

                if (input == "--achievements" || input == "-a")
                {
                    ShowAchievements();
                    continue;
                }

                if (input.Equals(
                    "saturn",
                    StringComparison.OrdinalIgnoreCase)
                    || input.Equals(
                    "nebula",
                    StringComparison.OrdinalIgnoreCase)
                    || input.Equals(
                    "v1.4.0",
                    StringComparison.OrdinalIgnoreCase))
                {
                    ShowEasterEgg();
                    continue;
                }

                string[] inputParts = input.Split(
                    ' ',
                    StringSplitOptions.RemoveEmptyEntries);

                if (inputParts.Contains("--pro")
                    || inputParts.Contains("--silent")
                    || inputParts.Contains("--quiet"))
                {
                    isPro = true;
                }

                if (inputParts.Contains("--skip-readme"))
                    skipReadmeArg = true;

                if (inputParts.Contains("--skip-license"))
                    skipLicenceArg = true;

                var unknownFlags = inputParts.Where(a =>
                    a.StartsWith("--")
                    && a != "--pro"
                    && a != "--silent"
                    && a != "--quiet"
                    && a != "--skip-readme"
                    && a != "--skip-license").ToList();

                if (unknownFlags.Any())
                {
                    Console.ForegroundColor = ConsoleColor.Yellow;

                    Console.WriteLine(
                        $"[WARNING] Unknown flag(s) ignored: {string.Join(", ", unknownFlags)}");

                    Console.ResetColor();
                }

                input = inputParts.FirstOrDefault(
                    a => !a.StartsWith("--"));

                if (string.IsNullOrEmpty(input))
                    continue;

                string owner = "";
                string repo = "";

                input = input.Replace(".git", "");

                string[] parts = input.Split('/');

                if (input.Contains("github.com"))
                {
                    if (parts.Length >= 2)
                    {
                        owner = parts[parts.Length - 2];
                        repo = parts[parts.Length - 1];
                    }
                }
                else if (parts.Length == 2)
                {
                    owner = parts[0];
                    repo = parts[1];
                }

                if (string.IsNullOrEmpty(owner)
                    || string.IsNullOrEmpty(repo))
                {
                    Console.ForegroundColor = ConsoleColor.Red;

                    Console.WriteLine(
                        "Error: invalid format. Use 'owner/repo' or a GitHub URL.\n");

                    Console.ResetColor();

                    if (isPro)
                        Environment.Exit(2);

                    continue;
                }

                string? token;

                if (isPro)
                {
                    token = Environment.GetEnvironmentVariable(
                        "GITHUB_TOKEN");
                }
                else
                {
                    Console.Write(
                        "\nGitHub token (Enter to skip): ");

                    token = Console.ReadLine();
                }

                bool skipReadmeInteractive = false;
                bool skipLicenceInteractive = false;

                if (!isPro)
                {
                    Console.Write(
                        "\nSkip README check? (y/n): ");

                    skipReadmeInteractive =
                        Console.ReadLine()?.ToLower() == "y";

                    Console.Write(
                        "Skip LICENSE check? (y/n): ");

                    skipLicenceInteractive =
                        Console.ReadLine()?.ToLower() == "y";
                }

                bool skipReadme =
                    skipReadmeArg
                    || skipReadmeInteractive
                    || config.SkipReadme;

                bool skipLicence =
                    skipLicenceArg
                    || skipLicenceInteractive
                    || config.SkipLicense;

                GitHubClient github =
                    string.IsNullOrEmpty(token)
                    ? new GitHubClient(
                        new ProductHeaderValue("RepoMedic"))
                    : new GitHubClient(
                        new ProductHeaderValue("RepoMedic"))
                    {
                        Credentials = new Credentials(token)
                    };

                // One AutoFixService instance for this repository.
                var autoFixService = new AutoFixService(
                    github,
                    themeColor);

                Repository repoInfo;

                try
                {
                    repoInfo = await github.Repository.Get(
                        owner,
                        repo);
                }
                catch (NotFoundException)
                {
                    Console.WriteLine(
                        "Error: Repository not found!\n");

                    if (isPro)
                        Environment.Exit(1);

                    continue;
                }
                catch (AuthorizationException)
                {
                    Console.WriteLine(
                        "Error: Invalid GitHub token.\n");

                    if (isPro)
                        Environment.Exit(1);

                    continue;
                }

                Console.ForegroundColor = ConsoleColor.DarkGray;

                Console.WriteLine(
                    $"\nChecking: {owner}/{repo}\n");

                Console.ResetColor();

                bool hasREADME = skipReadme
                    ? false
                    : await FileExists(
                        github,
                        owner,
                        repo,
                        "README.md",
                        config.SearchPaths);

                bool hasGitignore = config.SkipGitignore
                    ? false
                    : await FileExists(
                        github,
                        owner,
                        repo,
                        ".gitignore",
                        config.SearchPaths);

                bool hasLICENSE = skipLicence
                    ? false
                    : (
                        await FileExists(
                            github,
                            owner,
                            repo,
                            "LICENSE",
                            config.SearchPaths)
                        ||
                        await FileExists(
                            github,
                            owner,
                            repo,
                            "LICENSE.md",
                            config.SearchPaths)
                        ||
                        await FileExists(
                            github,
                            owner,
                            repo,
                            "LICENSE.txt",
                            config.SearchPaths)
                    );

                bool hasWorkflows = config.SkipActions
                    ? false
                    : await HasWorkflows(
                        github,
                        owner,
                        repo);

                bool hasContributing = config.SkipContributing
                    ? false
                    : await FileExists(
                        github,
                        owner,
                        repo,
                        "CONTRIBUTING.md",
                        config.SearchPaths);

                bool hasDescription = config.SkipDescription
                    ? false
                    : !string.IsNullOrEmpty(repoInfo.Description);

                bool hasSecurity = config.SkipSecurity
                    ? false
                    : await FileExists(
                        github,
                        owner,
                        repo,
                        "SECURITY.md",
                        config.SearchPaths);

                bool hasCodeOfConduct = config.SkipCodeOfConduct
                    ? false
                    : await FileExists(
                        github,
                        owner,
                        repo,
                        "CODE_OF_CONDUCT.md",
                        config.SearchPaths);

                if (!skipReadme)
                    PrintResult(
                        "README.md",
                        hasREADME,
                        "Add README.md to your repository.",
                        isPro);

                if (!config.SkipGitignore)
                    PrintResult(
                        ".gitignore",
                        hasGitignore,
                        "Add .gitignore to ignore build files.",
                        isPro);

                if (!skipLicence)
                    PrintResult(
                        "LICENSE",
                        hasLICENSE,
                        "Add a LICENSE file.",
                        isPro);

                if (!config.SkipActions)
                    PrintResult(
                        "GitHub Actions",
                        hasWorkflows,
                        "Add GitHub Actions workflows.",
                        isPro);

                if (!config.SkipContributing)
                    PrintResult(
                        "CONTRIBUTING.md",
                        hasContributing,
                        "Add contributing guidelines.",
                        isPro);

                if (!config.SkipDescription)
                    PrintResult(
                        "Repository Description",
                        hasDescription,
                        "Add a short repository description.",
                        isPro);

                if (!config.SkipSecurity)
                    PrintResult(
                        "SECURITY.md",
                        hasSecurity,
                        "Add a security policy.",
                        isPro);

                if (!config.SkipCodeOfConduct)
                    PrintResult(
                        "CODE_OF_CONDUCT.md",
                        hasCodeOfConduct,
                        "Add a code of conduct.",
                        isPro);

                int passed = 0;
                int total = 0;

                if (!skipReadme)
                {
                    total++;
                    if (hasREADME) passed++;
                }

                if (!config.SkipGitignore)
                {
                    total++;
                    if (hasGitignore) passed++;
                }

                if (!skipLicence)
                {
                    total++;
                    if (hasLICENSE) passed++;
                }

                if (!config.SkipActions)
                {
                    total++;
                    if (hasWorkflows) passed++;
                }

                if (!config.SkipContributing)
                {
                    total++;
                    if (hasContributing) passed++;
                }

                if (!config.SkipDescription)
                {
                    total++;
                    if (hasDescription) passed++;
                }

                if (!config.SkipSecurity)
                {
                    total++;
                    if (hasSecurity) passed++;
                }

                if (!config.SkipCodeOfConduct)
                {
                    total++;
                    if (hasCodeOfConduct) passed++;
                }

                int score = total == 0
                    ? 100
                    : (passed * 100) / total;

                if (!isPro)
                {
                    if (score >= 75)
                        Console.ForegroundColor = ConsoleColor.Green;
                    else if (score >= 50)
                        Console.ForegroundColor = ConsoleColor.Yellow;
                    else
                        Console.ForegroundColor = ConsoleColor.Red;

                    Console.WriteLine(
                        $"\nYour score: {score}/100");

                    Console.ResetColor();

                    if (score == 100)
                    {
                        Console.ForegroundColor = ConsoleColor.Green;

                        Console.WriteLine(
                            "PERFECT! Your repository is in ideal health!");
                    }
                    else if (score >= 50)
                    {
                        Console.ForegroundColor = ConsoleColor.Yellow;

                        Console.WriteLine(
                            "Not bad, but your repo needs a little checkup.");
                    }
                    else
                    {
                        Console.ForegroundColor = ConsoleColor.Red;

                        Console.WriteLine(
                            "Ouch... Your repository is sick. Let's fix it!");
                    }

                    Console.ResetColor();
                }
                else
                {
                    if (score == 100)
                        Console.WriteLine(
                            $"Score: {score}/100\n[SYSTEM] Perfect health detected.");
                    else if (score < 50)
                        Console.WriteLine(
                            $"Score: {score}/100\n[SYSTEM] Critical failure.");
                    else
                        Console.WriteLine(
                            $"Score: {score}/100");
                }

                if (score == 100)
                    UnlockAchievement("Perfect Health", isPro);

                if (total == 0)
                    UnlockAchievement("Ghost Repo", isPro);
                else if (
                    skipReadme
                    || skipLicence
                    || config.SkipGitignore
                    || config.SkipActions
                    || config.SkipContributing
                    || config.SkipSecurity
                    || config.SkipCodeOfConduct)
                {
                    UnlockAchievement("Selective Surgeon", isPro);
                }

                // AUTO-FIX: Create README.
                if (!isPro && !skipReadme && !hasREADME)
                {
                    Console.WriteLine(
                        "\n[Auto-fix] README is missing!");

                    string readmeTemplate =
                        configuredReadmeTemplate
                        ?? SelectReadmeTemplate();

                    if (configuredReadmeTemplate != null)
                    {
                        Console.WriteLine(
                            $"[Auto-fix] Using configured README template: {readmeTemplate}");
                    }

                    await autoFixService.CreateReadmeAsync(
                        owner,
                        repo,
                        config.SearchPaths.ToArray(),
                        "Add README",
                        readmeTemplate);
                }

                // AUTO-FIX: Create selected LICENSE.
                if (!isPro && !skipLicence && !hasLICENSE)
                {
                    Console.WriteLine(
                        "\n[Auto-fix] LICENSE is missing!");

                    string? selectedLicense = config.LicenseType;

                    if (string.IsNullOrWhiteSpace(selectedLicense))
                    {
                        selectedLicense = SelectLicense();
                    }
                    else
                    {
                        Console.WriteLine(
                            $"[Auto-fix] Using configured license: {selectedLicense}");
                    }

                    if (selectedLicense == null)
                    {
                        Console.WriteLine(
                            "[Auto-fix] Operation cancelled.");
                    }
                    else
                    {
                        try
                        {
                            var licenseService =
                                new LicenseTemplateService();

                            string? copyrightHolder = null;

                            if (licenseService.RequiresCopyrightHolder(
                                selectedLicense))
                            {
                                Console.Write("\nCopyright holder: ");

                                copyrightHolder = Console.ReadLine();

                                if (string.IsNullOrWhiteSpace(copyrightHolder))
                                {
                                    Console.WriteLine(
                                        "[Auto-fix] Copyright holder is empty. Operation cancelled.");
                                }
                                else
                                {
                                    await autoFixService.CreateLicenseAsync(
                                        owner,
                                        repo,
                                        selectedLicense,
                                        copyrightHolder,
                                        config.SearchPaths.ToArray(),
                                        config.CommitMessage);
                                }
                            }
                            else
                            {
                                await autoFixService.CreateLicenseAsync(
                                    owner,
                                    repo,
                                    selectedLicense,
                                    null,
                                    config.SearchPaths.ToArray(),
                                    config.CommitMessage);
                            }
                        }
                        catch (Exception ex)
                        {
                            Console.WriteLine(
                                $"[Auto-fix error] {ex.Message}");
                        }
                    }
                }

                if (isPro)
                {
                    UnlockAchievement("Silent Assassin", true);

                    Environment.Exit(
                        score < 50 ? 1 : 0);
                }

                Console.WriteLine(
                    "\nPress Enter to check another repository.");

                Console.ReadLine();
                Console.Clear();
            }
        }
    }
}
