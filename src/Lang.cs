using System.Globalization;

namespace Zhasni
{
    /// <summary>Dva jazyky, oba texty vždy vedľa seba: L.T("po slovensky", "in English").</summary>
    static class L
    {
        public static bool English = !IsSlovakOrCzech();

        public static string Code { get { return English ? "en" : "sk"; } }

        public static string T(string sk, string en) { return English ? en : sk; }

        /// <summary>Neznámy kód nechá jazyk tak, ako je.</summary>
        public static void Set(string code)
        {
            if (code == "en") English = true;
            else if (code == "sk") English = false;
        }

        static bool IsSlovakOrCzech()
        {
            string ui = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
            return ui == "sk" || ui == "cs";
        }
    }
}
