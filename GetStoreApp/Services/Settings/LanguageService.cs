using GetStoreApp.Extensions.DataType.Constant;
using GetStoreApp.Services.Root;
using GetStoreApp.WindowsAPI.PInvoke.User32;
using Microsoft.UI.Xaml;
using Microsoft.Windows.Globalization;
using System;
using System.Collections.Generic;
using System.Globalization;

namespace GetStoreApp.Services.Settings
{
    /// <summary>
    /// 应用语言设置服务
    /// </summary>
    internal static class LanguageService
    {
        private static readonly string settingsKey = ConfigKey.LanguageKey;

        internal static KeyValuePair<string, string> DefaultAppLanguage { get; private set; }

        internal static KeyValuePair<string, string> AppLanguage { get; private set; }

        internal static FlowDirection FlowDirection { get; private set; }

        private static IReadOnlyList<string> AppLanguageList { get; } = ApplicationLanguages.ManifestLanguages;

        internal static List<KeyValuePair<string, string>> LanguageList { get; } = [];

        /// <summary>
        /// 应用在初始化前获取设置存储的语言值，如果设置值为空，设定默认的应用语言值
        /// </summary>
        internal static void InitializeLanguage()
        {
            InitializeLanguageList();
            DefaultAppLanguage = LanguageList.Find(item => string.Equals(item.Key, "en-US", StringComparison.OrdinalIgnoreCase));
            AppLanguage = GetLanguage();
        }

        /// <summary>
        /// 初始化应用语言信息列表
        /// </summary>
        private static void InitializeLanguageList()
        {
            // 语言列表为静态集合。重新初始化前先清除旧项，避免重复添加清单中的语言。
            LanguageList.Clear();
            foreach (string appLanguage in AppLanguageList)
            {
                CultureInfo culture = CultureInfo.GetCultureInfo(appLanguage);
                LanguageList.Add(KeyValuePair.Create(culture.Name, culture.NativeName));
            }
            LanguageList.Sort((item1, item2) => item1.Key.CompareTo(item2.Key));
        }

        /// <summary>
        /// 当设置中的键值为空时，判断当前系统语言是否存在于语言列表中
        /// </summary>
        private static bool IsExistsInLanguageList(CultureInfo currentCulture, out KeyValuePair<string, string> language)
        {
            if (string.IsNullOrEmpty(currentCulture?.Name))
            {
                language = default;
                return false;
            }

            foreach (KeyValuePair<string, string> languageItem in LanguageList)
            {
                // 匹配完整语言标签或以连字符分隔的子标签。只比较字符串前缀会误匹配其他语言。
                if (string.Equals(languageItem.Key, currentCulture.Name, StringComparison.OrdinalIgnoreCase) || languageItem.Key.StartsWith(currentCulture.Name + "-", StringComparison.OrdinalIgnoreCase))
                {
                    language = languageItem;
                    return true;
                }
            }

            language = new();
            return false;
        }

        /// <summary>
        /// 获取设置存储的语言值，如果设置没有存储，使用默认值
        /// </summary>
        private static KeyValuePair<string, string> GetLanguage()
        {
            string language = LocalSettingsService.ReadSetting<string>(settingsKey);

            // 当前系统语言和当前系统语言的父区域性的语言
            CultureInfo currentCultureInfo = CultureInfo.CurrentCulture;
            CultureInfo currentParentCultureInfo = CultureInfo.CurrentCulture.Parent;
            bool existResult = false;

            if (string.IsNullOrEmpty(language))
            {
                // 判断当前系统语言是否存在应用默认添加的语言列表中
                existResult = IsExistsInLanguageList(currentCultureInfo, out KeyValuePair<string, string> currentLanguage);

                // 如果存在，设置存储值和应用初次设置的语言为当前系统的语言
                if (existResult)
                {
                    SetLanguage(currentLanguage);
                    FlowDirection = currentCultureInfo.TextInfo.IsRightToLeft ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;
                    User32Library.SetProcessDefaultLayout(Convert.ToUInt32(currentCultureInfo.TextInfo.IsRightToLeft));
                    return currentLanguage;
                }
                else
                {
                    existResult = IsExistsInLanguageList(currentParentCultureInfo, out KeyValuePair<string, string> currentParentLanguage);

                    // 如果存在，设置存储值和应用初次设置的语言为当前系统语言的父区域性的语言
                    if (existResult)
                    {
                        SetLanguage(currentParentLanguage);
                        CultureInfo.DefaultThreadCurrentUICulture = currentParentCultureInfo;
                        FlowDirection = currentParentCultureInfo.TextInfo.IsRightToLeft ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;
                        User32Library.SetProcessDefaultLayout(Convert.ToUInt32(currentParentCultureInfo.TextInfo.IsRightToLeft));
                        return currentParentLanguage;
                    }

                    // 不存在，设置存储值和应用初次设置的语言为默认语言：English(United States)
                    else
                    {
                        SetLanguage(DefaultAppLanguage);
                        CultureInfo defaultCultureInfo = CultureInfo.GetCultureInfo(DefaultAppLanguage.Key);
                        CultureInfo.DefaultThreadCurrentUICulture = defaultCultureInfo;
                        FlowDirection = defaultCultureInfo.TextInfo.IsRightToLeft ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;
                        User32Library.SetProcessDefaultLayout(Convert.ToUInt32(defaultCultureInfo.TextInfo.IsRightToLeft));
                        return DefaultAppLanguage;
                    }
                }
            }
            else
            {
                // 用户可能保留着旧版本的语言设置。先在当前清单中查找，未找到时回退到默认语言。
                KeyValuePair<string, string> languageKey = LanguageList.Find(item => string.Equals(item.Key, language, StringComparison.OrdinalIgnoreCase));
                if (string.IsNullOrEmpty(languageKey.Key))
                {
                    languageKey = DefaultAppLanguage;
                    SetLanguage(languageKey);
                }
                CultureInfo savedCultureInfo = CultureInfo.GetCultureInfo(languageKey.Key);
                CultureInfo.DefaultThreadCurrentUICulture = savedCultureInfo;
                FlowDirection = savedCultureInfo.TextInfo.IsRightToLeft ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;
                User32Library.SetProcessDefaultLayout(Convert.ToUInt32(savedCultureInfo.TextInfo.IsRightToLeft));
                return languageKey;
            }
        }

        /// <summary>
        /// 语言发生修改后修改设置存储的语言值
        /// </summary>
        internal static void SetLanguage(KeyValuePair<string, string> language)
        {
            AppLanguage = language;
            LocalSettingsService.SaveSetting(settingsKey, language.Key);
            Windows.Globalization.ApplicationLanguages.PrimaryLanguageOverride = language.Key;
        }
    }
}
