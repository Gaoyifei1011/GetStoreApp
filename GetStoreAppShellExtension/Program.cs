using GetStoreAppShellExtension.Commands;
using GetStoreAppShellExtension.Services.Root;
using GetStoreAppShellExtension.Services.Settings;
using System;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;
using WinRT;

namespace GetStoreAppShellExtension
{
    /// <summary>
    /// 获取商店应用 右键菜单扩展
    /// </summary>
    internal class Program
    {
        internal static StrategyBasedComWrappers StrategyBasedComWrappers { get; } = new();

        /// <summary>
        /// 从 DLL 对象处理程序或对象应用程序中检索类对象。
        /// </summary>
        /// <param name="clsid">将关联正确数据和代码的 CLSID。</param>
        /// <param name="riid">对调用方用于与类对象通信的接口标识符的引用。 通常，IID_IClassFactory (OLE 标头中将其定义为 IClassFactory) 的接口标识符。</param>
        /// <param name="ppv">接收 riid 中请求的接口指针的指针变量的地址。 成功返回后，*ppv 包含请求的接口指针。 如果发生错误，接口指针为 NULL。</param>
        /// <returns>此函数可以返回标准返回值E_INVALIDARG、E_OUTOFMEMORY和E_UNEXPECTED，以及以下值。</returns>
        [UnmanagedCallersOnly(EntryPoint = "DllGetClassObject")]
        internal static unsafe int DllGetClassObject(Guid* clsid, Guid* riid, nint* ppv)
        {
            if (ppv == null)
            {
                return unchecked((int)0x80004003);
            }
            // 导出函数接收原生指针。先确认输出地址有效并清空它，确保失败时不会留下无效接口地址。
            *ppv = nint.Zero;
            if (clsid == null || riid == null)
            {
                return unchecked((int)0x80070057);
            }
            if (*clsid != typeof(RootExplorerCommand).GUID)
            {
                return unchecked((int)0x80040111);
            }

            try
            {
                ComWrappersSupport.InitializeComWrappers();
                AppInstallService.InitializeAppInstall();
                LanguageService.InitializeLanguage();
                ResourceService.InitializeResource(LanguageService.DefaultAppLanguage, LanguageService.AppLanguage);

                ShellMenuClassFactory factory = new();
                nint unknown = StrategyBasedComWrappers.GetOrCreateComInterfaceForObject(factory, CreateComInterfaceFlags.None);
                try
                {
                    // 按调用方传入的 IID 查询工厂接口。成功时调用方持有独立引用，
                    // 因此无论查询结果如何，都要在 finally 中释放临时的 IUnknown 引用。
                    return Marshal.QueryInterface(unknown, in *riid, out *ppv);
                }
                finally
                {
                    Marshal.Release(unknown);
                }
            }
            catch (Exception e)
            {
                return Marshal.GetHRForException(e);
            }
        }
    }
}