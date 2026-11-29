using System;
using System.Collections.Generic;
using JTLStudio.SDK;

namespace Game.Localization
{
    public static class Loc
    {
        private const string Fallback = "ru";

        private static readonly LanguageCodes Codes = new LanguageCodes();
        private static bool _subscribed;

        public static event Action<string> Changed;

        public static string Lang => JTLSDK.IsCreated ? Codes.ToCode(JTLSDK.Language.Current) : Fallback;

        public static IReadOnlyList<string> SupportedCodes
        {
            get
            {
                var codes = new List<string>();

                if (JTLSDK.IsCreated == false)
                {
                    codes.Add(Fallback);
                    return codes;
                }

                foreach (Language language in JTLSDK.Language.Supported)
                {
                    codes.Add(Codes.ToCode(language));
                }

                return codes;
            }
        }

        internal static void Init()
        {
            if (_subscribed || JTLSDK.IsCreated == false) return;
            JTLSDK.Language.Changed += OnChanged;
            _subscribed = true;
        }

        public static void SetByCode(string code)
        {
            if (JTLSDK.IsCreated == false || string.IsNullOrWhiteSpace(code)) return;
            if (Codes.TryParse(code, out Language language)) JTLSDK.Language.Set(language);
        }

        private static void OnChanged(Language language) => Changed?.Invoke(Codes.ToCode(language));
    }
}
