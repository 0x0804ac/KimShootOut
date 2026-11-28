namespace ShootOut.Preferences
{
    public static class PreferencesConstants
    {
        public const string INPUT_ACTION_ASSET_NAME = "PreferencesGameplay";

        public const string LOCALE_CODE_KOREAN = "ko";
        public const string LOCALE_CODE_ENGLISH = "en";

        public const string PATH_KEYBOARD = "<Keyboard>/";

        public const int PREFERENCES_SLIDER_MIN = 0;
        public const int PREFERENCES_SLIDER_MAX = 100;

        public static string GetPreferencesFilePath(string directory)
        {
            return System.IO.Path.Combine(directory, "preferences.json");
        }
    }
}