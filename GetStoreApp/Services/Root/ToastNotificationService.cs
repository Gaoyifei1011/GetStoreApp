using GetStoreApp.Extensions.DataType.Classes;
using GetStoreApp.Extensions.DataType.Enums;
using Microsoft.Windows.AppNotifications;
using System;
using System.IO;
using System.Threading.Tasks;
using Windows.Data.Xml.Dom;
using Windows.Foundation;
using Windows.Foundation.Diagnostics;
using Windows.System;
using Windows.UI.Notifications;

namespace GetStoreApp.Services.Root
{
    /// <summary>
    /// 应用通知服务
    /// </summary>
    internal static class ToastNotificationService
    {
        internal static ToastNotifier AppToastNotifier { get; } = ToastNotificationManager.CreateToastNotifier();

        internal static AppNotificationManager AppNotificationManager { get; } = AppNotificationManager.Default;

        /// <summary>
        /// 处理应用通知
        /// </summary>
        internal static async Task HandleToastNotificationAsync(string content, bool isLaunched)
        {
            if (string.IsNullOrEmpty(content))
            {
                return;
            }

            // 按参数名读取已解码的操作值，通知中还可能含有其他参数，不能依赖参数顺序。
            string notificationArgs = null;
            foreach (IWwwFormUrlDecoderEntry entry in new WwwFormUrlDecoder(content))
            {
                if (entry.Name is "action")
                {
                    notificationArgs = entry.Value;
                    break;
                }
            }
            if (string.IsNullOrEmpty(notificationArgs))
            {
                return;
            }

            if (notificationArgs is "CheckNetWorkConnection")
            {
                await Launcher.LaunchUriAsync(new("ms-settings:network"));
                if (!isLaunched)
                {
                    Environment.Exit(Environment.ExitCode);
                }
            }
            else if (notificationArgs.StartsWith("OpenDownloadFolder:", StringComparison.Ordinal))
            {
                // 只拆分操作名后的第一个冒号，保留 Windows 盘符中的冒号和后面的完整路径。
                string[] splitList = notificationArgs.Split(':', 2);
                if (splitList.Length > 1)
                {
                    if (Directory.Exists(splitList[1]))
                    {
                        await Launcher.LaunchFolderPathAsync(splitList[1]);
                    }
                    else
                    {
                        await Launcher.LaunchFolderPathAsync(Path.GetTempPath());
                    }
                }

                if (!isLaunched)
                {
                    Environment.Exit(Environment.ExitCode);
                }
            }
            else if (notificationArgs is "OpenSettings")
            {
                await Launcher.LaunchUriAsync(new("ms-settings:appsfeatures"));
                if (!isLaunched)
                {
                    Environment.Exit(Environment.ExitCode);
                }
            }
            else if (notificationArgs.Contains("OpenApp"))
            {
                AppLaunchArguments appLaunchArguments = new()
                {
                    AppLaunchKind = AppLaunchKind.ToastNotification,
                    IsLaunched = isLaunched
                };

                appLaunchArguments.SubParameterList.Add("OpenApp");
                DesktopLaunchService.SignalAppLaunchActivated(appLaunchArguments);
            }
            else if (notificationArgs.Contains("ViewDownloadPage"))
            {
                AppLaunchArguments appLaunchArguments = new()
                {
                    AppLaunchKind = AppLaunchKind.ToastNotification,
                    IsLaunched = isLaunched
                };

                appLaunchArguments.SubParameterList.Add("ViewDownloadPage");
                DesktopLaunchService.SignalAppLaunchActivated(appLaunchArguments);
            }
        }

        /// <summary>
        /// 显示通知
        /// </summary>
        internal static void Show(AppNotification appNotification)
        {
            if (appNotification is null)
            {
                return;
            }

            try
            {
                if (AppNotificationManager.IsSupported())
                {
                    AppNotificationManager.Show(appNotification);
                }
                else
                {
                    XmlDocument notificationDocument = new();
                    notificationDocument.LoadXml(appNotification.Payload);
                    ToastNotification toastNotification = new(notificationDocument);
                    AppToastNotifier.Show(toastNotification);
                }
            }
            catch (Exception e)
            {
                LogService.WriteLog(LoggingLevel.Error, nameof(GetStoreApp), nameof(ToastNotificationService), nameof(Show), 1, e);
            }
        }
    }
}
