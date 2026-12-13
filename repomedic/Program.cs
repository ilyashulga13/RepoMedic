
using repomedic.Models;
using Octokit;
using repomedic.Services;
using System.Text;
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
        public string? CommitMessage { get; set; } = null;
    }

    internal class Program
    {
        private const string AppVersion = "1.5.0";
        private const string AppCodename = "Quasar";

        private static readonly string ConfigPath = ".repomedic.json";
        private static readonly string AchievementsPath = "achievements.txt";

        private static readonly string[] ReadmeTemplates =
        {
            "Basic",
            "OpenSource",
            "Professional"
        };

        private static readonly List<string> DefaultPaths =
            new() { "", ".github", "docs" };

        private static RepoMedicConfig config = new();
        private static ConsoleColor themeColor = ConsoleColor.Cyan;

        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            WriteIndented = true,
            PropertyNameCaseInsensitive = true
        };

        private static readonly JsonSerializerOptions OutputJsonOptions = new()
        {
            WriteIndented = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };

        // ==========================================
        // MAIN
        // ==========================================

        private static async Task Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;

            bool jsonOutput = args.Contains("--json");

            LoadConfig(!jsonOutput);
            themeColor = GetCustomColor(config);

            if (args.Contains("--test-license-template"))
            {
                TestLicenseTemplates();
                return;
            }

            if (args.Contains("--test-readme-template"))
            {
                TestReadmeTemplates();
                return;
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

            if (args.Length == 1 && IsEasterEgg(args[0]))
            {
                ShowEasterEgg(args[0]);
                return;
            }

            string? repositoryArgument = args.FirstOrDefault(
                argument => !argument.StartsWith("--"));

            if (!string.IsNullOrWhiteSpace(repositoryArgument))
            {
                bool isPro =
                    args.Contains("--pro")
                    || args.Contains("--silent")
                    || args.Contains("--quiet");

                bool skipReadme = args.Contains("--skip-readme");
                bool skipLicense = args.Contains("--skip-license");

                if (!TryParseRepository(
                    repositoryArgument,
                    out string owner,
                    out string repo))
                {
                    if (jsonOutput)
                        WriteJsonError(
                            "Invalid repository format. Use owner/repo or a GitHub URL.");
                    else
                        WriteError(
                            "Invalid repository format. Use owner/repo or a GitHub URL.");

                    return;
                }

                // JSON mode never asks interactive questions.
                string? token = jsonOutput || isPro
                    ? Environment.GetEnvironmentVariable("GITHUB_TOKEN")
                    : AskForToken();

                try
                {
                    RepoCheckResult? result = await CheckRepositoryAsync(
                        owner,
                        repo,
                        token,
                        isPro,
                        skipReadme,
                        skipLicense,
                        !jsonOutput,
                        jsonOutput);

                    if (jsonOutput && result != null)
                    {
                        Console.WriteLine(
                            JsonSerializer.Serialize(
                                result,
                                OutputJsonOptions));
                    }
                }
                catch (ApiException ex)
                {
                    if (jsonOutput)
                        WriteJsonError($"GitHub API error: {ex.Message}");
                    else
                        WriteError($"GitHub API error: {ex.Message}");
                }
                catch (HttpRequestException ex)
                {
                    if (jsonOutput)
                        WriteJsonError($"Network error: {ex.Message}");
                    else
                        WriteError($"Network error: {ex.Message}");
                }
                catch (Exception ex)
                {
                    if (jsonOutput)
                        WriteJsonError($"Unexpected error: {ex.Message}");
                    else
                        WriteError($"Unexpected error: {ex.Message}");
                }

                return;
            }

            if (jsonOutput)
            {
                WriteJsonError(
                    "A repository argument is required. Usage: repomedic owner/repo --json");

                return;
            }

            await MainMenuAsync();
        }

        // ==========================================
        // JSON OUTPUT
        // ==========================================

        private static void WriteJsonError(string message)
        {
            var error = new
            {
                error = message
            };

            Console.WriteLine(
                JsonSerializer.Serialize(
                    error,
                    OutputJsonOptions));
        }

        // ==========================================
        // CONFIGURATION
        // ==========================================

        private static void LoadConfig(bool showMessages = true)
        {
            if (!File.Exists(ConfigPath))
                return;

            try
            {
                string json = File.ReadAllText(ConfigPath);

                config = JsonSerializer.Deserialize<RepoMedicConfig>(
                    json,
                    JsonOptions) ?? new RepoMedicConfig();

                config.SearchPaths ??= new List<string>(DefaultPaths);

                if (config.SearchPaths.Count == 0)
                    config.SearchPaths = new List<string>(DefaultPaths);

                if (showMessages)
                {
                    Console.WriteLine(
                        "[INFO] Settings loaded from .repomedic.json");
                }
            }
            catch (JsonException)
            {
                if (showMessages)
                {
                    WriteWarning(
                        "Invalid .repomedic.json. Default settings will be used.");
                }

                config = new RepoMedicConfig();
            }
            catch (IOException ex)
            {
                if (showMessages)
                {
                    WriteWarning(
                        $"Could not read configuration: {ex.Message}");
                }

                config = new RepoMedicConfig();
            }
        }

        private static void SaveConfig()
        {
            try
            {
                string json = JsonSerializer.Serialize(
                    config,
                    JsonOptions);

                File.WriteAllText(ConfigPath, json);

                WriteSuccess("Settings saved.");
            }
            catch (IOException ex)
            {
                WriteError($"Could not save settings: {ex.Message}");
            }
        }

        private static ConsoleColor GetCustomColor(RepoMedicConfig settings)
        {
            if (Enum.TryParse<ConsoleColor>(
                    settings.ConsoleColor,
                    true,
                    out ConsoleColor color)
                && Enum.IsDefined(typeof(ConsoleColor), color))
            {
                return color;
            }

            return ConsoleColor.Cyan;
        }

        // ==========================================
        // USER INTERFACE
        // ==========================================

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

            Console.WriteLine("             ✦ QUASAR ✦");

            Console.ForegroundColor = ConsoleColor.DarkGray;
            Console.WriteLine("       GitHub Repository Health Checker");
            Console.WriteLine($"       Version {AppVersion} | Development Build");

            Console.ForegroundColor = themeColor;
            Console.WriteLine("================================================");

            Console.ResetColor();
        }

        private static void ShowMainMenu()
        {
            Console.ForegroundColor = themeColor;
            Console.WriteLine("\n                    MAIN MENU");
            Console.WriteLine("================================================");
            Console.ResetColor();

            Console.WriteLine("  [1]  Check repository");
            Console.WriteLine("  [2]  Repository diagnostics");
            Console.WriteLine("  [3]  Auto-fix center");
            Console.WriteLine("  [4]  Achievements");
            Console.WriteLine("  [5]  Settings");
            Console.WriteLine("  [6]  About RepoMedic");
            Console.WriteLine("  [7]  Secret room");
            Console.WriteLine("  [0]  Exit");

            Console.ForegroundColor = themeColor;
            Console.WriteLine("================================================");
            Console.Write("Select an option: ");
            Console.ResetColor();
        }

        private static async Task MainMenuAsync()
        {
            while (true)
            {
                Console.Clear();
                ShowBanner();
                ShowMainMenu();

                string? choice = Console.ReadLine()?.Trim();

                switch (choice)
                {
                    case "1":
                        await StartRepositoryCheckAsync(true);
                        break;

                    case "2":
                        await StartRepositoryCheckAsync(false);
                        break;

                    case "3":
                        await AutoFixCenterAsync();
                        break;

                    case "4":
                        ShowAchievements();
                        break;

                    case "5":
                        SettingsMenu();
                        break;

                    case "6":
                        ShowAbout();
                        break;

                    case "7":
                        SecretRoom();
                        break;

                    case "0":
                        Console.WriteLine("\nThanks for using RepoMedic!");
                        return;

                    default:
                        WriteWarning("Unknown option. Please try again.");
                        break;
                }

                if (choice != "0")
                    WaitForEnter();
            }
        }

        private static void ShowHelp()
        {
            Console.ForegroundColor = themeColor;
            Console.WriteLine("\nRepoMedic - GitHub Repository Health Checker");
            Console.ResetColor();

            Console.WriteLine("\nInteractive mode:");
            Console.WriteLine("  repomedic");
            Console.WriteLine("  Opens the main menu.");

            Console.WriteLine("\nDirect commands:");
            Console.WriteLine("  repomedic owner/repo");
            Console.WriteLine("  repomedic owner/repo --pro");
            Console.WriteLine("  repomedic owner/repo --skip-readme");
            Console.WriteLine("  repomedic owner/repo --skip-license");
            Console.WriteLine("  repomedic owner/repo --json");

            Console.WriteLine("\nOther commands:");
            Console.WriteLine("  --help, -h");
            Console.WriteLine("  --achievements, -a");
            Console.WriteLine("  --pro, --silent, --quiet");
            Console.WriteLine("  --json");
            Console.WriteLine("  --test-license-template");
            Console.WriteLine("  --test-readme-template");

            Console.WriteLine("\nEaster Eggs:");
            Console.WriteLine("  saturn");
            Console.WriteLine("  nebula");
            Console.WriteLine("  quasar");
        }

        private static void ShowAbout()
        {
            Console.ForegroundColor = themeColor;

            Console.WriteLine("\n================================================");
            Console.WriteLine("                 ABOUT REPOMEDIC");
            Console.WriteLine("================================================");

            Console.ResetColor();

            Console.WriteLine("Name:        RepoMedic");
            Console.WriteLine($"Codename:    {AppCodename}");
            Console.WriteLine($"Version:     {AppVersion} (development)");
            Console.WriteLine("Platform:    .NET 8");
            Console.WriteLine("API:         GitHub API");
            Console.WriteLine("Purpose:     GitHub repository health checker");

            Console.WriteLine("\nRepoMedic helps developers identify");
            Console.WriteLine("missing files and improve repository readiness.");
        }

        // ==========================================
        // REPOSITORY INPUT
        // ==========================================

        private static async Task StartRepositoryCheckAsync(bool enableAutoFix)
        {
            Console.Write("\nGitHub repository (owner/repo): ");

            string? input = Console.ReadLine()?.Trim();

            if (string.IsNullOrWhiteSpace(input))
            {
                WriteWarning("Repository was not provided.");
                return;
            }

            if (!TryParseRepository(input, out string owner, out string repo))
            {
                WriteError(
                    "Invalid format. Use owner/repo or a GitHub URL.");

                return;
            }

            string? token = AskForToken();

            await CheckRepositoryAsync(
                owner,
                repo,
                token,
                false,
                false,
                false,
                enableAutoFix);
        }

        private static string? AskForToken()
        {
            string? environmentToken =
                Environment.GetEnvironmentVariable("GITHUB_TOKEN");

            if (!string.IsNullOrWhiteSpace(environmentToken))
            {
                Console.WriteLine("[INFO] GitHub token loaded from environment.");
                return environmentToken.Trim();
            }

            Console.Write("\nGitHub token (Enter to skip): ");

            return Console.ReadLine()?.Trim();
        }

        private static bool TryParseRepository(
            string input,
            out string owner,
            out string repo)
        {
            owner = "";
            repo = "";

            string value = input.Trim();

            if (Uri.TryCreate(value, UriKind.Absolute, out Uri? uri)
                && uri.Host.Equals(
                    "github.com",
                    StringComparison.OrdinalIgnoreCase))
            {
                string[] segments = uri.AbsolutePath
                    .Split('/', StringSplitOptions.RemoveEmptyEntries);

                if (segments.Length != 2)
                    return false;

                owner = segments[0];
                repo = segments[1];
            }
            else
            {
                value = value
                    .Replace(".git", "", StringComparison.OrdinalIgnoreCase)
                    .Trim('/');

                string[] parts = value.Split(
                    '/',
                    StringSplitOptions.RemoveEmptyEntries);

                if (parts.Length != 2)
                    return false;

                owner = parts[0];
                repo = parts[1];
            }

            repo = repo.Replace(
                ".git",
                "",
                StringComparison.OrdinalIgnoreCase);

            return !string.IsNullOrWhiteSpace(owner)
                && !string.IsNullOrWhiteSpace(repo);
        }

        private static GitHubClient CreateGitHubClient(string? token)
        {
            var client = new GitHubClient(
                new ProductHeaderValue("RepoMedic"));

            if (!string.IsNullOrWhiteSpace(token))
                client.Credentials = new Credentials(token);

            return client;
        }

        // ==========================================
        // REPOSITORY CHECK
        // ==========================================

        private static async Task<RepoCheckResult?> CheckRepositoryAsync(
            string owner,
            string repo,
            string? token,
            bool isPro,
            bool skipReadmeArgument,
            bool skipLicenseArgument,
            bool enableAutoFix,
            bool jsonOutput = false)
        {
            bool skipReadme = skipReadmeArgument || config.SkipReadme;
            bool skipLicense = skipLicenseArgument || config.SkipLicense;

            GitHubClient github = CreateGitHubClient(token);

            Repository repository;

            try
            {
                repository = await github.Repository.Get(owner, repo);
            }
            catch (NotFoundException ex)
            {
                PrintGitHubApiError(404, ex.Message, jsonOutput);
                return null;
            }
            catch (AuthorizationException ex)
            {
                PrintGitHubApiError(401, ex.Message, jsonOutput);
                return null;
            }
            catch (RateLimitExceededException ex)
            {
                PrintGitHubApiError(403, ex.Message, jsonOutput);
                return null;
            }
            catch (ApiException ex)
            {
                PrintGitHubApiError(
                    (int)ex.StatusCode,
                    ex.Message,
                    jsonOutput);

                return null;
            }

            if (!jsonOutput)
            {
                Console.ForegroundColor = themeColor;
                Console.WriteLine("\n================================================");
                Console.WriteLine($"  REPOSITORY: {owner}/{repo}");
                Console.WriteLine("================================================");
                Console.ResetColor();

                Console.WriteLine(
                    $"Description: {repository.Description ?? "Not provided"}");

                Console.WriteLine("\nRunning health checks...\n");
            }

            bool hasReadme = skipReadme
                ? false
                : await FileExists(
                    github, owner, repo, "README.md", config.SearchPaths);

            bool hasGitignore = config.SkipGitignore
                ? false
                : await FileExists(
                    github, owner, repo, ".gitignore", config.SearchPaths);

            bool hasLicense = false;

            if (!skipLicense)
            {
                hasLicense =
                    await FileExists(github, owner, repo, "LICENSE", config.SearchPaths)
                    || await FileExists(github, owner, repo, "LICENSE.md", config.SearchPaths)
                    || await FileExists(github, owner, repo, "LICENSE.txt", config.SearchPaths);
            }

            bool hasWorkflows = config.SkipActions
                ? false
                : await HasWorkflows(github, owner, repo);

            bool hasContributing = config.SkipContributing
                ? false
                : await FileExists(
                    github, owner, repo, "CONTRIBUTING.md", config.SearchPaths);

            bool hasDescription = config.SkipDescription
                ? false
                : !string.IsNullOrWhiteSpace(repository.Description);

            bool hasSecurity = config.SkipSecurity
                ? false
                : await FileExists(
                    github, owner, repo, "SECURITY.md", config.SearchPaths);

            bool hasCodeOfConduct = config.SkipCodeOfConduct
                ? false
                : await FileExists(
                    github, owner, repo, "CODE_OF_CONDUCT.md", config.SearchPaths);

            // Display results only in interactive mode.
            if (!jsonOutput)
            {
                if (!skipReadme)
                    PrintResult("README.md", hasReadme,
                        "Add a README.md file.");

                if (!config.SkipGitignore)
                    PrintResult(".gitignore", hasGitignore,
                        "Add a .gitignore file.");

                if (!skipLicense)
                    PrintResult("LICENSE", hasLicense,
                        "Add a LICENSE file.");

                if (!config.SkipActions)
                    PrintResult("GitHub Actions", hasWorkflows,
                        "Add a workflow under .github/workflows.");

                if (!config.SkipContributing)
                    PrintResult("CONTRIBUTING.md", hasContributing,
                        "Add contribution guidelines.");

                if (!config.SkipDescription)
                    PrintResult("Repository description", hasDescription,
                        "Add a short repository description.");

                if (!config.SkipSecurity)
                    PrintResult("SECURITY.md", hasSecurity,
                        "Add a security policy.");

                if (!config.SkipCodeOfConduct)
                    PrintResult("CODE_OF_CONDUCT.md", hasCodeOfConduct,
                        "Add a code of conduct.");
            }

            // Calculate score.
            int passed = 0;
            int total = 0;

            AddScore(ref passed, ref total, !skipReadme, hasReadme);
            AddScore(ref passed, ref total, !config.SkipGitignore, hasGitignore);
            AddScore(ref passed, ref total, !skipLicense, hasLicense);
            AddScore(ref passed, ref total, !config.SkipActions, hasWorkflows);
            AddScore(ref passed, ref total, !config.SkipContributing, hasContributing);
            AddScore(ref passed, ref total, !config.SkipDescription, hasDescription);
            AddScore(ref passed, ref total, !config.SkipSecurity, hasSecurity);
            AddScore(ref passed, ref total, !config.SkipCodeOfConduct, hasCodeOfConduct);

            int score = total == 0
                ? 100
                : passed * 100 / total;

            var result = new RepoCheckResult
            {
                Repository = $"{owner}/{repo}",
                Score = score,

                Readme = skipReadme ? null : hasReadme,
                License = skipLicense ? null : hasLicense,
                Gitignore = config.SkipGitignore ? null : hasGitignore,
                Actions = config.SkipActions ? null : hasWorkflows,
                Contributing = config.SkipContributing ? null : hasContributing,
                Description = config.SkipDescription ? null : hasDescription,
                Security = config.SkipSecurity ? null : hasSecurity,
                CodeOfConduct = config.SkipCodeOfConduct ? null : hasCodeOfConduct
            };

            if (!jsonOutput)
            {
                ShowScore(score, isPro);

                // Achievements.
                if (total > 0 && score == 100)
                    UnlockAchievement("Perfect Health", isPro);

                if (total == 0)
                    UnlockAchievement("Ghost Repo", isPro);

                if (skipReadme
                    || skipLicense
                    || config.SkipGitignore
                    || config.SkipActions
                    || config.SkipContributing
                    || config.SkipDescription
                    || config.SkipSecurity
                    || config.SkipCodeOfConduct)
                {
                    UnlockAchievement("Selective Surgeon", isPro);
                }

                // Auto-fix after diagnostics.
                if (enableAutoFix && !isPro)
                {
                    await RunAutomaticFixesAsync(
                        owner,
                        repo,
                        github,
                        hasReadme,
                        hasLicense,
                        skipReadme,
                        skipLicense);
                }

                if (isPro)
                    UnlockAchievement("Silent Assassin", true);

                Console.WriteLine();
            }

            return result;
        }

        private static void AddScore(
            ref int passed,
            ref int total,
            bool enabled,
            bool success)
        {
            if (!enabled)
                return;

            total++;

            if (success)
                passed++;
        }

        private static void ShowScore(int score, bool isPro)
        {
            if (isPro)
            {
                Console.WriteLine($"\nScore: {score}/100");
                return;
            }

            Console.ForegroundColor =
                score >= 75 ? ConsoleColor.Green :
                score >= 50 ? ConsoleColor.Yellow :
                ConsoleColor.Red;

            Console.WriteLine($"\nYour score: {score}/100");

            if (score == 100)
                Console.WriteLine("PERFECT! Your repository is in excellent health!");
            else if (score >= 50)
                Console.WriteLine("Your repository needs a little checkup.");
            else
                Console.WriteLine("Your repository needs attention.");

            Console.ResetColor();
        }

        private static void PrintResult(
            string name,
            bool success,
            string tip)
        {
            if (success)
            {
                Console.ForegroundColor = ConsoleColor.Green;
                Console.WriteLine($"[OK] {name} found.");
            }
            else
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine($"[X] {name} not found.");

                Console.ForegroundColor = ConsoleColor.Yellow;
                Console.WriteLine($"    Tip: {tip}");
            }

            Console.ResetColor();
        }

        // ==========================================
        // FILE CHECKS
        // ==========================================

        private static string[] NormalizeSearchPaths(
            IEnumerable<string>? searchPaths)
        {
            var paths = (searchPaths ?? Enumerable.Empty<string>())
                .Where(path => !string.IsNullOrWhiteSpace(path))
                .Select(path => path.Trim().Trim('/'))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            paths.Insert(0, "");

            return paths.ToArray();
        }

        private static async Task<bool> FileExists(
            GitHubClient github,
            string owner,
            string repo,
            string filename,
            IEnumerable<string>? searchPaths)
        {
            foreach (string prefix in NormalizeSearchPaths(searchPaths))
            {
                string path = string.IsNullOrEmpty(prefix)
                    ? filename
                    : $"{prefix}/{filename}";

                try
                {
                    await github.Repository.Content.GetAllContents(
                        owner,
                        repo,
                        path);

                    return true;
                }
                catch (NotFoundException)
                {
                    // Try the next configured path.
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
        }

        // ==========================================
        // AUTO-FIX
        // ==========================================

        private static async Task RunAutomaticFixesAsync(
            string owner,
            string repo,
            GitHubClient github,
            bool hasReadme,
            bool hasLicense,
            bool skipReadme,
            bool skipLicense)
        {
            var autoFixService = new AutoFixService(
                github,
                themeColor);

            if (!skipReadme && !hasReadme)
            {
                Console.WriteLine("\n[Auto-fix] README is missing.");

                string? selectedTemplate =
                    ValidateReadmeTemplate(config.ReadmeTemplate)
                    ?? SelectReadmeTemplate();

                if (!string.IsNullOrWhiteSpace(selectedTemplate))
                {
                    await autoFixService.CreateReadmeAsync(
                        owner,
                        repo,
                        config.SearchPaths.ToArray(),
                        "Add README",
                        selectedTemplate);
                }
            }

            if (!skipLicense && !hasLicense)
            {
                Console.WriteLine("\n[Auto-fix] LICENSE is missing.");

                string? selectedLicense = GetConfiguredLicense();

                if (selectedLicense != null)
                {
                    var licenseService = new LicenseTemplateService();

                    string? copyrightHolder = null;

                    if (licenseService.RequiresCopyrightHolder(selectedLicense))
                    {
                        Console.Write("Copyright holder: ");
                        copyrightHolder = Console.ReadLine()?.Trim();

                        if (string.IsNullOrWhiteSpace(copyrightHolder))
                        {
                            WriteWarning(
                                "Copyright holder is required. LICENSE creation cancelled.");
                            return;
                        }
                    }

                    await autoFixService.CreateLicenseAsync(
                        owner,
                        repo,
                        selectedLicense,
                        copyrightHolder,
                        config.SearchPaths.ToArray(),
                        config.CommitMessage);
                }
            }
        }

        private static async Task AutoFixCenterAsync()
        {
            Console.Write("\nGitHub repository (owner/repo): ");

            string? input = Console.ReadLine()?.Trim();

            if (string.IsNullOrWhiteSpace(input)
                || !TryParseRepository(input, out string owner, out string repo))
            {
                WriteError("Invalid repository.");
                return;
            }

            string? token = AskForToken();
            GitHubClient github = CreateGitHubClient(token);

            try
            {
                await github.Repository.Get(owner, repo);
            }
            catch (NotFoundException)
            {
                WriteError("Repository not found. Check the owner and repository name.");
                return;
            }
            catch (AuthorizationException ex)
            {
                PrintGitHubApiError(401, ex.Message);
                return;
            }
            catch (RateLimitExceededException ex)
            {
                PrintGitHubApiError(403, ex.Message);
                return;
            }
            catch (ApiException ex)
            {
                PrintGitHubApiError(
                    (int)ex.StatusCode,
                    ex.Message);

                return;
            }

            Console.WriteLine("\nAUTO-FIX CENTER");
            Console.WriteLine("==============================");
            Console.WriteLine("[1] Create README");
            Console.WriteLine("[2] Create LICENSE");
            Console.WriteLine("[3] Create both");
            Console.WriteLine("[4] Delete file");
            Console.WriteLine("[0] Cancel");
            Console.Write("\nSelect an option: ");

            string? choice = Console.ReadLine()?.Trim();

            var autoFixService = new AutoFixService(
                github,
                themeColor);

            if (choice == "1" || choice == "3")
            {
                string? template = SelectReadmeTemplate();

                if (!string.IsNullOrWhiteSpace(template))
                {
                    await autoFixService.CreateReadmeAsync(
                        owner,
                        repo,
                        config.SearchPaths.ToArray(),
                        "Add README",
                        template);
                }
            }

            if (choice == "2" || choice == "3")
            {
                string? license = GetConfiguredLicense();

                if (license != null)
                {
                    var licenseService = new LicenseTemplateService();

                    string? copyrightHolder = null;

                    if (licenseService.RequiresCopyrightHolder(license))
                    {
                        Console.Write("Copyright holder: ");
                        copyrightHolder = Console.ReadLine()?.Trim();

                        if (string.IsNullOrWhiteSpace(copyrightHolder))
                        {
                            WriteWarning("Copyright holder is required.");
                            return;
                        }
                    }

                    await autoFixService.CreateLicenseAsync(
                        owner,
                        repo,
                        license,
                        copyrightHolder,
                        config.SearchPaths.ToArray(),
                        config.CommitMessage);
                }
            }

            if (choice == "4")
            {
                Console.Write("\nEnter file path to delete: ");

                string? filePath = Console.ReadLine()?.Trim();

                if (string.IsNullOrWhiteSpace(filePath))
                {
                    WriteWarning("File path was not provided.");
                    return;
                }

                await autoFixService.DeleteFileAsync(
                    owner,
                    repo,
                    filePath,
                    config.CommitMessage);
            }
            else if (choice == "0")
            {
                WriteWarning("Auto-fix cancelled.");
            }
            else if (choice != "1" && choice != "2" && choice != "3")
            {
                WriteWarning("Unknown option.");
            }
        }

        // ==========================================
        // TEMPLATE SELECTION
        // ==========================================


        private static string? SelectReadmeTemplate()
        {
            while (true)
            {
                Console.WriteLine("\nAvailable README templates:");

                for (int i = 0; i < ReadmeTemplates.Length; i++)
                    Console.WriteLine($"[{i + 1}] {ReadmeTemplates[i]}");

                Console.Write("Choose template (Enter to cancel): ");

                string? input = Console.ReadLine()?.Trim();

                // Allow the user to cancel by pressing Enter.
                if (string.IsNullOrWhiteSpace(input))
                    return null;

                if (int.TryParse(input, out int choice)
                    && choice >= 1
                    && choice <= ReadmeTemplates.Length)
                {
                    return ReadmeTemplates[choice - 1];
                }

                WriteWarning(
                    $"Invalid selection. Choose 1-{ReadmeTemplates.Length} or press Enter to cancel.");
            }
        }


        private static string? ValidateReadmeTemplate(string? template)
        {
            if (string.IsNullOrWhiteSpace(template))
                return null;

            return ReadmeTemplates.FirstOrDefault(
                item => item.Equals(
                    template.Trim(),
                    StringComparison.OrdinalIgnoreCase));
        }

        private static string? GetConfiguredLicense()
        {
            var service = new LicenseTemplateService();

            string[] availableLicenses = service.GetAvailableLicenses();

            if (!string.IsNullOrWhiteSpace(config.LicenseType))
            {
                string? configured = availableLicenses.FirstOrDefault(
                    item => item.Equals(
                        config.LicenseType.Trim(),
                        StringComparison.OrdinalIgnoreCase));

                if (configured != null)
                {
                    Console.WriteLine(
                        $"[Auto-fix] Using configured license: {configured}");

                    return configured;
                }

                WriteWarning(
                    $"Unknown configured license: {config.LicenseType}");
            }

            return SelectLicense(availableLicenses);
        }

        private static string? SelectLicense(string[] licenses)
        {
            while (true)
            {
                Console.WriteLine("\nAvailable licenses:");

                for (int i = 0; i < licenses.Length; i++)
                    Console.WriteLine($"[{i + 1}] {licenses[i]}");

                Console.Write("Choose license (Enter to cancel): ");

                string? input = Console.ReadLine()?.Trim();

                if (string.IsNullOrWhiteSpace(input))
                    return null;

                if (int.TryParse(input, out int choice)
                    && choice >= 1
                    && choice <= licenses.Length)
                {
                    return licenses[choice - 1];
                }

                WriteWarning("Invalid license selection.");
            }
        }

        // ==========================================
        // SETTINGS
        // ==========================================

        private static void SettingsMenu()
        {
            while (true)
            {
                Console.Clear();

                Console.ForegroundColor = themeColor;
                Console.WriteLine("\n              REPOMEDIC SETTINGS");
                Console.WriteLine("================================================");
                Console.ResetColor();

                Console.WriteLine($"Current color:       {config.ConsoleColor}");
                Console.WriteLine($"README template:     {config.ReadmeTemplate ?? "Interactive selection"}");
                Console.WriteLine($"License:             {config.LicenseType ?? "Interactive selection"}");
                Console.WriteLine($"Commit message:      {config.CommitMessage ?? "Automatic"}");
                Console.WriteLine($"Search paths:        {string.Join(", ", config.SearchPaths)}");

                Console.WriteLine("\n[1] Change console color");
                Console.WriteLine("[2] Set default README template");
                Console.WriteLine("[3] Set default license");
                Console.WriteLine("[4] Change search paths");
                Console.WriteLine("[5] Change commit message");
                Console.WriteLine("[6] Reset settings");
                Console.WriteLine("[0] Back");

                Console.Write("\nSelect an option: ");

                string? choice = Console.ReadLine()?.Trim();

                switch (choice)
                {
                    case "1":
                        ChangeConsoleColor();
                        break;

                    case "2":
                        {
                            string? selectedTemplate = SelectReadmeTemplate();

                            if (selectedTemplate != null)
                            {
                                config.ReadmeTemplate = selectedTemplate;
                                SaveConfig();
                            }
                            else
                            {
                                WriteWarning("README template selection cancelled.");
                            }

                            break;
                        }

                    case "3":
                        {
                            var service = new LicenseTemplateService();

                            string? selectedLicense = SelectLicense(
                                service.GetAvailableLicenses());

                            if (selectedLicense != null)
                            {
                                config.LicenseType = selectedLicense;
                                SaveConfig();
                            }
                            else
                            {
                                WriteWarning("License selection cancelled.");
                            }

                            break;
                        }
                    case "4":
                        ChangeSearchPaths();
                        break;

                    case "5":
                        Console.Write(
                            "New commit message (Enter for automatic): ");

                        string? message = Console.ReadLine()?.Trim();

                        config.CommitMessage =
                            string.IsNullOrWhiteSpace(message)
                            ? null
                            : message;

                        SaveConfig();
                        break;

                    case "6":
                        config = new RepoMedicConfig();
                        themeColor = GetCustomColor(config);
                        SaveConfig();
                        WriteSuccess("Settings reset to defaults.");
                        break;

                    case "0":
                        return;

                    default:
                        WriteWarning("Unknown option.");
                        break;
                }

                WaitForEnter();
            }
        }

        private static void ChangeConsoleColor()
        {
            string[] colors = Enum.GetNames<ConsoleColor>();

            Console.WriteLine("\nAvailable colors:");

            for (int i = 0; i < colors.Length; i++)
                Console.WriteLine($"[{i + 1}] {colors[i]}");

            Console.Write("\nChoose a color: ");

            string? input = Console.ReadLine()?.Trim();

            if (!int.TryParse(input, out int choice)
                || choice < 1
                || choice > colors.Length)
            {
                WriteWarning("Invalid color selection.");
                return;
            }

            config.ConsoleColor = colors[choice - 1];
            themeColor = GetCustomColor(config);

            SaveConfig();
        }

        private static void ChangeSearchPaths()
        {
            Console.WriteLine(
                "\nEnter paths separated by commas.");

            Console.WriteLine(
                "Use 'root' for the repository root.");

            Console.Write("Paths: ");

            string? input = Console.ReadLine();

            if (string.IsNullOrWhiteSpace(input))
            {
                WriteWarning("Search paths were not changed.");
                return;
            }

            var paths = input
                .Split(',', StringSplitOptions.RemoveEmptyEntries)
                .Select(path => path.Trim())
                .Where(path => !string.IsNullOrWhiteSpace(path))
                .Select(path =>
                    path.Equals("root", StringComparison.OrdinalIgnoreCase)
                    ? ""
                    : path.Trim('/'))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            if (!paths.Contains("", StringComparer.OrdinalIgnoreCase))
                paths.Insert(0, "");

            config.SearchPaths = paths;

            SaveConfig();
        }

        // ==========================================
        // ACHIEVEMENTS
        // ==========================================

        private static void ShowAchievements()
        {
            Console.ForegroundColor = themeColor;

            Console.WriteLine("\n================================================");
            Console.WriteLine("              REPOMEDIC ACHIEVEMENTS");
            Console.WriteLine("================================================");

            Console.ResetColor();

            if (!File.Exists(AchievementsPath))
            {
                Console.WriteLine(
                    "\nNo achievements yet. Go check some repositories!");

                return;
            }

            string[] unlocked = File.ReadAllLines(AchievementsPath)
                .Where(line => !string.IsNullOrWhiteSpace(line))
                .ToArray();

            if (unlocked.Length == 0)
            {
                Console.WriteLine(
                    "\nNo achievements yet. Go check some repositories!");

                return;
            }

            foreach (string achievement in unlocked)
            {
                Console.ForegroundColor = ConsoleColor.Green;
                Console.WriteLine($"  [UNLOCKED] {achievement}");
            }

            Console.ResetColor();
        }

        private static void UnlockAchievement(
            string achievement,
            bool silent)
        {
            List<string> achievements = File.Exists(AchievementsPath)
                ? File.ReadAllLines(AchievementsPath).ToList()
                : new List<string>();

            if (achievements.Contains(
                achievement,
                StringComparer.OrdinalIgnoreCase))
            {
                return;
            }

            achievements.Add(achievement);

            File.WriteAllLines(
                AchievementsPath,
                achievements);

            if (!silent)
            {
                Console.ForegroundColor = themeColor;
                Console.WriteLine($"\n✦ NEW ACHIEVEMENT: {achievement}");
                Console.ResetColor();
            }
        }

        // ==========================================
        // EASTER EGGS
        // ==========================================

        private static bool IsEasterEgg(string value)
        {
            return value.Equals("saturn", StringComparison.OrdinalIgnoreCase)
                || value.Equals("nebula", StringComparison.OrdinalIgnoreCase)
                || value.Equals("v1.4.0", StringComparison.OrdinalIgnoreCase)
                || value.Equals("quasar", StringComparison.OrdinalIgnoreCase)
                || value.Equals("v1.5.0", StringComparison.OrdinalIgnoreCase);
        }

        private static void SecretRoom()
        {
            Console.WriteLine("\nThe room is locked.");
            Console.Write("Enter the secret word: ");

            string? secret = Console.ReadLine()?.Trim();

            if (string.IsNullOrWhiteSpace(secret))
                return;

            if (IsEasterEgg(secret))
            {
                ShowEasterEgg(secret);
                return;
            }

            WriteWarning("Nothing happened...");
        }

        private static void ShowEasterEgg(string secret)
        {
            Console.Clear();
            Console.ForegroundColor = themeColor;

            if (secret.Equals("saturn", StringComparison.OrdinalIgnoreCase))
            {
                Console.WriteLine(@"
             .-=========-.
          .-'             '-.
        .'       SATURN      '.
       /      .-========-.     \
       \      '-========-'     /
        '.                   .'
          '-.             .-'
             '-=========-'
");

                Console.WriteLine("The journey started with Saturn.");
            }
            else if (secret.Equals("nebula", StringComparison.OrdinalIgnoreCase)
                || secret.Equals("v1.4.0", StringComparison.OrdinalIgnoreCase))
            {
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

                Console.WriteLine("You found the Nebula.");
                Console.WriteLine("Some things are hidden in the stars.");
            }
            else
            {
                Console.WriteLine(@"
             *          .          *
                  .-~~~~~~~~-.
              .-'              '-.
             /       QUASAR       \
            |     *   .   *         |
             \                    /
              '-.              .-'
                 '-.________.-'
             *          .          *
");

                Console.WriteLine("SIGNAL DETECTED.");
                Console.WriteLine("Welcome to the edge of the universe.");
                Console.WriteLine("The next chapter has begun.");
            }

            Console.ResetColor();
            Console.WriteLine();
        }

        // ==========================================
        // README TEMPLATE TEST
        // ==========================================
        private static void TestReadmeTemplates()
        {
            string templateDirectory = Path.Combine(
                AppContext.BaseDirectory,
                "Templates",
                "README");

            Console.WriteLine("\nTesting README templates...\n");

            bool allPassed = true;

            foreach (string template in ReadmeTemplates)
            {
                string filePath = Path.Combine(
                    templateDirectory,
                    $"{template}.md");

                try
                {
                    if (!File.Exists(filePath))
                    {
                        WriteError($"FAIL: {template} - file not found.");
                        allPassed = false;
                        continue;
                    }

                    string content = File.ReadAllText(filePath);

                    if (string.IsNullOrWhiteSpace(content))
                    {
                        WriteError($"FAIL: {template} - file is empty.");
                        allPassed = false;
                        continue;
                    }

                    WriteSuccess(
                        $"PASS: {template} ({content.Length} characters)");
                }
                catch (IOException ex)
                {
                    WriteError($"FAIL: {template} - {ex.Message}");
                    allPassed = false;
                }
            }

            Console.WriteLine();

            if (allPassed)
                WriteSuccess("All README templates passed!");
            else
                WriteWarning("Some README templates failed.");
        }

        // ==========================================
        // LICENSE TEMPLATE TEST
        // ==========================================

        private static void TestLicenseTemplates()
        {
            var service = new LicenseTemplateService();

            string[] licenses = service.GetAvailableLicenses();

            Console.WriteLine("\nTesting license templates...\n");

            foreach (string license in licenses)
            {
                bool requiresHolder =
                    service.RequiresCopyrightHolder(license);

                string? holder = requiresHolder ? "2bytes" : null;

                string content = service.GenerateLicense(
                    license,
                    holder);

                if (string.IsNullOrWhiteSpace(content))
                    WriteError($"FAIL: {license}");
                else
                    WriteSuccess($"PASS: {license}");
            }
        }

        // ==========================================
        // CONSOLE HELPERS
        // ==========================================

        private static void WriteSuccess(string message)
        {
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine($"[OK] {message}");
            Console.ResetColor();
        }

        private static void WriteWarning(string message)
        {
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.WriteLine($"[WARNING] {message}");
            Console.ResetColor();
        }

        private static void WriteError(string message)
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine($"[ERROR] {message}");
            Console.ResetColor();
        }

        private static void WaitForEnter()
        {
            Console.WriteLine("\nPress Enter to continue...");
            Console.ReadLine();
        }

        private static void PrintGitHubApiError(
            int statusCode,
            string message,
            bool jsonOutput = false)
        {
            string errorMessage = statusCode switch
            {
                401 =>
                    "GitHub rejected the authentication credentials. Check your token.",

                403 =>
                    "Access forbidden. Check token permissions, repository access or API rate limits.",

                404 =>
                    "Repository or requested resource was not found.",

                409 =>
                    "Conflict. Refresh the repository state and try again.",

                422 =>
                    "GitHub could not process the request. Check the request parameters.",

                429 =>
                    "GitHub API rate limit exceeded. Wait before trying again.",

                _ =>
                    $"Unexpected GitHub API error (HTTP {statusCode})."
            };

            if (jsonOutput)
            {
                WriteJsonError(errorMessage);
                return;
            }

            Console.ForegroundColor = ConsoleColor.Red;

            Console.WriteLine("\n========== GITHUB API ERROR ==========");
            Console.WriteLine($"[{statusCode}] {errorMessage}");
            Console.WriteLine($"Technical details: {message}");
            Console.WriteLine("======================================");

            Console.ResetColor();
        }
    }
}
