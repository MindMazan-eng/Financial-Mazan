using System;
using System.Data.SQLite;
using System.Globalization;

namespace Mazandasht.Desktop.Services
{
    public sealed class UserPreferences
    {
        public string SelectedSection { get; set; }
        public int HomeTabIndex { get; set; }
        public int CatalogTabIndex { get; set; }
        public int ScaleTabIndex { get; set; }
        public int ReportsTabIndex { get; set; }
        public int SettingsTabIndex { get; set; }
        public bool ShowToman { get; set; }
        public string Theme { get; set; }

        public UserPreferences()
        {
            SelectedSection = "Home";
            Theme = "Dark";
        }
    }

    /// <summary>Stores presentation preferences per signed-in user in the existing local settings table.</summary>
    public static class UserPreferencesService
    {
        private static string SettingKey(int userId)
        {
            return "UI.Workspace.User." + userId.ToString(CultureInfo.InvariantCulture);
        }

        public static UserPreferences Load(int userId)
        {
            var preferences = new UserPreferences();
            if (userId <= 0) return preferences;

            string value;
            using (var connection = Database.Open())
            using (var command = new SQLiteCommand("SELECT SettingValue FROM AppSettings WHERE SettingKey=@key", connection))
            {
                command.Parameters.AddWithValue("@key", SettingKey(userId));
                var result = command.ExecuteScalar();
                value = result == null || result == DBNull.Value
                    ? null : Convert.ToString(result, CultureInfo.InvariantCulture);
            }

            if (string.IsNullOrWhiteSpace(value)) return preferences;
            var fields = value.Split('|');
            if (fields.Length != 9 || fields[0] != "1") return preferences;

            string section = fields[1];
            if (section == "Home" || section == "Catalog" || section == "Scale" ||
                section == "Reports" || section == "Settings")
                preferences.SelectedSection = section;

            preferences.HomeTabIndex = ParseIndex(fields[2]);
            preferences.CatalogTabIndex = ParseIndex(fields[3]);
            preferences.ScaleTabIndex = ParseIndex(fields[4]);
            preferences.ReportsTabIndex = ParseIndex(fields[5]);
            preferences.SettingsTabIndex = ParseIndex(fields[6]);
            preferences.ShowToman = fields[7] == "1";
            preferences.Theme = fields[8] == "Light" ? "Light" : "Dark";
            return preferences;
        }

        public static void Save(int userId, UserPreferences preferences)
        {
            if (userId <= 0 || preferences == null) return;
            string section = preferences.SelectedSection;
            if (section != "Home" && section != "Catalog" && section != "Scale" &&
                section != "Reports" && section != "Settings") section = "Home";
            string theme = preferences.Theme == "Light" ? "Light" : "Dark";
            string value = string.Join("|", new[]
            {
                "1", section,
                ClampIndex(preferences.HomeTabIndex).ToString(CultureInfo.InvariantCulture),
                ClampIndex(preferences.CatalogTabIndex).ToString(CultureInfo.InvariantCulture),
                ClampIndex(preferences.ScaleTabIndex).ToString(CultureInfo.InvariantCulture),
                ClampIndex(preferences.ReportsTabIndex).ToString(CultureInfo.InvariantCulture),
                ClampIndex(preferences.SettingsTabIndex).ToString(CultureInfo.InvariantCulture),
                preferences.ShowToman ? "1" : "0", theme
            });

            using (var connection = Database.Open())
            using (var command = new SQLiteCommand(
                "INSERT OR REPLACE INTO AppSettings(SettingKey,SettingValue) VALUES(@key,@value)", connection))
            {
                command.Parameters.AddWithValue("@key", SettingKey(userId));
                command.Parameters.AddWithValue("@value", value);
                command.ExecuteNonQuery();
            }
        }

        private static int ParseIndex(string value)
        {
            int result;
            return int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out result)
                ? ClampIndex(result) : 0;
        }

        private static int ClampIndex(int value)
        {
            return value < 0 ? 0 : value > 50 ? 50 : value;
        }
    }
}
