using System;
using System.IO;
using System.Text;
using System.Web.Script.Serialization;
using CrosshairStudio.Models;

namespace CrosshairStudio.Services
{
    public static class ConfigService
    {
        private static readonly JavaScriptSerializer Serializer = new JavaScriptSerializer();

        public static string GetConfigPath()
        {
            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            string localPath = Path.Combine(baseDir, "settings.json");

            try
            {
                if (File.Exists(localPath))
                {
                    return localPath;
                }
                // Verify write access to local folder for portable mode
                string probe = Path.Combine(baseDir, ".write_test.tmp");
                File.WriteAllText(probe, "ok");
                File.Delete(probe);
                return localPath;
            }
            catch
            {
                string appData = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "CrosshairStudio");
                if (!Directory.Exists(appData))
                {
                    Directory.CreateDirectory(appData);
                }
                return Path.Combine(appData, "settings.json");
            }
        }

        public static AppConfig Load()
        {
            string path = GetConfigPath();
            if (!File.Exists(path))
            {
                AppConfig fresh = new AppConfig();
                Save(fresh);
                return fresh;
            }

            try
            {
                string json = File.ReadAllText(path, Encoding.UTF8);
                AppConfig loaded = Serializer.Deserialize<AppConfig>(json);
                if (loaded == null) return new AppConfig();
                if (loaded.Profiles == null || loaded.Profiles.Count == 0)
                {
                    loaded.Profiles = AppConfig.GetDefaultPresets();
                }
                if (loaded.ActiveSettings == null)
                {
                    loaded.ActiveSettings = loaded.Profiles[0].Clone();
                }
                if (loaded.ActiveProfileIndex < 0 || loaded.ActiveProfileIndex >= loaded.Profiles.Count)
                {
                    loaded.ActiveProfileIndex = 0;
                }
                return loaded;
            }
            catch
            {
                return new AppConfig();
            }
        }

        public static void Save(AppConfig config)
        {
            if (config == null) return;
            try
            {
                string rawJson = Serializer.Serialize(config);
                string pretty = FormatJson(rawJson);
                File.WriteAllText(GetConfigPath(), pretty, Encoding.UTF8);
            }
            catch
            {
            }
        }

        public static string ExportProfileCode(CrosshairSettings settings)
        {
            if (settings == null) return "";
            CrosshairSettings copy = settings.Clone();
            return Serializer.Serialize(copy);
        }

        public static CrosshairSettings ImportProfileCode(string code)
        {
            if (string.IsNullOrWhiteSpace(code)) return null;
            try
            {
                CrosshairSettings imported = Serializer.Deserialize<CrosshairSettings>(code.Trim());
                if (imported == null) return null;
                if (string.IsNullOrWhiteSpace(imported.Name))
                {
                    imported.Name = "Imported Crosshair";
                }
                if (string.IsNullOrWhiteSpace(imported.ColorHex))
                {
                    imported.ColorHex = "#00F0FF";
                }
                return imported;
            }
            catch
            {
                return null;
            }
        }

        private static string FormatJson(string json)
        {
            if (string.IsNullOrEmpty(json)) return json;
            StringBuilder sb = new StringBuilder();
            int indent = 0;
            bool inQuotes = false;
            bool escaped = false;

            foreach (char ch in json)
            {
                if (escaped)
                {
                    sb.Append(ch);
                    escaped = false;
                    continue;
                }
                if (ch == '\\' && inQuotes)
                {
                    sb.Append(ch);
                    escaped = true;
                    continue;
                }
                if (ch == '"')
                {
                    inQuotes = !inQuotes;
                    sb.Append(ch);
                    continue;
                }
                if (!inQuotes)
                {
                    if (ch == '{' || ch == '[')
                    {
                        sb.Append(ch);
                        sb.AppendLine();
                        indent++;
                        sb.Append(new string(' ', indent * 2));
                    }
                    else if (ch == '}' || ch == ']')
                    {
                        sb.AppendLine();
                        indent = Math.Max(0, indent - 1);
                        sb.Append(new string(' ', indent * 2));
                        sb.Append(ch);
                    }
                    else if (ch == ',')
                    {
                        sb.Append(ch);
                        sb.AppendLine();
                        sb.Append(new string(' ', indent * 2));
                    }
                    else if (ch == ':')
                    {
                        sb.Append(": ");
                    }
                    else
                    {
                        sb.Append(ch);
                    }
                }
                else
                {
                    sb.Append(ch);
                }
            }
            return sb.ToString();
        }
    }
}
