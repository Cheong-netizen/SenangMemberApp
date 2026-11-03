using System;
using System.Globalization;
using Microsoft.Extensions.Localization;

namespace SenangMemberApp.Shared.Services
{
    public class LanguageService
    {
        private readonly IStringLocalizer<LanguageService>? _localizer;

        public LanguageService(IStringLocalizer<LanguageService>? localizer = null)
        {
            _localizer = localizer;
        }

        public string GetText(string key)
        {
            if (string.IsNullOrWhiteSpace(key))
                return string.Empty;

            if (_localizer != null)
            {
                var localized = _localizer[key];
                if (!localized.ResourceNotFound && !string.IsNullOrEmpty(localized.Value))
                {
                    return localized.Value;
                }
            }

            var resourceValue = Resources.Services.LanguageService.ResourceManager.GetString(key, CultureInfo.CurrentUICulture);
            if (!string.IsNullOrEmpty(resourceValue))
            {
                return resourceValue;
            }

            return key;
        }

        public string this[string key] => GetText(key);
    }
}