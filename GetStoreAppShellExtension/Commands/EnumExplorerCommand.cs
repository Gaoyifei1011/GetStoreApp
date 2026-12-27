using GetStoreAppShellExtension.WindowsAPI.ComTypes;
using System.Runtime.InteropServices.Marshalling;

namespace GetStoreAppShellExtension.Commands
{
    /// <summary>
    /// 命令栏的命令枚举接口实现类
    /// </summary>
    [GeneratedComClass]
    internal sealed partial class EnumExplorerCommand(IExplorerCommand[] explorerCommands) : IEnumExplorerCommand
    {
        private readonly IExplorerCommand[] subExplorerCommandArray = explorerCommands is null ? [] : explorerCommands;
        private int index;

        /// <summary>
        /// 复制当前枚举位置。
        /// </summary>
        public int Clone(out IEnumExplorerCommand ppenum)
        {
            // 克隆时共享命令数组并复制当前索引。两个枚举器之后各自前进，互不改变对方的位置。
            EnumExplorerCommand enumExplorerCommand = new(subExplorerCommandArray)
            {
                index = index
            };
            ppenum = enumExplorerCommand;
            return 0;
        }

        /// <summary>
        /// 检索指定数量的直接跟随当前元素的元素。
        /// </summary>
        public int Next(uint celt, IExplorerCommand[] pUICommand, out uint pceltFetched)
        {
            pceltFetched = 0;

            // 请求零项时无需写入缓冲区。其余请求先检查容量，失败时保持游标和已取数量不变。
            if (celt > 0 && (pUICommand is null || celt > pUICommand.Length))
            {
                return unchecked((int)0x80070057);
            }

            int start = index;
            for (int i = 0; i < celt && index < subExplorerCommandArray.Length; i++)
            {
                pUICommand[i] = subExplorerCommandArray[index];
                index++;
            }
            // 用游标的实际增量报告取出的数量。到达末尾而未取满时，已写入的项仍有效，返回 S_FALSE。
            pceltFetched = (uint)(index - start);
            return celt == index - start ? 0 : 1;
        }

        /// <summary>
        /// 将枚举重置为 0。
        /// </summary>
        public int Reset()
        {
            index = 0;
            return 0;
        }

        /// <summary>
        /// 跳过指定数量的命令。
        /// </summary>
        public int Skip(uint celt)
        {
            // 先限制到剩余项数再推进游标，避免超大请求转换成有符号整数后溢出或越界。
            uint remaining = (uint)(subExplorerCommandArray.Length - index);
            uint skipped = celt > remaining ? remaining : celt;
            index += (int)skipped;
            return skipped == celt ? 0 : 1;
        }
    }
}
