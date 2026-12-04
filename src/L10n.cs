using System;

namespace LiteFinder
{
    internal static class L
    {
        public static bool Chinese;

        public static string T(string english, string chinese)
        {
            return Chinese ? chinese : english;
        }

        public static string F(string english, string chinese, params object[] args)
        {
            return string.Format(Chinese ? chinese : english, args);
        }

        public static string LanguageCode
        {
            get { return Chinese ? "zh" : "en"; }
        }
    }
}