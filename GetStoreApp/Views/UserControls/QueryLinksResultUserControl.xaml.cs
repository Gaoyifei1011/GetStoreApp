using GetStoreApp.Extensions.DataType.Classes;
using GetStoreApp.Extensions.DataType.Enums;
using GetStoreApp.Helpers.Root;
using GetStoreApp.Models;
using GetStoreApp.Services.Download;
using GetStoreApp.Services.Root;
using GetStoreApp.Services.Settings;
using GetStoreApp.Views.Pages;
using GetStoreApp.Views.Windows;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Input;
using Microsoft.Windows.Storage.Pickers;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Runtime.InteropServices.Marshalling;
using System.Threading;
using System.Threading.Tasks;
using Windows.ApplicationModel;
using Windows.Foundation.Diagnostics;
using Windows.System;

// 抑制 CA1822，IDE0060 警告
#pragma warning disable CA1822,IDE0060

namespace GetStoreApp.Views.UserControls
{
    /// <summary>
    /// 查询链接结果用户控件
    /// </summary>
    internal sealed partial class QueryLinksResultUserControl : UserControl, INotifyPropertyChanged
    {
        #region 第一部分：常量、资源与状态字段

        private readonly string QueriedAppDescriptionString = ResourceService.GetLocalized("QueryLinksResult/QueriedAppDescription");
        private readonly string QueriedAppNameString = ResourceService.GetLocalized("QueryLinksResult/QueriedAppName");
        private readonly string QueriedAppPublisherString = ResourceService.GetLocalized("QueryLinksResult/QueriedAppPublisher");
        private readonly string QueryLinksResultCountInfoString = ResourceService.GetLocalized("QueryLinksResult/QueryLinksResultCountInfo");
        private readonly Lock queryLinksResultLock = new();
        private readonly SemaphoreSlim createDownloadTaskSemaphoreSlim = new(1, 1);
        private bool isInitialized;
        private StorePage storePage;

        #endregion 第一部分：常量、资源与状态字段

        #region 第二部分：属性、集合与事件

        private AppInfoModel AppInfo
        {
            get;

            set
            {
                if (!Equals(field, value))
                {
                    field = value;
                    PropertyChanged?.Invoke(this, new(nameof(AppInfo)));
                }
            }
        }

        private bool IsAppInfoVisible
        {
            get;

            set
            {
                if (!Equals(field, value))
                {
                    field = value;
                    PropertyChanged?.Invoke(this, new(nameof(IsAppInfoVisible)));
                }
            }
        }

        private bool IsPackagedApp
        {
            get;

            set
            {
                if (!Equals(field, value))
                {
                    field = value;
                    PropertyChanged?.Invoke(this, new(nameof(IsPackagedApp)));
                }
            }
        }

        private ListViewSelectionMode SelectionMode
        {
            get;

            set
            {
                if (!Equals(field, value))
                {
                    field = value;
                    PropertyChanged?.Invoke(this, new(nameof(SelectionMode)));
                }
            }
        }

        private ObservableCollection<QueryLinksResultModel> QueryLinksResultCollection { get; } = [];

        public event PropertyChangedEventHandler PropertyChanged;

        #endregion 第二部分：属性、集合与事件

        #region 第三部分：构造函数

        internal QueryLinksResultUserControl()
        {
            InitializeComponent();
        }

        #endregion 第三部分：构造函数

        #region 第四部分：父类虚方法重写

        /// <summary>
        /// 根据设置存储的文件链接操作方式操作获取到的文件链接
        /// </summary>
        private async void OnDownloadExecuteRequested(XamlUICommand sender, ExecuteRequestedEventArgs args)
        {
            if (args.Parameter is QueryLinksResultModel queryLinksResult)
            {
                string downloadFolder = await GetDownloadFolderAsync();

                if (!string.IsNullOrEmpty(downloadFolder))
                {
                    bool isDownloadSuccessfully = await CreateDownloadTaskAsync(downloadFolder, [queryLinksResult]);

                    // 显示下载任务创建状态消息
                    await MainWindow.Current.ShowNotificationAsync(new(OperationKind.DownloadCreate, isDownloadSuccessfully));
                }
            }
        }

        /// <summary>
        /// 打开指定项目的链接
        /// </summary>
        private void OnOpenLinkExecuteRequested(XamlUICommand sender, ExecuteRequestedEventArgs args)
        {
            if (args.Parameter is string fileLink && !string.IsNullOrEmpty(fileLink))
            {
                OpenLink(fileLink);
            }
        }

        /// <summary>
        /// 复制指定项目的链接
        /// </summary>
        private async void OnCopyLinkExecuteRequested(XamlUICommand sender, ExecuteRequestedEventArgs args)
        {
            if (args.Parameter is string fileLink && !string.IsNullOrEmpty(fileLink))
            {
                bool copyResult = CopyPasteHelper.CopyTextToClipBoard(fileLink);
                await MainWindow.Current.ShowNotificationAsync(new(OperationKind.CopyToClipboard, copyResult));
            }
        }

        /// <summary>
        /// 复制指定项目的信息
        /// </summary>
        private async void OnCopyInformationExecuteRequested(XamlUICommand sender, ExecuteRequestedEventArgs args)
        {
            if (args.Parameter is QueryLinksResultModel queryLinksResult)
            {
                string copyInformation = await GetCopyInformationStringAsync(queryLinksResult.FileName, queryLinksResult.FileLink, queryLinksResult.FileSize);
                if (!string.IsNullOrEmpty(copyInformation))
                {
                    bool copyResult = CopyPasteHelper.CopyTextToClipBoard(copyInformation);
                    await MainWindow.Current.ShowNotificationAsync(new(OperationKind.CopyToClipboard, copyResult));
                }
            }
        }

        #endregion 第四部分：父类虚方法重写

        #region 第五部分：挂载事件处理

        /// <summary>
        /// 返回主页
        /// </summary>
        private void OnBackToHomePageClicked(object sender, RoutedEventArgs args)
        {
            storePage.StoreControl = StoreControl.StoreSelector;
        }

        /// <summary>
        /// 复制应用信息
        /// </summary>
        private async void OnCopyQueriedAppInfoClicked(object sender, RoutedEventArgs args)
        {
            string appInformation = await GetAppInformationStringAsync(AppInfo.Name, AppInfo.Publisher, AppInfo.Description);
            if (!string.IsNullOrEmpty(appInformation))
            {
                bool copyResult = CopyPasteHelper.CopyTextToClipBoard(appInformation);
                await MainWindow.Current.ShowNotificationAsync(new(OperationKind.CopyToClipboard, copyResult));
            }
        }

        /// <summary>
        /// 查看应用更多信息
        /// </summary>
        private void OnLearnMoreClicked(object sender, RoutedEventArgs args)
        {
            LearnMore();
        }

        /// <summary>
        /// 进入多选模式
        /// </summary>
        private void OnSelectClicked(object sender, RoutedEventArgs args)
        {
            queryLinksResultLock.Enter();

            try
            {
                SelectionMode = ListViewSelectionMode.Multiple;
                foreach (QueryLinksResultModel queryLinksResultItem in QueryLinksResultCollection)
                {
                    queryLinksResultItem.SelectionMode = ListViewSelectionMode.Multiple;
                }
            }
            catch (Exception e)
            {
                ExceptionAsVoidMarshaller.ConvertToUnmanaged(e);
            }
            finally
            {
                queryLinksResultLock.Exit();
            }
        }

        /// <summary>
        /// 全选
        /// </summary>
        private void OnSelectAllClicked(object sender, RoutedEventArgs args)
        {
            queryLinksResultLock.Enter();

            try
            {
                QueryLinksResultListView.SelectAll();
            }
            catch (Exception e)
            {
                ExceptionAsVoidMarshaller.ConvertToUnmanaged(e);
            }
            finally
            {
                queryLinksResultLock.Exit();
            }
        }

        /// <summary>
        /// 全部不选
        /// </summary>
        private void OnSelectNoneClicked(object sender, RoutedEventArgs args)
        {
            queryLinksResultLock.Enter();

            try
            {
                QueryLinksResultListView.DeselectRange(new(0, (uint)QueryLinksResultListView.Items.Count));
            }
            catch (Exception e)
            {
                ExceptionAsVoidMarshaller.ConvertToUnmanaged(e);
            }
            finally
            {
                queryLinksResultLock.Exit();
            }
        }

        /// <summary>
        /// 全部反选
        /// </summary>
        private void OnSelectReverseClicked(object sender, RoutedEventArgs args)
        {
            queryLinksResultLock.Enter();

            try
            {
                ReadOnlyCollection<ItemIndexRange> selectedRangeCollection = new List<ItemIndexRange>(QueryLinksResultListView.SelectedRanges).AsReadOnly();
                QueryLinksResultListView.SelectAll();
                foreach (ItemIndexRange itemIndexRange in selectedRangeCollection)
                {
                    QueryLinksResultListView.DeselectRange(itemIndexRange);
                }
            }
            catch (Exception e)
            {
                ExceptionAsVoidMarshaller.ConvertToUnmanaged(e);
            }
            finally
            {
                queryLinksResultLock.Exit();
            }
        }

        /// <summary>
        /// 复制选定项目的内容
        /// </summary>
        private async void OnCopySelectedClicked(object sender, RoutedEventArgs args)
        {
            ReadOnlyCollection<QueryLinksResultModel> selectedQueryLinksResultCollection = GetSelectedItemsCollection(QueryLinksResultListView.SelectedItems);

            // 内容为空时显示空提示对话框
            if (selectedQueryLinksResultCollection is null || selectedQueryLinksResultCollection.Count is 0)
            {
                await MainWindow.Current.ShowNotificationAsync(new(OperationKind.SelectEmpty));
                return;
            }
            else
            {
                string queryLinksResultCopyString = await Task.Run(() =>
                {
                    List<string> queryLinksCopyStringList = [];

                    foreach (QueryLinksResultModel queryLinksResultItem in selectedQueryLinksResultCollection)
                    {
                        queryLinksCopyStringList.Add(string.Format("[\n{0}\n{1}\n{2}\n]", queryLinksResultItem.FileName, queryLinksResultItem.FileLink, queryLinksResultItem.FileSize));
                    }

                    return string.Join(Environment.NewLine, queryLinksCopyStringList);
                });

                bool copyResult = CopyPasteHelper.CopyTextToClipBoard(queryLinksResultCopyString);
                await MainWindow.Current.ShowNotificationAsync(new(OperationKind.CopyToClipboard, copyResult));
            }
        }

        /// <summary>
        /// 复制选定项目的链接
        /// </summary>
        private async void OnCopySelectedLinkClicked(object sender, RoutedEventArgs args)
        {
            ReadOnlyCollection<QueryLinksResultModel> selectedQueryLinksResultCollection = GetSelectedItemsCollection(QueryLinksResultListView.SelectedItems);

            // 内容为空时显示空提示对话框
            if (selectedQueryLinksResultCollection is null || selectedQueryLinksResultCollection.Count is 0)
            {
                await MainWindow.Current.ShowNotificationAsync(new(OperationKind.SelectEmpty));
                return;
            }
            else
            {
                string queryLinksResultCopyString = await GetQueryLinksResultCopyStringAsync(selectedQueryLinksResultCollection);
                if (!string.IsNullOrEmpty(queryLinksResultCopyString))
                {
                    bool copyResult = CopyPasteHelper.CopyTextToClipBoard(queryLinksResultCopyString);
                    await MainWindow.Current.ShowNotificationAsync(new(OperationKind.CopyToClipboard, copyResult));
                }
            }
        }

        /// <summary>
        /// 下载选定项目
        /// </summary>
        private async void OnDownloadClicked(object sender, RoutedEventArgs args)
        {
            string downloadFolder = await GetDownloadFolderAsync();

            if (!string.IsNullOrEmpty(downloadFolder))
            {
                // 获取选中项
                ReadOnlyCollection<QueryLinksResultModel> selectedQueryLinksResultCollection = GetSelectedItemsCollection(QueryLinksResultListView.SelectedItems);

                // 退出多选模式
                SelectionMode = ListViewSelectionMode.None;
                queryLinksResultLock.Enter();

                try
                {
                    foreach (QueryLinksResultModel queryLinksResultItem in QueryLinksResultCollection)
                    {
                        queryLinksResultItem.SelectionMode = ListViewSelectionMode.None;
                    }
                }
                catch (Exception e)
                {
                    ExceptionAsVoidMarshaller.ConvertToUnmanaged(e);
                }
                finally
                {
                    queryLinksResultLock.Exit();
                }

                // 内容为空时显示空提示对话框
                if (selectedQueryLinksResultCollection is null || selectedQueryLinksResultCollection.Count is 0)
                {
                    await MainWindow.Current.ShowNotificationAsync(new(OperationKind.SelectEmpty));
                    return;
                }
                else
                {
                    // 下载选中项
                    bool isDownloadSuccessfully = await CreateDownloadTaskAsync(downloadFolder, selectedQueryLinksResultCollection);

                    // 显示下载任务创建成功消息
                    await MainWindow.Current.ShowNotificationAsync(new(OperationKind.DownloadCreate, isDownloadSuccessfully));
                }
            }
        }

        /// <summary>
        /// 退出多选模式
        /// </summary>
        private void OnCancelClicked(object sender, RoutedEventArgs args)
        {
            queryLinksResultLock.Enter();

            try
            {
                SelectionMode = ListViewSelectionMode.None;

                foreach (QueryLinksResultModel queryLinksResultItem in QueryLinksResultCollection)
                {
                    queryLinksResultItem.SelectionMode = ListViewSelectionMode.None;
                }
            }
            catch (Exception e)
            {
                ExceptionAsVoidMarshaller.ConvertToUnmanaged(e);
            }
            finally
            {
                queryLinksResultLock.Exit();
            }
        }

        #endregion 第五部分：挂载事件处理

        #region 第六部分：数据操作与业务逻辑

        /// <summary>
        /// 初始化查询链接结果用户控件
        /// </summary>
        internal void InitializeQueryLinksResult(StorePage storePageData)
        {
            if (!isInitialized)
            {
                isInitialized = true;
                storePage = storePageData;
            }
        }

        /// <summary>
        /// 获取选中项
        /// </summary>
        private ReadOnlyCollection<QueryLinksResultModel> GetSelectedItemsCollection(IList<object> selectedItemsList)
        {
            if (selectedItemsList is null || selectedItemsList.Count is 0)
            {
                return default;
            }

            List<QueryLinksResultModel> selectedQueryLinksResultList = [];
            queryLinksResultLock.Enter();

            try
            {
                foreach (object queryLinksResultItemObj in selectedItemsList)
                {
                    if (queryLinksResultItemObj is QueryLinksResultModel queryLinksResultItem)
                    {
                        selectedQueryLinksResultList.Add(queryLinksResultItem);
                    }
                }
            }
            catch (Exception e)
            {
                ExceptionAsVoidMarshaller.ConvertToUnmanaged(e);
            }
            finally
            {
                queryLinksResultLock.Exit();
            }
            return selectedQueryLinksResultList.AsReadOnly();
        }

        /// <summary>
        /// 获取选中项目的信息内容
        /// </summary>
        private static async Task<string> GetQueryLinksResultCopyStringAsync(ReadOnlyCollection<QueryLinksResultModel> selectedQueryLinksResultCollection)
        {
            return await Task.Run(() =>
            {
                List<string> queryLinksCopyStringList = [];

                foreach (QueryLinksResultModel queryLinksResultItem in selectedQueryLinksResultCollection)
                {
                    queryLinksCopyStringList.Add(string.Format("[\n{0}\n{1}\n{2}\n]", queryLinksResultItem.FileName, queryLinksResultItem.FileLink, queryLinksResultItem.FileSize));
                }

                return string.Join(Environment.NewLine, queryLinksCopyStringList);
            });
        }

        /// <summary>
        /// 获取下载目录
        /// </summary>
        private async Task<string> GetDownloadFolderAsync()
        {
            string downloadFolder = string.Empty;

            if (DownloadOptionsService.ManualSetDownloadFolder)
            {
                try
                {
                    FolderPicker folderPicker = new(MainWindow.Current.AppWindow.Id)
                    {
                        SuggestedStartFolder = DownloadOptionsService.DownloadFolder
                    };

                    if (await folderPicker.PickSingleFolderAsync() is PickFolderResult pickFolderResult)
                    {
                        downloadFolder = pickFolderResult.Path;
                    }
                }
                catch (Exception e)
                {
                    LogService.WriteLog(LoggingLevel.Error, nameof(GetStoreApp), nameof(QueryLinksResultUserControl), nameof(GetDownloadFolderAsync), 1, e);
                    downloadFolder = DownloadOptionsService.DownloadFolder;
                }
            }
            else
            {
                downloadFolder = DownloadOptionsService.DownloadFolder;
            }

            return downloadFolder;
        }

        private async Task<bool> CreateDownloadTaskAsync(string downloadFolder, ReadOnlyCollection<QueryLinksResultModel> queryLinksResultCollection)
        {
            if (string.IsNullOrEmpty(downloadFolder) || queryLinksResultCollection is null || queryLinksResultCollection.Count is 0)
            {
                return default;
            }

            await Task.CompletedTask.ConfigureAwait(ConfigureAwaitOptions.ForceYielding);
            // 让多个提交请求依次进行文件名检查和任务创建，避免它们同时看到同一个空闲文件名。
            await createDownloadTaskSemaphoreSlim.WaitAsync().ConfigureAwait(false);
            try
            {
                // 下载任务入队后，文件可能尚未在磁盘上创建。先复制活动任务的路径，
                // 随后释放调度器信号量，避免等待引擎时阻塞进度回调。
                HashSet<string> reservedPaths = new(StringComparer.OrdinalIgnoreCase);
                await DownloadSchedulerService.DownloadSchedulerSemaphoreSlim.WaitAsync().ConfigureAwait(false);
                try
                {
                    foreach (DownloadScheduler active in DownloadSchedulerService.DownloadSchedulerList)
                    {
                        reservedPaths.Add(active.FilePath);
                    }
                }
                finally
                {
                    DownloadSchedulerService.DownloadSchedulerSemaphoreSlim.Release();
                }

                bool allSubmitted = true;
                foreach (QueryLinksResultModel queryLInksResultItem in queryLinksResultCollection)
                {
                    try
                    {
                        if (string.IsNullOrWhiteSpace(queryLInksResultItem.FileLink) || string.IsNullOrWhiteSpace(queryLInksResultItem.FileName) || queryLInksResultItem.FileName is "." or ".." || queryLInksResultItem.FileName.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
                        {
                            allSubmitted = false;
                            continue;
                        }
                        Directory.CreateDirectory(downloadFolder);
                        string path = RenameDuplicatedFile(Path.Combine(downloadFolder, queryLInksResultItem.FileName), reservedPaths);
                        if (await DownloadSchedulerService.CreateDownloadAsync(queryLInksResultItem.FileLink, path).ConfigureAwait(false))
                        {
                            // 同一批的下一项也要避开刚刚提交的路径，无需等待引擎创建文件或发送首个进度通知。
                            reservedPaths.Add(path);
                        }
                        else
                        {
                            allSubmitted = false;
                        }
                    }
                    catch (Exception e)
                    {
                        allSubmitted = false;
                        LogService.WriteLog(LoggingLevel.Error, nameof(GetStoreApp), nameof(QueryLinksResultUserControl), nameof(CreateDownloadTaskAsync), 1, e);
                    }
                }
                // 某项失败时继续提交剩余项。返回值表示整批是否全部入队，已接受的任务仍继续执行。
                return allSubmitted;
            }
            finally
            {
                createDownloadTaskSemaphoreSlim.Release();
            }
        }

        /// <summary>
        /// 更新查询链接结果
        /// </summary>
        internal void UpdateQueryLinksResultData(AppInfoModel appInfo, bool isPackagedApp, ReadOnlyCollection<QueryLinksResultModel> queryLinksResultCollection)
        {
            IsAppInfoVisible = false;
            IsPackagedApp = isPackagedApp;
            AppInfo = null;
            QueryLinksResultCollection.Clear();

            if (appInfo is not null)
            {
                IsAppInfoVisible = true;
                AppInfo = appInfo;
            }
            else
            {
                IsAppInfoVisible = false;
            }

            queryLinksResultLock.Enter();

            try
            {
                foreach (QueryLinksResultModel queryLinksResultItem in queryLinksResultCollection)
                {
                    queryLinksResultItem.SelectionMode = SelectionMode;
                    QueryLinksResultCollection.Add(queryLinksResultItem);
                }
            }
            catch (Exception e)
            {
                ExceptionAsVoidMarshaller.ConvertToUnmanaged(e);
            }
            finally
            {
                queryLinksResultLock.Exit();
            }
        }

        /// <summary>
        /// 打开文件链接
        /// </summary>
        private void OpenLink(string fileLink)
        {
            Task.Run(async () =>
            {
                try
                {
                    await Launcher.LaunchUriAsync(new(fileLink));
                }
                catch (Exception e)
                {
                    ExceptionAsVoidMarshaller.ConvertToUnmanaged(e);
                }
            });
        }

        /// <summary>
        /// 获取指定项目的信息内容
        /// </summary>
        private async Task<string> GetCopyInformationStringAsync(string fileName, string fileLink, string fileSize)
        {
            if (string.IsNullOrEmpty(fileName) || string.IsNullOrEmpty(fileLink) || string.IsNullOrEmpty(fileSize))
            {
                return default;
            }

            return await Task.Run(() =>
            {
                return string.Format("[\n{0}\n{1}\n{2}\n]\n", fileName, fileLink, fileSize);
            });
        }

        /// <summary>
        /// 获取应用信息内容
        /// </summary>
        private async Task<string> GetAppInformationStringAsync(string name, string publisher, string description)
        {
            if (string.IsNullOrEmpty(name) || string.IsNullOrEmpty(publisher) || string.IsNullOrEmpty(description))
            {
                return default;
            }

            return await Task.Run(() =>
            {
                List<string> appInformationCopyStringList =
                [
                    QueriedAppNameString + AppInfo.Name,
                    QueriedAppPublisherString + AppInfo.Publisher,
                    QueriedAppDescriptionString,
                    AppInfo.Description
                ];
                return string.Join(Environment.NewLine, appInformationCopyStringList);
            });
        }

        /// <summary>
        /// 打开链接
        /// </summary>
        private void LearnMore()
        {
            Task.Run(async () =>
            {
                try
                {
                    if (Equals(AppLinkOpenModeService.AppLinkOpenMode, AppLinkOpenModeService.AppLinkOpenModeCollection[0]))
                    {
                        await Launcher.LaunchUriAsync(new("getstoreappwebview:"), new() { TargetApplicationPackageFamilyName = Package.Current.Id.FamilyName }, new()
                            {
                                {"AppLink", string.Format("https://apps.microsoft.com/store/detail/{0}", AppInfo.ProductID) },
                            });
                    }
                    else if (Equals(AppLinkOpenModeService.AppLinkOpenMode, AppLinkOpenModeService.AppLinkOpenModeCollection[1]))
                    {
                        await Launcher.LaunchUriAsync(new(string.Format("https://apps.microsoft.com/store/detail/{0}", AppInfo.ProductID)));
                    }
                }
                catch (Exception e)
                {
                    ExceptionAsVoidMarshaller.ConvertToUnmanaged(e);
                }
            });
        }

        /// <summary>
        /// 重命名重复文件
        /// </summary>
        private static string RenameDuplicatedFile(string filePath, HashSet<string> reservedPaths)
        {
            string directory = Path.GetDirectoryName(filePath);
            string filename = Path.GetFileNameWithoutExtension(filePath);
            string extension = Path.GetExtension(filePath);
            int counter = 1;
            string newFilename = string.Format("{0}{1}", filename, extension);
            string newFullPath = Path.Combine(directory, newFilename);
            while (File.Exists(newFullPath) || Directory.Exists(newFullPath) || reservedPaths.Contains(newFullPath))
            {
                newFilename = string.Format("{0}({1}){2}", filename, counter, extension);
                newFullPath = Path.Combine(directory, newFilename);
                counter++;
            }
            filePath = newFullPath;
            return filePath;
        }

        #endregion 第六部分：数据操作与业务逻辑
    }
}
