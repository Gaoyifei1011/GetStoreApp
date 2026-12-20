using GetStoreApp.Services.Root;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using Windows.Foundation.Diagnostics;
using Windows.System.Diagnostics;

namespace GetStoreApp.Helpers.Root
{
    /// <summary>
    /// 进程辅助类
    /// </summary>
    internal static class ProcessHelper
    {
        /// <summary>
        /// 根据进程名称获取所有的进程列表信息
        /// </summary>
        internal static ReadOnlyCollection<uint> GetProcessPIDByName(string processName)
        {
            if (string.IsNullOrEmpty(processName))
            {
                return default;
            }

            if (!processName.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
            {
                processName += ".exe";
            }

            List<uint> processPIDList = [];

            try
            {
                foreach (ProcessDiagnosticInfo processInfo in ProcessDiagnosticInfo.GetForProcesses())
                {
                    if (string.Equals(processInfo.ExecutableFileName, processName, StringComparison.OrdinalIgnoreCase))
                    {
                        processPIDList.Add(processInfo.ProcessId);
                    }
                }
            }
            catch (Exception e)
            {
                LogService.WriteLog(LoggingLevel.Error, nameof(GetStoreApp), nameof(ProcessHelper), nameof(GetProcessPIDByName), 1, e);
            }

            return processPIDList.AsReadOnly();
        }
    }
}
