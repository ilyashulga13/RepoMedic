
using Octokit;

namespace repomedic.Services
{
    public class AutoFixService
    {
        private readonly GitHubClient _github;
        private readonly LicenseTemplateService _licenseTemplateService;
        private readonly ConsoleColor _themeColor;

        private static readonly string[] LicenseFileNames =
        {
            "LICENSE",
            "LICENSE.md",
            "LICENSE.txt"
        };

        public AutoFixService(GitHubClient github, ConsoleColor themeColor)
        {
            _github = github
                ?? throw new ArgumentNullException(nameof(github));

            _licenseTemplateService = new LicenseTemplateService();
            _themeColor = themeColor;
        }

        public async Task CreateLicenseAsync(
            string owner,
            string repo,
            string licenseType,
            string? copyrightHolder,
            string[] searchPaths,
            string commitMessage)
        {
            if (string.IsNullOrWhiteSpace(owner))
                throw new ArgumentException("Repository owner cannot be empty.",
                    nameof(owner));

            if (string.IsNullOrWhiteSpace(repo))
                throw new ArgumentException("Repository name cannot be empty.",
                    nameof(repo));

            if (string.IsNullOrWhiteSpace(licenseType))
                throw new ArgumentException("License type cannot be empty.",
                    nameof(licenseType));

            searchPaths ??= Array.Empty<string>();

            // 1. Check whether a LICENSE file already exists.
            Console.WriteLine("\n[Auto-fix] Checking existing LICENSE files...");

            var pathsToCheck = searchPaths
                .Where(path => path != null)
                .Select(path => path.Trim().Trim('/'))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            if (!pathsToCheck.Contains(
                "",
                StringComparer.OrdinalIgnoreCase))
            {
                pathsToCheck.Insert(0, "");
            }

            foreach (string searchPath in pathsToCheck)
            {
                foreach (string fileName in LicenseFileNames)
                {
                    string path = string.IsNullOrWhiteSpace(searchPath)
                        ? fileName
                        : $"{searchPath}/{fileName}";

                    try
                    {
                        await _github.Repository.Content.GetAllContents(
                            owner,
                            repo,
                            path);

                        Console.WriteLine($"[Auto-fix] LICENSE already exists: {path}");

                        Console.WriteLine("[Auto-fix] No changes were made.");

                        return;
                    }
                    catch (NotFoundException)
                    {
                        // File does not exist. Continue searching.
                    }
                }
            }

            // 2. Generate the selected license.
            string licenseContent =
                _licenseTemplateService.GenerateLicense(
                    licenseType,
                    copyrightHolder);

            // 3. Prepare the commit message.
            if (string.IsNullOrWhiteSpace(commitMessage))
            {
                commitMessage = $"Add {licenseType} License";
            }

            // 4. Show the planned operation.
            Console.WriteLine("\n==============================================");

            Console.WriteLine("             REPOMEDIC AUTO-FIX");

            Console.WriteLine("==============================================");

            Console.WriteLine($"Repository: {owner}/{repo}");
            Console.WriteLine($"License:    {licenseType}");
            Console.WriteLine("Target:     LICENSE");
            Console.WriteLine($"Commit:     {commitMessage}");

            Console.WriteLine("==============================================");

            Console.Write("\nCreate this file? [y/N]: ");

            string? answer = Console.ReadLine();

            if (!string.Equals(
                answer?.Trim(),
                "y",
                StringComparison.OrdinalIgnoreCase))
            {
                Console.WriteLine("[Auto-fix] Operation cancelled.");

                return;
            }

            // 5. Create LICENSE through GitHub API.
            try
            {
                var request = new CreateFileRequest(
                    commitMessage,
                    licenseContent);

                await _github.Repository.Content.CreateFile(
                    owner,
                    repo,
                    "LICENSE",
                    request);

                Console.ForegroundColor = ConsoleColor.Green;

                Console.WriteLine("\n[Auto-fix] LICENSE successfully created!");

                Console.ResetColor();
            }
            catch (ApiException ex)
            {
                Console.ForegroundColor = ConsoleColor.Red;

                Console.WriteLine($"\n[Auto-fix] GitHub API error: {ex.Message}");

                Console.ResetColor();
            }
        }


        public async Task CreateReadmeAsync(
            string owner,
            string repo,
            string[] searchPaths,
            string commitMessage)
        {
            if (string.IsNullOrWhiteSpace(owner))
            {
                throw new ArgumentException("Repository owner cannot be empty.",
                    nameof(owner));
            }

            if (string.IsNullOrWhiteSpace(repo))
            {
                throw new ArgumentException("Repository name cannot be empty.",
                    nameof(repo));
            }

            searchPaths ??= Array.Empty<string>();

            // 1. Display Auto-fix header.
            Console.ForegroundColor = _themeColor;

            Console.WriteLine("\n==============================================");

            Console.WriteLine("             REPOMEDIC AUTO-FIX");

            Console.WriteLine("==============================================");

            Console.ResetColor();

            Console.WriteLine($"Repository: {owner}/{repo}");
            Console.WriteLine("Feature:    README Auto-fix");
            Console.WriteLine("Target:     README.md");
            Console.WriteLine($"Commit:     {commitMessage}");

            Console.WriteLine("==============================================");

            // 2. Prepare search paths.
            Console.WriteLine("\n[Auto-fix] Checking existing README files...");

            var pathsToCheck = searchPaths
                .Where(path => path != null)
                .Select(path => path.Trim().Trim('/'))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            if (!pathsToCheck.Contains(
                "",
                StringComparer.OrdinalIgnoreCase))
            {
                pathsToCheck.Insert(0, "");
            }

            // 3. Check whether README already exists.
            foreach (string searchPath in pathsToCheck)
            {
                string path = string.IsNullOrWhiteSpace(searchPath)
                    ? "README.md"
                    : $"{searchPath}/README.md";

                try
                {
                    await _github.Repository.Content.GetAllContents(
                        owner,
                        repo,
                        path);

                    Console.ForegroundColor = ConsoleColor.Yellow;

                    Console.WriteLine($"\n[Auto-fix] README already exists: {path}");

                    Console.WriteLine("[Auto-fix] No changes were made.");

                    Console.ResetColor();

                    return;
                }
                catch (NotFoundException)
                {
                    // File does not exist. Continue searching.
                }
            }

            // 4. README was not found.
            Console.ForegroundColor = ConsoleColor.Green;

            Console.WriteLine("\n[Auto-fix] README not found.");

            Console.WriteLine("[Auto-fix] Ready to create README.");

            Console.ResetColor();

            string templatePath = Path.Combine(AppContext.BaseDirectory, "Templates", "README.md");

            if (!File.Exists(templatePath))
            {
                Console.ForegroundColor = ConsoleColor.Red;

                Console.WriteLine("[System Error] README template not found!");

                Console.ResetColor();

                return;
            }

            string readmeContent = File.ReadAllText(templatePath);

            if (string.IsNullOrWhiteSpace(readmeContent))
            {
                Console.ForegroundColor = ConsoleColor.Red;

                Console.WriteLine(
                    "\n[System Error] README template is empty!");

                Console.ResetColor();

                return;
            }

            if (string.IsNullOrWhiteSpace(commitMessage))
            {
                commitMessage = "Add README";
            }

            Console.ForegroundColor = _themeColor;

            Console.WriteLine("\n==============================================");

            Console.WriteLine("             README AUTO-FIX");

            Console.WriteLine("==============================================");

            Console.ResetColor();

            Console.WriteLine($"Repository: {owner}/{repo}");
            Console.WriteLine("Target:     README.md");
            Console.WriteLine($"Commit:     {commitMessage}");

            Console.WriteLine("==============================================");

            Console.Write("\nCreate README.md? [y/N]: ");

            string? answer = Console.ReadLine();

            if (!string.Equals(
                answer?.Trim(),
                "y",
                StringComparison.OrdinalIgnoreCase))
            {
                Console.WriteLine("[Auto-fix] Operation cancelled.");

                return;
            }
        }
    }
}
