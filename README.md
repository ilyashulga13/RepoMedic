# RepoMedic

[![Version](https://img.shields.io/badge/Release-v1.4.0_Nebula-purple?style=for-the-badge)](https://github.com/ilyashulga13/RepoMedic/releases)
<br />

[![NuGet](https://img.shields.io/nuget/v/RepoMedic.svg)](https://www.nuget.org/packages/RepoMedic)
[![Publish to NuGet](https://github.com/ilyashulga13/RepoMedic/actions/workflows/publish.yml/badge.svg?branch=main)](https://github.com/ilyashulga13/RepoMedic/actions/workflows/publish.yml?branch=main)

> [!NOTE]
> The upcoming **v1.5.0** update is delayed. Thank you for your patience!

RepoMedic is a simple and fast CLI tool written in C# that checks the health of your GitHub repository. It verifies if your project has the essential files and settings needed for open-source development and gives it a score out of 100.

## Why use RepoMedic?

When starting a new project, it is easy to forget the small but crucial details that make a repository look professional. RepoMedic automates this check. It acts like a doctor for your repository, telling you exactly what is missing and how to fix it before you share your project with the world.

## Features

- Checks for `README.md`, `.gitignore`, and `LICENSE` (supports `LICENSE`, `LICENSE.md`, `LICENSE.txt`).
- Checks if GitHub Actions are set up (in the `.github/workflows` folder).
- Checks for `CONTRIBUTING.md` and Repository Description.
- Checks for `SECURITY.md` and `CODE_OF_CONDUCT.md`.
- **Flexible:** Skip checks using interactive prompts, command-line flags, or a `.repomedic.json` configuration file.
- **Customizable:** Configure file search paths and console colors using `.repomedic.json`.
- **Interactive:** Check multiple repositories without restarting the program.
- Gives a final "Doctor's Verdict" based on your score.
- **Pro Mode (`--pro`, `--silent`, `--quiet`):** Designed for CI/CD pipelines. Disables interactive prompts and returns a non-zero exit code if the score is below 50.
- **Achievements System:** Unlock special achievements for your activity. View them using `--achievements` or `-a`.
- **Command-line shortcuts:** Access help using `--help` or `-h`.

## Installation

Make sure you have the [.NET SDK](https://dotnet.microsoft.com/download) installed. Then open your terminal and run:

    dotnet tool install --global RepoMedic

## Updating

To update RepoMedic to the latest version, run:

    dotnet tool update --global RepoMedic

## Usage

Once installed, simply run:

    repomedic

You can also pass a repository directly:

    repomedic owner/repo

Or use a GitHub URL:

    repomedic https://github.com/owner/repo

### Command-line options

| Command | Description |
|---|---|
| `--help`, `-h` | Display the help menu |
| `--achievements`, `-a` | Display unlocked achievements |
| `--pro` | Enable Pro Mode |
| `--silent`, `--quiet` | Run without interactive prompts |
| `--skip-readme` | Skip the README check |
| `--skip-license` | Skip the LICENSE check |

### Pro Mode

For CI/CD pipelines, you can pass arguments directly:

    repomedic --pro owner/repo

Pro Mode uses the `GITHUB_TOKEN` environment variable for authentication. It disables interactive prompts and returns an exit code based on the repository's score.

## Configuration

RepoMedic supports a `.repomedic.json` configuration file that allows you to customize checks, file search paths, and console colors.

Example configuration:

    {
      "SkipReadme": false,
      "SkipLicense": false,
      "SkipGitignore": false,
      "SkipActions": false,
      "SkipContributing": false,
      "SkipDescription": false,
      "SkipSecurity": false,
      "SkipCodeOfConduct": false,
      "SearchPaths": ["", ".github", "docs"],
      "ConsoleColor": "Magenta"
    }

### Configuration options

| Option | Description |
|---|---|
| `SkipReadme` | Skip the README check |
| `SkipLicense` | Skip the LICENSE check |
| `SkipGitignore` | Skip the .gitignore check |
| `SkipActions` | Skip the GitHub Actions check |
| `SkipContributing` | Skip the CONTRIBUTING.md check |
| `SkipDescription` | Skip the repository description check |
| `SkipSecurity` | Skip the SECURITY.md check |
| `SkipCodeOfConduct` | Skip the CODE_OF_CONDUCT.md check |
| `SearchPaths` | Customize the directories where files are searched |
| `ConsoleColor` | Customize the console theme color |

The configuration file is optional. RepoMedic uses its default settings if the file is missing.

## Example

    Checking: owner/repo

    Checking repository...

    [OK] README.md found!
    [OK] .gitignore found!
    [OK] LICENSE found!
    [OK] GitHub Actions found!
    [OK] CONTRIBUTING.md found!
    [OK] Repository Description found!
    [OK] SECURITY.md found!
    [OK] CODE_OF_CONDUCT.md found!

    ----------------------------------------
    Your score: 100/100
    PERFECT! Your repository is in ideal health!

### How the Scoring Works

RepoMedic checks 8 repository health indicators:

- **README.md**
- **.gitignore**
- **LICENSE**
- **GitHub Actions**
- **CONTRIBUTING.md**
- **Repository Description**
- **SECURITY.md**
- **CODE_OF_CONDUCT.md**

Each check contributes to the final score. If you skip checks using configuration or supported options, the score is recalculated dynamically.

## Why should I use a token?

Without a token, GitHub allows 60 API requests per hour. By providing a Personal Access Token (PAT), the limit increases to up to 5000 requests per hour.

The token is not saved anywhere; it is only used for the current session, unless you explicitly configure your environment to provide it.

## Build from source

If you want to test the code or contribute:

1. Clone the repository:

       git clone https://github.com/ilyashulga13/RepoMedic.git

2. Go to the project folder:

       cd RepoMedic

3. Run the application:

       dotnet run

## Contributing

I'm still learning, so any help is awesome! If you have ideas, bug reports, or improvements, feel free to open an Issue or send a Pull Request.

## About me

Hey! I'm Ilya, a developer learning C#. I built this tool to practice programming and help developers improve their repositories. I'm constantly updating it, so let me know what you think!

## License

This project uses the MIT License. You can read the details in the [LICENSE](LICENSE) file.
