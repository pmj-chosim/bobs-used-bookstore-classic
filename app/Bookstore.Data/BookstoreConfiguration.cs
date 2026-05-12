using System;
using System.Collections.Generic;
using System.Configuration;

namespace BobsBookstoreClassic.Data
{
    public sealed class BookstoreConfiguration
    {
        private static readonly Lazy<BookstoreConfiguration> Lazy = new Lazy<BookstoreConfiguration>(() => new BookstoreConfiguration());

        private static BookstoreConfiguration Instance => Lazy.Value;

        private readonly Dictionary<string, string> _appSettings = new Dictionary<string, string>();
        private readonly Dictionary<string, string> _connectionStrings = new Dictionary<string, string>();

        private BookstoreConfiguration()
        {
            // Load from ConfigurationManager (app.config / web.config) if available
            try
            {
                foreach (string key in ConfigurationManager.AppSettings)
                {
                    _appSettings[key] = ConfigurationManager.AppSettings[key];
                }

                foreach (ConnectionStringSettings connectionStringSettings in ConfigurationManager.ConnectionStrings)
                {
                    _connectionStrings[connectionStringSettings.Name] = connectionStringSettings.ConnectionString;
                }
            }
            catch
            {
                // ConfigurationManager may not be available in all environments
            }

            // Environment variables override config file values
            foreach (var key in _appSettings.Keys)
            {
                var envValue = Environment.GetEnvironmentVariable(key);
                if (envValue != null)
                {
                    _appSettings[key] = envValue;
                }
            }
        }

        /// <summary>
        /// Initializes settings from IConfiguration (appsettings.json, environment variables, etc.)
        /// Call this from Program.cs after building the configuration.
        /// </summary>
        public static void Initialize(Microsoft.Extensions.Configuration.IConfiguration configuration)
        {
            // Load AppSettings section
            var appSettings = configuration.GetSection("AppSettings");
            foreach (var child in appSettings.GetChildren())
            {
                Instance._appSettings[child.Key] = child.Value ?? string.Empty;
            }

            // Load Services section (Services/Authentication, etc.)
            var services = configuration.GetSection("Services");
            foreach (var child in services.GetChildren())
            {
                Instance._appSettings[$"Services/{child.Key}"] = child.Value ?? string.Empty;
            }

            // Load Authentication section
            var auth = configuration.GetSection("Authentication");
            LoadNestedSection(auth, "Authentication", Instance._appSettings);

            // Load Files section
            var files = configuration.GetSection("Files");
            foreach (var child in files.GetChildren())
            {
                Instance._appSettings[$"Files/{child.Key}"] = child.Value ?? string.Empty;
            }

            // Load connection strings
            var connectionStrings = configuration.GetSection("ConnectionStrings");
            foreach (var child in connectionStrings.GetChildren())
            {
                Instance._connectionStrings[child.Key] = child.Value ?? string.Empty;
            }
        }

        private static void LoadNestedSection(Microsoft.Extensions.Configuration.IConfigurationSection section, string prefix, Dictionary<string, string> target)
        {
            foreach (var child in section.GetChildren())
            {
                var key = $"{prefix}/{child.Key}";
                if (child.Value != null)
                {
                    target[key] = child.Value;
                }
                else
                {
                    LoadNestedSection(child, key, target);
                }
            }
        }

        public static void AddSetting(string key, string value)
        {
            Instance._appSettings[key] = value;
        }

        public static string GetSetting(string key)
        {
            return Instance._appSettings.TryGetValue(key, out var value) ? value : string.Empty;
        }

        public static T GetSetting<T>(string key)
        {
            var value = Instance._appSettings[key];
            return (T)Convert.ChangeType(value, typeof(T));
        }

        public static void AddConnectionString(string key, string value)
        {
            Instance._connectionStrings[key] = value;
        }

        public static string GetConnectionString(string key)
        {
            return Instance._connectionStrings.TryGetValue(key, out var value) ? value : string.Empty;
        }
    }
}
