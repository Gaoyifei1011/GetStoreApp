using Microsoft.UI.Xaml;
using System.Collections.Generic;
using WinRT;

namespace GetStoreAppInstaller.Views.CustomControls
{
    /// <summary>
    /// Adapted from https://github.com/rudyhuyn/XamlPlus
    /// </summary>
    internal static class ResourceDictionaryExtensions
    {
        /// <summary>
        /// Copies  the ResourceDictionary provided as a parameter into the calling dictionary, includes overwriting the source location, theme dictionaries, and merged dictionaries
        /// </summary>
        /// <param name="destination">ResourceDictionary to copy values to</param>
        /// <param name="source">ResourceDictionary to copy values from</param>
        [DynamicWindowsRuntimeCast(typeof(ResourceDictionary))]
        internal static void CopyFrom(this ResourceDictionary destination, ResourceDictionary source)
        {
            if (source.Source is not null)
            {
                destination.Source = source.Source;
            }
            else
            {
                // Clone theme dictionaries
                if (source.ThemeDictionaries is not null)
                {
                    foreach (KeyValuePair<object, object> theme in source.ThemeDictionaries)
                    {
                        if (theme.Value is ResourceDictionary themedResource)
                        {
                            ResourceDictionary themeDictionary = [];
                            themeDictionary.CopyFrom(themedResource);
                            destination.ThemeDictionaries[theme.Key] = themeDictionary;
                        }
                        else
                        {
                            destination.ThemeDictionaries[theme.Key] = theme.Value;
                        }
                    }
                }

                // Clone merged dictionaries
                if (source.MergedDictionaries is not null)
                {
                    foreach (ResourceDictionary mergedResource in source.MergedDictionaries)
                    {
                        ResourceDictionary themeDictionary = [];
                        themeDictionary.CopyFrom(mergedResource);
                        destination.MergedDictionaries.Add(themeDictionary);
                    }
                }

                // Clone all contents
                foreach (KeyValuePair<object, object> item in source)
                {
                    destination[item.Key] = item.Value;
                }
            }
        }
    }
}
