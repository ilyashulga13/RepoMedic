namespace repomedic.Models
{
    public class RepoCheckResult
    {
        public string Repository { get; set; } = string.Empty;

        public int Score { get; set; }

        public bool? Readme { get; set; }
        public bool? License { get; set; }
        public bool? Gitignore { get; set; }
        public bool? Actions { get; set; }
        public bool? Contributing { get; set; }
        public bool? Description { get; set; }
        public bool? Security { get; set; }
        public bool? CodeOfConduct { get; set; }
    }
}