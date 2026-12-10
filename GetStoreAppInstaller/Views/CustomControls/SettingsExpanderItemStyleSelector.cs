using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace GetStoreAppInstaller.Views.CustomControls
{
    /// <summary>
    /// StyleSelector used by SettingsExpander to choose the proper SettingsCard container style (clickable or not)
    /// </summary>
    internal partial class SettingsExpanderItemStyleSelector : StyleSelector
    {
        /// <summary>
        /// Gets or sets the default Style
        /// </summary>
        public Style DefaultStyle { get; set; }

        /// <summary>
        /// Gets or sets the Style when clickable
        /// </summary>
        public Style ClickableStyle { get; set; }

        /// <summary>
        /// Initializes a new instance of the SettingsExpanderItemStyleSelector class
        /// </summary>
        internal SettingsExpanderItemStyleSelector()
        {
        }

        protected override Style SelectStyleCore(object item, DependencyObject container)
        {
            return container is SettingsCard card && card.IsClickEnabled ? ClickableStyle : DefaultStyle;
        }
    }
}