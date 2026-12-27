using GetStoreApp.Extensions.DataType.Classes;
using GetStoreApp.Extensions.DataType.Enums;
using GetStoreApp.Models;
using GetStoreApp.WindowsAPI.PInvoke.Shell32;
using Microsoft.Windows.AppLifecycle;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using Windows.ApplicationModel.Activation;
using Windows.ApplicationModel.DataTransfer;
using Windows.ApplicationModel.DataTransfer.ShareTarget;
using Windows.Foundation.Collections;
using Windows.System;
using WinRT;

namespace GetStoreApp.Services.Root
{
    /// <summary>
    /// 桌面应用启动服务
    /// </summary>
    internal static partial class DesktopLaunchService
    {
        private static ReadOnlyCollection<TypeModel> TypeCollection { get; } =
        [
            new() { InternalName = "url", ShortName = "url" },
            new() { InternalName = "ProductId", ShortName = "pid" }
        ];

        private static ReadOnlyCollection<ChannelModel> ChannelCollection { get; } =
        [
            new() { InternalName = "WIF", ShortName = "wif" },
            new() { InternalName = "WIS", ShortName = "wis" },
            new() { InternalName = "RP", ShortName = "rp" },
            new() { InternalName = "Retail", ShortName = "rt" }
        ];

        internal static AppLaunchArguments AppLaunchArguments { get; private set; }

        internal static event EventHandler<AppLaunchArguments> AppLaunchActivated;

        // 只在选项位置识别参数，避免把值误当作下一个开关。
        private static AppLaunchArguments ParseConsoleArguments(IReadOnlyList<string> arguments, bool isLaunched)
        {
            string type = null;
            string channel = null;
            string link = null;
            // 每个选项与紧随其后的值成对读取，值即使形似开关也只消费一次。
            // 末尾缺少值时停止读取，重复选项保留第一个非 null 的值，参数顺序不影响输出位置。
            for (int i = 0; i + 1 < arguments.Count; i += 2)
            {
                switch (arguments[i]?.ToLowerInvariant())
                {
                    case "-t" or "--type":
                        type ??= arguments[i + 1];
                        break;
                    case "-c" or "--channel":
                        channel ??= arguments[i + 1];
                        break;
                    case "-l" or "--link":
                        link ??= arguments[i + 1];
                        break;
                }
            }

            AppLaunchArguments result = new() { AppLaunchKind = AppLaunchKind.Console, IsLaunched = isLaunched };
            // 页面按类型、渠道、链接的固定顺序读取参数。缺失的索引仍用 -1 表示，以沿用页面默认值。
            result.SubParameterList.Add(FindOptionIndex(TypeCollection, item => item.ShortName, type).ToString());
            result.SubParameterList.Add(FindOptionIndex(ChannelCollection, item => item.ShortName, channel).ToString());
            result.SubParameterList.Add(string.IsNullOrEmpty(link) ? "PlaceHolderText" : link);
            return result;

            static int FindOptionIndex<T>(IReadOnlyList<T> options, Func<T, string> getName, string value)
            {
                for (int i = 0; i < options.Count; i++)
                {
                    if (string.Equals(getName(options[i]), value, StringComparison.OrdinalIgnoreCase))
                    {
                        return i;
                    }
                }
                return -1;
            }
        }

        /// <summary>
        /// 处理桌面应用启动的方式
        /// </summary>
        [DynamicWindowsRuntimeCast(typeof(LaunchActivatedEventArgs)), DynamicWindowsRuntimeCast(typeof(ShareTargetActivatedEventArgs)), DynamicWindowsRuntimeCast(typeof(ProtocolActivatedEventArgs)), DynamicWindowsRuntimeCast(typeof(ToastNotificationActivatedEventArgs))]
        internal static async Task InitializeLaunchAsync(AppActivationArguments appActivationArguments, bool isLaunched)
        {
            if (appActivationArguments is null)
            {
                return;
            }

            // 正常参数启动
            if (appActivationArguments.Kind is ExtendedActivationKind.Launch)
            {
                string executableFileName = Path.GetFileName(Environment.ProcessPath);
                List<string> argumentsList = [];
                AppLaunchArguments appLaunchArguments = new();
                LaunchActivatedEventArgs launchActivatedEventArgs = appActivationArguments.Data is IInspectable inspectable ? LaunchActivatedEventArgs.FromAbi(inspectable.ThisPtr) : appActivationArguments.Data as LaunchActivatedEventArgs;

                // 解析参数
                if (!string.IsNullOrEmpty(launchActivatedEventArgs.Arguments))
                {
                    nint argv = Shell32Library.CommandLineToArgvW(launchActivatedEventArgs.Arguments, out int argc);
                    if (argv != nint.Zero)
                    {
                        try
                        {
                            for (int index = 0; index < argc; index++)
                            {
                                nint ptr = Marshal.ReadIntPtr(argv, index * nint.Size);
                                string arguments = Marshal.PtrToStringUni(ptr);

                                if (string.IsNullOrEmpty(arguments) || (index is 0 && string.Equals(Path.GetFileName(arguments), executableFileName, StringComparison.OrdinalIgnoreCase)))
                                {
                                    continue;
                                }
                                else
                                {
                                    argumentsList.Add(arguments);
                                }
                            }
                        }
                        finally
                        {
                            Marshal.FreeHGlobal(argv);
                        }
                    }
                }

                // 正常启动
                if (argumentsList.Count is 0)
                {
                    appLaunchArguments.AppLaunchKind = AppLaunchKind.Launch;
                    appLaunchArguments.IsLaunched = isLaunched;
                }
                else if (argumentsList.Count is 1)
                {
                    // 应用程序重新启动
                    if (argumentsList[0] is "Restart")
                    {
                        appLaunchArguments.AppLaunchKind = AppLaunchKind.Launch;
                        appLaunchArguments.IsLaunched = isLaunched;
                        appLaunchArguments.SubParameterList.Add("Restart");
                    }
                    // 带参数启动：只有一个参数，直接输入链接
                    else
                    {
                        appLaunchArguments.AppLaunchKind = AppLaunchKind.Console;
                        appLaunchArguments.IsLaunched = isLaunched;
                        appLaunchArguments.SubParameterList.Add("-1");
                        appLaunchArguments.SubParameterList.Add("-1");
                        appLaunchArguments.SubParameterList.Add(argumentsList[0]);
                    }
                }
                else if (argumentsList.Count >= 2)
                {
                    // 从跳转列表启动或从辅助磁贴启动
                    if (argumentsList[0] is "JumpList" || argumentsList[0] is "SecondaryTile")
                    {
                        if (argumentsList[1] is "Web")
                        {
                            await Launcher.LaunchUriAsync(new("getstoreappwebview:"));
                            if (!isLaunched)
                            {
                                Environment.Exit(Environment.ExitCode);
                            }
                        }
                        else
                        {
                            if (argumentsList[0] is "JumpList")
                            {
                                appLaunchArguments.AppLaunchKind = AppLaunchKind.JumpList;
                            }
                            else if (argumentsList[0] is "SecondaryTile")
                            {
                                appLaunchArguments.AppLaunchKind = AppLaunchKind.SecondaryTile;
                            }

                            appLaunchArguments.IsLaunched = isLaunched;
                            appLaunchArguments.SubParameterList.AddRange(argumentsList[1..]);
                        }
                    }
                    // 带参数启动：包含多个参数
                    else if (argumentsList.Count % 2 is 0)
                    {
                        appLaunchArguments = ParseConsoleArguments(argumentsList, isLaunched);
                    }
                    else
                    {
                        if (!isLaunched)
                        {
                            Environment.Exit(Environment.ExitCode);
                        }
                    }
                }

                SignalAppLaunchActivated(appLaunchArguments);
            }
            // 通过共享目标启动
            else if (appActivationArguments.Kind is ExtendedActivationKind.ShareTarget)
            {
                ShareTargetActivatedEventArgs shareTargetActivatedEventArgs = appActivationArguments.Data as ShareTargetActivatedEventArgs;
                ShareOperation shareOperation = shareTargetActivatedEventArgs.ShareOperation;
                Uri sharedUri = null;
                try
                {
                    if (shareOperation.Data.Contains(StandardDataFormats.WebLink))
                    {
                        sharedUri = await shareOperation.Data.GetWebLinkAsync();
                    }
                    else if (shareOperation.Data.Contains(StandardDataFormats.Uri))
                    {
                        sharedUri = await shareOperation.Data.GetUriAsync();
                    }
                }
                catch (Exception e)
                {
                    shareOperation.ReportError(e.Message);
                    return;
                }
                // 系统收到完成通知后可结束共享操作。必须先等待链接读取完成，失败时只报告错误。
                shareOperation.ReportCompleted();

                if (sharedUri is not null)
                {
                    AppLaunchArguments appLaunchArguments = new()
                    {
                        AppLaunchKind = AppLaunchKind.ShareTarget,
                        IsLaunched = isLaunched
                    };

                    appLaunchArguments.SubParameterList.Add("-1");
                    appLaunchArguments.SubParameterList.Add("-1");
                    appLaunchArguments.SubParameterList.Add(sharedUri.AbsoluteUri);
                    SignalAppLaunchActivated(appLaunchArguments);
                }
                else
                {
                    if (!isLaunched)
                    {
                        Environment.Exit(Environment.ExitCode);
                    }
                }
            }
            // 通过协议启动
            else if (appActivationArguments.Kind is ExtendedActivationKind.Protocol)
            {
                ProtocolActivatedEventArgs protocolActivatedEventArgs = appActivationArguments.Data as ProtocolActivatedEventArgs;
                AppLaunchArguments appLaunchArguments = new()
                {
                    AppLaunchKind = AppLaunchKind.Protocol,
                    IsLaunched = isLaunched
                };

                if (protocolActivatedEventArgs.Data is ValueSet dataSet && dataSet.TryGetValue("Parameter", out object parameterObj))
                {
                    appLaunchArguments.SubParameterList.Add(Convert.ToString(parameterObj));
                }

                SignalAppLaunchActivated(appLaunchArguments);
            }
            // 应用通知启动
            else if (appActivationArguments.Kind is ExtendedActivationKind.ToastNotification)
            {
                ToastNotificationActivatedEventArgs toastNotificationActivatedEventArgs = appActivationArguments.Data as ToastNotificationActivatedEventArgs;
                await ToastNotificationService.HandleToastNotificationAsync(toastNotificationActivatedEventArgs.Argument, isLaunched);
            }
            else
            {
                if (!isLaunched)
                {
                    Environment.Exit(Environment.ExitCode);
                }
            }
        }

        internal static void SignalAppLaunchActivated(AppLaunchArguments appLaunchArguments)
        {
            if (appLaunchArguments is null)
            {
                return;
            }

            AppLaunchArguments = appLaunchArguments;
            AppLaunchActivated?.Invoke(null, AppLaunchArguments);
        }
    }
}
