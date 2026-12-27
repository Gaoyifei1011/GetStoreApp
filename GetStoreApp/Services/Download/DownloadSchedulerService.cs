using GetStoreApp.Extensions.DataType.Classes;
using GetStoreApp.Extensions.DataType.Enums;
using GetStoreApp.Services.Root;
using GetStoreApp.Services.Settings;
using Microsoft.Windows.AppNotifications;
using Microsoft.Windows.AppNotifications.Builder;
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices.Marshalling;
using System.Threading;
using System.Threading.Tasks;
using System.Diagnostics;
using Windows.Foundation.Diagnostics;

namespace GetStoreApp.Services.Download
{
    /// <summary>
    /// 下载调度服务
    /// </summary>
    internal static class DownloadSchedulerService
    {
        private static readonly Lock downloadSchedulerLock = new();
        private static bool isInitialized;
        private static bool hasDownloadFailed;
        private static int badgeCount;
        private static string doEngineMode;
        private static string DownloadCompletedString;
        private static string DownloadFailedString;
        private static string DownloadSuccessfullyString;
        private static string ViewDownloadPageString;

        internal static bool IsDownloadingPageInitialized { get; set; }

        internal static SemaphoreSlim DownloadSchedulerSemaphoreSlim { get; } = new(1, 1);

        internal static List<DownloadScheduler> DownloadSchedulerList { get; } = [];

        internal static List<DownloadScheduler> DownloadFailedList { get; } = [];

        internal static event Action<DownloadScheduler> DownloadProgress;

        /// <summary>
        /// 下载状态发生变化后触发的事件
        /// </summary>
        private static void OnDownloadProgress(DownloadProgress downloadProgress)
        {
            // 处于等待中（新添加下载任务或者已经恢复下载）
            if (downloadProgress.DownloadProgressState is DownloadProgressState.Queued)
            {
                DownloadSchedulerSemaphoreSlim?.Wait();

                try
                {
                    // 下载任务已经存在，更新下载状态
                    foreach (DownloadScheduler downloadSchedulerItem in DownloadSchedulerList)
                    {
                        if (string.Equals(downloadSchedulerItem.DownloadID, downloadProgress.DownloadID))
                        {
                            downloadSchedulerItem.DownloadProgressState = downloadProgress.DownloadProgressState;
                            downloadSchedulerItem.DownloadSpeed = 0;
                            downloadSchedulerItem.LastProgressTimestamp = Stopwatch.GetTimestamp();
                            DownloadProgress?.Invoke(new()
                            {
                                DownloadID = downloadSchedulerItem.DownloadID,
                                FileName = downloadSchedulerItem.FileName,
                                FilePath = downloadSchedulerItem.FilePath,
                                DownloadProgressState = downloadSchedulerItem.DownloadProgressState,
                                CompletedSize = downloadSchedulerItem.CompletedSize,
                                TotalSize = downloadSchedulerItem.TotalSize,
                                DownloadSpeed = downloadSchedulerItem.DownloadSpeed,
                            });
                            return;
                        }
                    }

                    // 不存在则添加任务
                    DownloadScheduler downloadScheduler = new()
                    {
                        DownloadID = downloadProgress.DownloadID,
                        DownloadProgressState = downloadProgress.DownloadProgressState,
                        FileName = downloadProgress.FileName,
                        FilePath = downloadProgress.FilePath,
                        CompletedSize = downloadProgress.CompletedSize,
                        TotalSize = downloadProgress.TotalSize,
                        DownloadSpeed = downloadProgress.DownloadSpeed,
                    };

                    downloadScheduler.LastProgressTimestamp = Stopwatch.GetTimestamp();
                    DownloadSchedulerList.Add(downloadScheduler);

                    downloadSchedulerLock.Enter();

                    try
                    {
                        UpdateBadgeAndToastNotification(DownloadSchedulerList.Count, true);
                    }
                    catch (Exception e)
                    {
                        ExceptionAsVoidMarshaller.ConvertToUnmanaged(e);
                    }
                    finally
                    {
                        downloadSchedulerLock.Exit();
                    }

                    DownloadProgress?.Invoke(new()
                    {
                        DownloadID = downloadScheduler.DownloadID,
                        FileName = downloadScheduler.FileName,
                        FilePath = downloadScheduler.FilePath,
                        DownloadProgressState = downloadScheduler.DownloadProgressState,
                        CompletedSize = downloadScheduler.CompletedSize,
                        TotalSize = downloadScheduler.TotalSize,
                        DownloadSpeed = downloadScheduler.DownloadSpeed,
                    });
                }
                catch (Exception e)
                {
                    ExceptionAsVoidMarshaller.ConvertToUnmanaged(e);
                }
                finally
                {
                    DownloadSchedulerSemaphoreSlim?.Release();
                }
            }
            // 下载任务正在下载中
            else if (downloadProgress.DownloadProgressState is DownloadProgressState.Downloading)
            {
                DownloadSchedulerSemaphoreSlim?.Wait();

                try
                {
                    foreach (DownloadScheduler downloadSchedulerItem in DownloadSchedulerList)
                    {
                        if (string.Equals(downloadSchedulerItem.DownloadID, downloadProgress.DownloadID))
                        {
                            downloadSchedulerItem.DownloadProgressState = downloadProgress.DownloadProgressState;
                            // Aria2 直接上报每秒字节数。其他引擎用两次采样的字节增量除以实际秒数，
                            // 必须在覆盖上次进度之前计算，并过滤重复采样或字节数回退产生的无效速度。
                            long now = Stopwatch.GetTimestamp();
                            double seconds = Stopwatch.GetElapsedTime(downloadSchedulerItem.LastProgressTimestamp, now).TotalSeconds;
                            downloadSchedulerItem.DownloadSpeed = doEngineMode == DownloadOptionsService.DoEngineModeCollection[2]
                                ? downloadProgress.DownloadSpeed
                                : seconds > 0 ? Math.Max(0, downloadProgress.CompletedSize - downloadSchedulerItem.CompletedSize) / seconds : 0;
                            downloadSchedulerItem.LastProgressTimestamp = now;
                            downloadSchedulerItem.CompletedSize = downloadProgress.CompletedSize;
                            downloadSchedulerItem.TotalSize = downloadProgress.TotalSize;
                            DownloadProgress?.Invoke(new()
                            {
                                DownloadID = downloadSchedulerItem.DownloadID,
                                FileName = downloadSchedulerItem.FileName,
                                FilePath = downloadSchedulerItem.FilePath,
                                DownloadProgressState = downloadSchedulerItem.DownloadProgressState,
                                CompletedSize = downloadSchedulerItem.CompletedSize,
                                TotalSize = downloadSchedulerItem.TotalSize,
                                DownloadSpeed = downloadSchedulerItem.DownloadSpeed,
                            });
                            return;
                        }
                    }
                }
                catch (Exception e)
                {
                    ExceptionAsVoidMarshaller.ConvertToUnmanaged(e);
                }
                finally
                {
                    DownloadSchedulerSemaphoreSlim?.Release();
                }
            }
            // 下载任务已暂停
            else if (downloadProgress.DownloadProgressState is DownloadProgressState.Paused)
            {
                DownloadSchedulerSemaphoreSlim?.Wait();

                try
                {
                    foreach (DownloadScheduler downloadSchedulerItem in DownloadSchedulerList)
                    {
                        if (string.Equals(downloadSchedulerItem.DownloadID, downloadProgress.DownloadID))
                        {
                            downloadSchedulerItem.DownloadProgressState = downloadProgress.DownloadProgressState;
                            downloadSchedulerItem.DownloadSpeed = 0;
                            downloadSchedulerItem.LastProgressTimestamp = Stopwatch.GetTimestamp();
                            DownloadProgress?.Invoke(new()
                            {
                                DownloadID = downloadSchedulerItem.DownloadID,
                                FileName = downloadSchedulerItem.FileName,
                                FilePath = downloadSchedulerItem.FilePath,
                                DownloadProgressState = downloadSchedulerItem.DownloadProgressState,
                                CompletedSize = downloadSchedulerItem.CompletedSize,
                                TotalSize = downloadSchedulerItem.TotalSize,
                                DownloadSpeed = downloadSchedulerItem.DownloadSpeed,
                            });
                            return;
                        }
                    }
                }
                catch (Exception e)
                {
                    ExceptionAsVoidMarshaller.ConvertToUnmanaged(e);
                }
                finally
                {
                    DownloadSchedulerSemaphoreSlim?.Release();
                }
            }
            // 下载任务已失败
            else if (downloadProgress.DownloadProgressState is DownloadProgressState.Failed)
            {
                DownloadSchedulerSemaphoreSlim?.Wait();

                try
                {
                    foreach (DownloadScheduler downloadSchedulerItem in DownloadSchedulerList)
                    {
                        if (string.Equals(downloadSchedulerItem.DownloadID, downloadProgress.DownloadID))
                        {
                            downloadSchedulerItem.DownloadProgressState = downloadProgress.DownloadProgressState;
                            downloadSchedulerItem.DownloadSpeed = 0;
                            if (downloadProgress.TotalSize > 0)
                            {
                                downloadSchedulerItem.TotalSize = downloadProgress.TotalSize;
                                downloadSchedulerItem.CompletedSize = downloadProgress.CompletedSize;
                            }
                            DownloadProgress?.Invoke(new()
                            {
                                DownloadID = downloadSchedulerItem.DownloadID,
                                FileName = downloadSchedulerItem.FileName,
                                FilePath = downloadSchedulerItem.FilePath,
                                DownloadProgressState = downloadSchedulerItem.DownloadProgressState,
                                CompletedSize = downloadSchedulerItem.CompletedSize,
                                TotalSize = downloadSchedulerItem.TotalSize,
                                DownloadSpeed = downloadSchedulerItem.DownloadSpeed,
                            });

                            // 下载页面未初始化前将下载内容存放到下载失败记录列表中
                            if (!IsDownloadingPageInitialized)
                            {
                                DownloadFailedList.Add(new()
                                {
                                    DownloadID = downloadSchedulerItem.DownloadID,
                                    FileName = downloadSchedulerItem.FileName,
                                    FilePath = downloadSchedulerItem.FilePath,
                                    DownloadProgressState = downloadSchedulerItem.DownloadProgressState,
                                    CompletedSize = downloadSchedulerItem.CompletedSize,
                                    TotalSize = downloadSchedulerItem.TotalSize,
                                    DownloadSpeed = downloadSchedulerItem.DownloadSpeed,
                                });
                            }
                            DownloadSchedulerList.Remove(downloadSchedulerItem);

                            downloadSchedulerLock.Enter();

                            try
                            {
                                hasDownloadFailed = true;
                                UpdateBadgeAndToastNotification(DownloadSchedulerList.Count, true);
                            }
                            catch (Exception e)
                            {
                                ExceptionAsVoidMarshaller.ConvertToUnmanaged(e);
                            }
                            finally
                            {
                                downloadSchedulerLock.Exit();
                            }
                            return;
                        }
                    }
                }
                catch (Exception e)
                {
                    ExceptionAsVoidMarshaller.ConvertToUnmanaged(e);
                }
                finally
                {
                    DownloadSchedulerSemaphoreSlim?.Release();
                }
            }
            // 下载任务已完成
            else if (downloadProgress.DownloadProgressState is DownloadProgressState.Finished)
            {
                DownloadSchedulerSemaphoreSlim?.Wait();

                try
                {
                    foreach (DownloadScheduler downloadSchedulerItem in DownloadSchedulerList)
                    {
                        if (string.Equals(downloadSchedulerItem.DownloadID, downloadProgress.DownloadID))
                        {
                            downloadSchedulerItem.DownloadProgressState = downloadProgress.DownloadProgressState;
                            // 完成回调可能紧跟最后一次进度通知，间隔为零时不能做除法。
                            long now = Stopwatch.GetTimestamp();
                            double seconds = Stopwatch.GetElapsedTime(downloadSchedulerItem.LastProgressTimestamp, now).TotalSeconds;
                            downloadSchedulerItem.DownloadSpeed = doEngineMode == DownloadOptionsService.DoEngineModeCollection[2]
                                ? downloadProgress.DownloadSpeed
                                : seconds > 0 ? Math.Max(0, downloadProgress.CompletedSize - downloadSchedulerItem.CompletedSize) / seconds : 0;
                            downloadSchedulerItem.LastProgressTimestamp = now;
                            downloadSchedulerItem.CompletedSize = downloadProgress.CompletedSize;
                            downloadSchedulerItem.TotalSize = downloadProgress.TotalSize;
                            DownloadProgress?.Invoke(new()
                            {
                                DownloadID = downloadSchedulerItem.DownloadID,
                                FileName = downloadSchedulerItem.FileName,
                                FilePath = downloadSchedulerItem.FilePath,
                                DownloadProgressState = downloadSchedulerItem.DownloadProgressState,
                                CompletedSize = downloadSchedulerItem.CompletedSize,
                                TotalSize = downloadSchedulerItem.TotalSize,
                                DownloadSpeed = downloadSchedulerItem.DownloadSpeed,
                            });
                            DownloadStorageService.AddDownloadData(downloadSchedulerItem);
                            DownloadSchedulerList.Remove(downloadSchedulerItem);

                            downloadSchedulerLock.Enter();

                            try
                            {
                                UpdateBadgeAndToastNotification(DownloadSchedulerList.Count, true);
                            }
                            catch (Exception e)
                            {
                                ExceptionAsVoidMarshaller.ConvertToUnmanaged(e);
                            }
                            finally
                            {
                                downloadSchedulerLock.Exit();
                            }
                            return;
                        }
                    }
                }
                catch (Exception e)
                {
                    ExceptionAsVoidMarshaller.ConvertToUnmanaged(e);
                }
                finally
                {
                    DownloadSchedulerSemaphoreSlim?.Release();
                }
            }
            // 下载任务已删除
            else if (downloadProgress.DownloadProgressState is DownloadProgressState.Deleted)
            {
                DownloadSchedulerSemaphoreSlim?.Wait();

                try
                {
                    foreach (DownloadScheduler downloadSchedulerItem in DownloadSchedulerList)
                    {
                        if (string.Equals(downloadSchedulerItem.DownloadID, downloadProgress.DownloadID))
                        {
                            downloadSchedulerItem.DownloadProgressState = downloadProgress.DownloadProgressState;
                            downloadSchedulerItem.DownloadSpeed = 0;
                            downloadSchedulerItem.LastProgressTimestamp = Stopwatch.GetTimestamp();
                            DownloadProgress?.Invoke(new()
                            {
                                DownloadID = downloadSchedulerItem.DownloadID,
                                FileName = downloadSchedulerItem.FileName,
                                FilePath = downloadSchedulerItem.FilePath,
                                DownloadProgressState = downloadSchedulerItem.DownloadProgressState,
                                CompletedSize = downloadSchedulerItem.CompletedSize,
                                TotalSize = downloadSchedulerItem.TotalSize,
                                DownloadSpeed = downloadSchedulerItem.DownloadSpeed,
                            });
                            DownloadSchedulerList.Remove(downloadSchedulerItem);

                            // 下载任务已完成
                            downloadSchedulerLock.Enter();

                            try
                            {
                                UpdateBadgeAndToastNotification(DownloadSchedulerList.Count, false);
                            }
                            catch (Exception e)
                            {
                                ExceptionAsVoidMarshaller.ConvertToUnmanaged(e);
                            }
                            finally
                            {
                                downloadSchedulerLock.Exit();
                            }
                            return;
                        }
                    }
                }
                catch (Exception e)
                {
                    ExceptionAsVoidMarshaller.ConvertToUnmanaged(e);
                }
                finally
                {
                    DownloadSchedulerSemaphoreSlim?.Release();
                }
            }
        }

        /// <summary>
        /// 集合的数量发生变化后修改任务栏徽标下载调度任务数量
        /// </summary>
        private static void UpdateBadgeAndToastNotification(int count, bool needNotification)
        {
            // 当前下载任务数量发生变化后，更新当前下载任务数量通知
            if (badgeCount != count)
            {
                BadgeNotificationService.Show(count);
                badgeCount = count;
            }

            if (count is 0 && !needNotification)
            {
                hasDownloadFailed = false;
            }
            if (count is 0 && needNotification)
            {
                // 显示下载失败通知
                if (hasDownloadFailed)
                {
                    AppNotificationBuilder appNotificationBuilder = new();
                    appNotificationBuilder.AddArgument("action", "OpenApp");
                    appNotificationBuilder.AddText(DownloadCompletedString);
                    appNotificationBuilder.AddText(DownloadFailedString);
                    AppNotificationButton viewDownloadPageButton = new(ViewDownloadPageString);
                    viewDownloadPageButton.Arguments.Add("action", "ViewDownloadPage");
                    appNotificationBuilder.AddButton(viewDownloadPageButton);
                    AppNotification appNotification = appNotificationBuilder.BuildNotification();
                    ToastNotificationService.Show(appNotification);
                }
                // 显示下载成功通知
                else
                {
                    AppNotificationBuilder appNotificationBuilder = new();
                    appNotificationBuilder.AddArgument("action", "OpenApp");
                    appNotificationBuilder.AddText(DownloadCompletedString);
                    appNotificationBuilder.AddText(DownloadSuccessfullyString);
                    AppNotificationButton viewDownloadPageButton = new(ViewDownloadPageString);
                    viewDownloadPageButton.Arguments.Add("action", "ViewDownloadPage");
                    appNotificationBuilder.AddButton(viewDownloadPageButton);
                    AppNotification appNotification = appNotificationBuilder.BuildNotification();
                    ToastNotificationService.Show(appNotification);
                }

                hasDownloadFailed = false;
            }
        }

        /// <summary>
        /// 初始化后台下载调度器
        /// </summary>
        internal static void InitializeDownloadScheduler()
        {
            if (!isInitialized)
            {
                isInitialized = true;
                DownloadCompletedString = ResourceService.GetLocalized("Application/DownloadCompleted");
                DownloadFailedString = ResourceService.GetLocalized("Application/DownloadFailed");
                DownloadSuccessfullyString = ResourceService.GetLocalized("Application/DownloadSuccessfully");
                ViewDownloadPageString = ResourceService.GetLocalized("Application/ViewDownloadPage");

                // 获取当前下载引擎
                doEngineMode = DownloadOptionsService.DoEngineMode;

                // 更新当前下载任务数量通知
                BadgeNotificationService.Show(badgeCount);

                // 初始化下载服务
                if (string.Equals(doEngineMode, DownloadOptionsService.DoEngineModeCollection[0]))
                {
                    DeliveryOptimizationService.DownloadProgress += OnDownloadProgress;
                }
                else if (string.Equals(doEngineMode, DownloadOptionsService.DoEngineModeCollection[1]))
                {
                    BitsService.DownloadProgress += OnDownloadProgress;
                }
                else if (string.Equals(doEngineMode, DownloadOptionsService.DoEngineModeCollection[2]))
                {
                    Aria2Service.InitializeAria2Conf();
                    Aria2Service.Initialize();
                    Aria2Service.DownloadProgress += OnDownloadProgress;
                }
            }
        }

        /// <summary>
        /// 关闭下载监控任务
        /// </summary>
        internal static void CloseDownloadScheduler()
        {
            if (isInitialized)
            {
                isInitialized = false;

                // 仍可能有回调正在退出临界区，保留进程级信号量。

                // 注销下载服务
                try
                {
                    if (string.Equals(doEngineMode, DownloadOptionsService.DoEngineModeCollection[0]))
                    {
                        DeliveryOptimizationService.TerminateDownload();
                        DeliveryOptimizationService.DownloadProgress -= OnDownloadProgress;
                    }
                    else if (string.Equals(doEngineMode, DownloadOptionsService.DoEngineModeCollection[1]))
                    {
                        BitsService.TerminateDownload();
                        BitsService.DownloadProgress -= OnDownloadProgress;
                    }
                    else if (string.Equals(doEngineMode, DownloadOptionsService.DoEngineModeCollection[2]))
                    {
                        Aria2Service.Release();
                        Aria2Service.DownloadProgress -= OnDownloadProgress;
                    }
                }
                catch (Exception e)
                {
                    LogService.WriteLog(LoggingLevel.Error, nameof(GetStoreApp), nameof(DownloadSchedulerService), nameof(CloseDownloadScheduler), 1, e);
                }
            }
        }

        /// <summary>
        /// 创建下载任务
        /// </summary>
        internal static Task<bool> CreateDownloadAsync(string fileLink, string filePath)
        {
            if (!isInitialized || string.IsNullOrEmpty(fileLink) || string.IsNullOrEmpty(filePath))
            {
                return Task.FromResult(false);
            }

            if (doEngineMode == DownloadOptionsService.DoEngineModeCollection[0])
            {
                return DeliveryOptimizationService.CreateDownloadAsync(fileLink, filePath);
            }
            if (doEngineMode == DownloadOptionsService.DoEngineModeCollection[1])
            {
                return BitsService.CreateDownloadAsync(fileLink, filePath);
            }
            if (doEngineMode == DownloadOptionsService.DoEngineModeCollection[2])
            {
                return Aria2Service.CreateDownloadAsync(fileLink, filePath);
            }
            return Task.FromResult(false);
        }

        /// <summary>
        /// 继续下载任务
        /// </summary>
        internal static void ContinueDownload(string downloadID)
        {
            if (string.IsNullOrEmpty(downloadID))
            {
                return;
            }

            if (string.Equals(doEngineMode, DownloadOptionsService.DoEngineModeCollection[0]))
            {
                DeliveryOptimizationService.ContinueDownload(downloadID);
            }
            else if (string.Equals(doEngineMode, DownloadOptionsService.DoEngineModeCollection[1]))
            {
                BitsService.ContinueDownload(downloadID);
            }
            else if (string.Equals(doEngineMode, DownloadOptionsService.DoEngineModeCollection[2]))
            {
                Aria2Service.ContinueDownload(downloadID);
            }
        }

        /// <summary>
        /// 暂停下载任务
        /// </summary>
        internal static void PauseDownload(string downloadID)
        {
            if (string.IsNullOrEmpty(downloadID))
            {
                return;
            }

            if (string.Equals(doEngineMode, DownloadOptionsService.DoEngineModeCollection[0]))
            {
                DeliveryOptimizationService.PauseDownload(downloadID);
            }
            else if (string.Equals(doEngineMode, DownloadOptionsService.DoEngineModeCollection[1]))
            {
                BitsService.PauseDownload(downloadID);
            }
            else if (string.Equals(doEngineMode, DownloadOptionsService.DoEngineModeCollection[2]))
            {
                Aria2Service.PauseDownload(downloadID);
            }
        }

        /// <summary>
        /// 删除下载任务
        /// </summary>
        internal static void DeleteDownload(string downloadID)
        {
            if (string.IsNullOrEmpty(downloadID))
            {
                return;
            }

            if (string.Equals(doEngineMode, DownloadOptionsService.DoEngineModeCollection[0]))
            {
                DeliveryOptimizationService.DeleteDownload(downloadID);
            }
            else if (string.Equals(doEngineMode, DownloadOptionsService.DoEngineModeCollection[1]))
            {
                BitsService.DeleteDownload(downloadID);
            }
            else if (string.Equals(doEngineMode, DownloadOptionsService.DoEngineModeCollection[2]))
            {
                Aria2Service.DeleteDownload(downloadID);
            }
        }

        /// <summary>
        /// 应用关闭时终止所有下载任务
        /// </summary>
        internal static void TerminateDownload()
        {
            if (string.Equals(doEngineMode, DownloadOptionsService.DoEngineModeCollection[0]))
            {
                DeliveryOptimizationService.TerminateDownload();
            }
            else if (string.Equals(doEngineMode, DownloadOptionsService.DoEngineModeCollection[1]))
            {
                BitsService.TerminateDownload();
            }
            else if (string.Equals(doEngineMode, DownloadOptionsService.DoEngineModeCollection[2]))
            {
                Aria2Service.Release();
            }
        }
    }
}
