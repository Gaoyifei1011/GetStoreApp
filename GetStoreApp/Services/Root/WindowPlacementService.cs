using GetStoreApp.WindowsAPI.PInvoke.User32;
using Microsoft.Windows.Storage;
using System;
using System.Collections.Generic;
using Windows.Data.Json;
using Windows.Foundation.Diagnostics;

namespace GetStoreApp.Services.Root
{
    /// <summary>
    /// 窗口位置服务
    /// </summary>
    internal static class WindowPlacementService
    {
        private static bool isInitialized;
        private static readonly ApplicationDataContainer localSettingsContainer = ApplicationData.GetDefault().LocalSettings;
        private static ApplicationDataContainer windowInfoServiceContainer;

        /// <summary>
        /// 初始化窗口位置服务
        /// </summary>
        internal static void Initialize()
        {
            if (!isInitialized)
            {
                isInitialized = true;
                windowInfoServiceContainer = localSettingsContainer.CreateContainer("WindowInfoServiceContainer", ApplicationDataCreateDisposition.Always);
            }
        }

        /// <summary>
        /// 获取窗口位置
        /// </summary>
        internal static unsafe WINDOWPLACEMENT? GetWindowPlacement(string windowName)
        {
            if (isInitialized && !string.IsNullOrEmpty(windowName) && windowInfoServiceContainer is not null)
            {
                try
                {
                    if (windowInfoServiceContainer.Values.TryGetValue(windowName, out object windowPlacementObj) &&
                        windowPlacementObj is string windowPlacementInfo &&
                        JsonObject.TryParse(windowPlacementInfo, out JsonObject windowPlacementRootObject))
                    {
                        List<RECT> monitorInfoList = GetAllMonitorInfoList();

                        // 检查显示器布局自我们记录位置以来是否有变化
                        if (windowPlacementRootObject.TryGetValue("Monitor", out IJsonValue monitorJsonValue) && monitorJsonValue.ValueType is JsonValueType.Array)
                        {
                            JsonArray monitorArray = monitorJsonValue.GetArray();
                            // 未取得当前布局或显示器数量已经改变时，旧坐标可能落在屏幕外，交给窗口执行默认定位。
                            if (monitorInfoList.Count is 0 || monitorArray.Count != monitorInfoList.Count)
                            {
                                return null;
                            }

                            for (uint index = 0; index < monitorArray.Count; index++)
                            {
                                JsonObject monitorObject = monitorArray.GetObjectAt(index);
                                int left = monitorObject.TryGetValue("left", out IJsonValue leftJsonValue) && leftJsonValue.ValueType is JsonValueType.Number ? Convert.ToInt32(leftJsonValue.GetNumber()) : 0;
                                int top = monitorObject.TryGetValue("top", out IJsonValue topJsonValue) && topJsonValue.ValueType is JsonValueType.Number ? Convert.ToInt32(topJsonValue.GetNumber()) : 0;
                                int right = monitorObject.TryGetValue("right", out IJsonValue rightJsonValue) && rightJsonValue.ValueType is JsonValueType.Number ? Convert.ToInt32(rightJsonValue.GetNumber()) : 0;
                                int bottom = monitorObject.TryGetValue("bottom", out IJsonValue bottomJsonValue) && bottomJsonValue.ValueType is JsonValueType.Number ? Convert.ToInt32(bottomJsonValue.GetNumber()) : 0;

                                // 显示器枚举顺序可能改变，每个矩形只匹配一次。
                                int match = monitorInfoList.FindIndex(rect => rect.left == left && rect.top == top && rect.right == right && rect.bottom == bottom);
                                if (match < 0)
                                {
                                    return null;
                                }
                                // 从本次比较的临时列表中移除已匹配项。这样，即使保存数据中有重复的矩形，
                                // 也不能用同一台显示器满足两次匹配。
                                monitorInfoList.RemoveAt(match);
                            }
                        }
                        else
                        {
                            return null;
                        }

                        // 读取窗口位置
                        if (windowPlacementRootObject.TryGetValue("WindowPlacement", out IJsonValue windowPlacementJsonValue) &&
                            windowPlacementJsonValue.ValueType is JsonValueType.Object)
                        {
                            JsonObject windowPlacementObject = windowPlacementJsonValue.GetObject();
                            WINDOWPLACEMENT windowPlacement = new()
                            {
                                length = sizeof(WINDOWPLACEMENT)
                            };
                            if (windowPlacementObject.TryGetValue("Flags", out IJsonValue flagsJsonValue) &&
                                flagsJsonValue.ValueType is JsonValueType.String &&
                                Enum.TryParse(flagsJsonValue.GetString(), out WINDOWPLACEMENTFLAGS windowPlacementFlags))
                            {
                                windowPlacement.flags = windowPlacementFlags;
                            }
                            if (windowPlacementObject.TryGetValue("ShowCmd", out IJsonValue showCmdJsonValue) &&
                                showCmdJsonValue.ValueType is JsonValueType.String &&
                                Enum.TryParse(showCmdJsonValue.GetString(), out SHOWWINDOWCMD showWindowCmd))
                            {
                                windowPlacement.showCmd = showWindowCmd;
                            }
                            windowPlacement.ptMinPosition.X = windowPlacementObject.TryGetValue("MinPositionX", out IJsonValue minPositionXJsonValue) && minPositionXJsonValue.ValueType is JsonValueType.Number ? Convert.ToInt32(minPositionXJsonValue.GetNumber()) : 0;
                            windowPlacement.ptMinPosition.Y = windowPlacementObject.TryGetValue("MinPositionY", out IJsonValue minPositionYJsonValue) && minPositionYJsonValue.ValueType is JsonValueType.Number ? Convert.ToInt32(minPositionYJsonValue.GetNumber()) : 0;
                            windowPlacement.ptMaxPosition.X = windowPlacementObject.TryGetValue("MaxPositionX", out IJsonValue maxPositionXJsonValue) && maxPositionXJsonValue.ValueType is JsonValueType.Number ? Convert.ToInt32(maxPositionXJsonValue.GetNumber()) : 0;
                            windowPlacement.ptMaxPosition.Y = windowPlacementObject.TryGetValue("MaxPositionY", out IJsonValue maxPositionYJsonValue) && maxPositionYJsonValue.ValueType is JsonValueType.Number ? Convert.ToInt32(maxPositionYJsonValue.GetNumber()) : 0;
                            windowPlacement.rcNormalPosition.left = windowPlacementObject.TryGetValue("RcNormalPositionLeft", out IJsonValue rcNormalPositionLeftJsonValue) && rcNormalPositionLeftJsonValue.ValueType is JsonValueType.Number ? Convert.ToInt32(rcNormalPositionLeftJsonValue.GetNumber()) : 0;
                            windowPlacement.rcNormalPosition.top = windowPlacementObject.TryGetValue("RcNormalPositionTop", out IJsonValue rcNormalPositionTopJsonValue) && rcNormalPositionTopJsonValue.ValueType is JsonValueType.Number ? Convert.ToInt32(rcNormalPositionTopJsonValue.GetNumber()) : 0;
                            windowPlacement.rcNormalPosition.right = windowPlacementObject.TryGetValue("RcNormalPositionRight", out IJsonValue rcNormalPositionRightJsonValue) && rcNormalPositionRightJsonValue.ValueType is JsonValueType.Number ? Convert.ToInt32(rcNormalPositionRightJsonValue.GetNumber()) : 0;
                            windowPlacement.rcNormalPosition.bottom = windowPlacementObject.TryGetValue("RcNormalPositionBottom", out IJsonValue rcNormalPositionBottomJsonValue) && rcNormalPositionBottomJsonValue.ValueType is JsonValueType.Number ? Convert.ToInt32(rcNormalPositionBottomJsonValue.GetNumber()) : 0;
                            if (windowPlacement.showCmd is SHOWWINDOWCMD.SW_SHOWMINIMIZED && (windowPlacement.flags & WINDOWPLACEMENTFLAGS.WPF_RESTORETOMAXIMIZED) is not 0)
                            {
                                windowPlacement.showCmd = SHOWWINDOWCMD.SW_MAXIMIZE;
                            }
                            else if (windowPlacement.showCmd is not SHOWWINDOWCMD.SW_MAXIMIZE)
                            {
                                windowPlacement.showCmd = SHOWWINDOWCMD.SW_NORMAL;
                            }
                            if (windowPlacement.rcNormalPosition.right <= windowPlacement.rcNormalPosition.left || windowPlacement.rcNormalPosition.bottom <= windowPlacement.rcNormalPosition.top)
                            {
                                return null;
                            }
                            return windowPlacement;
                        }
                        else
                        {
                            return null;
                        }
                    }
                    else
                    {
                        return null;
                    }
                }
                catch (Exception e)
                {
                    LogService.WriteLog(LoggingLevel.Error, nameof(GetStoreApp), nameof(WindowPlacementService), nameof(GetWindowPlacement), 1, e);
                    return null;
                }
            }
            else
            {
                return null;
            }
        }

        /// <summary>
        /// 保存窗口位置
        /// </summary>
        internal static void SaveWindowPlacement(string windowName, WINDOWPLACEMENT windowPlacement)
        {
            if (isInitialized && !string.IsNullOrEmpty(windowName) && windowInfoServiceContainer is not null)
            {
                try
                {
                    JsonObject windowPlacementRootObject = [];

                    // 获取显示器信息
                    JsonArray monitorArray = [];
                    List<RECT> monitorInfoList = GetAllMonitorInfoList();
                    foreach (RECT monitorInfo in monitorInfoList)
                    {
                        JsonObject monitorObject = new()
                        {
                            ["left"] = JsonValue.CreateNumberValue(monitorInfo.left),
                            ["top"] = JsonValue.CreateNumberValue(monitorInfo.top),
                            ["right"] = JsonValue.CreateNumberValue(monitorInfo.right),
                            ["bottom"] = JsonValue.CreateNumberValue(monitorInfo.bottom),
                        };
                        monitorArray.Add(monitorObject);
                    }
                    windowPlacementRootObject["Monitor"] = monitorArray;

                    // 存储窗口位置
                    JsonObject windowPlacementObject = new()
                    {
                        ["Flags"] = JsonValue.CreateStringValue(Convert.ToString(windowPlacement.flags)),
                        ["ShowCmd"] = JsonValue.CreateStringValue(Convert.ToString(windowPlacement.showCmd)),
                        ["MinPositionX"] = JsonValue.CreateNumberValue(windowPlacement.ptMinPosition.X),
                        ["MinPositionY"] = JsonValue.CreateNumberValue(windowPlacement.ptMinPosition.Y),
                        ["MaxPositionX"] = JsonValue.CreateNumberValue(windowPlacement.ptMaxPosition.X),
                        // 最大化位置有独立的纵坐标。副屏在主屏上方时 Y 可能为负，需原样保存。
                        ["MaxPositionY"] = JsonValue.CreateNumberValue(windowPlacement.ptMaxPosition.Y),
                        ["RcNormalPositionLeft"] = JsonValue.CreateNumberValue(windowPlacement.rcNormalPosition.left),
                        ["RcNormalPositionTop"] = JsonValue.CreateNumberValue(windowPlacement.rcNormalPosition.top),
                        ["RcNormalPositionBottom"] = JsonValue.CreateNumberValue(windowPlacement.rcNormalPosition.bottom),
                        ["RcNormalPositionRight"] = JsonValue.CreateNumberValue(windowPlacement.rcNormalPosition.right),
                    };
                    windowPlacementRootObject["WindowPlacement"] = windowPlacementObject;
                    windowInfoServiceContainer.Values[windowName] = windowPlacementRootObject.Stringify();
                }
                catch (Exception e)
                {
                    LogService.WriteLog(LoggingLevel.Error, nameof(GetStoreApp), nameof(WindowPlacementService), nameof(SaveWindowPlacement), 1, e);
                }
            }
        }

        /// <summary>
        /// 获取所有显示器信息列表
        /// </summary>
        private static unsafe List<RECT> GetAllMonitorInfoList()
        {
            List<RECT> monitorList = [];

            int MonitorEnumProc(nint hMonitor, nint hdc, nint lprcMonitor, nint dwData)
            {
                monitorList.Add((*(RECT*)lprcMonitor));
                return 1;
            }

            return User32Library.EnumDisplayMonitors(nint.Zero, nint.Zero, MonitorEnumProc, 0) ? monitorList : [];
        }
    }
}
