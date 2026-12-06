
using System.Reflection;

namespace repomedic.Services
{
    public class LicenseTemplateService
    {
        private const string ResourcePrefix =
            "repomedic.Templates.LICENSE.";

        private static readonly Dictionary<string, string> Licenses =
            new(StringComparer.OrdinalIgnoreCase)
            {
                ["MIT"] = "MIT.txt",
                ["Apache-2.0"] = "Apache-2.0.txt",
                ["GPL-3.0"] = "GPL-3.0.txt",
                ["BSD-3-Clause"] = "BSD-3-Clause.txt",
                ["ISC"] = "ISC.txt"
            };

        public string[] GetAvailableLicenses()
        {
            return Licenses.Keys.ToArray();
        }

        public string GenerateLicense(
            string licenseType,
            string? copyrightHolder = null)
        {
            if (string.IsNullOrWhiteSpace(licenseType))
            {
                throw new ArgumentException(
                    "License type cannot be empty!",
                    nameof(licenseType));
            }

            if (!Licenses.TryGetValue(
                licenseType.Trim(),
                out string? fileName))
            {
                throw new ArgumentException(
                    $"Unsupported license type: {licenseType}",
                    nameof(licenseType));
            }

            string template = GetTemplate(fileName);

            if (template.Contains("{{COPYRIGHT_HOLDER}}") &&
                string.IsNullOrWhiteSpace(copyrightHolder))
            {
                throw new ArgumentException(
                    "Copyright holder cannot be empty!",
                    nameof(copyrightHolder));
            }

            template = template.Replace(
                "{{YEAR}}",
                DateTime.Now.Year.ToString());

            template = template.Replace(
                "{{COPYRIGHT_HOLDER}}",
                copyrightHolder ?? "");

            return template;
        }

        public bool RequiresCopyrightHolder(string licenseType)
        {
            if (string.IsNullOrWhiteSpace(licenseType) ||
                !Licenses.TryGetValue(
                    licenseType.Trim(),
                    out string? fileName))
            {
                throw new ArgumentException(
                    $"Unsupported license type: {licenseType}",
                    nameof(licenseType));
            }

            string template = GetTemplate(fileName);

            return template.Contains("{{COPYRIGHT_HOLDER}}");
        }

        private string GetTemplate(string fileName)
        {
            var assembly = Assembly.GetExecutingAssembly();

            string resourceName = ResourcePrefix + fileName;

            using Stream? stream =
                assembly.GetManifestResourceStream(resourceName);

            if (stream == null)
            {
                throw new FileNotFoundException(
                    $"License template not found: {fileName}");
            }

            using var reader = new StreamReader(stream);

            return reader.ReadToEnd();
        }

        // Backward compatibility with the previous MIT implementation.
        public string GenerateMitLicense(string copyrightHolder)
        {
            return GenerateLicense("MIT", copyrightHolder);
        }

        public string GetMitTemplate()
        {
            return GetTemplate("MIT.txt");
        }
    }
}
