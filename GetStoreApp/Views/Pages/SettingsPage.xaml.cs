using GetStoreApp.Extensions.DataType.Enums;
using GetStoreApp.Services.Root;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Documents;
using Microsoft.UI.Xaml.Navigation;
using System;
using System.Collections.ObjectModel;
using System.Runtime.InteropServices.Marshalling;
using System.Threading.Tasks;
using Windows.Foundation.Diagnostics;
using Windows.System;
using Windows.UI.Text;
using WinRT;

// 抑制 CA1822，IDE0060 警告
#pragma warning disable CA1822,IDE0060

namespace GetStoreApp.Views.Pages
{
    /// <summary>
    /// 设置页面
    /// </summary>
    internal sealed partial class SettingsPage : Page
    {
        #region 第一部分：常量、资源与状态字段

        private readonly string SettingsString = ResourceService.GetLocalized("Settings/Settings");
        private readonly string PackageVolumeConfigurationString = ResourceService.GetLocalized("Settings/PackageVolumeConfiguration");
        private readonly string WinGetSourceConfigurationString = ResourceService.GetLocalized("Settings/WinGetSourceConfiguration");

        #endregion 第一部分：常量、资源与状态字段

        #region 第二部分：属性、集合与事件

        internal ReadOnlyCollection<Type> PageCollection { get; } = [typeof(SettingsItemPage), typeof(SettingsWinGetSourcePage), typeof(SettingsPackageVolumePage)];

        internal ObservableCollection<ContentLinkInfo> BreadcrumbBarCollection { get; } = [];

        #endregion 第二部分：属性、集合与事件

        #region 第三部分：构造函数

        internal SettingsPage()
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
            SettingsFrame.ContentTransitions = SuppressNavigationTransitionCollection;

            if (args.Parameter is AppNaviagtionArgs.WinGetDataSource)
            {
                // 导航到 WinGet 数据源配置页面
                if (!Equals(GetCurrentPageType(), PageCollection[1]))
                {
                    NavigateTo(PageCollection[1]);
                }
            }
            else if (args.Parameter is AppNaviagtionArgs.PackageVolume)
            {
                // 导航到应用包存储卷配置页面
                if (!Equals(GetCurrentPageType(), PageCollection[2]))
                {
                    NavigateTo(PageCollection[2]);
                }
            }
            else if (args.Parameter is AppNaviagtionArgs.Download)
            {
                if (!Equals(GetCurrentPageType(), PageCollection[0]))
                {
                    NavigateTo(PageCollection[0], args.Parameter);
                }
                else if (GetFrameContent() is SettingsItemPage itemPage && !Equals(itemPage.GetCurrentPageType(), itemPage.PageCollection[3]))
                {
                    if (itemPage.IsLoaded)
                    {
                        int currentIndex = -1;
                        for (int i = 0; i < itemPage.PageCollection.Count; i++)
                        {
                            if (Equals(itemPage.PageCollection[i], itemPage.GetCurrentPageType()))
                            {
                                currentIndex = i;
                                break;
                            }
                        }
                        itemPage.NavigateTo(itemPage.PageCollection[3], null, 3 > currentIndex);
                    }
                    else
                    {
                        itemPage.SetNavigateContent(true, itemPage.PageCollection[3]);
                    }
                }
            }
            else if (args.Parameter is AppNaviagtionArgs.AppInstall)
            {
                if (!Equals(GetCurrentPageType(), PageCollection[0]))
                {
                    NavigateTo(PageCollection[0], args.Parameter);
                }
                else if (GetFrameContent() is SettingsItemPage itemPage && !Equals(itemPage.GetCurrentPageType(), itemPage.PageCollection[4]))
                {
                    if (itemPage.IsLoaded)
                    {
                        int currentIndex = -1;
                        for (int i = 0; i < itemPage.PageCollection.Count; i++)
                        {
                            if (Equals(itemPage.PageCollection[i], itemPage.GetCurrentPageType()))
                            {
                                currentIndex = i;
                                break;
                            }
                        }
                        itemPage.NavigateTo(itemPage.PageCollection[4], null, 4 > currentIndex);
                    }
                    else
                    {
                        itemPage.SetNavigateContent(true, itemPage.PageCollection[4]);
                    }
                }
            }
            else
            {
                // 第一次导航
                if (GetCurrentPageType() is null)
                {
                    NavigateTo(PageCollection[0]);
                }
            }

            if (GetFrameContent() is SettingsItemPage settingsItemPage)
            {
                settingsItemPage.ResetFrameTransition();
            }
        }

        #endregion 第四部分：父类虚方法重写

        #region 第五部分：挂载事件处理

        /// <summary>
        /// 单击痕迹栏条目时发生的事件
        /// </summary>
        [DynamicWindowsRuntimeCast(typeof(ContentLinkInfo))]
        private void OnItemClicked(BreadcrumbBar sender, BreadcrumbBarItemClickedEventArgs args)
        {
            if (args.Item is ContentLinkInfo breadcrumbBarItem && BreadcrumbBarCollection.Count is 2 && string.Equals(breadcrumbBarItem.SecondaryText, BreadcrumbBarCollection[0].SecondaryText))
            {
                NavigateTo(PageCollection[0], null, false);
            }
        }

        /// <summary>
        /// 导航完成后发生
        /// </summary>
        private void OnNavigated(object sender, NavigationEventArgs args)
        {
            if (BreadcrumbBarCollection.Count is 0)
            {
                if (Equals(GetCurrentPageType(), PageCollection[0]))
                {
                    BreadcrumbBarCollection.Add(new()
                    {
                        DisplayText = SettingsString,
                        SecondaryText = "Settings"
                    });
                }
                else if (Equals(GetCurrentPageType(), PageCollection[1]))
                {
                    BreadcrumbBarCollection.Add(new()
                    {
                        DisplayText = SettingsString,
                        SecondaryText = "Settings"
                    });
                    BreadcrumbBarCollection.Add(new()
                    {
                        DisplayText = WinGetSourceConfigurationString,
                        SecondaryText = "WinGetSourceConfiguration"
                    });
                }
                else if (Equals(GetCurrentPageType(), PageCollection[2]))
                {
                    BreadcrumbBarCollection.Add(new()
                    {
                        DisplayText = SettingsString,
                        SecondaryText = "Settings"
                    });
                    BreadcrumbBarCollection.Add(new()
                    {
                        DisplayText = PackageVolumeConfigurationString,
                        SecondaryText = "PackageVolumeConfiguration"
                    });
                }
            }

            if (BreadcrumbBarCollection.Count is 1 && Equals(GetCurrentPageType(), PageCollection[1]))
            {
                BreadcrumbBarCollection.Add(new()
                {
                    DisplayText = WinGetSourceConfigurationString,
                    SecondaryText = "WinGetSourceConfiguration"
                });
            }
            else if (BreadcrumbBarCollection.Count is 1 && Equals(GetCurrentPageType(), PageCollection[2]))
            {
                BreadcrumbBarCollection.Add(new()
                {
                    DisplayText = PackageVolumeConfigurationString,
                    SecondaryText = "PackageVolumeConfiguration"
                });
            }
            else if (BreadcrumbBarCollection.Count is 2 && Equals(GetCurrentPageType(), PageCollection[0]))
            {
                BreadcrumbBarCollection.RemoveAt(1);
            }
            // 子页切换只会改变当前页面的面包屑，外层 Frame 不一定触发导航事件。
            // 更新完面包屑后主动刷新标题栏，确保直接打开子页时也能返回。
            GetStoreApp.Views.Windows.MainWindow.Current?.RefreshBackButton();
        }

        /// <summary>
        /// 导航失败后发生的事件
        /// </summary>
        private void OnNavigationFailed(object sender, NavigationFailedEventArgs args)
        {
            args.Handled = true;
            LogService.WriteLog(LoggingLevel.Error, nameof(GetStoreApp), nameof(SettingsPage), nameof(OnNavigationFailed), 1, args.Exception);
        }

        /// <summary>
        /// 关闭使用说明浮出栏
        /// </summary>
        private void OnCloseClicked(object sender, RoutedEventArgs args)
        {
            if (SettingsSplitView.IsPaneOpen)
            {
                SettingsSplitView.IsPaneOpen = false;
            }
        }

        /// <summary>
        /// 应用设置
        /// </summary>
        private void OnAppSettingsClicked(Hyperlink sender, HyperlinkClickEventArgs args)
        {
            SettingsSplitView.IsPaneOpen = false;
            OpenAppSettings();
        }

        /// <summary>
        /// 了解加密包
        /// </summary>
        private void OnLearnEncryptedPackageClicked(Hyperlink sender, HyperlinkClickEventArgs args)
        {
            SettingsSplitView.IsPaneOpen = false;
        }

        /// <summary>
        /// 了解包块映射文件
        /// </summary>
        private void OnLearnBlockMapClicked(Hyperlink sender, HyperlinkClickEventArgs args)
        {
            SettingsSplitView.IsPaneOpen = false;
        }

        /// <summary>
        /// 了解 WinGet 配置选项
        /// </summary>
        private void OnLearnWinGetConfigClicked(Hyperlink sender, HyperlinkClickEventArgs args)
        {
            SettingsSplitView.IsPaneOpen = false;
        }

        /// <summary>
        /// 了解传递优化
        /// </summary>
        private void OnLearnDeliveryOptimizationClicked(Hyperlink sender, HyperlinkClickEventArgs args)
        {
            SettingsSplitView.IsPaneOpen = false;
        }

        /// <summary>
        /// 了解后台智能传输服务
        /// </summary>
        private void OnLearnBitsClicked(Hyperlink sender, HyperlinkClickEventArgs args)
        {
            SettingsSplitView.IsPaneOpen = false;
        }

        /// <summary>
        /// 疑难解答
        /// </summary>
        private void OnTroubleShootClicked(Hyperlink sender, HyperlinkClickEventArgs args)
        {
            SettingsSplitView.IsPaneOpen = false;
            OpenTroubleShoot();
        }

        #endregion 第五部分：挂载事件处理

        #region 第五部分：数据操作与业务逻辑

        /// <summary>
        /// 页面向前导航
        /// </summary>
        internal void NavigateTo(Type navigationPageType, object parameter = null, bool? slideDirection = null)
        {
            try
            {
                SettingsFrame.ContentTransitions = slideDirection.HasValue ? slideDirection.Value ? RightSlideNavigationTransitionCollection : LeftSlideNavigationTransitionCollection : SuppressNavigationTransitionCollection;

                // 导航到该项目对应的页面
                SettingsFrame.Navigate(navigationPageType, parameter);
            }
            catch (Exception e)
            {
                LogService.WriteLog(LoggingLevel.Error, nameof(GetStoreApp), nameof(SettingsPage), nameof(NavigateTo), 1, e);
            }
        }

        /// <summary>
        /// 获取当前导航到的页
        /// </summary>
        internal Type GetCurrentPageType()
        {
            return SettingsFrame.CurrentSourcePageType;
        }

        /// <summary>
        /// 获取当前导航控件内容对应的页面
        /// </summary>
        internal object GetFrameContent()
        {
            return SettingsFrame.Content;
        }

        /// <summary>
        /// 显示设置说明
        /// </summary>
        internal async Task ShowSettingsInstructionAsync(bool needWait)
        {
            if (!SettingsSplitView.IsPaneOpen)
            {
                if (needWait)
                {
                    await Task.Delay(300);
                }
                SettingsSplitView.IsPaneOpen = true;
            }
        }

        /// <summary>
        /// 打开应用设置
        /// </summary>
        private void OpenAppSettings()
        {
            Task.Run(async () =>
            {
                try
                {
                    await Launcher.LaunchUriAsync(new("ms-settings:appsfeatures-app"));
                }
                catch (Exception e)
                {
                    ExceptionAsVoidMarshaller.ConvertToUnmanaged(e);
                }
            });
        }

        /// <summary>
        /// 打开疑难解答
        /// </summary>
        private void OpenTroubleShoot()
        {
            Task.Run(async () =>
            {
                try
                {
                    await Launcher.LaunchUriAsync(new("ms-settings:troubleshoot"));
                }
                catch (Exception e)
                {
                    ExceptionAsVoidMarshaller.ConvertToUnmanaged(e);
                }
            });
        }

        #endregion 第五部分：数据操作与业务逻辑
    }
}
