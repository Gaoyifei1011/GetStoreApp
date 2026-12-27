using GetStoreApp.Models;
using GetStoreApp.Services.Root;
using Microsoft.Windows.Storage;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Threading;
using Windows.Foundation.Diagnostics;
using WinRT;

namespace GetStoreApp.Services.History
{
    /// <summary>
    /// 历史记录存储服务
    /// </summary>
    internal static class HistoryStorageService
    {
        internal const int HistoryLimit = 20;
        private const string QueryLinks = "QueryLinks";
        private const string SearchApps = "SearchApps";
        private const string CreateTimeStamp = "CreateTimeStamp";
        private const string HistoryAppName = "HistoryAppName";
        private const string HistoryContent = "HistoryContent";
        private const string HistoryType = "HistoryType";
        private const string HistoryChannel = "HistoryChannel";
        private const string HistoryLink = "HistoryLink";

        private static readonly Lock historyStorageLock = new();
        private static readonly ApplicationDataContainer localSettingsContainer = ApplicationData.GetDefault().LocalSettings;
        private static ApplicationDataContainer queryLinksContainer;
        private static ApplicationDataContainer searchAppsContainer;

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

        internal static event Action QueryLinksCleared;

        internal static event Action SearchAppsCleared;

        /// <summary>
        /// 初始化历史记录存储服务
        /// </summary>
        internal static void Initialize()
        {
            queryLinksContainer = localSettingsContainer.CreateContainer(QueryLinks, ApplicationDataCreateDisposition.Always);
            searchAppsContainer = localSettingsContainer.CreateContainer(SearchApps, ApplicationDataCreateDisposition.Always);
        }

        /// <summary>
        /// 检查历史记录中的类型和渠道是否仍受支持。存储中使用的是内部名称，
        /// 例如 ProductId 和 Retail，不能用命令行的缩写 pid 和 rt 来匹配。
        /// </summary>
        private static bool IsSupportedQuery(string historyType, string historyChannel)
        {
            // 两个字段都必须有效。类型未知时直接跳过这条旧记录，继续读取下一条。
            bool typeFound = false;
            foreach (TypeModel type in TypeCollection)
            {
                if (string.Equals(type.InternalName, historyType, StringComparison.OrdinalIgnoreCase))
                {
                    typeFound = true;
                    break;
                }
            }

            if (!typeFound)
            {
                return false;
            }

            // 渠道与类型使用相同的比较规则，兼容旧版本写入的不同大小写。
            foreach (ChannelModel channel in ChannelCollection)
            {
                if (string.Equals(channel.InternalName, historyChannel, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// 对本次读取生成的临时列表进行排序和裁剪。调用方已释放存储锁，
        /// 此处只修改本地列表，读取历史不会删除设置容器中的数据。
        /// </summary>
        private static ReadOnlyCollection<HistoryModel> GetRecentHistory(List<HistoryModel> items)
        {
            // 容器的枚举顺序不能代表创建时间，必须先对全部有效记录按时间降序排列。
            items.Sort((left, right) => right.CreateTimeStamp.CompareTo(left.CreateTimeStamp));

            // 从下标 HistoryLimit 开始才是多余的记录。空列表及恰好达到上限的列表无需裁剪。
            if (items.Count > HistoryLimit)
            {
                items.RemoveRange(HistoryLimit, items.Count - HistoryLimit);
            }

            return items.AsReadOnly();
        }

        /// <summary>
        /// 获取查询链接历史记录数据
        /// </summary>
        [DynamicWindowsRuntimeCast(typeof(Windows.Storage.ApplicationDataCompositeValue))]
        internal static ReadOnlyCollection<HistoryModel> GetQueryLinksDataCollection()
        {
            List<HistoryModel> queryLinksHistoryList = [];
            historyStorageLock.Enter();

            try
            {
                if (queryLinksContainer is not null)
                {
                    foreach (KeyValuePair<string, object> queryLinksContainerItem in queryLinksContainer.Values)
                    {
                        if (queryLinksContainerItem.Key.Length is 32 && queryLinksContainerItem.Value is Windows.Storage.ApplicationDataCompositeValue compositeValue)
                        {
                            // 查询记录依赖类型、渠道、时间和链接。应用名称是可选字段，缺失时仍能复用链接。
                            if (!compositeValue.TryGetValue(HistoryType, out object typeValue) || typeValue is not string historyType ||
                                !compositeValue.TryGetValue(HistoryChannel, out object channelValue) || channelValue is not string historyChannel ||
                                !compositeValue.TryGetValue(CreateTimeStamp, out object timestamp) || timestamp is not long created ||
                                !compositeValue.TryGetValue(HistoryLink, out object link) || link is not string historyLink ||
                                !IsSupportedQuery(historyType, historyChannel))
                            {
                                continue;
                            }
                            queryLinksHistoryList.Add(new()
                            {
                                HistoryKey = queryLinksContainerItem.Key,
                                CreateTimeStamp = created,
                                HistoryAppName = compositeValue.TryGetValue(HistoryAppName, out object name) ? Convert.ToString(name) : string.Empty,
                                HistoryType = historyType,
                                HistoryChannel = historyChannel,
                                HistoryLink = historyLink
                            });
                        }
                    }
                }
            }
            catch (Exception e)
            {
                LogService.WriteLog(LoggingLevel.Error, nameof(GetStoreApp), nameof(HistoryStorageService), nameof(GetQueryLinksDataCollection), 1, e);
            }
            finally
            {
                historyStorageLock.Exit();
            }

            return GetRecentHistory(queryLinksHistoryList);
        }

        /// <summary>
        /// 获取搜索应用历史记录数据
        /// </summary>
        [DynamicWindowsRuntimeCast(typeof(Windows.Storage.ApplicationDataCompositeValue))]
        internal static ReadOnlyCollection<HistoryModel> GetSearchAppsDataCollection()
        {
            List<HistoryModel> searchAppsHistoryList = [];
            historyStorageLock.Enter();

            try
            {
                if (searchAppsContainer is not null)
                {
                    foreach (KeyValuePair<string, object> searchAppsContainerItem in searchAppsContainer.Values)
                    {
                        if (searchAppsContainerItem.Key.Length is 32 && searchAppsContainerItem.Value is Windows.Storage.ApplicationDataCompositeValue compositeValue)
                        {
                            // 搜索记录只保存时间和关键词。要求它也包含查询链接字段，会导致重启后搜索历史为空。
                            if (!compositeValue.TryGetValue(CreateTimeStamp, out object timestamp) || timestamp is not long created ||
                                !compositeValue.TryGetValue(HistoryContent, out object content) || content is not string text)
                            {
                                continue;
                            }
                            searchAppsHistoryList.Add(new()
                            {
                                HistoryKey = searchAppsContainerItem.Key,
                                CreateTimeStamp = created,
                                HistoryContent = text,
                            });
                        }
                    }
                }
            }
            catch (Exception e)
            {
                LogService.WriteLog(LoggingLevel.Error, nameof(GetStoreApp), nameof(HistoryStorageService), nameof(GetSearchAppsDataCollection), 1, e);
            }
            finally
            {
                historyStorageLock.Exit();
            }

            return GetRecentHistory(searchAppsHistoryList);
        }

        // 每次只写入本次查询，并从对应容器移除超过上限的旧记录。
        [DynamicWindowsRuntimeCast(typeof(Windows.Storage.ApplicationDataCompositeValue))]
        internal static void SaveHistory(HistoryModel item, bool isSearch)
        {
            if (item is null || string.IsNullOrEmpty(item.HistoryKey))
            {
                return;
            }

            using Lock.Scope scope = historyStorageLock.EnterScope();
            try
            {
                ApplicationDataContainer container = isSearch ? searchAppsContainer : queryLinksContainer;
                Windows.Storage.ApplicationDataCompositeValue value = new() { [CreateTimeStamp] = item.CreateTimeStamp };
                if (isSearch)
                {
                    value[HistoryContent] = item.HistoryContent;
                }
                else
                {
                    value[HistoryAppName] = item.HistoryAppName ?? string.Empty;
                    value[HistoryType] = item.HistoryType;
                    value[HistoryChannel] = item.HistoryChannel;
                    value[HistoryLink] = item.HistoryLink;
                }
                // 使用索引器同时处理新增与更新。相同键只保留本次写入的数据和时间。
                container.Values[item.HistoryKey] = value;

                List<(string Key, long Created)> previous = [];
                foreach (KeyValuePair<string, object> entry in container.Values)
                {
                    if (entry.Key.Length is 32 && entry.Key != item.HistoryKey &&
                        entry.Value is Windows.Storage.ApplicationDataCompositeValue data &&
                        data.TryGetValue(CreateTimeStamp, out object stamp) && stamp is long created)
                    {
                        previous.Add((entry.Key, created));
                    }
                }
                // 本次写入的键已被排除，所以旧记录中只能再保留 HistoryLimit - 1 条。
                // 先枚举再删除，避免直接修改正在遍历的设置容器。
                previous.Sort((a, b) => b.Created.CompareTo(a.Created));
                for (int i = HistoryLimit - 1; i < previous.Count; i++)
                {
                    container.Values.Remove(previous[i].Key);
                }
            }
            catch (Exception e)
            {
                LogService.WriteLog(LoggingLevel.Error, nameof(GetStoreApp), nameof(HistoryStorageService), nameof(SaveHistory), 1, e);
            }
        }

        /// <summary>
        /// 移除查询链接历史记录数据
        /// </summary>
        internal static void RemoveQueryLinksData(string historyKey)
        {
            if (string.IsNullOrEmpty(historyKey))
            {
                return;
            }

            historyStorageLock.Enter();

            try
            {
                queryLinksContainer.Values.Remove(historyKey);
            }
            catch (Exception e)
            {
                LogService.WriteLog(LoggingLevel.Error, nameof(GetStoreApp), nameof(HistoryStorageService), nameof(RemoveQueryLinksData), 1, e);
            }
            finally
            {
                historyStorageLock.Exit();
            }
        }

        /// <summary>
        /// 移除搜索应用记录数据
        /// </summary>
        internal static void RemoveSearchAppsData(string historyKey)
        {
            if (string.IsNullOrEmpty(historyKey))
            {
                return;
            }

            historyStorageLock.Enter();

            try
            {
                searchAppsContainer.Values.Remove(historyKey);
            }
            catch (Exception e)
            {
                LogService.WriteLog(LoggingLevel.Error, nameof(GetStoreApp), nameof(HistoryStorageService), nameof(RemoveSearchAppsData), 1, e);
            }
            finally
            {
                historyStorageLock.Exit();
            }
        }

        /// <summary>
        /// 清除历史记录
        /// </summary>
        internal static bool ClearData()
        {
            historyStorageLock.Enter();

            try
            {
                queryLinksContainer.Values.Clear();
                QueryLinksCleared?.Invoke();
                searchAppsContainer.Values.Clear();
                SearchAppsCleared?.Invoke();
                return true;
            }
            catch (Exception e)
            {
                LogService.WriteLog(LoggingLevel.Error, nameof(GetStoreApp), nameof(HistoryStorageService), nameof(ClearData), 1, e);
                return false;
            }
            finally
            {
                historyStorageLock.Exit();
            }
        }
    }
}
