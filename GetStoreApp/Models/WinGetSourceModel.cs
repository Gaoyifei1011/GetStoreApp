using GetStoreApp.Extensions.DataType.Classes;
using System.Collections.ObjectModel;
using System.ComponentModel;

namespace GetStoreApp.Models
{
    /// <summary>
    /// WinGet 数据源模型
    /// </summary>
    public sealed partial class WinGetSourceModel : INotifyPropertyChanged
    {
        public bool IsOperating
        {
            get;

            set
            {
                if (!Equals(field, value))
                {
                    field = value;
                    PropertyChanged?.Invoke(this, new(nameof(IsOperating)));
                }
            }
        }

        /// <summary>
        /// 数据源信息
        /// </summary>
        public PackageCatalogInformation PackageCatalogInformation { get; set; }

        /// <summary>
        /// 数据源名称
        /// </summary>
        public string Name { get; set; }

        /// <summary>
        /// 数据源参数
        /// </summary>
        public string Arguments { get; set; }

        /// <summary>
        /// WinGet 数据源信息数据集合
        /// </summary>
        public ObservableCollection<WinGetSourceInfoModel> WinGetSourceInfoCollection { get; } = [];

        /// <summary>
        /// 是否是内置源
        /// </summary>
        public bool IsInternal { get; set; }

        public event PropertyChangedEventHandler PropertyChanged;
    }
}
