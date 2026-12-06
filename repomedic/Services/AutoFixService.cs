
using Octokit;

namespace repomedic.Services
{
    public class AutoFixService
    {
        private readonly GitHubClient _github;
        private readonly LicenseTemplateService _licenseTemplateService;

        public AutoFixService(GitHubClient github)
        {
            _github = github;
            _licenseTemplateService = new LicenseTemplateService();
        }

        public async Task CreateMitLicenseAsync(
            string owner,
            string repo,
            string copyrightHolder,
            string[] searchPaths,
            string commitMessage)
        {
            // 1. Check whether LICENSE already exists.
            foreach (string searchPath in searchPaths)
            {
                string path = string.IsNullOrEmpty(searchPath)
                    ? "LICENSE"
                    : $"{searchPath.TrimEnd('/')}/LICENSE";

                try
                {
                    await _github.Repository.Content
                        .GetAllContents(owner, repo, path);

                    Console.WriteLine(
                        $"LICENSE already exists: {path}");

                    return;
                }
                catch (NotFoundException)
                {
                    // File not found. Continue searching.
                }
            }

            // 2. Generate MIT License.
            string licenseContent =
                _licenseTemplateService.GenerateMitLicense(
                    copyrightHolder);

            // 3. Validate commit message.
            if (string.IsNullOrWhiteSpace(commitMessage))
            {
                commitMessage = "Add MIT License";
            }

            var request = new CreateFileRequest(
                commitMessage,
                licenseContent);

            // 4. Ask for user confirmation.
            Console.WriteLine(
                "\nRepoMedic is ready to create LICENSE.");

            Console.WriteLine("Target: LICENSE");
            Console.WriteLine($"Commit message: {commitMessage}");
            Console.Write("Continue? [y/N]: ");

            string? answer = Console.ReadLine();

            if (!string.Equals(
                answer,
                "y",
                StringComparison.OrdinalIgnoreCase))
            {
                Console.WriteLine("Operation cancelled!");
                return;
            }

            // 5. Create LICENSE through GitHub API.
            try
            {
                await _github.Repository.Content.CreateFile(
                    owner,
                    repo,
                    "LICENSE",
                    request);

                Console.WriteLine(
                    "MIT License successfully created!");
            }
            catch (ApiException ex)
            {
                Console.WriteLine(
                    $"GitHub API error: {ex.Message}");
            }
        }
    }
}
