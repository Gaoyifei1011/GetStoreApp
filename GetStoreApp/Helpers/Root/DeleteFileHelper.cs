using GetStoreApp.Services.Root;
using GetStoreApp.WindowsAPI.ComTypes;
using GetStoreApp.WindowsAPI.PInvoke.Ole32;
using GetStoreApp.WindowsAPI.PInvoke.Shell32;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Runtime.InteropServices;
using Windows.Foundation.Diagnostics;

namespace GetStoreApp.Helpers.Root
{
    /// <summary>
    /// 删除文件辅助类
    /// </summary>
    internal static class DeleteFileHelper
    {
        private static readonly Guid CLSID_FileOperation = new("3AD05575-8857-4850-9277-11B85BDB8E09");

        internal static bool DeleteFileToRecycleBin(string filePath)
        {
            return !string.IsNullOrWhiteSpace(filePath) && DeleteFilesToRecycleBin([filePath]);
        }

        internal static bool DeleteFilesToRecycleBin(ReadOnlyCollection<string> filePathCollection)
        {
            if (filePathCollection is null || filePathCollection.Count is 0)
            {
                return true;
            }

            try
            {
                // 每次操作独立排队。上一次失败的待删除项不能混入下一次操作。
                int result = Ole32Library.CoCreateInstance(CLSID_FileOperation, nint.Zero, CLSCTX.CLSCTX_INPROC_SERVER, typeof(IFileOperation).GUID, out nint ppv);
                if (result < 0 || ppv == nint.Zero)
                {
                    return false;
                }

                // 每次请求都使用单独的删除队列。若某个路径无法加入队列，本批次就不执行，
                // 已排队的项目也不会在下次删除其他文件时被一并处理。
                IFileOperation operation;
                try
                {
                    operation = (IFileOperation)Program.StrategyBasedComWrappers.GetOrCreateObjectForComInstance(ppv, CreateObjectFlags.None);
                }
                finally
                {
                    Marshal.Release(ppv);
                }

                if (operation.SetOperationFlags(FileOperationFlags.FOF_ALLOWUNDO) < 0)
                {
                    return false;
                }
                foreach (string filePath in filePathCollection)
                {
                    if (string.IsNullOrWhiteSpace(filePath) ||
                        Shell32Library.SHCreateItemFromParsingName(filePath, nint.Zero, typeof(IShellItem).GUID, out IShellItem item) < 0 ||
                        item is null || operation.DeleteItem(item, nint.Zero) < 0)
                    {
                        return false;
                    }
                }

                // 用户取消操作时，PerformOperations 仍可能返回成功。只有操作完成且未取消，
                // 调用方才可以按整批删除成功来更新列表。
                return operation.PerformOperations() >= 0 && operation.GetAnyOperationsAborted(out bool aborted) >= 0 && !aborted;
            }
            catch (Exception e)
            {
                LogService.WriteLog(LoggingLevel.Error, nameof(GetStoreApp), nameof(DeleteFileHelper), nameof(DeleteFilesToRecycleBin), 1, e);
                return false;
            }
        }
    }
}
