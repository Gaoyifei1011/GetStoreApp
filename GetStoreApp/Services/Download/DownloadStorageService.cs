using GetStoreApp.Extensions.DataType.Classes;
using GetStoreApp.Helpers.Root;
using GetStoreApp.Services.Root;
using Microsoft.Windows.Storage;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Threading;
using Windows.Foundation.Diagnostics;
using WinRT;

namespace GetStoreApp.Services.Download
{
    /// <summary>
    /// 已下载完成任务数据存储服务
    /// </summary>
    internal static class DownloadStorageService
    {
        private const string DownloadStorage = "DownloadStorage";
        private const string DownloadKey = "DownloadKey";
        private const string FileName = "FileName";
        private const string FilePath = "FilePath";
        private const string FileSize = "FileSize";

        private static ApplicationDataContainer localSettingsContainer;
        private static ApplicationDataContainer downloadStorageContainer;

        internal static SemaphoreSlim DownloadStorageSemaphoreSlim { get; private set; } = new(1, 1);

        internal static event Action<DownloadScheduler> StorageDataAdded;

        internal static event Action<string> StorageDataDeleted;

        internal static event Action StorageDataCleared;

        /// <summary>
        /// 初始化下载记录服务
        /// </summary>
        internal static void Initialize()
        {
            localSettingsContainer = ApplicationData.GetDefault().LocalSettings;
            DownloadStorageSemaphoreSlim?.Wait();

            try
            {
                downloadStorageContainer = localSettingsContainer.CreateContainer(DownloadStorage, ApplicationDataCreateDisposition.Always);
            }
            catch (Exception e)
            {
                LogService.WriteLog(LoggingLevel.Error, nameof(GetStoreApp), nameof(DownloadStorageService), nameof(Initialize), 1, e);
            }
            finally
            {
                DownloadStorageSemaphoreSlim.Release();
            }
        }

        /// <summary>
        /// 直接添加已下载完成任务数据
        /// </summary>
        internal static void AddDownloadData(DownloadScheduler downloadScheduler)
        {
            if (downloadScheduler is null || downloadStorageContainer is null)
            {
                return;
            }

            DownloadStorageSemaphoreSlim?.Wait();

            try
            {
                Windows.Storage.ApplicationDataCompositeValue compositeValue = [];

                downloadScheduler.DownloadKey = string.IsNullOrEmpty(downloadScheduler.DownloadKey)
                    ? HashAlgorithmHelper.GenerateDownloadKey(downloadScheduler.FileName, downloadScheduler.FilePath)
                    : downloadScheduler.DownloadKey;

                compositeValue[DownloadKey] = downloadScheduler.DownloadKey;
                compositeValue[FileName] = downloadScheduler.FileName;
                compositeValue[FilePath] = downloadScheduler.FilePath;
                compositeValue[FileSize] = downloadScheduler.TotalSize;

                // 重新下载同一文件时可能复用原存储键。先完成写入，再按删除旧项、添加新项的
                // 顺序通知界面，避免出现两个相同的条目或写入失败后丢失原条目。
                bool replacing = downloadStorageContainer.Values.ContainsKey(downloadScheduler.DownloadKey);
                downloadStorageContainer.Values[downloadScheduler.DownloadKey] = compositeValue;
                if (replacing)
                {
                    StorageDataDeleted?.Invoke(downloadScheduler.DownloadKey);
                }
                StorageDataAdded?.Invoke(downloadScheduler);
            }
            catch (Exception e)
            {
                LogService.WriteLog(LoggingLevel.Error, nameof(GetStoreApp), nameof(DownloadStorageService), nameof(AddDownloadData), 1, e);
            }
            finally
            {
                DownloadStorageSemaphoreSlim.Release();
            }
        }

        /// <summary>
        /// 删除已下载完成任务数据
        /// </summary>
        internal static void DeleteDownloadData(string downloadKey)
        {
            if (string.IsNullOrEmpty(downloadKey) || downloadStorageContainer is null)
            {
                return;
            }

            DownloadStorageSemaphoreSlim?.Wait();

            try
            {
                if (downloadStorageContainer.Values.Remove(downloadKey))
                {
                    StorageDataDeleted?.Invoke(downloadKey);
                }
            }
            catch (Exception e)
            {
                LogService.WriteLog(LoggingLevel.Error, nameof(GetStoreApp), nameof(DownloadStorageService), nameof(DeleteDownloadData), 1, e);
            }
            finally
            {
                DownloadStorageSemaphoreSlim.Release();
            }
        }

        /// <summary>
        /// 获取已下载完成任务数据，为保证安全访问，需要手动对访问的锁进行加锁和释放
        /// </summary>
        [DynamicWindowsRuntimeCast(typeof(Windows.Storage.ApplicationDataCompositeValue))]
        internal static ReadOnlyCollection<DownloadScheduler> GetDownloadDataCollection()
        {
            List<DownloadScheduler> downloadSchedulerList = [];

            if (downloadStorageContainer is null)
            {
                return downloadSchedulerList.AsReadOnly();
            }

            foreach (KeyValuePair<string, object> downloadStorageItem in downloadStorageContainer.Values)
            {
                try
                {
                    if (downloadStorageItem.Value is Windows.Storage.ApplicationDataCompositeValue compositeValue)
                    {
                        downloadSchedulerList.Add(new()
                        {
                            DownloadKey = downloadStorageItem.Key,
                            FileName = Convert.ToString(compositeValue[FileName]),
                            FilePath = Convert.ToString(compositeValue[FilePath]),
                            TotalSize = Convert.ToDouble(compositeValue[FileSize])
                        });
                    }
                }
                catch (Exception e)
                {
                    LogService.WriteLog(LoggingLevel.Error, nameof(GetStoreApp), nameof(DownloadStorageService), nameof(GetDownloadDataCollection), 1, e);
                }
            }

            return downloadSchedulerList.AsReadOnly();
        }

        /// <summary>
        /// 清除下载记录
        /// </summary>
        internal static bool ClearDownloadData()
        {
            bool result = false;

            if (downloadStorageContainer is null)
            {
                return result;
            }

            DownloadStorageSemaphoreSlim?.Wait();

            try
            {
                downloadStorageContainer.Values.Clear();
                StorageDataCleared?.Invoke();
                result = true;
            }
            catch (Exception e)
            {
                LogService.WriteLog(LoggingLevel.Error, nameof(GetStoreApp), nameof(DownloadStorageService), nameof(ClearDownloadData), 1, e);
            }
            finally
            {
                DownloadStorageSemaphoreSlim.Release();
            }
            return result;
        }
    }
}
