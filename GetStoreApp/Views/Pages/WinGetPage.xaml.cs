using GetStoreApp.Extensions.DataType.Enums;
using GetStoreApp.Helpers.Root;
using GetStoreApp.Helpers.WinGet;
using GetStoreApp.Models;
using GetStoreApp.Services.Root;
using GetStoreApp.Views.Dialogs;
using GetStoreApp.Views.Windows;
using Microsoft.Management.Deployment;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Navigation;
using Microsoft.Windows.AppNotifications.Builder;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Runtime.InteropServices.Marshalling;
using System.Threading;
using System.Threading.Tasks;
using Windows.Foundation;
using Windows.Foundation.Diagnostics;
using Windows.System;
using WinRT;

// 抑制 CA1822，IDE0060 警告
#pragma warning disable CA1822,IDE0060

namespace GetStoreApp.Views.Pages
{
    /// <summary>
    /// WinGet 程序包页面
    /// </summary>
    internal sealed partial class WinGetPage : Page, INotifyPropertyChanged
    {
        #region 第一部分：常量、资源与状态字段

        private readonly string InstalledAppsString = ResourceService.GetLocalized("WinGet/InstalledApps");
        private readonly string NotAvailableString = ResourceService.GetLocalized("WinGet/NotAvailable");
        private readonly string PackageDownloadFailedContent1String = ResourceService.GetLocalized("WinGet/PackageDownloadFailedContent1");
        private readonly string PackageDownloadFailedContent2String = ResourceService.GetLocalized("WinGet/PackageDownloadFailedContent2");
        private readonly string PackageDownloadFailedContent3String = ResourceService.GetLocalized("WinGet/PackageDownloadFailedContent3");
        private readonly string PackageDownloadFailedContent4String = ResourceService.GetLocalized("WinGet/PackageDownloadFailedContent4");
        private readonly string PackageInstallFailedContent1String = ResourceService.GetLocalized("WinGet/PackageInstallFailedContent1");
        private readonly string PackageInstallFailedContent2String = ResourceService.GetLocalized("WinGet/PackageInstallFailedContent2");
        private readonly string PackageInstallFailedContent3String = ResourceService.GetLocalized("WinGet/PackageInstallFailedContent3");
        private readonly string PackageInstallFailedContent4String = ResourceService.GetLocalized("WinGet/PackageInstallFailedContent4");
        private readonly string PackageRepairFailedContent1String = ResourceService.GetLocalized("WinGet/PackageRepairFailedContent1");
        private readonly string PackageRepairFailedContent2String = ResourceService.GetLocalized("WinGet/PackageRepairFailedContent2");
        private readonly string PackageRepairFailedContent3String = ResourceService.GetLocalized("WinGet/PackageRepairFailedContent3");
        private readonly string PackageRepairFailedContent4String = ResourceService.GetLocalized("WinGet/PackageRepairFailedContent4");
        private readonly string PackageUninstallFailedContent1String = ResourceService.GetLocalized("WinGet/PackageUninstallFailedContent1");
        private readonly string PackageUninstallFailedContent2String = ResourceService.GetLocalized("WinGet/PackageUninstallFailedContent2");
        private readonly string PackageUninstallFailedContent3String = ResourceService.GetLocalized("WinGet/PackageUninstallFailedContent3");
        private readonly string PackageUninstallFailedContent4String = ResourceService.GetLocalized("WinGet/PackageUninstallFailedContent4");
        private readonly string PackageUpgradeFailedContent1String = ResourceService.GetLocalized("WinGet/PackageUpgradeFailedContent1");
        private readonly string PackageUpgradeFailedContent2String = ResourceService.GetLocalized("WinGet/PackageUpgradeFailedContent2");
        private readonly string PackageUpgradeFailedContent3String = ResourceService.GetLocalized("WinGet/PackageUpgradeFailedContent3");
        private readonly string PackageUpgradeFailedContent4String = ResourceService.GetLocalized("WinGet/PackageUpgradeFailedContent4");
        private readonly string RestartPCString = ResourceService.GetLocalized("WinGet/RestartPC");
        private readonly string SearchAppsString = ResourceService.GetLocalized("WinGet/SearchApps");
        private readonly string UpgradableAppsString = ResourceService.GetLocalized("WinGet/UpgradableApps");
        private readonly string WinGetPackageDownloadAgreementsNotAcceptedString = ResourceService.GetLocalized("WinGet/WinGetPackageDownloadAgreementsNotAccepted");
        private readonly string WinGetPackageDownloadBlockedByPolicyString = ResourceService.GetLocalized("WinGet/WinGetPackageDownloadBlockedByPolicy");
        private readonly string WinGetPackageDownloadCatalogErrorString = ResourceService.GetLocalized("WinGet/WinGetPackageDownloadCatalogError");
        private readonly string WinGetPackageDownloadErrorString = ResourceService.GetLocalized("WinGet/WinGetPackageDownloadError");
        private readonly string WinGetPackageDownloadInternalErrorString = ResourceService.GetLocalized("WinGet/WinGetPackageDownloadInternalError");
        private readonly string WinGetPackageDownloadInvalidOptionsString = ResourceService.GetLocalized("WinGet/WinGetPackageDownloadInvalidOptions");
        private readonly string WinGetPackageDownloadManifestErrorString = ResourceService.GetLocalized("WinGet/WinGetPackageDownloadManifestError");
        private readonly string WinGetPackageDownloadNoApplicableInstallersString = ResourceService.GetLocalized("WinGet/WinGetPackageDownloadNoApplicableInstallers");
        private readonly string WinGetPackageDownloadOtherErrorString = ResourceService.GetLocalized("WinGet/WinGetPackageDownloadOtherError");
        private readonly string WinGetPackageInstallAgreementsNotAcceptedString = ResourceService.GetLocalized("WinGet/WinGetPackageInstallAgreementsNotAccepted");
        private readonly string WinGetPackageInstallBlockedByPolicyString = ResourceService.GetLocalized("WinGet/WinGetPackageInstallBlockedByPolicy");
        private readonly string WinGetPackageInstallCatalogErrorString = ResourceService.GetLocalized("WinGet/WinGetPackageInstallCatalogError");
        private readonly string WinGetPackageInstallDownloadErrorString = ResourceService.GetLocalized("WinGet/WinGetPackageInstallDownloadError");
        private readonly string WinGetPackageInstallErrorString = ResourceService.GetLocalized("WinGet/WinGetPackageInstallError");
        private readonly string WinGetPackageInstallInternalErrorString = ResourceService.GetLocalized("WinGet/WinGetPackageInstallInternalError");
        private readonly string WinGetPackageInstallInvalidOptionsString = ResourceService.GetLocalized("WinGet/WinGetPackageInstallInvalidOptions");
        private readonly string WinGetPackageInstallManifestErrorString = ResourceService.GetLocalized("WinGet/WinGetPackageInstallManifestError");
        private readonly string WinGetPackageInstallNoApplicableInstallersString = ResourceService.GetLocalized("WinGet/WinGetPackageInstallNoApplicableInstallers");
        private readonly string WinGetPackageInstallOtherErrorString = ResourceService.GetLocalized("WinGet/WinGetPackageInstallOtherError");
        private readonly string WinGetPackageOperationCompletedString = ResourceService.GetLocalized("WinGet/WinGetPackageOperationCompleted");
        private readonly string WinGetPackageRepairAgreementsNotAcceptedString = ResourceService.GetLocalized("WinGet/WinGetPackageRepairAgreementsNotAccepted");
        private readonly string WinGetPackageRepairBlockedByPolicyString = ResourceService.GetLocalized("WinGet/WinGetPackageRepairBlockedByPolicy");
        private readonly string WinGetPackageRepairCatalogErrorString = ResourceService.GetLocalized("WinGet/WinGetPackageRepairCatalogError");
        private readonly string WinGetPackageRepairErrorString = ResourceService.GetLocalized("WinGet/WinGetPackageRepairError");
        private readonly string WinGetPackageRepairInternalErrorString = ResourceService.GetLocalized("WinGet/WinGetPackageRepairInternalError");
        private readonly string WinGetPackageRepairInvalidOptionsString = ResourceService.GetLocalized("WinGet/WinGetPackageRepairInvalidOptions");
        private readonly string WinGetPackageRepairManifestErrorString = ResourceService.GetLocalized("WinGet/WinGetPackageRepairManifestError");
        private readonly string WinGetPackageRepairNoApplicableRepairerString = ResourceService.GetLocalized("WinGet/WinGetPackageRepairNoApplicableRepairer");
        private readonly string WinGetPackageRepairOtherErrorString = ResourceService.GetLocalized("WinGet/WinGetPackageRepairOtherError");
        private readonly string WinGetPackageUninstallBlockedByPolicyString = ResourceService.GetLocalized("WinGet/WinGetPackageUninstallBlockedByPolicy");
        private readonly string WinGetPackageUninstallCatalogErrorString = ResourceService.GetLocalized("WinGet/WinGetPackageUninstallCatalogError");
        private readonly string WinGetPackageUninstallInternalErrorString = ResourceService.GetLocalized("WinGet/WinGetPackageUninstallInternalError");
        private readonly string WinGetPackageUninstallInvalidOptionsString = ResourceService.GetLocalized("WinGet/WinGetPackageUninstallInvalidOptions");
        private readonly string WinGetPackageUninstallErrorString = ResourceService.GetLocalized("WinGet/WinGetPackageUninstallError");
        private readonly string WinGetPackageUninstallManifestErrorString = ResourceService.GetLocalized("WinGet/WinGetPackageUninstallManifestError");
        private readonly string WinGetPackageUninstallOtherErrorString = ResourceService.GetLocalized("WinGet/WinGetPackageUninstallOtherError");
        private readonly string WinGetPackageUpgradeAgreementsNotAcceptedString = ResourceService.GetLocalized("WinGet/WinGetPackageUpgradeAgreementsNotAccepted");
        private readonly string WinGetPackageUpgradeBlockedByPolicyString = ResourceService.GetLocalized("WinGet/WinGetPackageUpgradeBlockedByPolicy");
        private readonly string WinGetPackageUpgradeCatalogErrorString = ResourceService.GetLocalized("WinGet/WinGetPackageUpgradeCatalogError");
        private readonly string WinGetPackageUpgradeDownloadErrorString = ResourceService.GetLocalized("WinGet/WinGetPackageUpgradeDownloadError");
        private readonly string WinGetPackageUpgradeErrorString = ResourceService.GetLocalized("WinGet/WinGetPackageUpgradeError");
        private readonly string WinGetPackageUpgradeInternalErrorString = ResourceService.GetLocalized("WinGet/WinGetPackageUpgradeInternalError");
        private readonly string WinGetPackageUpgradeInvalidOptionsString = ResourceService.GetLocalized("WinGet/WinGetPackageUpgradeInvalidOptions");
        private readonly string WinGetPackageUpgradeManifestErrorString = ResourceService.GetLocalized("WinGet/WinGetPackageUpgradeManifestError");
        private readonly string WinGetPackageUpgradeNoApplicableInstallersString = ResourceService.GetLocalized("WinGet/WinGetPackageUpgradeNoApplicableInstallers");
        private readonly string WinGetPackageUpgradeNoApplicableUpgradeString = ResourceService.GetLocalized("WinGet/WinGetPackageUpgradeNoApplicableUpgrade");
        private readonly string WinGetPackageUpgradeOtherErrorString = ResourceService.GetLocalized("WinGet/WinGetPackageUpgradeOtherError");
        internal readonly Lock PackageOperationLock = new();

        #endregion 第一部分：常量、资源与状态字段

        #region 第二部分：属性、集合与事件

        private int SelectedIndex
        {
            get;

            set
            {
                if (!Equals(field, value))
                {
                    field = value;
                    PropertyChanged?.Invoke(this, new(nameof(SelectedIndex)));
                }
            }
        }

        private WinGetPaneKind WinGetPaneKind
        {
            get;

            set
            {
                if (!Equals(field, value))
                {
                    field = value;
                    PropertyChanged?.Invoke(this, new(nameof(WinGetPaneKind)));
                }
            }
        }

        private List<RadioButtonItemModel> WinGetSelectorRadioList { get; } = [];

        private ReadOnlyCollection<Type> PageCollection { get; } = [typeof(WinGetSearchPage), typeof(WinGetInstalledPage), typeof(WinGetUpgradePage)];

        internal ObservableCollection<PackageOperationModel> PackageOperationCollection { get; } = [];

        internal event Action<bool, bool, InstalledAppsModel, UninstallResult> InstalledAppsPackageOperationEvent;

        internal event Action<bool, bool, UpgradableAppsModel, InstallResult> UpgradeAppsPackageOperationEvent;

        public event PropertyChangedEventHandler PropertyChanged;

        #endregion 第二部分：属性、集合与事件

        #region 第三部分：构造函数

        internal WinGetPage()
        {
            InitializeComponent();
            InitializeData();
        }

        #endregion 第三部分：构造函数

        #region 第四部分：父类虚方法重写

        /// <summary>
        /// 导航到该页面触发的事件
        /// </summary>
        protected override void OnNavigatedTo(NavigationEventArgs args)
        {
            base.OnNavigatedTo(args);
            WinGetFrame.ContentTransitions = SuppressNavigationTransitionCollection;

            // 第一次导航
            if (GetCurrentPageType() is null)
            {
                NavigateTo(PageCollection[0], this);
            }
        }

        #endregion 第四部分：父类虚方法重写

        #region 第五部分：命令调用处理

        /// <summary>
        /// 取消应用包任务
        /// </summary>
        private void OnCancelTaskExecuteRequested(XamlUICommand sender, ExecuteRequestedEventArgs args)
        {
            if (args.Parameter is PackageOperationModel packageOperation)
            {
                CancelTask(packageOperation);
            }
        }

        /// <summary>
        /// 移除任务
        /// </summary>
        private void OnRemoveTaskExecuteRequested(XamlUICommand sender, ExecuteRequestedEventArgs args)
        {
            if (args.Parameter is PackageOperationModel packageOperation)
            {
                PackageOperationLock.Enter();
                try
                {
                    PackageOperationCollection.Remove(packageOperation);
                }
                catch (Exception e)
                {
                    LogService.WriteLog(LoggingLevel.Error, nameof(GetStoreApp), nameof(WinGetPage), nameof(OnRemoveTaskExecuteRequested), 1, e);
                }
                finally
                {
                    PackageOperationLock.Exit();
                }
            }
        }

        /// <summary>
        /// 打开应用包目录
        /// </summary>
        private void OnOpenPackageFolderExecuteRequested(XamlUICommand sender, ExecuteRequestedEventArgs args)
        {
            if (args.Parameter is string packagePath && !string.IsNullOrEmpty(packagePath) && Directory.Exists(packagePath))
            {
                OpenPackageFolder(packagePath);
            }
        }

        #endregion 第五部分：命令调用处理

        #region 第六部分：挂载事件处理

        /// <summary>
        /// 了解 WinGet 程序包
        /// </summary>
        private void OnLearnWinGetClicked(object sender, RoutedEventArgs args)
        {
            WinGetSplitView.IsPaneOpen = false;
        }

        /// <summary>
        /// 移除已完成任务
        /// </summary>
        private void OnRemoveFinishedTaskClicked(object sender, RoutedEventArgs args)
        {
            PackageOperationLock.Enter();

            try
            {
                for (int index = PackageOperationCollection.Count - 1; index >= 0; index--)
                {
                    if (IsFinished(PackageOperationCollection[index]))
                    {
                        PackageOperationCollection.RemoveAt(index);
                    }
                }
            }
            catch (Exception e)
            {
                ExceptionAsVoidMarshaller.ConvertToUnmanaged(e);
            }
            finally
            {
                PackageOperationLock.Exit();
            }
        }

        /// <summary>
        /// 点击关闭按钮关闭任务管理
        /// </summary>
        private void OnCloseClicked(object sender, RoutedEventArgs args)
        {
            if (WinGetSplitView.IsPaneOpen)
            {
                WinGetSplitView.IsPaneOpen = false;
            }
        }

        /// <summary>
        /// 点击选择器栏选中项发生变化后发生的事件
        /// </summary>
        [DynamicWindowsRuntimeCast(typeof(RadioButtons))]
        private void OnSelectionChanged(object sender, SelectionChangedEventArgs args)
        {
            if (sender is RadioButtons radioButtons && !Equals(SelectedIndex, radioButtons.SelectedIndex))
            {
                SelectedIndex = radioButtons.SelectedIndex;
            }

            if (SelectedIndex >= 0 && SelectedIndex < WinGetSelectorRadioList.Count)
            {
                int index = SelectedIndex;
                Type currentPage = GetCurrentPageType();
                int currentIndex = -1;
                for (int i = 0; i < PageCollection.Count; i++)
                {
                    if (Equals(PageCollection[i], currentPage))
                    {
                        currentIndex = i;
                        break;
                    }
                }

                if (index is 0)
                {
                    if (currentPage is null)
                    {
                        NavigateTo(PageCollection[0]);
                    }
                    else if (!Equals(currentPage, PageCollection[0]))
                    {
                        NavigateTo(PageCollection[0], null, index > currentIndex);
                    }
                }
                else if (index is 1 && !Equals(GetCurrentPageType(), PageCollection[1]))
                {
                    NavigateTo(PageCollection[1], this, index > currentIndex);
                }
                else if (index is 2 && !Equals(GetCurrentPageType(), PageCollection[2]))
                {
                    NavigateTo(PageCollection[2], this, index > currentIndex);
                }
            }
        }

        /// <summary>
        /// 导航完成后发生的事件
        /// </summary>
        private void OnNavigated(object sender, NavigationEventArgs args)
        {
            int index = -1;
            for (int i = 0; i < PageCollection.Count; i++)
            {
                if (Equals(PageCollection[i], GetCurrentPageType()))
                {
                    index = i;
                    break;
                }
            }

            if (index >= 0 && index < WinGetSelectorRadioList.Count)
            {
                SelectedIndex = index;
            }
        }

        /// <summary>
        /// 导航失败后发生的事件
        /// </summary>
        private void OnNavigationFailed(object sender, NavigationFailedEventArgs args)
        {
            args.Handled = true;
            int index = -1;
            for (int i = 0; i < PageCollection.Count; i++)
            {
                if (Equals(PageCollection[i], GetCurrentPageType()))
                {
                    index = i;
                    break;
                }
            }

            if (index >= 0 && index < WinGetSelectorRadioList.Count)
            {
                SelectedIndex = index;
            }

            LogService.WriteLog(LoggingLevel.Error, nameof(GetStoreApp), nameof(WinGetPage), nameof(OnNavigationFailed), 1, args.Exception);
        }

        /// <summary>
        /// 更新应用下载进度
        /// </summary>
        private void OnPackageDownloadProgress(IAsyncOperationWithProgress<DownloadResult, PackageDownloadProgress> result, PackageDownloadProgress progress, PackageOperationModel item)
        {
            UpdateProgress(item, () =>
            {
                if (progress.State is PackageDownloadProgressState.Queued or PackageDownloadProgressState.Downloading)
                {
                    item.PackageDownloadProgressState = progress.State;
                    if (progress.State is PackageDownloadProgressState.Downloading)
                    {
                        item.PackageOperationProgress = Math.Round(progress.DownloadProgress * 100, 2);
                        item.DownloadedFileSize = progress.BytesDownloaded;
                        item.TotalFileSize = progress.BytesRequired;
                    }
                }
            });
        }

        private void OnPackageInstallProgress(IAsyncOperationWithProgress<InstallResult, InstallProgress> result, InstallProgress progress, PackageOperationModel item)
        {
            UpdateProgress(item, () =>
            {
                if (progress.State is PackageInstallProgressState.Finished)
                {
                    return;
                }
                item.PackageInstallProgressState = progress.State;
                if (progress.State is PackageInstallProgressState.Downloading)
                {
                    item.PackageOperationProgress = Math.Round(progress.DownloadProgress * 100, 2);
                    item.DownloadedFileSize = progress.BytesDownloaded;
                    item.TotalFileSize = progress.BytesRequired;
                }
                else if (progress.State is PackageInstallProgressState.Installing)
                {
                    item.PackageOperationProgress = 100;
                }
            });
        }

        private void OnPackageUninstallProgress(IAsyncOperationWithProgress<UninstallResult, UninstallProgress> result, UninstallProgress progress, PackageOperationModel item)
        {
            UpdateProgress(item, () =>
            {
                if (progress.State is not PackageUninstallProgressState.Finished)
                {
                    item.PackageUninstallProgressState = progress.State;
                }
            });
        }

        private void OnPackageRepairProgress(IAsyncOperationWithProgress<RepairResult, RepairProgress> result, RepairProgress progress, PackageOperationModel item)
        {
            UpdateProgress(item, () =>
            {
                if (progress.State is not PackageRepairProgressState.Finished)
                {
                    item.PackageRepairProgressState = progress.State;
                    if (progress.State is PackageRepairProgressState.Repairing)
                    {
                        item.PackageOperationProgress = Math.Round(progress.RepairCompletionProgress * 100, 2);
                    }
                }
            });
        }

        // 最终状态只由异步操作结果决定，忽略延迟送达的进度回调。
        private void UpdateProgress(PackageOperationModel packageOperationItem, Action update)
        {
            DispatcherQueue.TryEnqueue(() =>
            {
                lock (PackageOperationLock)
                {
                    // 进度通知可能早已排队，实际执行时任务却已结束。必须在 UI 回调内再次检查，
                    // 防止迟到的进度把已完成或失败的任务改回进行中。
                    if (packageOperationItem.PackageOperationResultKind is PackageOperationResultKind.Normal && !IsFinished(packageOperationItem))
                    {
                        update();
                    }
                }
            });
        }

        #endregion 第六部分：挂载事件处理

        #region 第七部分：数据操作与业务逻辑

        /// <summary>
        /// 初始化数据
        /// </summary>
        private void InitializeData()
        {
            WinGetSelectorRadioList.Add(new() { SelectorName = SearchAppsString });
            WinGetSelectorRadioList.Add(new() { SelectorName = InstalledAppsString });
            WinGetSelectorRadioList.Add(new() { SelectorName = UpgradableAppsString });
        }

        /// <summary>
        /// 显示任务管理
        /// </summary>
        internal async Task ShowTaskManagerAsync()
        {
            WinGetPaneKind = WinGetPaneKind.TaskManager;

            if (!WinGetSplitView.IsPaneOpen)
            {
                await Task.Delay(300);
                WinGetSplitView.OpenPaneLength = 400;
                WinGetSplitView.IsPaneOpen = true;
            }
        }

        /// <summary>
        /// 添加任务
        /// </summary>
        internal async Task AddTaskAsync(PackageOperationModel packageOperation)
        {
            if (packageOperation is null || !Enum.IsDefined(packageOperation.PackageOperationKind) || !TryAddPackageOperation(packageOperation))
            {
                return;
            }

            bool canceled;
            bool reboot = false;
            WinGetOperationKind winGetOperationKind;
            string failure;
            switch (packageOperation.PackageOperationKind)
            {
                case PackageOperationKind.Download:
                    {
                        (bool result, bool isCanceled, DownloadResult outcome, Exception exception) = await DownloadPackageAsync(packageOperation);
                        canceled = isCanceled;
                        winGetOperationKind = WinGetOperationKind.SearchDownload;
                        // 这五类操作都要分别判断调用是否成功、用户是否取消和 WinGet 的业务状态。
                        // 未抛出异常仍可能返回失败状态，取消则单独处理，避免显示失败详情。
                        bool success = result && !canceled && outcome?.Status is DownloadResultStatus.Ok;
                        failure = success || canceled ? null : GetDownloadFailure(outcome, exception);
                        break;
                    }
                case PackageOperationKind.Install:
                    {
                        (bool result, bool isCanceled, InstallResult outcome, Exception exception) = await InstallPackageAsync(packageOperation);
                        canceled = isCanceled;
                        winGetOperationKind = WinGetOperationKind.SearchInstall;
                        bool success = result && !canceled && outcome?.Status is InstallResultStatus.Ok;
                        reboot = success && outcome.RebootRequired;
                        failure = success || canceled ? null : GetInstallFailure(outcome, exception);
                        break;
                    }
                case PackageOperationKind.Uninstall:
                    {
                        (bool result, bool isCanceled, UninstallResult outcome, Exception exception) = await UninstallPackageAsync(packageOperation);
                        canceled = isCanceled;
                        winGetOperationKind = WinGetOperationKind.Uninstall;
                        bool success = result && !canceled && outcome?.Status is UninstallResultStatus.Ok;
                        InstalledAppsPackageOperationEvent?.Invoke(success, canceled, packageOperation.InstalledApps, outcome);
                        reboot = success && outcome.RebootRequired;
                        failure = success || canceled ? null : GetUninstallFailure(outcome, exception);
                        break;
                    }
                case PackageOperationKind.Repair:
                    {
                        (bool result, bool isCanceled, RepairResult outcome, Exception exception) = await RepairPackageAsync(packageOperation);
                        canceled = isCanceled;
                        winGetOperationKind = WinGetOperationKind.SearchRepair;
                        bool success = result && !canceled && outcome?.Status is RepairResultStatus.Ok;
                        reboot = success && outcome.RebootRequired;
                        failure = success || canceled ? null : GetRepairFailure(outcome, exception);
                        break;
                    }
                case PackageOperationKind.Upgrade:
                    {
                        (bool result, bool isCanceled, InstallResult outcome, Exception exception) = await UpgradePackageAsync(packageOperation);
                        canceled = isCanceled;
                        winGetOperationKind = WinGetOperationKind.Upgrade;
                        bool success = result && !canceled && outcome?.Status is InstallResultStatus.Ok;
                        UpgradeAppsPackageOperationEvent?.Invoke(success, canceled, packageOperation.UpgradableApps, outcome);
                        reboot = success && outcome.RebootRequired;
                        failure = success || canceled ? null : GetUpgradeFailure(outcome, exception);
                        break;
                    }
                default:
                    return;
            }

            lock (PackageOperationLock)
            {
                if (canceled)
                {
                    PackageOperationCollection.Remove(packageOperation);
                    return;
                }

                // 进度到达终点表示本次操作已结束，成功与否由结果字段区分。
                // 同时设置对应操作的结束状态，供列表刷新和重试判断使用。
                packageOperation.PackageOperationProgress = 100;
                packageOperation.PackageOperationFailedContent = failure ?? string.Empty;
                packageOperation.PackageOperationResultKind = failure is null ? PackageOperationResultKind.Normal : PackageOperationResultKind.Failed;
                switch (packageOperation.PackageOperationKind)
                {
                    case PackageOperationKind.Download:
                        {
                            packageOperation.PackageDownloadProgressState = PackageDownloadProgressState.Finished;
                            break;
                        }
                    case PackageOperationKind.Install or PackageOperationKind.Upgrade:
                        {
                            packageOperation.PackageInstallProgressState = PackageInstallProgressState.Finished;
                            break;
                        }
                    case PackageOperationKind.Uninstall:
                        {
                            packageOperation.PackageUninstallProgressState = PackageUninstallProgressState.Finished;
                            break;
                        }
                    case PackageOperationKind.Repair:
                        {
                            packageOperation.PackageRepairProgressState = PackageRepairProgressState.Finished;
                            break;
                        }
                }
            }

            ShowTaskCompletedNotification();
            if (reboot && await MainWindow.Current.ShowDialogAsync(new RebootDialog(winGetOperationKind, packageOperation.AppName)) is ContentDialogResult.Primary)
            {
                await RestartPCAsync();
            }
        }

        /// <summary>
        /// 显示使用说明
        /// </summary>
        internal async Task ShowUseInstructionAsync()
        {
            WinGetPaneKind = WinGetPaneKind.UseInstruction;
            if (!WinGetSplitView.IsPaneOpen)
            {
                await Task.Delay(300);
                WinGetSplitView.OpenPaneLength = 320;
                WinGetSplitView.IsPaneOpen = true;
            }
        }

        /// <summary>
        /// 取消任务
        /// </summary>
        private void CancelTask(PackageOperationModel packageOperation)
        {
            if (packageOperation is null)
            {
                return;
            }

            PackageOperationLock.Enter();
            try
            {
                if (packageOperation.PackageOperationKind is PackageOperationKind.Download && packageOperation.PackageDownloadProgressState is not PackageDownloadProgressState.Finished && packageOperation.PackageDownloadProgress is not null)
                {
                    packageOperation.PackageDownloadProgress.Cancel();
                }
                else if (packageOperation.PackageOperationKind is PackageOperationKind.Install && packageOperation.PackageInstallProgressState is not PackageInstallProgressState.Finished && packageOperation.PackageInstallProgress is not null)
                {
                    packageOperation.PackageInstallProgress.Cancel();
                }
                else if (packageOperation.PackageOperationKind is PackageOperationKind.Uninstall && packageOperation.PackageUninstallProgressState is not PackageUninstallProgressState.Finished && packageOperation.PackageUninstallProgress is not null)
                {
                    packageOperation.PackageUninstallProgress.Cancel();
                }
                else if (packageOperation.PackageOperationKind is PackageOperationKind.Repair && packageOperation.PackageRepairProgressState is not PackageRepairProgressState.Finished && packageOperation.PackageRepairProgress is not null)
                {
                    packageOperation.PackageRepairProgress.Cancel();
                }
                else if (packageOperation.PackageOperationKind is PackageOperationKind.Upgrade && packageOperation.PackageInstallProgressState is not PackageInstallProgressState.Finished && packageOperation.PackageInstallProgress is not null)
                {
                    packageOperation.PackageInstallProgress.Cancel();
                }

                packageOperation.PackageOperationProgress = 100;
                packageOperation.PackageOperationResultKind = PackageOperationResultKind.Cancel;
            }
            catch (Exception e)
            {
                LogService.WriteLog(LoggingLevel.Error, nameof(GetStoreApp), nameof(WinGetPage), nameof(CancelTask), 1, e);
            }
            finally
            {
                PackageOperationLock.Exit();
            }
        }

        /// <summary>
        /// 打开应用包目录
        /// </summary>
        private void OpenPackageFolder(string packagePath)
        {
            if (string.IsNullOrEmpty(packagePath))
            {
                return;
            }

            Task.Run(async () =>
            {
                try
                {
                    await Launcher.LaunchFolderPathAsync(packagePath);
                }
                catch (Exception e)
                {
                    ExceptionAsVoidMarshaller.ConvertToUnmanaged(e);
                }
            });
        }

        /// <summary>
        /// 下载应用包
        /// </summary>
        private async Task<(bool, bool, DownloadResult, Exception)> DownloadPackageAsync(PackageOperationModel packageOperation)
        {
            if (packageOperation is null)
            {
                return default;
            }

            return await Task.Run(async () =>
            {
                try
                {
                    PackageManager packageManager = WinGetFactoryHelper.CreatePackageManager();
                    IAsyncOperationWithProgress<DownloadResult, PackageDownloadProgress> downloadPackageWithProgress = packageManager.DownloadPackageAsync(packageOperation.SearchApps.CatalogPackage, packageOperation.DownloadOptions);

                    PackageOperationLock.Enter();

                    try
                    {
                        packageOperation.PackageDownloadProgress = downloadPackageWithProgress;
                        if (packageOperation.PackageOperationResultKind is PackageOperationResultKind.Cancel)
                        {
                            downloadPackageWithProgress.Cancel();
                        }
                    }
                    catch (Exception e)
                    {
                        ExceptionAsVoidMarshaller.ConvertToUnmanaged(e);
                    }
                    finally
                    {
                        PackageOperationLock.Exit();
                    }

                    // 第二部分：更新应用下载进度
                    downloadPackageWithProgress.Progress = (result, progress) => OnPackageDownloadProgress(result, progress, packageOperation);
                    return ValueTuple.Create<bool, bool, DownloadResult, Exception>(true, false, await downloadPackageWithProgress, null);
                }
                // 任务已取消
                catch (OperationCanceledException e)
                {
                    return ValueTuple.Create<bool, bool, DownloadResult, Exception>(false, true, null, e);
                }
                // 其他异常
                catch (Exception e)
                {
                    LogService.WriteLog(LoggingLevel.Error, nameof(GetStoreApp), nameof(WinGetPage), nameof(DownloadPackageAsync), 1, e);
                    return ValueTuple.Create<bool, bool, DownloadResult, Exception>(false, false, null, e);
                }
            });
        }

        /// <summary>
        /// 安装应用包
        /// </summary>
        private async Task<(bool, bool, InstallResult, Exception)> InstallPackageAsync(PackageOperationModel packageOperation)
        {
            if (packageOperation is null)
            {
                return default;
            }

            return await Task.Run(async () =>
            {
                try
                {
                    PackageManager packageManager = WinGetFactoryHelper.CreatePackageManager();
                    IAsyncOperationWithProgress<InstallResult, InstallProgress> installPackageWithProgress = packageManager.InstallPackageAsync(packageOperation.SearchApps.CatalogPackage, packageOperation.InstallOptions);

                    PackageOperationLock.Enter();

                    try
                    {
                        packageOperation.PackageInstallProgress = installPackageWithProgress;
                        if (packageOperation.PackageOperationResultKind is PackageOperationResultKind.Cancel)
                        {
                            installPackageWithProgress.Cancel();
                        }
                    }
                    catch (Exception e)
                    {
                        ExceptionAsVoidMarshaller.ConvertToUnmanaged(e);
                    }
                    finally
                    {
                        PackageOperationLock.Exit();
                    }

                    // 第二部分：更新应用安装进度
                    installPackageWithProgress.Progress = (result, progress) => OnPackageInstallProgress(result, progress, packageOperation);
                    return ValueTuple.Create<bool, bool, InstallResult, Exception>(true, false, await installPackageWithProgress, null);
                }
                // 任务已取消
                catch (OperationCanceledException e)
                {
                    return ValueTuple.Create<bool, bool, InstallResult, Exception>(false, true, null, e);
                }
                // 其他异常
                catch (Exception e)
                {
                    LogService.WriteLog(LoggingLevel.Error, nameof(GetStoreApp), nameof(WinGetPage), nameof(InstallPackageAsync), 1, e);
                    return ValueTuple.Create<bool, bool, InstallResult, Exception>(false, false, null, e);
                }
            });
        }

        /// <summary>
        /// 卸载应用包
        /// </summary>
        private async Task<(bool, bool, UninstallResult, Exception)> UninstallPackageAsync(PackageOperationModel packageOperation)
        {
            if (packageOperation is null)
            {
                return default;
            }

            return await Task.Run(async () =>
            {
                try
                {
                    PackageManager packageManager = WinGetFactoryHelper.CreatePackageManager();
                    IAsyncOperationWithProgress<UninstallResult, UninstallProgress> uninstallPackageWithProgress = packageManager.UninstallPackageAsync(packageOperation.InstalledApps.CatalogPackage, packageOperation.UninstallOptions);

                    PackageOperationLock.Enter();

                    try
                    {
                        packageOperation.PackageUninstallProgress = uninstallPackageWithProgress;
                        if (packageOperation.PackageOperationResultKind is PackageOperationResultKind.Cancel)
                        {
                            uninstallPackageWithProgress.Cancel();
                        }
                    }
                    catch (Exception e)
                    {
                        ExceptionAsVoidMarshaller.ConvertToUnmanaged(e);
                    }
                    finally
                    {
                        PackageOperationLock.Exit();
                    }

                    // 第二部分：更新应用卸载进度
                    uninstallPackageWithProgress.Progress = (result, progress) => OnPackageUninstallProgress(result, progress, packageOperation);
                    return ValueTuple.Create<bool, bool, UninstallResult, Exception>(true, false, await uninstallPackageWithProgress, null);
                }
                // 任务已取消
                catch (OperationCanceledException e)
                {
                    return ValueTuple.Create<bool, bool, UninstallResult, Exception>(false, true, null, e);
                }
                // 其他异常
                catch (Exception e)
                {
                    LogService.WriteLog(LoggingLevel.Error, nameof(GetStoreApp), nameof(WinGetPage), nameof(UninstallPackageAsync), 1, e);
                    return ValueTuple.Create<bool, bool, UninstallResult, Exception>(false, false, null, e);
                }
            });
        }

        /// <summary>
        /// 修复应用包
        /// </summary>
        private async Task<(bool, bool, RepairResult, Exception)> RepairPackageAsync(PackageOperationModel packageOperation)
        {
            if (packageOperation is null)
            {
                return default;
            }

            return await Task.Run(async () =>
            {
                try
                {
                    PackageManager packageManager = WinGetFactoryHelper.CreatePackageManager();
                    IAsyncOperationWithProgress<RepairResult, RepairProgress> repairPackageWithProgress = packageManager.RepairPackageAsync(packageOperation.SearchApps.CatalogPackage, packageOperation.RepairOptions);

                    PackageOperationLock.Enter();

                    try
                    {
                        packageOperation.PackageRepairProgress = repairPackageWithProgress;
                        if (packageOperation.PackageOperationResultKind is PackageOperationResultKind.Cancel)
                        {
                            repairPackageWithProgress.Cancel();
                        }
                    }
                    catch (Exception e)
                    {
                        ExceptionAsVoidMarshaller.ConvertToUnmanaged(e);
                    }
                    finally
                    {
                        PackageOperationLock.Exit();
                    }

                    // 第二部分：更新应用安装进度
                    repairPackageWithProgress.Progress = (result, progress) => OnPackageRepairProgress(result, progress, packageOperation);
                    return ValueTuple.Create<bool, bool, RepairResult, Exception>(true, false, await repairPackageWithProgress, null);
                }
                // 任务已取消
                catch (OperationCanceledException e)
                {
                    return ValueTuple.Create<bool, bool, RepairResult, Exception>(false, true, null, e);
                }
                // 其他异常
                catch (Exception e)
                {
                    LogService.WriteLog(LoggingLevel.Error, nameof(GetStoreApp), nameof(WinGetPage), nameof(RepairPackageAsync), 1, e);
                    return ValueTuple.Create<bool, bool, RepairResult, Exception>(false, false, null, e);
                }
            });
        }

        /// <summary>
        /// 更新应用包
        /// </summary>
        private async Task<(bool, bool, InstallResult, Exception)> UpgradePackageAsync(PackageOperationModel packageOperation)
        {
            if (packageOperation is null)
            {
                return default;
            }

            return await Task.Run(async () =>
            {
                try
                {
                    PackageManager packageManager = WinGetFactoryHelper.CreatePackageManager();
                    IAsyncOperationWithProgress<InstallResult, InstallProgress> upgradePackageWithProgress = packageManager.UpgradePackageAsync(packageOperation.UpgradableApps.CatalogPackage, packageOperation.InstallOptions);

                    PackageOperationLock.Enter();

                    try
                    {
                        packageOperation.PackageInstallProgress = upgradePackageWithProgress;
                        if (packageOperation.PackageOperationResultKind is PackageOperationResultKind.Cancel)
                        {
                            upgradePackageWithProgress.Cancel();
                        }
                    }
                    catch (Exception e)
                    {
                        ExceptionAsVoidMarshaller.ConvertToUnmanaged(e);
                    }
                    finally
                    {
                        PackageOperationLock.Exit();
                    }

                    // 第二部分：更新应用安装进度
                    upgradePackageWithProgress.Progress = (result, progress) => OnPackageInstallProgress(result, progress, packageOperation);
                    return ValueTuple.Create<bool, bool, InstallResult, Exception>(true, false, await upgradePackageWithProgress, null);
                }
                // 任务已取消
                catch (OperationCanceledException e)
                {
                    return ValueTuple.Create<bool, bool, InstallResult, Exception>(false, true, null, e);
                }
                // 其他异常
                catch (Exception e)
                {
                    LogService.WriteLog(LoggingLevel.Error, nameof(GetStoreApp), nameof(WinGetPage), nameof(UpgradePackageAsync), 1, e);
                    return ValueTuple.Create<bool, bool, InstallResult, Exception>(false, false, null, e);
                }
            });
        }

        private string FormatFailure(string title, string reasonFormat, string detailFormat, string codeFormat, string reason, Exception error)
        {
            // WinGet 可能只返回业务错误码而没有扩展异常。保留业务失败原因，
            // 异常对象存在时才读取 HRESULT，缺少详情时仍能正常生成提示。
            string description = string.IsNullOrEmpty(error?.Message) ? string.Format(reasonFormat, reason) : string.Format(detailFormat, reason, error.Message);
            string code = error is null ? NotAvailableString : string.Format(codeFormat, $"0x{error.HResult:X8}");
            return string.Join(Environment.NewLine, title, description, code);
        }

        private string GetDownloadFailure(DownloadResult outcome, Exception exception)
        {
            string reason = outcome?.Status switch
            {
                DownloadResultStatus.BlockedByPolicy => WinGetPackageDownloadBlockedByPolicyString,
                DownloadResultStatus.CatalogError => WinGetPackageDownloadCatalogErrorString,
                DownloadResultStatus.InternalError => WinGetPackageDownloadInternalErrorString,
                DownloadResultStatus.InvalidOptions => WinGetPackageDownloadInvalidOptionsString,
                DownloadResultStatus.DownloadError => WinGetPackageDownloadErrorString,
                DownloadResultStatus.ManifestError => WinGetPackageDownloadManifestErrorString,
                DownloadResultStatus.NoApplicableInstallers => WinGetPackageDownloadNoApplicableInstallersString,
                DownloadResultStatus.PackageAgreementsNotAccepted => WinGetPackageDownloadAgreementsNotAcceptedString,
                _ => WinGetPackageDownloadOtherErrorString
            };
            return FormatFailure(PackageDownloadFailedContent1String, PackageDownloadFailedContent2String, PackageDownloadFailedContent3String, PackageDownloadFailedContent4String, reason, outcome?.ExtendedErrorCode ?? exception);
        }

        private string GetInstallFailure(InstallResult outcome, Exception exception)
        {
            string reason = outcome?.Status switch
            {
                InstallResultStatus.BlockedByPolicy => WinGetPackageInstallBlockedByPolicyString,
                InstallResultStatus.CatalogError => WinGetPackageInstallCatalogErrorString,
                InstallResultStatus.InternalError => WinGetPackageInstallInternalErrorString,
                InstallResultStatus.InvalidOptions => WinGetPackageInstallInvalidOptionsString,
                InstallResultStatus.DownloadError => WinGetPackageInstallDownloadErrorString,
                InstallResultStatus.InstallError => WinGetPackageInstallErrorString,
                InstallResultStatus.ManifestError => WinGetPackageInstallManifestErrorString,
                InstallResultStatus.NoApplicableInstallers => WinGetPackageInstallNoApplicableInstallersString,
                InstallResultStatus.PackageAgreementsNotAccepted => WinGetPackageInstallAgreementsNotAcceptedString,
                _ => WinGetPackageInstallOtherErrorString
            };
            return FormatFailure(PackageInstallFailedContent1String, PackageInstallFailedContent2String, PackageInstallFailedContent3String, PackageInstallFailedContent4String, reason, outcome?.ExtendedErrorCode ?? exception);
        }

        private string GetUninstallFailure(UninstallResult outcome, Exception exception)
        {
            string reason = outcome?.Status switch
            {
                UninstallResultStatus.BlockedByPolicy => WinGetPackageUninstallBlockedByPolicyString,
                UninstallResultStatus.CatalogError => WinGetPackageUninstallCatalogErrorString,
                UninstallResultStatus.InternalError => WinGetPackageUninstallInternalErrorString,
                UninstallResultStatus.InvalidOptions => WinGetPackageUninstallInvalidOptionsString,
                UninstallResultStatus.UninstallError => WinGetPackageUninstallErrorString,
                UninstallResultStatus.ManifestError => WinGetPackageUninstallManifestErrorString,
                _ => WinGetPackageUninstallOtherErrorString
            };
            return FormatFailure(PackageUninstallFailedContent1String, PackageUninstallFailedContent2String, PackageUninstallFailedContent3String, PackageUninstallFailedContent4String, reason, outcome?.ExtendedErrorCode ?? exception);
        }

        private string GetRepairFailure(RepairResult outcome, Exception exception)
        {
            string reason = outcome?.Status switch
            {
                RepairResultStatus.BlockedByPolicy => WinGetPackageRepairBlockedByPolicyString,
                RepairResultStatus.CatalogError => WinGetPackageRepairCatalogErrorString,
                RepairResultStatus.InternalError => WinGetPackageRepairInternalErrorString,
                RepairResultStatus.InvalidOptions => WinGetPackageRepairInvalidOptionsString,
                RepairResultStatus.RepairError => WinGetPackageRepairErrorString,
                RepairResultStatus.ManifestError => WinGetPackageRepairManifestErrorString,
                RepairResultStatus.NoApplicableRepairer => WinGetPackageRepairNoApplicableRepairerString,
                RepairResultStatus.PackageAgreementsNotAccepted => WinGetPackageRepairAgreementsNotAcceptedString,
                _ => WinGetPackageRepairOtherErrorString
            };
            return FormatFailure(PackageRepairFailedContent1String, PackageRepairFailedContent2String, PackageRepairFailedContent3String, PackageRepairFailedContent4String, reason, outcome?.ExtendedErrorCode ?? exception);
        }

        private string GetUpgradeFailure(InstallResult outcome, Exception exception)
        {
            string reason = outcome?.Status switch
            {
                InstallResultStatus.BlockedByPolicy => WinGetPackageUpgradeBlockedByPolicyString,
                InstallResultStatus.CatalogError => WinGetPackageUpgradeCatalogErrorString,
                InstallResultStatus.InternalError => WinGetPackageUpgradeInternalErrorString,
                InstallResultStatus.InvalidOptions => WinGetPackageUpgradeInvalidOptionsString,
                InstallResultStatus.DownloadError => WinGetPackageUpgradeDownloadErrorString,
                InstallResultStatus.InstallError => WinGetPackageUpgradeErrorString,
                InstallResultStatus.ManifestError => WinGetPackageUpgradeManifestErrorString,
                InstallResultStatus.NoApplicableInstallers => WinGetPackageUpgradeNoApplicableInstallersString,
                InstallResultStatus.NoApplicableUpgrade => WinGetPackageUpgradeNoApplicableUpgradeString,
                InstallResultStatus.PackageAgreementsNotAccepted => WinGetPackageUpgradeAgreementsNotAcceptedString,
                _ => WinGetPackageUpgradeOtherErrorString
            };
            return FormatFailure(PackageUpgradeFailedContent1String, PackageUpgradeFailedContent2String, PackageUpgradeFailedContent3String, PackageUpgradeFailedContent4String, reason, outcome?.ExtendedErrorCode ?? exception);
        }

        /// <summary>
        /// 重启设备
        /// </summary>
        private async Task RestartPCAsync()
        {
            await Task.Run(() =>
            {
                ShutdownHelper.Restart(RestartPCString, TimeSpan.FromSeconds(120));
            });
        }

        /// <summary>
        /// 页面向前导航
        /// </summary>
        private void NavigateTo(Type navigationPageType, object parameter = null, bool? slideDirection = null)
        {
            try
            {
                WinGetFrame.ContentTransitions = slideDirection.HasValue ? slideDirection.Value ? RightSlideNavigationTransitionCollection : LeftSlideNavigationTransitionCollection : SuppressNavigationTransitionCollection;

                // 导航到该项目对应的页面
                WinGetFrame.Navigate(navigationPageType, parameter);
            }
            catch (Exception e)
            {
                LogService.WriteLog(LoggingLevel.Error, nameof(GetStoreApp), nameof(WinGetPage), nameof(NavigateTo), 1, e);
            }
        }

        /// <summary>
        /// 获取当前导航到的页
        /// </summary>
        private Type GetCurrentPageType()
        {
            return WinGetFrame.CurrentSourcePageType;
        }

        /// <summary>
        /// 添加并检测任务是否已经存在，不存在则添加任务
        /// </summary>
        private bool TryAddPackageOperation(PackageOperationModel operation)
        {
            lock (PackageOperationLock)
            {
                for (int i = PackageOperationCollection.Count - 1; i >= 0; i--)
                {
                    PackageOperationModel item = PackageOperationCollection[i];
                    // 同一应用可以执行不同操作，也可能同时涉及多个版本。只有操作、应用和版本均匹配
                    // 才算同一任务。仍在运行时拒绝重复提交，已结束时允许用本次重试替换旧记录。
                    if (item.PackageOperationKind != operation.PackageOperationKind ||
                        !string.Equals(item.AppID, operation.AppID, StringComparison.OrdinalIgnoreCase) ||
                        !string.Equals(item.AppVersion, operation.AppVersion, StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }
                    if (!IsFinished(item))
                    {
                        return false;
                    }
                    PackageOperationCollection.RemoveAt(i);
                }
                PackageOperationCollection.Add(operation);
                return true;
            }
        }

        internal static bool IsFinished(PackageOperationModel packageOperationItem)
        {
            // 失败记录本身已是终态。正常记录还需读取对应操作的进度字段，安装和升级共用同一字段。
            return packageOperationItem.PackageOperationResultKind is PackageOperationResultKind.Failed || (packageOperationItem.PackageOperationKind switch
            {
                PackageOperationKind.Download => packageOperationItem.PackageDownloadProgressState is PackageDownloadProgressState.Finished,
                PackageOperationKind.Install or PackageOperationKind.Upgrade => packageOperationItem.PackageInstallProgressState is PackageInstallProgressState.Finished,
                PackageOperationKind.Uninstall => packageOperationItem.PackageUninstallProgressState is PackageUninstallProgressState.Finished,
                PackageOperationKind.Repair => packageOperationItem.PackageRepairProgressState is PackageRepairProgressState.Finished,
                _ => false
            });
        }

        /// <summary>
        /// 显示所有任务都已经操作完成通知
        /// </summary>
        private void ShowTaskCompletedNotification()
        {
            bool taskCompleted = true;
            PackageOperationLock.Enter();

            try
            {
                foreach (PackageOperationModel packageOperationItem in PackageOperationCollection)
                {
                    if (!IsFinished(packageOperationItem))
                    {
                        taskCompleted = false;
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
                PackageOperationLock.Exit();
            }

            if (taskCompleted)
            {
                Task.Run(() =>
                {
                    // 显示 WinGet 应用操作完成通知
                    AppNotificationBuilder appNotificationBuilder = new();
                    appNotificationBuilder.AddArgument("action", "OpenApp");
                    appNotificationBuilder.AddText(WinGetPackageOperationCompletedString);
                    ToastNotificationService.Show(appNotificationBuilder.BuildNotification());
                });
            }
        }

        /// <summary>
        /// 检查 WinGet 程序包浮出面板状态
        /// </summary>
        private Visibility CheckWinGetPaneKindVisibility(WinGetPaneKind winGetPaneKind, WinGetPaneKind comparedWinGetPaneKind)
        {
            return Equals(winGetPaneKind, comparedWinGetPaneKind) ? Visibility.Visible : Visibility.Collapsed;
        }

        #endregion 第七部分：数据操作与业务逻辑
    }
}
