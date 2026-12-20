using System.Runtime.InteropServices;

// 抑制 CA1401 警告
#pragma warning disable CA1401

namespace GetStoreApp.WindowsAPI.PInvoke.Kernel32
{
    /// <summary>
    /// Kernel32.dll 函数库
    /// </summary>
    internal static partial class Kernel32Library
    {
        private const string Kernel32 = "kernel32.dll";

        /// <summary>
        /// 枚举由两个字母组成的国际标准化组织 (ISO) 3166-1 代码或数字联合国 (联合国) 系列 M，编号 49 (M.49) 操作系统上可用的地理位置代码。
        /// </summary>
        /// <param name="geoClass">要枚举其可用的双字母 ISO 3166-1 或数字 UN M.49 代码的地理位置类。</param>
        /// <param name="geoEnumProc">指向应用程序定义的回调函数 Geo_EnumNameProc的指针。 EnumSystemGeoNames 函数针对操作系统上可用的地理位置的每个双字母 ISO 3166-1 或数字 UN M.49 代码调用此回调函数，直到回调函数返回 FALSE。</param>
        /// <param name="data">要传递给 genEnumProc 参数指定的回调函数的应用程序特定信息。</param>
        /// <returns>如果成功，则返回非零值，否则返回 0。</returns>
        [LibraryImport(Kernel32, EntryPoint = "EnumSystemGeoNames", SetLastError = false), PreserveSig]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static partial bool EnumSystemGeoNames(SYSGEOCLASS geoClass, GEO_ENUMNAMEPROC geoEnumProc, nint data);

        /// <summary>
        /// 检索当前进程的伪句柄。
        /// </summary>
        /// <returns>返回值是当前进程的伪句柄。</returns>
        [LibraryImport(Kernel32, EntryPoint = "GetCurrentProcess", SetLastError = false), PreserveSig]
        internal static partial nint GetCurrentProcess();

        /// <summary>
        /// 检索调用线程的线程标识符。
        /// </summary>
        /// <returns>返回值是调用线程的线程标识符。</returns>
        [LibraryImport(Kernel32, EntryPoint = "GetCurrentThreadId", SetLastError = false), PreserveSig]
        internal static partial uint GetCurrentThreadId();
    }
}
