using MelonLoader;

namespace PotionVR
{
    internal static class Log
    {
        internal static MelonLogger.Instance Instance;

        public static void Msg(string s) => Instance?.Msg(s);
        public static void Warn(string s) => Instance?.Warning(s);
        public static void Error(string s) => Instance?.Error(s);
    }
}
