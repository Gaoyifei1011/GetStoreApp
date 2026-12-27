using GetStoreApp.Services.Root;
using System;
using System.IO;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Threading.Tasks;
using Windows.Foundation.Diagnostics;
using Windows.Security.Cryptography.Core;
using Windows.Storage;
using Windows.Storage.Streams;

namespace GetStoreApp.Helpers.Root
{
    /// <summary>
    /// 输入输出辅助类
    /// </summary>
    internal static class IOHelper
    {
        /// <summary>
        /// 清空缓存文件夹
        /// </summary>
        internal static bool CleanFolder(string folder)
        {
            try
            {
                if (string.IsNullOrEmpty(folder) || !Directory.Exists(folder))
                {
                    return true;
                }

                // 只把当前目录下的文件和子目录加入删除队列，保留下载根目录，
                // 避免清理后原有的下载目录设置指向一个已被移走的路径。
                return DeleteFileHelper.DeleteFilesToRecycleBin(new(Directory.GetFileSystemEntries(folder)));
            }
            catch (Exception e)
            {
                LogService.WriteLog(LoggingLevel.Error, nameof(GetStoreApp), nameof(IOHelper), nameof(CleanFolder), 1, e);
                return false;
            }
        }

        /// <summary>
        /// 获取文件的 SHA256 值
        /// </summary>
        internal static async Task<string> GetFileSHA256Async(string filePath)
        {
            try
            {
                HashAlgorithmProvider hashAlgorithmProvider = HashAlgorithmProvider.OpenAlgorithm(HashAlgorithmNames.Sha256);
                CryptographicHash cryptographicHash = hashAlgorithmProvider.CreateHash();
                using IRandomAccessStream randomAccessStream = await FileRandomAccessStream.OpenAsync(filePath, FileAccessMode.Read);
                const int bufferSize = 1024 * 64;
                while (true)
                {
                    IBuffer buffer = WindowsRuntimeBuffer.Create(bufferSize);
                    buffer = await randomAccessStream.ReadAsync(buffer, bufferSize, InputStreamOptions.None);
                    if (buffer.Length is 0)
                    {
                        break;
                    }
                    cryptographicHash.Append(buffer);
                }
                return Convert.ToHexString(cryptographicHash.GetValueAndReset().ToArray());
            }
            catch (Exception e)
            {
                LogService.WriteLog(LoggingLevel.Warning, nameof(GetStoreApp), nameof(IOHelper), nameof(GetFileSHA256Async), 1, e);
                return string.Empty;
            }
        }
    }
}
