
# RepoMedic ✦ Quasar

**A GitHub repository health checker and auto-fix CLI built with C# and .NET 8.**

RepoMedic analyzes GitHub repositories, evaluates their open-source readiness, calculates a health score out of 100, and helps fix missing files directly through the GitHub API.

![Version](https://img.shields.io/badge/version-1.5.0-purple)
![.NET](https://img.shields.io/badge/.NET-8.0-512BD4)
![License](https://img.shields.io/badge/license-MIT-green)

> ⏳ Next release: v2.0.0 — next year.
---

## ✨ Features

### Repository Diagnostics
RepoMedic checks your repository for:

- README.md
- LICENSE
- .gitignore
- GitHub Actions workflows
- CONTRIBUTING.md
- Repository description
- SECURITY.md
- CODE_OF_CONDUCT.md

Each check contributes to an overall repository health score from 0 to 100.

### 🛠️ Auto-fix Center

Missing files? RepoMedic can help you create them directly in your GitHub repository.

- Generate README files using different templates.
- Create LICENSE files using multiple license types.
- Delete repository files through the GitHub API.
- Search for existing files in configurable directories.
- Confirm potentially destructive operations before applying changes.

### 📄 Templates

**README templates:**
- Basic
- OpenSource
- Professional

**LICENSE templates:**
- MIT
- Apache-2.0
- GPL-3.0
- BSD-3-Clause
- ISC

### ⚙️ Configuration

Customize RepoMedic using `.repomedic.json`.

Available settings include:

- Skip individual repository checks.
- Configure file search paths.
- Choose a default README template.
- Choose a default license.
- Customize commit messages.
- Change console colors.

### 📊 JSON Output

Use `--json` to receive structured output suitable for scripts and automation.

Example:

```bash
repomedic owner/repo --json
```

Example response:

```json
{
  "repository": "owner/repo",
  "score": 87,
  "readme": true,
  "license": true,
  "gitignore": true,
  "actions": false,
  "contributing": true,
  "description": true,
  "security": true,
  "codeOfConduct": true
}
```

Skipped checks are represented by `null`.

### 🏆 Achievements

Unlock achievements as you use RepoMedic:

- Perfect Health
- Ghost Repo
- Selective Surgeon
- Silent Assassin

---

## 🚀 Installation

Install RepoMedic as a global .NET tool:

```bash
dotnet tool install --global RepoMedic
```

Update an existing installation:

```bash
dotnet tool update --global RepoMedic
```

---

## 💻 Usage

### Interactive mode

```bash
repomedic
```

Opens the main menu.

### Check a repository

```bash
repomedic owner/repo
```

### Silent mode

```bash
repomedic owner/repo --pro
```

### Skip individual checks

```bash
repomedic owner/repo --skip-readme
repomedic owner/repo --skip-license
```

### JSON output

```bash
repomedic owner/repo --json
```

### Other commands

```bash
repomedic --help
repomedic --achievements
```

---

## 🔐 GitHub Token

RepoMedic uses the GitHub API to inspect and modify repositories.

Without a token, public repository checks can be performed subject to GitHub's unauthenticated API rate limits.

For authenticated access, configure the `GITHUB_TOKEN` environment variable.

**PowerShell:**

```powershell
$env:GITHUB_TOKEN = "YOUR_GITHUB_TOKEN"
```

For Auto-fix operations, the token needs appropriate repository permissions, including Contents: Read and Write.

Never commit your token or share it publicly.

---

## 📝 Configuration Example

Create a `.repomedic.json` file in the working directory:

```json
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
  "ConsoleColor": "Magenta",
  "LicenseType": null,
  "CommitMessage": null,
  "ReadmeTemplate": null
}
```

---

## 🧰 Built With

- C#
- .NET 8
- Octokit
- System.Text.Json
- GitHub REST API

---


## 🤝 Contributing

Contributions, bug reports, and feature suggestions are welcome!

Feel free to open an issue or submit a pull request.

---

## 📜 License

This project is licensed under the MIT License.

---

**RepoMedic — Give your repository a checkup.** ✦
