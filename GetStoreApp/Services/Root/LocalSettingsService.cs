using Microsoft.Windows.Storage;

namespace GetStoreApp.Services.Root
{
    /// <summary>
    /// 应用本地设置服务
    /// </summary>
    internal static class LocalSettingsService
    {
        private static readonly ApplicationDataContainer localSettingsContainer = ApplicationData.GetDefault().LocalSettings;

        /// <summary>
        /// 读取设置选项存储信息
        /// </summary>
        internal static T ReadSetting<T>(string key)
        {
            if (string.IsNullOrEmpty(key))
            {
                return default;
            }

            // 首次启动可能没有这个键，升级后旧值的类型也可能改变。只接受与 T 兼容的值，
            // 其余情况交给各设置项的初始化逻辑处理，避免在启动时直接强制转换。
            return localSettingsContainer.Values.TryGetValue(key, out object value) && value is T setting ? setting : default;
        }

        /// <summary>
        /// 保存设置选项存储信息
        /// </summary>
        internal static void SaveSetting<T>(string key, T value)
        {
            if (string.IsNullOrEmpty(key))
            {
                return;
            }

            localSettingsContainer.Values[key] = value;
        }
    }
}
