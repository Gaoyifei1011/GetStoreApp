using GetStoreApp.Extensions.DataType.Classes;
using GetStoreApp.Extensions.DataType.Enums;
using GetStoreApp.Helpers.Root;
using GetStoreApp.Services.Root;
using GetStoreApp.WindowsAPI.PInvoke.Shell32;
using GetStoreApp.WindowsAPI.PInvoke.User32;
using Microsoft.Windows.Storage;
using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices.Marshalling;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Windows.Data.Json;
using Windows.Foundation.Diagnostics;
using Windows.System.Threading;
using Windows.Web.Http;

namespace GetStoreApp.Services.Download
{
    /// <summary>
    /// Aria2 下载服务
    /// </summary>
    internal static class Aria2Service
    {
        private static readonly string aria2FilePath = Path.Combine(InfoHelper.AppInstalledLocation, "Mile.Aria2.exe");
        private static readonly string defaultAria2Arguments = "-c --enable-rpc=true --rpc-allow-origin-all=true --rpc-listen-all=true --rpc-listen-port=6300 --stop-with-process={0} -D";
        private static readonly string rpcServerLink = "http://127.0.0.1:6300/jsonrpc";
        private static readonly string userAgent = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/149.0.0.0 Safari/537.36 Edg/149.0.0.0";
        private static string aria2Arguments;
        private static ThreadPoolTimer aria2Timer;

        private static SemaphoreSlim Aria2SemaphoreSlim { get; } = new(1, 1);

        private static Dictionary<string, string> Aria2DownloadDict { get; } = [];

        internal static string Aria2ConfPath { get; } = Path.Combine(ApplicationData.GetDefault().LocalFolder.Path, "Aria2.conf");

        internal static event Action<DownloadProgress> DownloadProgress;

        /// 初始化Aria2配置文件
        /// </summary>
        internal static void InitializeAria2Conf()
        {
            try
            {
                // 原配置文件存在且新的配置文件不存在，拷贝到指定目录
                if (!File.Exists(Aria2ConfPath))
                {
                    byte[] mileAria2 = ResourceService.GetEmbeddedData("Files/Assets/Embed/Mile.Aria2.conf");
                    FileStream fileStream = new(Aria2ConfPath, FileMode.Create);
                    fileStream.Write(mileAria2, 0, mileAria2.Length);
                    fileStream.Flush();
                    fileStream.Close();
                }

                // 使用自定义的配置文件目录
                aria2Arguments = string.Format("--conf-path=\"{0}\" --stop-with-process={1} -D", Aria2ConfPath, Environment.ProcessId);
            }
            //  发生异常时，使用默认的参数
            catch (Exception e)
            {
                LogService.WriteLog(LoggingLevel.Error, nameof(GetStoreApp), nameof(Aria2Service), nameof(InitializeAria2Conf), 1, e);
                aria2Arguments = string.Format(defaultAria2Arguments, Environment.ProcessId);
            }
        }

        /// <summary>
        /// 初始化运行 Aria2 下载进程和下载监控服务
        /// </summary>
        internal static void Initialize()
        {
            Task.Run(() =>
            {
                try
                {
                    Shell32Library.ShellExecute(nint.Zero, "open", aria2FilePath, aria2Arguments, null, SHOWWINDOWCMD.SW_HIDE);
                    aria2Timer = ThreadPoolTimer.CreatePeriodicTimer(OnTimerElapsed, TimeSpan.FromSeconds(1));
                }
                catch (Exception e)
                {
                    ExceptionAsVoidMarshaller.ConvertToUnmanaged(e);
                }
            });
        }

        /// <summary>
        /// 关闭 Aria2 下载监控服务
        /// </summary>
        internal static void Release()
        {
            Task.Run(() =>
            {
                try
                {
                    aria2Timer?.Cancel();
                    aria2Timer = null;
                }
                catch (Exception e)
                {
                    ExceptionAsVoidMarshaller.ConvertToUnmanaged(e);
                }
            });
        }

        /// <summary>
        /// 判断Aria2 rpc 端口是否存在
        /// </summary>
        internal static async Task<bool> IsAria2ExistedAsync()
        {
            try
            {
                JsonObject jsonObject = new()
                {
                    ["jsonrpc"] = JsonValue.CreateStringValue("2.0"),
                    ["id"] = JsonValue.CreateStringValue(string.Empty),
                    ["method"] = JsonValue.CreateStringValue("aria2.getVersion")
                };

                string versionString = jsonObject.Stringify();
                byte[] contentBytes = Encoding.UTF8.GetBytes(versionString);

                Uri rpcServerLinkUri = new(rpcServerLink);
                using HttpStringContent httpStringContent = new(versionString, Windows.Storage.Streams.UnicodeEncoding.Utf8);
                httpStringContent.Headers.ContentLength = Convert.ToUInt64(contentBytes.Length);
                httpStringContent.Headers.ContentType.CharSet = "utf-8";

                using HttpClient httpClient = new();
                httpClient.DefaultRequestHeaders.UserAgent.TryParseAdd(userAgent);
                httpClient.DefaultRequestHeaders.Referer = rpcServerLinkUri;
                httpClient.DefaultRequestHeaders.TryAppendWithoutValidation("Origin", rpcServerLinkUri.GetLeftPart(UriPartial.Authority));

                using HttpResponseMessage response = await httpClient.PostAsync(rpcServerLinkUri, httpStringContent);
                return response.IsSuccessStatusCode;
            }
            catch (Exception e)
            {
                LogService.WriteLog(LoggingLevel.Error, nameof(GetStoreApp), nameof(Aria2Service), nameof(IsAria2ExistedAsync), 1, e);
                return false;
            }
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

            return Task.Run(async () =>
            {
                try
                {
                    // 判断下载进程是否存在
                    if (await IsAria2ExistedAsync())
                    {
                        JsonObject jsonObject = new()
                        {
                            ["jsonrpc"] = JsonValue.CreateStringValue("2.0"),
                            ["id"] = JsonValue.CreateStringValue(string.Empty),
                            ["method"] = JsonValue.CreateStringValue("aria2.addUri"),
                            ["params"] = new JsonArray()
                            {
                                new JsonArray() { JsonValue.CreateStringValue(url) },
                                new JsonObject()
                                {
                                    ["dir"] = JsonValue.CreateStringValue(Path.GetDirectoryName(saveFilePath)),
                                    ["out"] = JsonValue.CreateStringValue(Path.GetFileName(saveFilePath))
                                }
                            }
                        };

                        string createDownloadString = jsonObject.Stringify();
                        byte[] contentBytes = Encoding.UTF8.GetBytes(createDownloadString);

                        Uri rpcServerLinkUri = new(rpcServerLink);
                        using HttpStringContent httpStringContent = new(createDownloadString, Windows.Storage.Streams.UnicodeEncoding.Utf8);
                        httpStringContent.Headers.ContentLength = Convert.ToUInt64(contentBytes.Length);
                        httpStringContent.Headers.ContentType.CharSet = "utf-8";

                        using HttpClient httpClient = new();
                        httpClient.DefaultRequestHeaders.UserAgent.TryParseAdd(userAgent);
                        httpClient.DefaultRequestHeaders.Referer = rpcServerLinkUri;
                        httpClient.DefaultRequestHeaders.TryAppendWithoutValidation("Origin", rpcServerLinkUri.GetLeftPart(UriPartial.Authority));

                        using HttpResponseMessage response = await httpClient.PostAsync(new(rpcServerLink), httpStringContent);

                        // 请求成功
                        if (response.IsSuccessStatusCode &&
                            await response.Content.ReadAsStringAsync() is string responseContent &&
                            JsonObject.TryParse(responseContent, out JsonObject resultObject) &&
                            resultObject.TryGetValue("result", out IJsonValue resultJsonValue) &&
                            resultJsonValue.ValueType is JsonValueType.String)
                        {
                            string gid = resultJsonValue.GetString();
                            if (!string.IsNullOrEmpty(gid))
                            {
                                await Aria2SemaphoreSlim.WaitAsync();

                                try
                                {
                                    if (!Aria2DownloadDict.TryAdd(gid, saveFilePath))
                                    {
                                        return false;
                                    }
                                    DownloadProgress?.Invoke(new()
                                    {
                                        DownloadID = gid,
                                        DownloadProgressState = DownloadProgressState.Queued,
                                        FileName = Path.GetFileName(saveFilePath),
                                        FilePath = saveFilePath,
                                        DownloadSpeed = 0,
                                        CompletedSize = 0,
                                        TotalSize = 0,
                                    });
                                    return true;
                                }
                                catch (Exception e)
                                {
                                    ExceptionAsVoidMarshaller.ConvertToUnmanaged(e);
                                }
                                finally
                                {
                                    Aria2SemaphoreSlim.Release();
                                }
                            }
                        }
                    }
                }
                catch (Exception e)
                {
                    LogService.WriteLog(LoggingLevel.Error, nameof(GetStoreApp), nameof(Aria2Service), nameof(CreateDownloadAsync), 1, e);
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

            Task.Run(async () =>
            {
                try
                {
                    // 判断下载进程是否存在
                    if (await IsAria2ExistedAsync())
                    {
                        JsonObject jsonObject = new()
                        {
                            ["jsonrpc"] = JsonValue.CreateStringValue("2.0"),
                            ["id"] = JsonValue.CreateStringValue(string.Empty),
                            ["method"] = JsonValue.CreateStringValue("aria2.unpause"),
                            ["params"] = new JsonArray()
                            {
                                JsonValue.CreateStringValue(downloadID),
                            }
                        };

                        string pauseDownloadString = jsonObject.Stringify();
                        byte[] contentBytes = Encoding.UTF8.GetBytes(pauseDownloadString);

                        Uri rpcServerLinkUri = new(rpcServerLink);
                        using HttpStringContent httpStringContent = new(pauseDownloadString, Windows.Storage.Streams.UnicodeEncoding.Utf8);
                        httpStringContent.Headers.ContentLength = Convert.ToUInt64(contentBytes.Length);
                        httpStringContent.Headers.ContentType.CharSet = "utf-8";

                        using HttpClient httpClient = new();
                        httpClient.DefaultRequestHeaders.UserAgent.TryParseAdd(userAgent);
                        httpClient.DefaultRequestHeaders.Referer = rpcServerLinkUri;
                        httpClient.DefaultRequestHeaders.TryAppendWithoutValidation("Origin", rpcServerLinkUri.GetLeftPart(UriPartial.Authority));

                        using HttpResponseMessage response = await httpClient.PostAsync(new(rpcServerLink), httpStringContent);

                        // 请求成功
                        if (response.IsSuccessStatusCode &&
                            await response.Content.ReadAsStringAsync() is string responseContent &&
                            JsonObject.TryParse(responseContent, out JsonObject resultObject) &&
                            resultObject.TryGetValue("result", out IJsonValue resultJsonValue) &&
                            resultJsonValue.ValueType is JsonValueType.String)
                        {
                            string gid = resultJsonValue.GetString();
                            if (!string.IsNullOrEmpty(gid))
                            {
                                await Aria2SemaphoreSlim.WaitAsync();

                                try
                                {
                                    if (Aria2DownloadDict.TryGetValue(gid, out string saveFilePath))
                                    {
                                        DownloadProgress?.Invoke(new()
                                        {
                                            DownloadID = gid,
                                            DownloadProgressState = DownloadProgressState.Queued,
                                            FileName = Path.GetFileName(saveFilePath),
                                            FilePath = saveFilePath,
                                            DownloadSpeed = 0,
                                            CompletedSize = 0,
                                            TotalSize = 0,
                                        });
                                    }
                                }
                                catch (Exception e)
                                {
                                    ExceptionAsVoidMarshaller.ConvertToUnmanaged(e);
                                }
                                finally
                                {
                                    Aria2SemaphoreSlim.Release();
                                }
                            }
                        }
                    }
                }
                catch (Exception e)
                {
                    LogService.WriteLog(LoggingLevel.Error, nameof(GetStoreApp), nameof(Aria2Service), nameof(ContinueDownload), 1, e);
                }
            });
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

            Task.Run(async () =>
            {
                try
                {
                    // 判断下载进程是否存在
                    if (await IsAria2ExistedAsync())
                    {
                        JsonObject jsonObject = new()
                        {
                            ["jsonrpc"] = JsonValue.CreateStringValue("2.0"),
                            ["id"] = JsonValue.CreateStringValue(string.Empty),
                            ["method"] = JsonValue.CreateStringValue("aria2.forcePause"),
                            ["params"] = new JsonArray()
                            {
                                JsonValue.CreateStringValue(downloadID),
                            }
                        };

                        string pauseDownloadString = jsonObject.Stringify();
                        byte[] contentBytes = Encoding.UTF8.GetBytes(pauseDownloadString);

                        Uri rpcServerLinkUri = new(rpcServerLink);
                        using HttpStringContent httpStringContent = new(pauseDownloadString, Windows.Storage.Streams.UnicodeEncoding.Utf8);
                        httpStringContent.Headers.ContentLength = Convert.ToUInt64(contentBytes.Length);
                        httpStringContent.Headers.ContentType.CharSet = "utf-8";

                        using HttpClient httpClient = new();
                        httpClient.DefaultRequestHeaders.UserAgent.TryParseAdd(userAgent);
                        httpClient.DefaultRequestHeaders.Referer = rpcServerLinkUri;
                        httpClient.DefaultRequestHeaders.TryAppendWithoutValidation("Origin", rpcServerLinkUri.GetLeftPart(UriPartial.Authority));

                        using HttpResponseMessage response = await httpClient.PostAsync(new(rpcServerLink), httpStringContent);

                        // 请求成功
                        if (response.IsSuccessStatusCode &&
                            await response.Content.ReadAsStringAsync() is string responseContent &&
                            JsonObject.TryParse(responseContent, out JsonObject resultObject) &&
                            resultObject.TryGetValue("result", out IJsonValue resultJsonValue) &&
                            resultJsonValue.ValueType is JsonValueType.String)
                        {
                            string gid = resultJsonValue.GetString();
                            if (!string.IsNullOrEmpty(gid))
                            {
                                await Aria2SemaphoreSlim.WaitAsync();
                                try
                                {
                                    if (Aria2DownloadDict.TryGetValue(gid, out string saveFilePath))
                                    {
                                        DownloadProgress?.Invoke(new()
                                        {
                                            DownloadID = gid,
                                            DownloadProgressState = DownloadProgressState.Paused,
                                            FileName = Path.GetFileName(saveFilePath),
                                            FilePath = saveFilePath,
                                            DownloadSpeed = 0,
                                            CompletedSize = 0,
                                            TotalSize = 0,
                                        });
                                    }
                                }
                                finally
                                {
                                    Aria2SemaphoreSlim.Release();
                                }
                            }
                        }
                    }
                }
                catch (Exception e)
                {
                    LogService.WriteLog(LoggingLevel.Error, nameof(GetStoreApp), nameof(Aria2Service), nameof(PauseDownload), 1, e);
                }
            });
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

            Task.Run(async () =>
            {
                try
                {
                    // 判断下载进程是否存在
                    if (await IsAria2ExistedAsync())
                    {
                        JsonObject jsonObject = new()
                        {
                            ["jsonrpc"] = JsonValue.CreateStringValue("2.0"),
                            ["id"] = JsonValue.CreateStringValue(string.Empty),
                            ["method"] = JsonValue.CreateStringValue("aria2.forceRemove"),
                            ["params"] = new JsonArray()
                            {
                                JsonValue.CreateStringValue(downloadID),
                            }
                        };

                        string deleteDownloadString = jsonObject.Stringify();
                        byte[] contentBytes = Encoding.UTF8.GetBytes(deleteDownloadString);

                        Uri rpcServerLinkUri = new(rpcServerLink);
                        using HttpStringContent httpStringContent = new(deleteDownloadString, Windows.Storage.Streams.UnicodeEncoding.Utf8);
                        httpStringContent.Headers.ContentLength = Convert.ToUInt64(contentBytes.Length);
                        httpStringContent.Headers.ContentType.CharSet = "utf-8";

                        using HttpClient httpClient = new();
                        httpClient.DefaultRequestHeaders.UserAgent.TryParseAdd(userAgent);
                        httpClient.DefaultRequestHeaders.Referer = rpcServerLinkUri;
                        httpClient.DefaultRequestHeaders.TryAppendWithoutValidation("Origin", rpcServerLinkUri.GetLeftPart(UriPartial.Authority));

                        using HttpResponseMessage response = await httpClient.PostAsync(new(rpcServerLink), httpStringContent);

                        // 请求成功
                        if (response.IsSuccessStatusCode &&
                            await response.Content.ReadAsStringAsync() is string responseContent &&
                            JsonObject.TryParse(responseContent, out JsonObject resultObject) &&
                            resultObject.TryGetValue("result", out IJsonValue resultJsonValue) &&
                            resultJsonValue.ValueType is JsonValueType.String)
                        {
                            string gid = resultJsonValue.GetString();
                            if (!string.IsNullOrEmpty(gid))
                            {
                                await Aria2SemaphoreSlim.WaitAsync();

                                try
                                {
                                    if (Aria2DownloadDict.TryGetValue(gid, out string saveFilePath))
                                    {
                                        Aria2DownloadDict.Remove(gid);
                                        DownloadProgress?.Invoke(new()
                                        {
                                            DownloadID = gid,
                                            DownloadProgressState = DownloadProgressState.Deleted,
                                            FileName = Path.GetFileName(saveFilePath),
                                            FilePath = saveFilePath,
                                            DownloadSpeed = 0,
                                            CompletedSize = 0,
                                            TotalSize = 0,
                                        });
                                    }

                                    await RemoveResultAsync(gid);
                                }
                                catch (Exception e)
                                {
                                    ExceptionAsVoidMarshaller.ConvertToUnmanaged(e);
                                }
                                finally
                                {
                                    Aria2SemaphoreSlim.Release();
                                }
                            }
                        }
                    }
                }
                catch (Exception e)
                {
                    LogService.WriteLog(LoggingLevel.Error, nameof(GetStoreApp), nameof(Aria2Service), nameof(DeleteDownload), 1, e);
                }
            });
        }

        /// <summary>
        /// 汇报下载任务状态信息
        /// </summary>
        private static async Task<(bool, DownloadProgressState, double, double, double)> TellStatusAsync(string downloadID)
        {
            bool isTellStatusSuccessfully = false;
            DownloadProgressState downloadProgressState = DownloadProgressState.Failed;
            double completedSize = 0;
            double totalSize = 0;
            double downloadSpeed = 0;

            if (!string.IsNullOrEmpty(downloadID))
            {
                try
                {
                    if (await IsAria2ExistedAsync())
                    {
                        JsonObject jsonObject = new()
                        {
                            ["jsonrpc"] = JsonValue.CreateStringValue("2.0"),
                            ["id"] = JsonValue.CreateStringValue(string.Empty),
                            ["method"] = JsonValue.CreateStringValue("aria2.tellStatus"),
                            ["params"] = new JsonArray()
                        {
                            JsonValue.CreateStringValue(downloadID),
                            new JsonArray()
                            {
                                JsonValue.CreateStringValue("gid"),
                                JsonValue.CreateStringValue("status"),
                                JsonValue.CreateStringValue("totalLength"),
                                JsonValue.CreateStringValue("completedLength"),
                                JsonValue.CreateStringValue("downloadSpeed")
                            }
                        }
                        };

                        string tellStatusString = jsonObject.Stringify();
                        byte[] contentBytes = Encoding.UTF8.GetBytes(tellStatusString);

                        Uri rpcServerLinkUri = new(rpcServerLink);
                        using HttpStringContent httpStringContent = new(tellStatusString, Windows.Storage.Streams.UnicodeEncoding.Utf8);
                        httpStringContent.Headers.ContentLength = Convert.ToUInt64(contentBytes.Length);
                        httpStringContent.Headers.ContentType.CharSet = "utf-8";

                        using HttpClient httpClient = new();
                        httpClient.DefaultRequestHeaders.UserAgent.TryParseAdd(userAgent);
                        httpClient.DefaultRequestHeaders.Referer = rpcServerLinkUri;
                        httpClient.DefaultRequestHeaders.TryAppendWithoutValidation("Origin", rpcServerLinkUri.GetLeftPart(UriPartial.Authority));

                        using HttpResponseMessage response = await httpClient.PostAsync(new(rpcServerLink), httpStringContent);

                        // 请求成功
                        if (response.IsSuccessStatusCode &&
                            await response.Content.ReadAsStringAsync() is string responseContent &&
                            JsonObject.TryParse(responseContent, out JsonObject resultObject) &&
                            resultObject.TryGetValue("result", out IJsonValue resultJsonValue) &&
                            resultJsonValue.ValueType is JsonValueType.Object)
                        {
                            JsonObject downloadResultObject = resultJsonValue.GetObject();
                            string status = downloadResultObject.TryGetValue("status", out IJsonValue statusJsonValue) && statusJsonValue.ValueType is JsonValueType.String ? statusJsonValue.GetString() : string.Empty;
                            completedSize = downloadResultObject.TryGetValue("completedLength", out IJsonValue completedLengthJsonValue) && completedLengthJsonValue.ValueType is JsonValueType.String ? Convert.ToDouble(completedLengthJsonValue.GetString()) : 0;
                            totalSize = downloadResultObject.TryGetValue("totalLength", out IJsonValue totalLengthJsonValue) && totalLengthJsonValue.ValueType is JsonValueType.String ? Convert.ToDouble(totalLengthJsonValue.GetString()) : 0;
                            downloadSpeed = downloadResultObject.TryGetValue("downloadSpeed", out IJsonValue downloadSpeedJsonValue) && downloadSpeedJsonValue.ValueType is JsonValueType.String ? Convert.ToDouble(downloadSpeedJsonValue.GetString()) : 0;

                            if (string.Equals(status, "active", StringComparison.OrdinalIgnoreCase))
                            {
                                downloadProgressState = DownloadProgressState.Downloading;
                            }
                            else if (string.Equals(status, "waiting", StringComparison.OrdinalIgnoreCase))
                            {
                                downloadProgressState = DownloadProgressState.Queued;
                            }
                            else if (string.Equals(status, "paused", StringComparison.OrdinalIgnoreCase))
                            {
                                downloadProgressState = DownloadProgressState.Paused;
                            }
                            else if (string.Equals(status, "error", StringComparison.OrdinalIgnoreCase))
                            {
                                downloadProgressState = DownloadProgressState.Failed;
                            }
                            else if (string.Equals(status, "complete", StringComparison.OrdinalIgnoreCase))
                            {
                                downloadProgressState = DownloadProgressState.Finished;
                            }
                            else if (string.Equals(status, "removed", StringComparison.OrdinalIgnoreCase))
                            {
                                downloadProgressState = DownloadProgressState.Deleted;
                            }
                            else
                            {
                                return default;
                            }
                            // 只有识别出明确的任务状态才允许更新界面。未知状态和无效响应由下轮重试，
                            // 不能把枚举的默认值当成真实的下载状态。
                            isTellStatusSuccessfully = true;
                        }
                    }
                }
                catch (Exception e)
                {
                    LogService.WriteLog(LoggingLevel.Error, nameof(GetStoreApp), nameof(Aria2Service), nameof(TellStatusAsync), 1, e);
                }
            }

            return ValueTuple.Create(isTellStatusSuccessfully, downloadProgressState, completedSize, totalSize, downloadSpeed);
        }

        /// <summary>
        /// 获取下载进度状态
        /// </summary>
        private static async void OnTimerElapsed(ThreadPoolTimer threadPoolTimer)
        {
            // 定时器不会等待上一次异步请求结束。如果上次轮询或任务变更仍在进行，
            // 跳过本次触发，避免重复通知同一结果，也避免慢请求导致轮询不断排队。
            if (!Aria2SemaphoreSlim.Wait(0))
            {
                return;
            }

            try
            {
                List<string> finishedDownloadKeyList = [];

                foreach (KeyValuePair<string, string> aria2DownloadItem in Aria2DownloadDict)
                {
                    (bool isTellStatusSuccessfully, DownloadProgressState downloadProgressState, double completedSize, double totalSize, double downloadSpeed) = await TellStatusAsync(aria2DownloadItem.Key);

                    if (isTellStatusSuccessfully)
                    {
                        DownloadProgress?.Invoke(new()
                        {
                            DownloadID = aria2DownloadItem.Key,
                            DownloadProgressState = downloadProgressState,
                            FileName = Path.GetFileName(aria2DownloadItem.Value),
                            FilePath = aria2DownloadItem.Value,
                            DownloadSpeed = downloadSpeed,
                            CompletedSize = completedSize,
                            TotalSize = totalSize,
                        });

                        // 任务下载失败或完成时从 Aria2 进程中删除队列任务
                        if (downloadProgressState is DownloadProgressState.Failed or DownloadProgressState.Finished or DownloadProgressState.Deleted)
                        {
                            finishedDownloadKeyList.Add(aria2DownloadItem.Key);
                        }
                    }
                }

                // 枚举结束后再移除任务，只清理已处理的 GID，保留其他任务尚未读取的结果。
                foreach (string finishedDownloadKey in finishedDownloadKeyList)
                {
                    Aria2DownloadDict.Remove(finishedDownloadKey);
                    await RemoveResultAsync(finishedDownloadKey);
                }
            }
            catch (Exception e)
            {
                ExceptionAsVoidMarshaller.ConvertToUnmanaged(e);
            }
            finally
            {
                Aria2SemaphoreSlim.Release();
            }
        }

        /// <summary>
        /// 移除下载完成结果
        /// </summary>
        private static async Task RemoveResultAsync(string gid)
        {
            await Task.Run(async () =>
            {
                try
                {
                    // 判断下载进程是否存在
                    if (await IsAria2ExistedAsync())
                    {
                        JsonObject jsonObject = new()
                        {
                            ["jsonrpc"] = JsonValue.CreateStringValue("2.0"),
                            ["id"] = JsonValue.CreateStringValue(string.Empty),
                            ["method"] = JsonValue.CreateStringValue("aria2.removeDownloadResult"),
                            ["params"] = new JsonArray { JsonValue.CreateStringValue(gid) }
                        };

                        string removeResultString = jsonObject.Stringify();
                        byte[] contentBytes = Encoding.UTF8.GetBytes(removeResultString);

                        Uri rpcServerLinkUri = new(rpcServerLink);
                        using HttpStringContent httpStringContent = new(removeResultString, Windows.Storage.Streams.UnicodeEncoding.Utf8);
                        httpStringContent.Headers.ContentLength = Convert.ToUInt64(contentBytes.Length);
                        httpStringContent.Headers.ContentType.CharSet = "utf-8";

                        using HttpClient httpClient = new();
                        httpClient.DefaultRequestHeaders.UserAgent.TryParseAdd(userAgent);
                        httpClient.DefaultRequestHeaders.Referer = rpcServerLinkUri;
                        httpClient.DefaultRequestHeaders.TryAppendWithoutValidation("Origin", rpcServerLinkUri.GetLeftPart(UriPartial.Authority));

                        using HttpResponseMessage response = await httpClient.PostAsync(new(rpcServerLink), httpStringContent);
                    }
                }
                catch (Exception e)
                {
                    LogService.WriteLog(LoggingLevel.Error, nameof(GetStoreApp), nameof(Aria2Service), nameof(RemoveResultAsync), 1, e);
                }
            });
        }
    }
}
