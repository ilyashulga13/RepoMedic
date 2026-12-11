
using Octokit;
using repomedic.Services;

namespace repomedic.Services
{
    public class AutoFixService
    {
        private readonly GitHubClient _github;
        private readonly LicenseTemplateService _licenseTemplateService;
        private readonly ConsoleColor _themeColor;

        public AutoFixService(
            GitHubClient github,
            ConsoleColor themeColor)
        {
            _github = github
                ?? throw new ArgumentNullException(nameof(github));

            _licenseTemplateService = new LicenseTemplateService();
            _themeColor = themeColor;
        }

        // --------------------------------------------------
        // LICENSE AUTO-FIX
        // --------------------------------------------------

        public async Task CreateLicenseAsync(
            string owner,
            string repo,
            string licenseType,
            string? copyrightHolder,
            string[] searchPaths,
            string? commitMessage)
        {
            if (string.IsNullOrWhiteSpace(owner) ||
                string.IsNullOrWhiteSpace(repo))
            {
                throw new ArgumentException(
                    "Owner and repository cannot be empty!");
            }

            if (string.IsNullOrWhiteSpace(licenseType))
            {
                throw new ArgumentException(
                    "License type cannot be empty!",
                    nameof(licenseType));
            }

            try
            {
                string[] paths = NormalizeSearchPaths(searchPaths);

                string[] licenseFileNames =
                {
                    "LICENSE",
                    "LICENSE.md",
                    "LICENSE.txt"
                };

                foreach (string path in paths)
                {
                    foreach (string fileName in licenseFileNames)
                    {
                        if (await FileExistsAsync(
                            owner, repo, path, fileName))
                        {
                            Console.ForegroundColor = ConsoleColor.Yellow;
                            Console.WriteLine(
                                $"[Auto-fix] License already exists: " +
                                $"{CombinePath(path, fileName)}");
                            Console.ResetColor();

                            return;
                        }
                    }
                }

                string licenseContent =
                    _licenseTemplateService.GenerateLicense(
                        licenseType,
                        copyrightHolder);

                if (string.IsNullOrWhiteSpace(licenseContent))
                {
                    Console.WriteLine(
                        "[Auto-fix] Generated license is empty!");

                    return;
                }

                string targetPath = "LICENSE";

                string message = string.IsNullOrWhiteSpace(commitMessage)
                    ? $"Add {licenseType} License"
                    : commitMessage.Trim();

                PrintHeader("LICENSE AUTO-FIX");

                Console.WriteLine($"Repository: {owner}/{repo}");
                Console.WriteLine($"License: {licenseType}");
                Console.WriteLine($"Target: {targetPath}");
                Console.WriteLine($"Commit message: {message}");

                Console.WriteLine();
                Console.Write(
                    "RepoMedic is ready to create LICENSE. Continue? [y/N]: ");

                string? answer = Console.ReadLine();

                if (!string.Equals(
                    answer?.Trim(),
                    "y",
                    StringComparison.OrdinalIgnoreCase))
                {
                    Console.WriteLine(
                        "[Auto-fix] Operation cancelled.");

                    return;
                }

                var request = new CreateFileRequest(
                    message,
                    licenseContent);

                await _github.Repository.Content.CreateFile(
                    owner,
                    repo,
                    targetPath,
                    request);

                Console.ForegroundColor = ConsoleColor.Green;
                Console.WriteLine(
                    $"[Auto-fix] Successfully created {targetPath}!");
                Console.ResetColor();
            }
            catch (NotFoundException)
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine(
                    "[Auto-fix] Repository or requested resource was not found.");
                Console.ResetColor();
            }
            catch (ApiException ex)
            {
                PrintApiError(ex);
            }
            catch (ArgumentException ex)
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine($"[Auto-fix] {ex.Message}");
                Console.ResetColor();
            }
            catch (FileNotFoundException ex)
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine($"[Auto-fix] {ex.Message}");
                Console.ResetColor();
            }
        }

        // --------------------------------------------------
        // README AUTO-FIX
        // --------------------------------------------------

        public async Task CreateReadmeAsync(
            string owner,
            string repo,
            string[] searchPaths,
            string? commitMessage,
            string readmeTemplate)
        {
            if (string.IsNullOrWhiteSpace(owner) ||
                string.IsNullOrWhiteSpace(repo))
            {
                throw new ArgumentException(
                    "Owner and repository cannot be empty!");
            }

            try
            {
                string[] paths = NormalizeSearchPaths(searchPaths);

                foreach (string path in paths)
                {
                    if (await FileExistsAsync(
                        owner, repo, path, "README.md"))
                    {
                        Console.ForegroundColor = ConsoleColor.Yellow;
                        Console.WriteLine(
                            $"[Auto-fix] README already exists: " +
                            $"{CombinePath(path, "README.md")}");
                        Console.ResetColor();

                        return;
                    }
                }

                string[] allowedTemplates =
                {
                    "Basic",
                    "OpenSource",
                    "Professional"
                };

                string? selectedTemplate = allowedTemplates.FirstOrDefault(
                    template => string.Equals(
                        template,
                        readmeTemplate?.Trim(),
                        StringComparison.OrdinalIgnoreCase));

                if (selectedTemplate == null)
                {
                    Console.WriteLine(
                        "[Auto-fix] Unknown README template!");

                    return;
                }

                string templatePath = Path.Combine(
                    AppContext.BaseDirectory,
                    "Templates",
                    "README",
                    $"{readmeTemplate}.md");

                if (!File.Exists(templatePath))
                {
                    Console.ForegroundColor = ConsoleColor.Red;
                    Console.WriteLine(
                        "[System Error] README template not found!");
                    Console.ResetColor();

                    return;
                }

                string readmeContent =
                    await File.ReadAllTextAsync(templatePath);

                if (string.IsNullOrWhiteSpace(readmeContent))
                {
                    Console.ForegroundColor = ConsoleColor.Red;
                    Console.WriteLine(
                        "[System Error] README template is empty!");
                    Console.ResetColor();

                    return;
                }

                string targetPath = "README.md";

                string message = string.IsNullOrWhiteSpace(commitMessage)
                    ? "Add README"
                    : commitMessage.Trim();

                PrintHeader("README AUTO-FIX");

                Console.WriteLine($"Repository: {owner}/{repo}");
                Console.WriteLine($"Target: {targetPath}");
                Console.WriteLine($"Template: {selectedTemplate}");
                Console.WriteLine($"Commit message: {message}");

                Console.WriteLine();
                Console.Write(
                    "RepoMedic is ready to create README. Continue? [y/N]: ");

                string? answer = Console.ReadLine();

                if (!string.Equals(
                    answer?.Trim(),
                    "y",
                    StringComparison.OrdinalIgnoreCase))
                {
                    Console.WriteLine(
                        "[Auto-fix] Operation cancelled.");

                    return;
                }

                var request = new CreateFileRequest(
                    message,
                    readmeContent);

                await _github.Repository.Content.CreateFile(
                    owner,
                    repo,
                    targetPath,
                    request);

                Console.ForegroundColor = ConsoleColor.Green;
                Console.WriteLine(
                    $"[Auto-fix] Successfully created {targetPath}!");
                Console.ResetColor();
            }
            catch (NotFoundException)
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine(
                    "[Auto-fix] Repository or requested resource was not found.");
                Console.ResetColor();
            }
            catch (ApiException ex)
            {
                PrintApiError(ex);
            }
            catch (IOException ex)
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine(
                    $"[Auto-fix] Could not read README template: {ex.Message}");
                Console.ResetColor();
            }
        }

        // --------------------------------------------------
        // HELPERS
        // --------------------------------------------------

        private async Task<bool> FileExistsAsync(
            string owner,
            string repo,
            string path,
            string fileName)
        {
            try
            {
                IReadOnlyList<RepositoryContent> contents =
                    string.IsNullOrWhiteSpace(path)
                        ? await _github.Repository.Content.GetAllContents(
                            owner, repo)
                        : await _github.Repository.Content.GetAllContents(
                            owner, repo, path);

                return contents.Any(item =>
                    string.Equals(
                        item.Name,
                        fileName,
                        StringComparison.OrdinalIgnoreCase));
            }
            catch (NotFoundException)
            {
                // A missing directory or file means this path has no match.
                return false;
            }
        }

        private static string[] NormalizeSearchPaths(
            string[]? searchPaths)
        {
            var paths = (searchPaths ?? Array.Empty<string>())
                .Where(path => !string.IsNullOrWhiteSpace(path))
                .Select(path => path.Trim().Trim('/'))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            // Always check the repository root.
            if (!paths.Any(string.IsNullOrEmpty))
            {
                paths.Insert(0, "");
            }

            return paths.ToArray();
        }

        private static string CombinePath(
            string directory,
            string fileName)
        {
            return string.IsNullOrWhiteSpace(directory)
                ? fileName
                : $"{directory}/{fileName}";
        }

        private void PrintHeader(string title)
        {
            Console.WriteLine();

            Console.ForegroundColor = _themeColor;
            Console.WriteLine($"========== {title} ==========");
            Console.ResetColor();
        }

        private static void PrintApiError(ApiException ex)
        {
            Console.ForegroundColor = ConsoleColor.Red;

            Console.WriteLine(
                $"[GitHub API Error] {ex.Message}");

            Console.WriteLine(
                $"HTTP Status: {(int)ex.StatusCode}");

            Console.ResetColor();
        }
    }
}
