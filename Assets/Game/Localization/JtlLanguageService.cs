using System;
using System.Collections.Generic;

namespace Game.Localization
{
    public class JtlLanguageService : ILanguageService, IDisposable
    {
        public JtlLanguageService()
        {
            Loc.Changed += OnLanguageSwitched;
        }

        public event Action<string> LanguageChanged;

        public string CurrentLanguage => Loc.Lang;

        public void SwitchToNextLanguage()
        {
            IReadOnlyList<string> supported = Loc.SupportedCodes;

            if (supported.Count == 0)
            {
                return;
            }

            int index = IndexOf(supported, Loc.Lang);
            int nextIndex = index < 0 ? 0 : (index + 1) % supported.Count;
            SwitchTo(supported[nextIndex]);
        }

        public void SwitchTo(string languageCode)
        {
            if (string.IsNullOrEmpty(languageCode))
            {
                return;
            }

            Loc.SetByCode(languageCode.ToLower());
        }

        public void Dispose()
        {
            Loc.Changed -= OnLanguageSwitched;
        }

        private int IndexOf(IReadOnlyList<string> codes, string code)
        {
            for (int i = 0; i < codes.Count; i++)
            {
                if (codes[i] == code)
                {
                    return i;
                }
            }

            return -1;
        }

        private void OnLanguageSwitched(string languageCode)
        {
            LanguageChanged?.Invoke(languageCode);
        }
    }
}
