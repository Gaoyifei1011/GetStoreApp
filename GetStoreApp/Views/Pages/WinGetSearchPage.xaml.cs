using GetStoreApp.Extensions.DataType.Enums;
using GetStoreApp.Helpers.WinGet;
using GetStoreApp.Models;
using GetStoreApp.Services.Root;
using GetStoreApp.Services.Settings;
using GetStoreApp.Views.Dialogs;
using GetStoreApp.Views.Windows;
using Microsoft.Management.Deployment;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Navigation;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Threading.Tasks;
using Windows.Foundation.Diagnostics;
using Windows.System;
using WinRT;

// 抑制 CA1822，IDE0060 警告
#pragma warning disable CA1822,IDE0060

namespace GetStoreApp.Views.Pages
{
    /// <summary>
    /// WinGet 搜索应用界面
    /// </summary>
    internal sealed partial class WinGetSearchPage : Page, INotifyPropertyChanged
    {
        #region 第一部分：常量、资源与状态字段

        private readonly string NotAvailableString = ResourceService.GetLocalized("WinGetSearch/NotAvailable");
        private readonly string SearchAppsEmptyDescriptionString = ResourceService.GetLocalized("WinGetSearch/SearchAppsEmptyDescription");
        private readonly string SearchAppsFailedString = ResourceService.GetLocalized("WinGetSearch/SearchAppsFailed");
        private readonly string SearchCatalogReferenceFailedString = ResourceService.GetLocalized("WinGetSearch/SearchCatalogReferenceFailed");
        private readonly string SearchedAppsCountInfoString = ResourceService.GetLocalized("WinGetSearch/SearchedAppsCountInfo");
        private readonly string SearchFindAppsFailedString = ResourceService.GetLocalized("WinGetSearch/SearchFindAppsFailed");
        private readonly string SearchNotSelectSourceString = ResourceService.GetLocalized("WinGetSearch/SearchNotSelectSource");
        private bool isInitialized;
        private string cachedSearchText;
        private WinGetPage WinGetPageInstance;

        #endregion 第一部分：常量、资源与状态字段

        #region 第二部分：属性、集合与事件

        private string SearchText
        {
            get;

            set
            {
                if (!string.Equals(field, value))
                {
                    field = value;
                    PropertyChanged?.Invoke(this, new(nameof(SearchText)));
                }
            }
        }

        private bool IsIncrease
        {
            get;

            set
            {
                if (!Equals(field, value))
                {
                    field = value;
                    PropertyChanged?.Invoke(this, new(nameof(IsIncrease)));
                }
            }
        }

        private SearchAppsResultKind SearchAppsResultKind
        {
            get;

            set
            {
                if (!Equals(field, value))
                {
                    field = value;
                    PropertyChanged?.Invoke(this, new(nameof(SearchAppsResultKind)));
                }
            }
        }

        private PackageMatchField PackageMatchField
        {
            get;

            set
            {
                if (!Equals(field, value))
                {
                    field = value;
                    PropertyChanged?.Invoke(this, new(nameof(PackageMatchField)));
                }
            }
        }

        private PackageFieldMatchOption PackageFieldMatchOption
        {
            get;

            set
            {
                if (!Equals(field, value))
                {
                    field = value;
                    PropertyChanged?.Invoke(this, new(nameof(PackageFieldMatchOption)));
                }
            }
        }

        private string SearchFailedContent
        {
            get;

            set
            {
                if (!string.Equals(field, value))
                {
                    field = value;
                    PropertyChanged?.Invoke(this, new(nameof(SearchFailedContent)));
                }
            }
        }

        private ObservableCollection<SearchAppsModel> SearchAppsCollection { get; } = [];

        public event PropertyChangedEventHandler PropertyChanged;

        #endregion 第二部分：属性、集合与事件

        #region 第三部分：构造函数

        internal WinGetSearchPage()
        {
            InitializeComponent();
        }

        #endregion 第三部分：构造函数

        #region 第四部分：父类虚方法重写

        /// <summary>
        /// 导航到该页面触发的事件
        /// </summary>
        protected override void OnNavigatedTo(NavigationEventArgs args)
        {
            base.OnNavigatedTo(args);

            if (!isInitialized)
            {
                isInitialized = true;
                IsIncrease = true;
                SearchAppsResultKind = SearchAppsResultKind.NotSearch;
                PackageMatchField = PackageMatchField.Name;
                PackageFieldMatchOption = PackageFieldMatchOption.EqualsCaseInsensitive;
                UpdateAnimatedVisualState(false);
            }

            if (args.Parameter is WinGetPage winGetPage && WinGetPageInstance is null)
            {
                WinGetPageInstance = winGetPage;
            }
        }

        #endregion 第四部分：父类虚方法重写

        #region 第五部分：命令调用处理

        /// <summary>
        /// 下载应用
        /// </summary>
        private async void OnDownloadExecuteRequested(XamlUICommand sender, ExecuteRequestedEventArgs args)
        {
            if (args.Parameter is SearchAppsModel searchApps && searchApps.CatalogPackage.DefaultInstallVersion is not null && WinGetPageInstance is not null)
            {
                DownloadOptions downloadOptions = await Task.Run(WinGetFactoryHelper.CreateDownloadOptions);
                downloadOptions?.DownloadDirectory = WinGetConfigService.DefaultDownloadFolder;

                await WinGetPageInstance.AddTaskAsync(new()
                {
                    PackageOperationKind = PackageOperationKind.Download,
                    AppID = searchApps.AppID,
                    AppName = searchApps.AppName,
                    AppVersion = searchApps.CatalogPackage.DefaultInstallVersion.Version,
                    PackagePath = WinGetConfigService.DefaultDownloadFolder,
                    PackageOperationProgress = 0,
                    PackageDownloadProgressState = PackageDownloadProgressState.Queued,
                    PackageVersionId = null,
                    DownloadedFileSize = 0,
                    TotalFileSize = 0,
                    PackageDownloadProgress = null,
                    SearchApps = searchApps,
                    DownloadOptions = downloadOptions
                });
            }
        }

        /// <summary>
        /// 安装应用
        /// </summary>
        private async void OnInstallExecuteRequested(XamlUICommand sender, ExecuteRequestedEventArgs args)
        {
            if (args.Parameter is SearchAppsModel searchApps && WinGetPageInstance is not null)
            {
                InstallOptions installOptions = await Task.Run(WinGetFactoryHelper.CreateInstallOptions);

                await WinGetPageInstance.AddTaskAsync(new()
                {
                    PackageOperationKind = PackageOperationKind.Install,
                    AppID = searchApps.AppID,
                    AppName = searchApps.AppName,
                    AppVersion = searchApps.CatalogPackage.DefaultInstallVersion.Version,
                    PackagePath = Path.Combine(Path.GetTempPath(), "WinGet"),
                    PackageOperationProgress = 0,
                    PackageInstallProgressState = PackageInstallProgressState.Queued,
                    PackageVersionId = null,
                    DownloadedFileSize = 0,
                    TotalFileSize = 0,
                    PackageInstallProgress = null,
                    SearchApps = searchApps,
                    InstallOptions = installOptions
                });
            }
        }

        /// <summary>
        /// 修复应用
        /// </summary>
        private async void OnRepairExecuteRequested(XamlUICommand sender, ExecuteRequestedEventArgs args)
        {
            if (args.Parameter is SearchAppsModel searchApps && WinGetPageInstance is not null)
            {
                RepairOptions repairOptions = await Task.Run(WinGetFactoryHelper.CreateRepairOptions);

                await WinGetPageInstance.AddTaskAsync(new()
                {
                    PackageOperationKind = PackageOperationKind.Repair,
                    AppID = searchApps.AppID,
                    AppName = searchApps.AppName,
                    AppVersion = searchApps.CatalogPackage.DefaultInstallVersion.Version,
                    PackagePath = Path.Combine(Path.GetTempPath(), "WinGet"),
                    PackageOperationProgress = 0,
                    PackageRepairProgressState = PackageRepairProgressState.Queued,
                    PackageVersionId = null,
                    DownloadedFileSize = 0,
                    TotalFileSize = 0,
                    PackageRepairProgress = null,
                    SearchApps = searchApps,
                    RepairOptions = repairOptions
                });
            }
        }

        /// <summary>
        /// 查看版本信息
        /// </summary>
        private async void OnViewVersionInfoExecuteRequested(XamlUICommand sender, ExecuteRequestedEventArgs args)
        {
            if (args.Parameter is SearchAppsModel searchApps && WinGetPageInstance is not null)
            {
                await MainWindow.Current.ShowDialogAsync(new WinGetAppsVersionDialog(WinGetOperationKind.VersionInfo, WinGetPageInstance, searchApps));
            }
        }

        #endregion 第五部分：命令调用处理

        #region 第六部分：挂载事件处理

        /// <summary>
        /// 根据排序方式对列表进行排序
        /// </summary>
        [DynamicWindowsRuntimeCast(typeof(RadioMenuFlyoutItem))]
        private void OnSortWayClicked(object sender, RoutedEventArgs args)
        {
            if (sender is RadioMenuFlyoutItem radioMenuFlyoutItem && radioMenuFlyoutItem.Tag is bool increase && SearchAppsResultKind is SearchAppsResultKind.HasResult)
            {
                IsIncrease = increase;
                SearchAppsResultKind = SearchAppsResultKind.Searching;
                UpdateAnimatedVisualState(true);
                List<SearchAppsModel> searchAppsList = [with(SearchAppsCollection)];
                SearchAppsCollection.Clear();
                if (IsIncrease)
                {
                    searchAppsList.Sort((item1, item2) => item1.AppName.CompareTo(item2.AppName));
                }
                else
                {
                    searchAppsList.Sort((item1, item2) => item2.AppName.CompareTo(item1.AppName));
                }

                foreach (SearchAppsModel searchAppsItem in searchAppsList)
                {
                    SearchAppsCollection.Add(searchAppsItem);
                }
                SearchAppsResultKind = SearchAppsResultKind.HasResult;
                UpdateAnimatedVisualState(false);
            }
        }

        /// <summary>
        /// 更新应用搜索过滤方式
        /// </summary>
        [DynamicWindowsRuntimeCast(typeof(PackageMatchField)), DynamicWindowsRuntimeCast(typeof(RadioMenuFlyoutItem))]
        private void OnPackageMatchFieldClicked(object sender, RoutedEventArgs args)
        {
            if (sender is RadioMenuFlyoutItem radioMenuFlyoutItem && radioMenuFlyoutItem.Tag is PackageMatchField packageMatchField)
            {
                PackageMatchField = packageMatchField;
            }
        }

        /// <summary>
        /// 更新应用搜索过滤规则
        /// </summary>
        [DynamicWindowsRuntimeCast(typeof(PackageFieldMatchOption)), DynamicWindowsRuntimeCast(typeof(RadioMenuFlyoutItem))]
        private void OnPackageFieldMatchOptionClicked(object sender, RoutedEventArgs args)
        {
            if (sender is RadioMenuFlyoutItem radioMenuFlyoutItem && radioMenuFlyoutItem.Tag is PackageFieldMatchOption packageFieldMatchOption)
            {
                PackageFieldMatchOption = packageFieldMatchOption;
            }
        }

        /// <summary>
        /// 打开任务管理
        /// </summary>

        private async void OnTaskManagerClicked(object sender, RoutedEventArgs args)
        {
            await WinGetPageInstance?.ShowTaskManagerAsync();
        }

        /// <summary>
        /// 打开临时下载目录
        /// </summary>
        private void OnOpenTempFolderClicked(object sender, RoutedEventArgs args)
        {
            Task.Run(async () =>
            {
                string winGetTempPath = Path.Combine(Path.GetTempPath(), "WinGet");
                if (Directory.Exists(winGetTempPath))
                {
                    await Launcher.LaunchFolderPathAsync(winGetTempPath);
                }
                else
                {
                    await Launcher.LaunchFolderPathAsync(Path.GetTempPath());
                }
            });
        }

        /// <summary>
        /// 了解 WinGet 程序包具体的使用说明
        /// </summary>
        private async void OnUseInstructionClicked(object sender, RoutedEventArgs args)
        {
            await WinGetPageInstance?.ShowUseInstructionAsync();
        }

        /// <summary>
        /// 刷新搜索应用数据
        /// </summary>
        private async void OnRefreshClicked(object sender, RoutedEventArgs args)
        {
            SearchAppsResultKind = SearchAppsResultKind.Searching;
            UpdateAnimatedVisualState(true);
            SearchAppsCollection.Clear();

            if (string.IsNullOrEmpty(cachedSearchText))
            {
                SearchAppsResultKind = SearchAppsResultKind.Failed;
                SearchFailedContent = SearchAppsEmptyDescriptionString;
                UpdateAnimatedVisualState(false);
            }
            else
            {
                await InitializeSearchAppsDataAsync();
            }
        }

        /// <summary>
        /// 配置 WinGet 数据源
        /// </summary>
        private void OnDataSourceSettingsClicked(object sender, RoutedEventArgs args)
        {
            MainWindow.Current.NavigateTo(typeof(SettingsPage), AppNaviagtionArgs.WinGetDataSource);
        }

        /// <summary>
        /// 根据输入的内容检索应用
        /// </summary>
        private async void OnQuerySubmitted(AutoSuggestBox sender, AutoSuggestBoxQuerySubmittedEventArgs args)
        {
            if (WinGetSearchFlyout.IsOpen)
            {
                WinGetSearchFlyout.Hide();
            }

            if (!string.IsNullOrEmpty(SearchText))
            {
                cachedSearchText = SearchText;
                SearchAppsResultKind = SearchAppsResultKind.Searching;
                UpdateAnimatedVisualState(true);
                SearchAppsCollection.Clear();
                await InitializeSearchAppsDataAsync();
            }
        }

        /// <summary>
        /// 文本输入框内容为空时，复原原来的内容
        /// </summary>
        private void OnTextChanged(AutoSuggestBox sender, AutoSuggestBoxTextChangedEventArgs args)
        {
            SearchText = sender.Text;
        }

        #endregion 第六部分：挂载事件处理

        #region 第七部分：数据操作与业务逻辑

        /// <summary>
        /// 初始化搜索应用数据
        /// </summary>
        private async Task InitializeSearchAppsDataAsync()
        {
            PackageManager packageManager = await Task.Run(WinGetFactoryHelper.CreatePackageManager);

            if (await Task.Run(() => { return GetPackageCatalogReference(packageManager); }) is PackageCatalogReference packageCatalogReference)
            {
                (ConnectResult connectResult, FindPackagesResult findPackagesResult, ReadOnlyCollection<SearchAppsModel> searchAppsCollection) = await Task.Run(async () =>
                {
                    return await SearchAppsAsync(packageCatalogReference, PackageMatchField, PackageFieldMatchOption, IsIncrease);
                });

                if (connectResult is not null && findPackagesResult is not null)
                {
                    if (connectResult.Status is ConnectResultStatus.Ok)
                    {
                        if (findPackagesResult.Status is FindPackagesResultStatus.Ok)
                        {
                            if (searchAppsCollection is null || searchAppsCollection.Count is 0)
                            {
                                SearchAppsResultKind = SearchAppsResultKind.Failed;
                                SearchFailedContent = SearchAppsEmptyDescriptionString;
                                UpdateAnimatedVisualState(false);
                            }
                            else
                            {
                                foreach (SearchAppsModel searchAppsItem in searchAppsCollection)
                                {
                                    SearchAppsCollection.Add(searchAppsItem);
                                }

                                SearchAppsResultKind = SearchAppsResultKind.HasResult;
                                UpdateAnimatedVisualState(false);
                            }
                        }
                        else
                        {
                            SearchAppsResultKind = SearchAppsResultKind.Failed;
                            SearchFailedContent = string.Format(SearchAppsFailedString, SearchFindAppsFailedString, findPackagesResult.ExtendedErrorCode is not null ? string.Format("0x{0:X8}", findPackagesResult.ExtendedErrorCode.HResult) : NotAvailableString);
                            UpdateAnimatedVisualState(false);
                        }
                    }
                    else
                    {
                        SearchAppsResultKind = SearchAppsResultKind.Failed;
                        SearchFailedContent = string.Format(SearchAppsFailedString, SearchCatalogReferenceFailedString, findPackagesResult.ExtendedErrorCode is not null ? string.Format("0x{0:X8}", findPackagesResult.ExtendedErrorCode.HResult) : NotAvailableString);
                        UpdateAnimatedVisualState(false);
                    }
                }
                else
                {
                    SearchAppsResultKind = SearchAppsResultKind.Failed;
                    SearchFailedContent = NotAvailableString;
                    UpdateAnimatedVisualState(false);
                }
            }
            else
            {
                SearchAppsResultKind = SearchAppsResultKind.Failed;
                SearchFailedContent = SearchNotSelectSourceString;
                UpdateAnimatedVisualState(false);
            }
        }

        /// <summary>
        /// 获取设置中选择的 WinGet 数据源
        /// </summary>
        private PackageCatalogReference GetPackageCatalogReference(PackageManager packageManager)
        {
            if (packageManager is null)
            {
                return default;
            }

            PackageCatalogReference packageCatalogReference = null;

            try
            {
                KeyValuePair<string, bool> winGetDataSourceName = WinGetConfigService.GetWinGetDataSourceName();

                if (!Equals(winGetDataSourceName, default))
                {
                    // 使用内置源
                    if (winGetDataSourceName.Value && WinGetConfigService.PredefinedPackageCatalogCollection is not null)
                    {
                        foreach (KeyValuePair<string, PredefinedPackageCatalog> predefinedPackageCatalog in WinGetConfigService.PredefinedPackageCatalogCollection)
                        {
                            if (string.Equals(winGetDataSourceName.Key, predefinedPackageCatalog.Key))
                            {
                                packageCatalogReference = packageManager.GetPredefinedPackageCatalog(predefinedPackageCatalog.Value);
                                break;
                            }
                        }
                    }
                    // 使用自定义源
                    else
                    {
                        packageCatalogReference = packageManager.GetPackageCatalogByName(winGetDataSourceName.Key);
                    }
                }

                return packageCatalogReference;
            }
            catch (Exception e)
            {
                LogService.WriteLog(LoggingLevel.Error, nameof(GetStoreApp), nameof(WinGetSearchPage), nameof(GetPackageCatalogReference), 1, e);
                return packageCatalogReference;
            }
        }

        /// <summary>
        /// 搜索应用
        /// </summary>
        private async Task<(ConnectResult, FindPackagesResult, ReadOnlyCollection<SearchAppsModel>)> SearchAppsAsync(PackageCatalogReference packageCatalogReference, PackageMatchField packageMatchField, PackageFieldMatchOption packageFieldMatchOption, bool isIncrease)
        {
            (ConnectResult connectResult, FindPackagesResult findPackagesResult, ReadOnlyCollection<SearchAppsModel> searchAppsCollection) searchAppsResult = ValueTuple.Create<ConnectResult, FindPackagesResult, ReadOnlyCollection<SearchAppsModel>>(null, null, null);

            if (packageCatalogReference is not null)
            {
                try
                {
                    ConnectResult connectResult = await packageCatalogReference.ConnectAsync();
                    searchAppsResult.connectResult = connectResult;

                    if (connectResult is not null && connectResult.Status is ConnectResultStatus.Ok)
                    {
                        FindPackagesOptions findPackagesOptions = WinGetFactoryHelper.CreateFindPackagesOptions();
                        PackageMatchFilter packageMatchFilter = WinGetFactoryHelper.CreatePackageMatchFilter();
                        packageMatchFilter.Field = packageMatchField;
                        packageMatchFilter.Option = packageFieldMatchOption;
                        packageMatchFilter.Value = cachedSearchText;

                        findPackagesOptions.Filters.Add(packageMatchFilter);
                        FindPackagesResult findPackagesResult = await connectResult.PackageCatalog.FindPackagesAsync(findPackagesOptions);
                        searchAppsResult.findPackagesResult = findPackagesResult;

                        if (findPackagesResult is not null && findPackagesResult.Status is FindPackagesResultStatus.Ok)
                        {
                            List<SearchAppsModel> searchAppsList = [];

                            int count = findPackagesResult.Matches.Count;
                            for (int index = 0; index < findPackagesResult.Matches.Count; index++)
                            {
                                MatchResult matchItem = findPackagesResult.Matches[index];

                                if (matchItem.CatalogPackage is CatalogPackage catalogPackage && catalogPackage.Id is not null)
                                {
                                    searchAppsList.Add(new()
                                    {
                                        AppID = catalogPackage.Id,
                                        AppName = string.IsNullOrEmpty(catalogPackage.Name) || string.Equals(catalogPackage.Name, "N/A", StringComparison.OrdinalIgnoreCase) ? NotAvailableString : catalogPackage.Name,
                                        CatalogPackage = matchItem.CatalogPackage,
                                    });
                                }
                            }

                            if (isIncrease)
                            {
                                searchAppsList.Sort((item1, item2) => item1.AppName.CompareTo(item2.AppName));
                            }
                            else
                            {
                                searchAppsList.Sort((item1, item2) => item2.AppName.CompareTo(item1.AppName));
                            }

                            searchAppsResult.searchAppsCollection = searchAppsList.AsReadOnly();
                        }
                    }
                }
                catch (Exception e)
                {
                    LogService.WriteLog(LoggingLevel.Error, nameof(GetStoreApp), nameof(WinGetSearchPage), nameof(SearchAppsAsync), 1, e);
                }
            }

            return searchAppsResult;
        }

        /// <summary>
        /// 更新动画播放器状态
        /// </summary>
        private void UpdateAnimatedVisualState(bool isSearching)
        {
            if (isSearching && !SearchingVisualPlayer.IsPlaying)
            {
                DispatcherQueue.TryEnqueue(async () =>
                {
                    await SearchingVisualPlayer.PlayAsync(0, 1, true);
                });
            }
            else if (!isSearching && SearchingVisualPlayer.IsPlaying)
            {
                SearchingVisualPlayer.Stop();
            }
        }

        /// <summary>
        /// 获取搜索应用是否加载完成
        /// </summary>
        private Visibility GetSearchAppsHasResultVisibility(SearchAppsResultKind searchAppsResultKind, bool isReverse)
        {
            return isReverse ? searchAppsResultKind is SearchAppsResultKind.HasResult ? Visibility.Collapsed : Visibility.Visible : searchAppsResultKind is SearchAppsResultKind.HasResult ? Visibility.Visible : Visibility.Collapsed;
        }

        /// <summary>
        /// 检查搜索应用结果状态
        /// </summary>
        private Visibility CheckSearchAppsResultKindVisibility(SearchAppsResultKind searchAppsResultKind, SearchAppsResultKind comparedSearchAppsResultKind)
        {
            return Equals(searchAppsResultKind, comparedSearchAppsResultKind) ? Visibility.Visible : Visibility.Collapsed;
        }

        /// <summary>
        /// 获取搜索框是否可进行搜索
        /// </summary>

        private bool GetSearchBoxEnabled(SearchAppsResultKind searchAppsResultKind)
        {
            return searchAppsResultKind is not SearchAppsResultKind.Searching;
        }

        /// <summary>
        /// 获取搜索框是否可进行搜索
        /// </summary>

        private bool GetSearchRefreshEnabled(SearchAppsResultKind searchAppsResultKind)
        {
            return !(Equals(searchAppsResultKind, SearchAppsResultKind.Searching) || Equals(searchAppsResultKind, SearchAppsResultKind.NotSearch));
        }

        #endregion 第七部分：数据操作与业务逻辑
    }
}
