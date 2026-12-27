using GetStoreAppInstaller.Extensions.DataType.Constant;
using GetStoreAppInstaller.Services.Root;
using GetStoreAppInstaller.WindowsAPI.PInvoke.User32;
using Microsoft.UI.Xaml;
using System;
using System.Collections.Generic;
using System.Globalization;
using Windows.Globalization;

namespace GetStoreAppInstaller.Services.Settings
{
    /// <summary>
    /// 应用语言设置服务
    /// </summary>
    internal static class LanguageService
    {
        private static readonly string settingsKey = ConfigKey.LanguageKey;

        internal static string DefaultAppLanguage { get; private set; }

        internal static FlowDirection FlowDirection { get; private set; }

        internal static string AppLanguage { get; private set; }

        private static IReadOnlyList<string> AppLanguageList { get; } = ApplicationLanguages.ManifestLanguages;

        /// <summary>
        /// 应用在初始化前获取设置存储的语言值，如果设置值为空，设定默认的应用语言值
        /// </summary>
        internal static void InitializeLanguage()
        {
            foreach (string language in AppLanguageList)
            {
                if (string.Equals(language, "en-US", StringComparison.OrdinalIgnoreCase))
                {
                    DefaultAppLanguage = language;
                    break;
                }
            }

            AppLanguage = LocalSettingsService.ReadSetting<string>(settingsKey);

            // 在设置语言覆盖值之前完成检查，避免把已经失效的标签传给系统。
            if (!IsSupportedLanguage(AppLanguageList, AppLanguage))
            {
                AppLanguage = DefaultAppLanguage;
            }

            ApplicationLanguages.PrimaryLanguageOverride = AppLanguage;
            CultureInfo cultureInfo = CultureInfo.GetCultureInfo(AppLanguage);
            CultureInfo.DefaultThreadCurrentUICulture = cultureInfo;
            FlowDirection = cultureInfo.TextInfo.IsRightToLeft ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;
            User32Library.SetProcessDefaultLayout(Convert.ToUInt32(cultureInfo.TextInfo.IsRightToLeft));
        }

        /// <summary>
        /// 检查本地设置中的语言标签是否仍在当前安装包的语言清单中。
        /// 首次启动时设置可能为空，升级后旧版本的语言资源也可能已被移除。
        /// </summary>
        private static bool IsSupportedLanguage(IReadOnlyList<string> languageList, string candidate)
        {
            if (string.IsNullOrEmpty(candidate))
            {
                return false;
            }

            // 语言标签与当前界面文化无关。忽略大小写，但仍要求完整标签匹配，
            // 例如 en-us 可以匹配 en-US，单独的 en 不能代替 en-US。
            foreach (string language in languageList)
            {
                if (string.Equals(language, candidate, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
