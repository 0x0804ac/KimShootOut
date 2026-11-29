namespace ShootOut.Option
{
    public static class OptionConstants
    {
        public const string INPUT_ACTION_ASSET_NAME = "OptionGameplay";

        public const string LOCALE_CODE_KOREAN = "ko";
        public const string LOCALE_CODE_ENGLISH = "en";

        public const string PATH_KEYBOARD = "<Keyboard>/";

        public const int OPTION_SLIDER_MIN = 0;
        public const int OPTION_SLIDER_MAX = 100;

        public static string GetOptionFilePath(string directory)
        {
            return System.IO.Path.Combine(directory, "option.json");
        }
    }
}