using Microsoft.UI.Xaml;
using System.Collections.Generic;
using WinRT;

namespace GetStoreAppInstaller.Views.CustomControls
{
    /// <summary>
    /// Helper class for setting a ResourceDictionary on a Style
    /// </summary>
    /// <remarks>
    /// Adapted from https://github.com/rudyhuyn/XamlPlus
    /// </remarks>
    internal static partial class StyleExtensions
    {
        // Used to distinct normal ResourceDictionary and the one we add
        private sealed partial class StyleExtensionResourceDictionary : ResourceDictionary
        {
        }

        /// <summary>
        /// Get a ResourceDictionary from a Style
        /// </summary>
        [DynamicWindowsRuntimeCast(typeof(ResourceDictionary))]
        internal static ResourceDictionary GetResources(Style obj)
        {
            return (ResourceDictionary)obj.GetValue(ResourcesProperty);
        }

        /// <summary>
        /// Set the ResourcesProperty on a Style to a ResourceDictionary value
        /// </summary>
        internal static void SetResources(Style obj, ResourceDictionary value)
        {
            obj.SetValue(ResourcesProperty, value);
        }

        /// <summary>
        /// Attached property to set a Style to a ResourceDictionary value
        /// </summary>
        internal static readonly DependencyProperty ResourcesProperty = DependencyProperty.RegisterAttached("Resources", typeof(ResourceDictionary), typeof(StyleExtensions), new PropertyMetadata(null, ResourcesChanged));

        [DynamicWindowsRuntimeCast(typeof(FrameworkElement)), DynamicWindowsRuntimeCast(typeof(ResourceDictionary))]
        private static void ResourcesChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
        {
            if (sender is not FrameworkElement frameworkElement)
            {
                return;
            }

            IList<ResourceDictionary> mergedDictionaries = frameworkElement.Resources?.MergedDictionaries;
            if (mergedDictionaries is null)
            {
                return;
            }

            ResourceDictionary existingResourceDictionary = null;
            for (int i = 0; i < mergedDictionaries.Count; i++)
            {
                if (mergedDictionaries[i] is StyleExtensionResourceDictionary)
                {
                    existingResourceDictionary = mergedDictionaries[i];
                    break;
                }
            }

            if (existingResourceDictionary is not null)
            {
                // Remove the existing resource dictionary
                mergedDictionaries.Remove(existingResourceDictionary);
            }

            if (args.NewValue is ResourceDictionary resource)
            {
                StyleExtensionResourceDictionary clonedResources = new();
                clonedResources.CopyFrom(resource);
                mergedDictionaries.Add(clonedResources);
            }

            if (frameworkElement.IsLoaded)
            {
                // Only force if the style was applied after the control was loaded
                ForceControlToReloadThemeResources(frameworkElement);
            }
        }

        private static void ForceControlToReloadThemeResources(FrameworkElement frameworkElement)
        {
            // To force the refresh of all resource references
            // Note: Doesn't work when in high-contrast
            ElementTheme currentRequestedTheme = frameworkElement.RequestedTheme;
            frameworkElement.RequestedTheme = currentRequestedTheme is ElementTheme.Dark ? ElementTheme.Light : ElementTheme.Dark;
            frameworkElement.RequestedTheme = currentRequestedTheme;
        }
    }
}
