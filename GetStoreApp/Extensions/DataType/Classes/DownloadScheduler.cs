using GetStoreApp.Extensions.DataType.Enums;

namespace GetStoreApp.Extensions.DataType.Classes
{
    /// <summary>
    /// 下载调度服务数据
    /// </summary>
    internal sealed class DownloadScheduler
    {
        /// <summary>
        /// 任务下载时创建的下载唯一标识符
        /// </summary>
        internal string DownloadKey { get; set; }

        /// <summary>
        /// 任务下载时创建下载 ID
        /// </summary>
        internal string DownloadID { get; set; }

        /// <summary>
        /// 下载文件名称
        /// </summary>
        internal string FileName { get; set; }

        /// <summary>
        /// 文件下载保存的路径
        /// </summary>
        internal string FilePath { get; set; }

        /// <summary>
        /// 文件下载状态
        /// </summary>
        internal DownloadProgressState DownloadProgressState { get; set; }

        /// <summary>
        /// 已下载完成的大小
        /// </summary>
        internal double CompletedSize { get; set; }

        /// <summary>
        /// 文件总大小
        /// </summary>
        internal double TotalSize { get; set; }

        /// <summary>
        /// 文件下载速度
        /// </summary>
        internal double DownloadSpeed { get; set; }

        /// <summary>
        /// 上次采样时 Stopwatch 的时间戳，与当时的 CompletedSize 配对使用。
        /// 回调间隔可能不同，计算速度时需先换算成秒，暂停或恢复时要更新采样起点。
        /// </summary>
        internal long LastProgressTimestamp { get; set; }
    }
}
