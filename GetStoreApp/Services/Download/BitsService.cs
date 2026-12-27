using GetStoreApp.Extensions.DataType.Classes;
using GetStoreApp.Extensions.DataType.Enums;
using GetStoreApp.Services.Root;
using GetStoreApp.WindowsAPI.ComTypes;
using GetStoreApp.WindowsAPI.PInvoke.Ole32;
using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;
using System.Threading;
using System.Threading.Tasks;
using Windows.Foundation.Diagnostics;

namespace GetStoreApp.Services.Download
{
    /// <summary>
    /// 后台智能传输服务
    /// </summary>
    internal static class BitsService
    {
        private static readonly string displayName = nameof(GetStoreApp);
        private static readonly Lock bitsLock = new();
        private static readonly Guid CLSID_BackgroundCopyManager = new("4991D34B-80A1-4291-83B6-3328366B9097");

        private static IBackgroundCopyManager backgroundCopyManager;

        private static Dictionary<string, (string saveFilePath, IBackgroundCopyJob backgroundCopyJob, BackgroundCopyCallback backgroundCopyCallback)> BitsDict { get; } = [];

        internal static event Action<DownloadProgress> DownloadProgress;

        /// <summary>
        /// 初始化后台智能传输服务
        /// </summary>
        internal static void Initialize()
        {
            lock (bitsLock)
            {
                if (backgroundCopyManager is not null)
                {
                    return;
                }
                try
                {
                    if (Ole32Library.CoCreateInstance(CLSID_BackgroundCopyManager, nint.Zero, CLSCTX.CLSCTX_LOCAL_SERVER, typeof(IBackgroundCopyManager).GUID, out nint ppv) is 0)
                    {
                        try
                        {
                            backgroundCopyManager = (IBackgroundCopyManager)Program.StrategyBasedComWrappers.GetOrCreateObjectForComInstance(ppv, CreateObjectFlags.None);
                        }
                        finally
                        {
                            Marshal.Release(ppv);
                        }
                    }
                }
                catch (Exception e)
                {
                    LogService.WriteLog(LoggingLevel.Error, nameof(GetStoreApp), nameof(BitsService), nameof(Initialize), 1, e);
                }
            }
        }

        /// <summary>
        /// 终止所有下载任务，仅用于应用关闭时
        /// </summary>
        internal static void TerminateDownload()
        {
            Task.Factory.StartNew((param) =>
            {
                bitsLock.Enter();

                try
                {
                    foreach (KeyValuePair<string, (string saveFilePath, IBackgroundCopyJob backgroundCopyJob, BackgroundCopyCallback backgroundCopyCallback)> bits in BitsDict)
                    {
                        bits.Value.backgroundCopyJob.Cancel();
                    }
                }
                catch (Exception e)
                {
                    LogService.WriteLog(LoggingLevel.Error, nameof(GetStoreApp), nameof(BitsService), nameof(TerminateDownload), 1, e);
                }
                finally
                {
                    bitsLock.Exit();
                }
            }, null, CancellationToken.None, TaskCreationOptions.DenyChildAttach, TaskScheduler.Default);
        }

        /// <summary>
        /// 使用下载链接创建下载
        /// </summary>
        internal static Task<bool> CreateDownloadAsync(string url, string saveFilePath)
        {
            if (string.IsNullOrEmpty(url) || string.IsNullOrEmpty(saveFilePath))
            {
                return Task.FromResult(false);
            }

            return Task.Run(() =>
            {
                IBackgroundCopyJob downloadJob = null;
                try
                {
                    Initialize();
                    if (backgroundCopyManager is null)
                    {
                        return false;
                    }

                    Marshal.ThrowExceptionForHR(backgroundCopyManager.CreateJob(displayName, BG_JOB_TYPE.BG_JOB_TYPE_DOWNLOAD, out Guid downloadID, out downloadJob));
                    Marshal.ThrowExceptionForHR(downloadJob.AddFile(url, saveFilePath));
                    // 显式订阅传输完成通知。仅靠进度变化无法确定最后一批数据已可提交。
                    Marshal.ThrowExceptionForHR(downloadJob.SetNotifyFlags(BG_JOB_NOTIFICATION_TYPE.BG_NOTIFY_JOB_TRANSFERRED | BG_JOB_NOTIFICATION_TYPE.BG_NOTIFY_JOB_ERROR | BG_JOB_NOTIFICATION_TYPE.BG_NOTIFY_JOB_MODIFICATION));
                    BackgroundCopyCallback backgroundCopyCallback = new()
                    {
                        DownloadID = Convert.ToString(downloadID)
                    };
                    backgroundCopyCallback.StatusChanged += OnStatusChanged;
                    nint callbackPointer = Program.StrategyBasedComWrappers.GetOrCreateComInterfaceForObject(backgroundCopyCallback, CreateComInterfaceFlags.None);
                    try
                    {
                        Marshal.ThrowExceptionForHR(downloadJob.SetNotifyInterface(callbackPointer));
                    }
                    finally
                    {
                        Marshal.Release(callbackPointer);
                    }

                    lock (bitsLock)
                    {
                        BitsDict.Add(backgroundCopyCallback.DownloadID, (saveFilePath, downloadJob, backgroundCopyCallback));
                    }

                    DownloadProgress?.Invoke(new()
                    {
                        DownloadID = backgroundCopyCallback.DownloadID,
                        DownloadProgressState = DownloadProgressState.Queued,
                        FileName = Path.GetFileName(saveFilePath),
                        FilePath = saveFilePath,
                        DownloadSpeed = 0,
                        CompletedSize = 0,
                        TotalSize = 0,
                    });

                    if (downloadJob.Resume() < 0)
                    {
                        OnStatusChanged(backgroundCopyCallback, downloadJob, BG_JOB_STATE.BG_JOB_STATE_ERROR);
                        return false;
                    }
                    return true;
                }
                catch (Exception e)
                {
                    downloadJob?.Cancel();
                    LogService.WriteLog(LoggingLevel.Error, nameof(GetStoreApp), nameof(BitsService), nameof(CreateDownloadAsync), 1, e);
                }
                return false;
            });
        }

        /// <summary>
        /// 继续下载
        /// </summary>
        internal static void ContinueDownload(string downloadID)
        {
            if (string.IsNullOrEmpty(downloadID))
            {
                return;
            }

            Task.Factory.StartNew((param) =>
            {
                bitsLock.Enter();

                try
                {
                    if (BitsDict.TryGetValue(downloadID, out (string saveFilePath, IBackgroundCopyJob backgroundCopyJob, BackgroundCopyCallback backgroundCopyCallback) downloadValue))
                    {
                        int continueResult = downloadValue.backgroundCopyJob.Resume();

                        if (continueResult is 0)
                        {
                            DownloadProgress?.Invoke(new()
                            {
                                DownloadID = downloadID,
                                DownloadProgressState = DownloadProgressState.Queued,
                                FileName = Path.GetFileName(downloadValue.saveFilePath),
                                FilePath = downloadValue.saveFilePath,
                                DownloadSpeed = 0,
                                CompletedSize = 0,
                                TotalSize = 0,
                            });
                        }
                    }
                }
                catch (Exception e)
                {
                    LogService.WriteLog(LoggingLevel.Error, nameof(GetStoreApp), nameof(BitsService), nameof(ContinueDownload), 1, e);
                }
                finally
                {
                    bitsLock.Exit();
                }
            }, null, CancellationToken.None, TaskCreationOptions.DenyChildAttach, TaskScheduler.Default);
        }

        /// <summary>
        /// 暂停下载
        /// </summary>
        internal static void PauseDownload(string downloadID)
        {
            if (string.IsNullOrEmpty(downloadID))
            {
                return;
            }

            Task.Factory.StartNew((param) =>
            {
                bitsLock.Enter();

                try
                {
                    if (BitsDict.TryGetValue(downloadID, out (string saveFilePath, IBackgroundCopyJob backgroundCopyJob, BackgroundCopyCallback backgroundCopyCallback) downloadValue))
                    {
                        int pauseResult = downloadValue.backgroundCopyJob.Suspend();

                        if (pauseResult is 0)
                        {
                            DownloadProgress?.Invoke(new()
                            {
                                DownloadID = downloadID,
                                DownloadProgressState = DownloadProgressState.Paused,
                                FileName = Path.GetFileName(downloadValue.saveFilePath),
                                FilePath = downloadValue.saveFilePath,
                                DownloadSpeed = 0,
                                CompletedSize = 0,
                                TotalSize = 0,
                            });
                        }
                    }
                }
                catch (Exception e)
                {
                    LogService.WriteLog(LoggingLevel.Error, nameof(GetStoreApp), nameof(BitsService), nameof(PauseDownload), 1, e);
                }
                finally
                {
                    bitsLock.Exit();
                }
            }, null, CancellationToken.None, TaskCreationOptions.DenyChildAttach, TaskScheduler.Default);
        }

        /// <summary>
        /// 删除下载
        /// </summary>
        internal static void DeleteDownload(string downloadID)
        {
            if (string.IsNullOrEmpty(downloadID))
            {
                return;
            }

            Task.Factory.StartNew((param) =>
            {
                bitsLock.Enter();

                try
                {
                    if (BitsDict.TryGetValue(downloadID, out (string saveFilePath, IBackgroundCopyJob backgroundCopyJob, BackgroundCopyCallback backgroundCopyCallback) downloadValue))
                    {
                        int deleteResult = downloadValue.backgroundCopyJob.Cancel();

                        if (deleteResult is 0)
                        {
                            downloadValue.backgroundCopyCallback.StatusChanged -= OnStatusChanged;
                            BitsDict.Remove(downloadID);
                            DownloadProgress?.Invoke(new()
                            {
                                DownloadID = downloadID,
                                DownloadProgressState = DownloadProgressState.Deleted,
                                FileName = Path.GetFileName(downloadValue.saveFilePath),
                                FilePath = downloadValue.saveFilePath,
                                DownloadSpeed = 0,
                                CompletedSize = 0,
                                TotalSize = 0,
                            });
                        }
                    }
                }
                catch (Exception e)
                {
                    LogService.WriteLog(LoggingLevel.Error, nameof(GetStoreApp), nameof(BitsService), nameof(DeleteDownload), 1, e);
                }
                finally
                {
                    bitsLock.Exit();
                }
            }, null, CancellationToken.None, TaskCreationOptions.DenyChildAttach, TaskScheduler.Default);
        }

        /// <summary>
        /// 下载状态发生变化后触发的事件
        /// </summary>
        private static void OnStatusChanged(BackgroundCopyCallback callback, IBackgroundCopyJob downloadJob, BG_JOB_STATE state)
        {
            // 暂时性错误由 BITS 自动重试。此时保留作业及回调，避免把一次断网当成永久失败。
            if (state is not (BG_JOB_STATE.BG_JOB_STATE_TRANSFERRING or BG_JOB_STATE.BG_JOB_STATE_TRANSFERRED or BG_JOB_STATE.BG_JOB_STATE_ERROR))
            {
                // 暂时性错误由 BITS 自动重试。
                return;
            }
            try
            {
                bool terminal = state is not BG_JOB_STATE.BG_JOB_STATE_TRANSFERRING;
                string path;
                lock (bitsLock)
                {
                    if (!BitsDict.TryGetValue(callback.DownloadID, out (string saveFilePath, IBackgroundCopyJob backgroundCopyJob, BackgroundCopyCallback backgroundCopyCallback) job))
                    {
                        return;
                    }
                    path = job.saveFilePath;
                    if (terminal)
                    {
                        BitsDict.Remove(callback.DownloadID);
                        callback.StatusChanged -= OnStatusChanged;
                    }
                }

                downloadJob.GetProgress(out BG_JOB_PROGRESS progress);
                DownloadProgressState progressState = DownloadProgressState.Downloading;
                if (terminal)
                {
                    // 传输结束后还需调用 Complete 提交文件。只有提交成功才通知调度器写入完成记录。
                    bool completed = state is BG_JOB_STATE.BG_JOB_STATE_TRANSFERRED && downloadJob.Complete() is 0;
                    if (!completed)
                    {
                        downloadJob.Cancel();
                    }
                    progressState = completed ? DownloadProgressState.Finished : DownloadProgressState.Failed;
                }

                DownloadProgress?.Invoke(new()
                {
                    DownloadID = callback.DownloadID,
                    DownloadProgressState = progressState,
                    FileName = Path.GetFileName(path),
                    FilePath = path,
                    CompletedSize = progress.BytesTransferred,
                    TotalSize = progress.BytesTotal == ulong.MaxValue ? 0 : progress.BytesTotal
                });
            }
            catch (Exception e)
            {
                LogService.WriteLog(LoggingLevel.Error, nameof(GetStoreApp), nameof(BitsService), nameof(OnStatusChanged), 1, e);
            }
        }
    }
}
