using GetStoreAppShellExtension.Commands;
using GetStoreAppShellExtension.WindowsAPI.ComTypes;
using System;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;

namespace GetStoreAppShellExtension
{
    /// <summary>
    /// 允许创建对象的类
    /// </summary>
    [GeneratedComClass]
    internal sealed partial class ShellMenuClassFactory : IClassFactory
    {
        private readonly IExplorerCommand rootExplorerCommand = new RootExplorerCommand();

        public int CreateInstance(nint pUnkOuter, in Guid riid, out nint ppvObject)
        {
            if (pUnkOuter != nint.Zero)
            {
                ppvObject = nint.Zero;
                return unchecked((int)0x80040110);
            }

            // 调用方请求的接口由 riid 决定。先取得临时 IUnknown，再查询目标接口，
            // 调用方持有查询得到的引用，当前方法负责释放临时引用。
            nint unknown = Program.StrategyBasedComWrappers.GetOrCreateComInterfaceForObject(rootExplorerCommand, CreateComInterfaceFlags.None);
            try
            {
                return Marshal.QueryInterface(unknown, in riid, out ppvObject);
            }
            finally
            {
                Marshal.Release(unknown);
            }
        }

        public int LockServer(bool fLock)
        {
            return 0;
        }
    }
}
