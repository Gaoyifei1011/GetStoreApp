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
using System.Runtime.InteropServices.Marshalling;
using System.Threading;
using System.Threading.Tasks;
using Windows.Foundation.Diagnostics;
using Windows.System;
using WinRT;

// 抑制 CA1822，IDE0060 警告
#pragma warning disable CA1822,IDE0060

namespace GetStoreApp.Views.Pages
{
    /// <summary>
    /// WinGet 更新应用界面
    /// </summary>
    internal sealed partial class WinGetUpgradePage : Page, INotifyPropertyChanged
    {
        #region 第一部分：常量、资源与状态字段

        private readonly string NotAvailableString = ResourceService.GetLocalized("WinGetUpgrade/NotAvailable");
        private readonly string UpgradableAppsCountInfoString = ResourceService.GetLocalized("WinGetUpgrade/UpgradableAppsCountInfo");
        private readonly string UpgradableAppsFailedString = ResourceService.GetLocalized("WinGetUpgrade/UpgradableAppsFailed");
        private readonly string UpgradableCatalogReferenceFailedString = ResourceService.GetLocalized("WinGetUpgrade/UpgradableCatalogReferenceFailed");
        private readonly string UpgradableFindAppsFailedString = ResourceService.GetLocalized("WinGetUpgrade/UpgradableFindAppsFailed");
        private readonly string UpgradableNotSelectSourceString = ResourceService.GetLocalized("WinGetUpgrade/UpgradableNotSelectSource");
        private readonly Lock UpgradableAppsLock = new();
        private bool isInitialized;
        private WinGetPage WinGetPageInstance;

        #endregion 第一部分：常量、资源与状态字段

        #region 第二部分：属性、集合与事件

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

        private AppSortRuleKind SelectedAppSortRuleKind
        {
            get;

            set
            {
                if (!Equals(field, value))
                {
                    field = value;
                    PropertyChanged?.Invoke(this, new(nameof(SelectedAppSortRuleKind)));
                }
            }
        }

        private UpgradableAppsResultKind UpgradableAppsResultKind
        {
            get;

            set
            {
                if (!Equals(field, value))
                {
                    field = value;
                    PropertyChanged?.Invoke(this, new(nameof(UpgradableAppsResultKind)));
                }
            }
        }

        private string UpgradableFailedContent
        {
            get;

            set
            {
                if (!string.Equals(field, value))
                {
                    field = value;
                    PropertyChanged?.Invoke(this, new(nameof(UpgradableFailedContent)));
                }
            }
        }

        private ObservableCollection<UpgradableAppsModel> UpgradableAppsCollection { get; } = [];

        public event PropertyChangedEventHandler PropertyChanged;

        #endregion 第二部分：属性、集合与事件

        #region 第三部分：构造函数

        internal WinGetUpgradePage()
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
                SelectedAppSortRuleKind = AppSortRuleKind.DisplayName;
                UpgradableAppsResultKind = UpgradableAppsResultKind.NotCheckUpdate;
                UpdateAnimatedVisualState(false);
            }

            if (args.Parameter is WinGetPage winGetPage && WinGetPageInstance is null)
            {
                WinGetPageInstance = winGetPage;
                MountWinGetEvent();
            }
        }

        #endregion 第四部分：父类虚方法重写

        #region 第五部分：命令调用处理

        /// <summary>
        /// 应用更新
        /// </summary>
        private async void OnUpgradeExecuteRequested(XamlUICommand sender, ExecuteRequestedEventArgs args)
        {
            if (args.Parameter is UpgradableAppsModel upgradableApps)
            {
                // 禁用当前应用的可更新状态
                UpgradableAppsLock.Enter();
                try
                {
                    upgradableApps.IsUpgrading = true;
                }
                catch (Exception e)
                {
                    ExceptionAsVoidMarshaller.ConvertToUnmanaged(e);
                }
                finally
                {
                    UpgradableAppsLock.Exit();
                }

                InstallOptions installOptions = await Task.Run(WinGetFactoryHelper.CreateInstallOptions);

                await WinGetPageInstance.AddTaskAsync(new()
                {
                    PackageOperationKind = PackageOperationKind.Upgrade,
                    AppID = upgradableApps.AppID,
                    AppName = upgradableApps.AppName,
                    AppVersion = upgradableApps.CatalogPackage.DefaultInstallVersion.Version,
                    PackagePath = Path.Combine(Path.GetTempPath(), "WinGet"),
                    PackageOperationProgress = 0,
                    PackageInstallProgressState = PackageInstallProgressState.Queued,
                    PackageVersionId = null,
                    DownloadedFileSize = 0,
                    TotalFileSize = 0,
                    PackageInstallProgress = null,
                    UpgradableApps = upgradableApps,
                    InstallOptions = installOptions,
                });
            }
        }

        /// <summary>
        /// 查看版本信息
        /// </summary>

        private async void OnViewVersionInfoExecuteRequested(XamlUICommand sender, ExecuteRequestedEventArgs args)
        {
            if (args.Parameter is UpgradableAppsModel upgradableApps && WinGetPageInstance is not null)
            {
                await MainWindow.Current.ShowDialogAsync(new WinGetAppsVersionDialog(WinGetOperationKind.VersionInfo, WinGetPageInstance, upgradableApps));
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
            if (sender is RadioMenuFlyoutItem radioMenuFlyoutItem && radioMenuFlyoutItem.Tag is bool increase && UpgradableAppsResultKind is UpgradableAppsResultKind.HasResult)
            {
                IsIncrease = Convert.ToBoolean(increase);
                InitializeMatchedUpgradableApps(SelectedAppSortRuleKind, IsIncrease);
            }
        }

        /// <summary>
        /// 根据排序规则对列表进行排序
        /// </summary>
        [DynamicWindowsRuntimeCast(typeof(RadioMenuFlyoutItem))]
        private void OnSortRuleClicked(object sender, RoutedEventArgs args)
        {
            if (sender is RadioMenuFlyoutItem radioMenuFlyoutItem && radioMenuFlyoutItem.Tag is AppSortRuleKind appSortRuleKind && UpgradableAppsResultKind is UpgradableAppsResultKind.HasResult)
            {
                SelectedAppSortRuleKind = appSortRuleKind;
                InitializeMatchedUpgradableApps(SelectedAppSortRuleKind, IsIncrease);
            }
        }

        /// <summary>
        /// 检查更新
        /// </summary>
        private async void OnCheckUpdateClicked(object sender, RoutedEventArgs args)
        {
            await InitializeUpgradableAppsDataAsync();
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
            OpenTempFolder();
        }

        /// <summary>
        /// 了解 WinGet 程序包具体的使用说明
        /// </summary>
        private async void OnUseInstructionClicked(object sender, RoutedEventArgs args)
        {
            await WinGetPageInstance?.ShowUseInstructionAsync();
        }

        /// <summary>
        /// 配置 WinGet 数据源
        /// </summary>
        private void OnDataSourceSettingsClicked(object sender, RoutedEventArgs args)
        {
            MainWindow.Current.NavigateTo(typeof(SettingsPage), AppNaviagtionArgs.WinGetDataSource);
        }

        /// <summary>
        /// 应用程序退出时触发的事件
        /// </summary>
        private void OnApplicationExit()
        {
            DismountWinGetEvent();
        }

        /// <summary>
        /// 可更新项目安装完成后发生的事件
        /// </summary>
        private void OnUpgradeAppsPackageOperationEvent(bool result, bool isCanceled, UpgradableAppsModel upgradableApps, InstallResult installResult)
        {
            DispatcherQueue.TryEnqueue(() =>
            {
                UpgradableAppsLock.Enter();

                try
                {
                    // 异步请求返回后还要检查升级结果。取消、空结果和失败状态都不能按成功处理。
                    if (result && !isCanceled && installResult?.Status is InstallResultStatus.Ok)
                    {
                        UpgradableAppsCollection.Remove(upgradableApps);

                        if (UpgradableAppsCollection.Count is 0)
                        {
                            UpgradableAppsResultKind = UpgradableAppsResultKind.AllUpdateToDate;
                            UpgradableFailedContent = string.Empty;
                            UpdateAnimatedVisualState(false);
                        }
                        else
                        {
                            UpgradableAppsResultKind = UpgradableAppsResultKind.HasResult;
                            UpgradableFailedContent = string.Empty;
                            UpdateAnimatedVisualState(false);
                        }
                    }
                    else
                    {
                        upgradableApps.IsUpgrading = false;
                    }
                }
                catch (Exception e)
                {
                    ExceptionAsVoidMarshaller.ConvertToUnmanaged(e);
                }
                finally
                {
                    UpgradableAppsLock.Exit();
                }
            });
        }

        #endregion 第六部分：挂载事件处理

        #region 第七部分：数据操作与业务逻辑

        /// <summary>
        /// 挂载 WinGet 相关事件
        /// </summary>
        private void MountWinGetEvent()
        {
            GlobalNotificationService.ApplicationExit += OnApplicationExit;
            WinGetPageInstance.UpgradeAppsPackageOperationEvent += OnUpgradeAppsPackageOperationEvent;
        }

        /// <summary>
        /// 卸载 WinGet 相关事件
        /// </summary>
        private void DismountWinGetEvent()
        {
            try
            {
                GlobalNotificationService.ApplicationExit -= OnApplicationExit;
                WinGetPageInstance.UpgradeAppsPackageOperationEvent -= OnUpgradeAppsPackageOperationEvent;
            }
            catch (Exception e)
            {
                LogService.WriteLog(LoggingLevel.Error, nameof(GetStoreApp), nameof(WinGetUpgradePage), nameof(OnApplicationExit), 1, e);
            }
        }

        /// <summary>
        /// 打开临时目录
        /// </summary>
        private void OpenTempFolder()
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
        /// 初始化可更新应用数据
        /// TODO：需要改造：显示内容获取失败和成功，集合为空时要区分是否是检测更新失败还是所有应用已经是最新版本
        /// </summary>
        private async Task InitializeUpgradableAppsDataAsync()
        {
            UpgradableAppsResultKind = UpgradableAppsResultKind.Loading;
            UpdateAnimatedVisualState(true);
            UpgradableAppsCollection.Clear();

            PackageManager packageManager = await Task.Run(WinGetFactoryHelper.CreatePackageManager);

            if (await Task.Run(() => { return GetPackageCatalogReference(packageManager); }) is PackageCatalogReference packageCatalogReference)
            {
                (ConnectResult connectResult, FindPackagesResult findPackagesResult, ReadOnlyCollection<UpgradableAppsModel> upgradableAppsCollection) = await Task.Run(async () =>
                {
                    return await UpgradableAppsAsync(packageCatalogReference, SelectedAppSortRuleKind, IsIncrease);
                });

                if (connectResult is not null && findPackagesResult is not null)
                {
                    if (connectResult.Status is ConnectResultStatus.Ok)
                    {
                        if (findPackagesResult.Status is FindPackagesResultStatus.Ok)
                        {
                            if (upgradableAppsCollection is null || upgradableAppsCollection.Count is 0)
                            {
                                UpgradableAppsResultKind = UpgradableAppsResultKind.AllUpdateToDate;
                                UpgradableFailedContent = string.Empty;
                                UpdateAnimatedVisualState(false);
                            }
                            else
                            {
                                foreach (UpgradableAppsModel upgradableAppsItem in upgradableAppsCollection)
                                {
                                    UpgradableAppsCollection.Add(upgradableAppsItem);
                                }

                                UpgradableAppsResultKind = UpgradableAppsResultKind.HasResult;
                                UpgradableFailedContent = string.Empty;
                                UpdateAnimatedVisualState(false);
                            }
                        }
                        else
                        {
                            UpgradableAppsResultKind = UpgradableAppsResultKind.Failed;
                            UpgradableFailedContent = string.Format(UpgradableAppsFailedString, UpgradableFindAppsFailedString, findPackagesResult.ExtendedErrorCode is not null ? string.Format("0x{0:X8}", findPackagesResult.ExtendedErrorCode.HResult) : NotAvailableString);
                            UpdateAnimatedVisualState(false);
                        }
                    }
                    else
                    {
                        UpgradableAppsResultKind = UpgradableAppsResultKind.Failed;
                        UpgradableFailedContent = string.Format(UpgradableAppsFailedString, UpgradableCatalogReferenceFailedString, findPackagesResult.ExtendedErrorCode is not null ? string.Format("0x{0:X8}", findPackagesResult.ExtendedErrorCode.HResult) : NotAvailableString);
                        UpdateAnimatedVisualState(false);
                    }
                }
                else
                {
                    UpgradableAppsResultKind = UpgradableAppsResultKind.Failed;
                    UpgradableFailedContent = NotAvailableString;
                    UpdateAnimatedVisualState(false);
                }
            }
            else
            {
                UpgradableAppsResultKind = UpgradableAppsResultKind.Failed;
                UpgradableFailedContent = UpgradableNotSelectSourceString;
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
                                CreateCompositePackageCatalogOptions createCompositePackageCatalogOptions = WinGetFactoryHelper.CreateCreateCompositePackageCatalogOptions();
                                createCompositePackageCatalogOptions.CompositeSearchBehavior = CompositeSearchBehavior.LocalCatalogs;
                                createCompositePackageCatalogOptions.Catalogs.Add(packageCatalogReference);
                                packageCatalogReference = packageManager.CreateCompositePackageCatalog(createCompositePackageCatalogOptions);
                                break;
                            }
                        }
                    }
                    // 使用自定义源
                    else
                    {
                        packageCatalogReference = packageManager.GetPackageCatalogByName(winGetDataSourceName.Key);

                        if (packageCatalogReference is not null)
                        {
                            CreateCompositePackageCatalogOptions createCompositePackageCatalogOptions = WinGetFactoryHelper.CreateCreateCompositePackageCatalogOptions();
                            createCompositePackageCatalogOptions.CompositeSearchBehavior = CompositeSearchBehavior.LocalCatalogs;
                            createCompositePackageCatalogOptions.Catalogs.Add(packageCatalogReference);
                            packageCatalogReference = packageManager.CreateCompositePackageCatalog(createCompositePackageCatalogOptions);
                        }
                    }
                }

                return packageCatalogReference;
            }
            catch (Exception e)
            {
                LogService.WriteLog(LoggingLevel.Error, nameof(GetStoreApp), nameof(WinGetUpgradePage), nameof(GetPackageCatalogReference), 1, e);
                return packageCatalogReference;
            }
        }

        /// <summary>
        /// 初始化符合的可更新应用结果
        /// </summary>
        private void InitializeMatchedUpgradableApps(AppSortRuleKind appSortRuleKind, bool isIncrease)
        {
            UpgradableAppsResultKind = UpgradableAppsResultKind.Loading;
            UpdateAnimatedVisualState(true);
            List<UpgradableAppsModel> upgradableAppsList = [with(UpgradableAppsCollection)];
            UpgradableAppsCollection.Clear();
            if (appSortRuleKind is AppSortRuleKind.DisplayName)
            {
                if (isIncrease)
                {
                    upgradableAppsList.Sort((item1, item2) => item1.AppName.CompareTo(item2.AppName));
                }
                else
                {
                    upgradableAppsList.Sort((item1, item2) => item2.AppName.CompareTo(item1.AppName));
                }
            }
            else
            {
                if (isIncrease)
                {
                    upgradableAppsList.Sort((item1, item2) => item1.AppPublisher.CompareTo(item2.AppPublisher));
                }
                else
                {
                    upgradableAppsList.Sort((item1, item2) => item2.AppPublisher.CompareTo(item1.AppPublisher));
                }
            }

            foreach (UpgradableAppsModel upgradableAppsItem in upgradableAppsList)
            {
                UpgradableAppsCollection.Add(upgradableAppsItem);
            }
            UpgradableAppsResultKind = UpgradableAppsResultKind.HasResult;
            UpdateAnimatedVisualState(false);
        }

        /// <summary>
        /// 获取可更新应用
        /// </summary>
        private async Task<(ConnectResult, FindPackagesResult, ReadOnlyCollection<UpgradableAppsModel>)> UpgradableAppsAsync(PackageCatalogReference packageCatalogReference, AppSortRuleKind appSortRuleKind, bool isIncrease)
        {
            (ConnectResult connectResult, FindPackagesResult findPackagesResult, ReadOnlyCollection<UpgradableAppsModel> upgradableAppsCollection) upgradableAppsResult = ValueTuple.Create<ConnectResult, FindPackagesResult, ReadOnlyCollection<UpgradableAppsModel>>(null, null, null);

            if (packageCatalogReference is not null)
            {
                try
                {
                    ConnectResult connectResult = await packageCatalogReference.ConnectAsync();
                    upgradableAppsResult.connectResult = connectResult;

                    if (connectResult is not null && connectResult.Status is ConnectResultStatus.Ok)
                    {
                        FindPackagesOptions findPackagesOptions = WinGetFactoryHelper.CreateFindPackagesOptions();
                        FindPackagesResult findPackagesResult = await connectResult.PackageCatalog.FindPackagesAsync(findPackagesOptions);
                        upgradableAppsResult.findPackagesResult = findPackagesResult;

                        if (findPackagesResult is not null && findPackagesResult.Status is FindPackagesResultStatus.Ok)
                        {
                            List<UpgradableAppsModel> upgradableAppsList = [];

                            for (int index = 0; index < findPackagesResult.Matches.Count; index++)
                            {
                                MatchResult matchItem = findPackagesResult.Matches[index];

                                if (matchItem.CatalogPackage is not null && matchItem.CatalogPackage.IsUpdateAvailable)
                                {
                                    bool isUpgrading = false;
                                    WinGetPageInstance.PackageOperationLock.Enter();
                                    try
                                    {
                                        foreach (PackageOperationModel packageOperationItem in WinGetPageInstance.PackageOperationCollection)
                                        {
                                            // 刷新列表时只恢复仍在执行的升级任务。任务管理器会保留已结束的记录，
                                            // 不能据此继续锁定操作按钮，否则失败后无法重试。
                                            if (packageOperationItem.PackageOperationKind is PackageOperationKind.Upgrade && !WinGetPage.IsFinished(packageOperationItem) && string.Equals(matchItem.CatalogPackage.DefaultInstallVersion.Id, packageOperationItem.AppID) && string.Equals(matchItem.CatalogPackage.DefaultInstallVersion.Version, packageOperationItem.AppVersion))
                                            {
                                                isUpgrading = true;
                                                break;
                                            }
                                        }
                                    }
                                    catch (Exception e)
                                    {
                                        ExceptionAsVoidMarshaller.ConvertToUnmanaged(e);
                                    }
                                    finally
                                    {
                                        WinGetPageInstance.PackageOperationLock.Exit();
                                    }

                                    upgradableAppsList.Add(new()
                                    {
                                        AppID = matchItem.CatalogPackage.DefaultInstallVersion.Id,
                                        AppName = string.IsNullOrEmpty(matchItem.CatalogPackage.DefaultInstallVersion.DisplayName) ? NotAvailableString : matchItem.CatalogPackage.DefaultInstallVersion.DisplayName,
                                        AppPublisher = string.IsNullOrEmpty(matchItem.CatalogPackage.DefaultInstallVersion.Publisher) ? NotAvailableString : matchItem.CatalogPackage.DefaultInstallVersion.Publisher,
                                        AppCurrentVersion = string.IsNullOrEmpty(matchItem.CatalogPackage.InstalledVersion.Version) ? NotAvailableString : matchItem.CatalogPackage.InstalledVersion.Version,
                                        AppNewestVersion = string.IsNullOrEmpty(matchItem.CatalogPackage.DefaultInstallVersion.Version) ? NotAvailableString : matchItem.CatalogPackage.DefaultInstallVersion.Version,
                                        IsUpgrading = isUpgrading,
                                        CatalogPackage = matchItem.CatalogPackage,
                                    });
                                }
                            }

                            if (appSortRuleKind is AppSortRuleKind.DisplayName)
                            {
                                if (isIncrease)
                                {
                                    upgradableAppsList.Sort((item1, item2) => item1.AppName.CompareTo(item2.AppName));
                                }
                                else
                                {
                                    upgradableAppsList.Sort((item1, item2) => item2.AppName.CompareTo(item1.AppName));
                                }
                            }
                            else
                            {
                                if (isIncrease)
                                {
                                    upgradableAppsList.Sort((item1, item2) => item1.AppPublisher.CompareTo(item2.AppPublisher));
                                }
                                else
                                {
                                    upgradableAppsList.Sort((item1, item2) => item2.AppPublisher.CompareTo(item1.AppPublisher));
                                }
                            }

                            upgradableAppsResult.upgradableAppsCollection = upgradableAppsList.AsReadOnly();
                        }
                    }
                }
                catch (Exception e)
                {
                    LogService.WriteLog(LoggingLevel.Error, nameof(GetStoreApp), nameof(WinGetUpgradePage), nameof(UpgradableAppsAsync), 1, e);
                }
            }

            return upgradableAppsResult;
        }

        /// <summary>
        /// 更新动画播放器状态
        /// </summary>
        private void UpdateAnimatedVisualState(bool isLoading)
        {
            if (isLoading && !LoadingVisualPlayer.IsPlaying)
            {
                DispatcherQueue.TryEnqueue(async () =>
                {
                    await LoadingVisualPlayer.PlayAsync(0, 1, true);
                });
            }
            else if (!isLoading && LoadingVisualPlayer.IsPlaying)
            {
                LoadingVisualPlayer.Stop();
            }
        }

        /// <summary>
        /// 获取可更新应用是否加载完成
        /// </summary>
        private Visibility GetUpgradableAppsHasResultVisibility(UpgradableAppsResultKind upgradableAppsResultKind, bool isReverse)
        {
            return isReverse ? upgradableAppsResultKind is UpgradableAppsResultKind.HasResult ? Visibility.Collapsed : Visibility.Visible : upgradableAppsResultKind is UpgradableAppsResultKind.HasResult ? Visibility.Visible : Visibility.Collapsed;
        }

        /// <summary>
        /// 检查可更新应用结果状态
        /// </summary>
        private Visibility CheckUpgradableAppsResultKindVisibility(UpgradableAppsResultKind upgradableAppsResultKind, UpgradableAppsResultKind comparedSearchAppsResultKind)
        {
            return Equals(upgradableAppsResultKind, comparedSearchAppsResultKind) ? Visibility.Visible : Visibility.Collapsed;
        }

        /// <summary>
        /// 获取是否正在检查更新中
        /// </summary>

        private bool GetIsCheckingUpdate(UpgradableAppsResultKind upgradableAppsResultKind)
        {
            return upgradableAppsResultKind is not UpgradableAppsResultKind.Loading;
        }

        #endregion 第七部分：数据操作与业务逻辑
    }
}
