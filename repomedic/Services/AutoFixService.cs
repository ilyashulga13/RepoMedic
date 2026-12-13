using Octokit;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Collections.Generic;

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

        private static string PrepareReadmeContent(
            string content,
            string owner,
            string repo)
        {
            string repositoryName = repo
                .Replace("-", " ")
                .Replace("_", " ");

            string repositoryUrl =
                $"https://github.com/{owner}/{repo}";

            return content
                .Replace(
                    "{{PROJECT_NAME}}",
                    repositoryName,
                    StringComparison.OrdinalIgnoreCase)
                .Replace(
                    "{{REPOSITORY_NAME}}",
                    repo,
                    StringComparison.OrdinalIgnoreCase)
                .Replace(
                    "{{REPOSITORY_URL}}",
                    repositoryUrl,
                    StringComparison.OrdinalIgnoreCase);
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
                    $"{selectedTemplate}.md");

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

                readmeContent = PrepareReadmeContent(
                    readmeContent,
                    owner,
                    repo);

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
        // DELETE FILE
        // --------------------------------------------------

        public async Task DeleteFileAsync(
            string owner,
            string repo,
            string filePath,
            string? commitMessage)
        {
            if (string.IsNullOrWhiteSpace(owner) ||
                string.IsNullOrWhiteSpace(repo))
            {
                throw new ArgumentException("Owner and repository are required.");
            }

            if (string.IsNullOrWhiteSpace(filePath))
            {
                Console.WriteLine("[Auto-fix] File path was not provided.");
                return;
            }

            string normalizedPath = filePath.Trim().Replace('\\', '/');

            // Prevent absolute paths and directory traversal outside the repository.
            if (normalizedPath.StartsWith('/') ||
                normalizedPath.Split('/').Any(part =>
                    string.IsNullOrWhiteSpace(part) ||
                    part == "." ||
                    part == ".."))
            {
                Console.WriteLine("[Auto-fix] Invalid file path.");
                return;
            }

            try
            {
                // Retrieve the file contents from GitHub.
                IReadOnlyList<RepositoryContent> contents =
                    await _github.Repository.Content.GetAllContents(
                        owner,
                        repo,
                        normalizedPath);

                RepositoryContent? file = contents.FirstOrDefault(item =>
                    string.Equals(
                        item.Path,
                        normalizedPath,
                        StringComparison.Ordinal));

                // Make sure the requested path points to a file.
                if (file == null || file.Type != ContentType.File)
                {
                    Console.ForegroundColor = ConsoleColor.Yellow;
                    Console.WriteLine(
                        $"[Auto-fix] File not found: {normalizedPath}");
                    Console.ResetColor();
                    return;
                }

                // Define important files that require additional confirmation.
                string[] protectedFileNames =
                {
                    "README",
                    "README.md",
                    "README.txt",
                    "LICENSE",
                    "LICENSE.md",
                    "LICENSE.txt",
                    "COPYING",
                    "COPYING.md",
                    "COPYING.txt",
                    ".gitignore",
                    "SECURITY.md",
                    "CONTRIBUTING.md",
                    "CODE_OF_CONDUCT.md"
                };

                // Check whether the requested file is protected.
                string fileName = normalizedPath.Split('/').Last();

                bool isProtectedFile = protectedFileNames.Any(name =>
                    string.Equals(
                        name,
                        fileName,
                        StringComparison.OrdinalIgnoreCase));

                // Require an additional confirmation for important files.
                if (isProtectedFile)
                {
                    Console.ForegroundColor = ConsoleColor.Yellow;
                    Console.WriteLine("\n[Warning] You are trying to delete an important repository file.");
                    Console.WriteLine($"File: {normalizedPath}");
                    Console.ResetColor();

                    Console.Write("Type DELETE to confirm: ");

                    string? confirmation = Console.ReadLine();

                    if (!string.Equals(
                            confirmation?.Trim(),
                            "DELETE",
                            StringComparison.Ordinal))
                    {
                        Console.WriteLine("[Auto-fix] Deletion cancelled.");
                        return;
                    }
                }

                if (string.IsNullOrWhiteSpace(file.Sha))
                {
                    Console.WriteLine("[Auto-fix] Could not get file SHA.");
                    return;
                }

                string message = string.IsNullOrWhiteSpace(commitMessage)
                    ? $"Delete {normalizedPath}"
                    : commitMessage.Trim();

                PrintHeader("DELETE FILE");

                Console.WriteLine($"Repository: {owner}/{repo}");
                Console.WriteLine($"File: {file.Path}");
                Console.WriteLine($"Commit message: {message}");

                Console.ForegroundColor = ConsoleColor.Yellow;
                Console.WriteLine(
                    "\nWarning: This will remove the file from the current branch.");
                Console.WriteLine(
                    "Previous versions may still exist in Git history.");
                Console.ResetColor();

                Console.Write("\nAre you sure you want to delete this file? [y/N]: ");

                string? answer = Console.ReadLine();

                if (!string.Equals(
                        answer?.Trim(),
                        "y",
                        StringComparison.OrdinalIgnoreCase))
                {
                    Console.WriteLine("[Auto-fix] Deletion cancelled.");
                    return;
                }

                // Create a deletion request using the GitHub API.
                var request = new DeleteFileRequest(message, file.Sha);

                await _github.Repository.Content.DeleteFile(
                    owner,
                    repo,
                    normalizedPath,
                    request);

                Console.ForegroundColor = ConsoleColor.Green;
                Console.WriteLine(
                    $"\n[Auto-fix] Successfully deleted: {normalizedPath}");
                Console.ResetColor();
            }
            catch (NotFoundException)
            {
                Console.ForegroundColor = ConsoleColor.Yellow;
                Console.WriteLine(
                    $"[Auto-fix] File or repository not found: {normalizedPath}");
                Console.ResetColor();
            }
            catch (ApiException ex)
            {
                PrintApiError(ex);
            }
            catch (ArgumentException ex)
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine($"[Auto-fix] Invalid argument: {ex.Message}");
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
                return false;
            }
        }

        private static string[] NormalizeSearchPaths(string[]? searchPaths)
        {
            var paths = (searchPaths ?? Array.Empty<string>())
                .Where(path => !string.IsNullOrWhiteSpace(path))
                .Select(path => path.Trim().Trim('/'))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            paths.Insert(0, "");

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
            int statusCode = (int)ex.StatusCode;

            Console.ForegroundColor = ConsoleColor.Red;

            Console.WriteLine("\n========== GITHUB API ERROR ==========");

            switch (statusCode)
            {
                case 401:
                    Console.WriteLine("[401] Unauthorized");
                    Console.WriteLine(
                        "GitHub rejected the authentication credentials.");
                    Console.WriteLine(
                        "Check whether your GitHub token is valid and has not expired.");
                    break;

                case 403:
                    Console.WriteLine("[403] Forbidden");

                    if (ex.Message.Contains(
                            "rate limit",
                            StringComparison.OrdinalIgnoreCase))
                    {
                        Console.WriteLine(
                            "GitHub API rate limit may have been exceeded.");
                        Console.WriteLine(
                            "Wait before making more requests.");
                    }
                    else
                    {
                        Console.WriteLine(
                            "You do not have permission to perform this operation,");
                        Console.WriteLine(
                            "or GitHub has temporarily restricted the request.");
                        Console.WriteLine(
                            "Check your token permissions and repository access.");
                    }

                    break;

                case 404:
                    Console.WriteLine("[404] Not Found");
                    Console.WriteLine(
                        "The repository or requested file could not be found.");
                    Console.WriteLine(
                        "Check the repository name and file path.");
                    break;

                case 409:
                    Console.WriteLine("[409] Conflict");
                    Console.WriteLine(
                        "The operation conflicts with the current repository state.");
                    Console.WriteLine(
                        "Refresh the repository state and try again.");
                    break;

                case 422:
                    Console.WriteLine("[422] Unprocessable Entity");
                    Console.WriteLine(
                        "GitHub could not process the request.");
                    Console.WriteLine(
                        "Check the request parameters and file content.");
                    break;

                case 429:
                    Console.WriteLine("[429] Too Many Requests");
                    Console.WriteLine(
                        "GitHub is receiving too many requests.");
                    Console.WriteLine(
                        "Wait before trying again.");
                    break;

                default:
                    Console.WriteLine(
                        $"[HTTP {statusCode}] Unexpected GitHub API error.");
                    break;
            }

            Console.WriteLine($"\nTechnical details: {ex.Message}");

            Console.WriteLine("======================================");

            Console.ResetColor();
        }
    }
}
