using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Markup;
using System;
using System.Collections.Generic;
using WinRT;

// 抑制 IDE0060 警告
#pragma warning disable IDE0060

namespace GetStoreAppInstaller.Views.CustomControls
{
    /// <summary>
    ///  The SettingsExpander is a collapsable control to host multiple SettingsCards
    /// </summary>
    //// Note: ItemsRepeater will request all the available horizontal space: https://github.com/microsoft/microsoft-ui-xaml/issues/3842
    [TemplatePart(Name = PART_ItemsRepeater, Type = typeof(ItemsRepeater))]
    [ContentProperty(Name = nameof(Content))]
    internal partial class SettingsExpander : Control
    {
        private const string PART_ItemsRepeater = "PART_ItemsRepeater";

        private ItemsRepeater _itemsRepeater;

        /// <summary>
        /// Gets or sets the Header
        /// </summary>
        public object Header
        {
            get => GetValue(HeaderProperty);
            set => SetValue(HeaderProperty, value);
        }

        /// <summary>
        /// The backing DependencyProperty for the Header property
        /// </summary>
        public static readonly DependencyProperty HeaderProperty = DependencyProperty.Register(
            nameof(Header),
            typeof(object),
            typeof(SettingsExpander),
            new PropertyMetadata(defaultValue: null));

        /// <summary>
        /// Gets or sets the Description
        /// </summary>
        public object Description
        {
            get => GetValue(DescriptionProperty);
            set => SetValue(DescriptionProperty, value);
        }

        /// <summary>
        /// The backing DependencyProperty for the Description property
        /// </summary>
        public static readonly DependencyProperty DescriptionProperty = DependencyProperty.Register(
            nameof(Description),
            typeof(object),
            typeof(SettingsExpander),
            new PropertyMetadata(defaultValue: null));

        /// <summary>
        /// Gets or sets the HeaderIcon
        /// </summary>
        public IconElement HeaderIcon
        {
            [DynamicWindowsRuntimeCast(typeof(IconElement))]
            get => (IconElement)GetValue(HeaderIconProperty);
            set => SetValue(HeaderIconProperty, value);
        }

        /// <summary>
        /// The backing DependencyProperty for the HeaderIcon property
        /// </summary>
        public static readonly DependencyProperty HeaderIconProperty = DependencyProperty.Register(
            nameof(HeaderIcon),
            typeof(IconElement),
            typeof(SettingsExpander),
            new PropertyMetadata(defaultValue: null));

        /// <summary>
        /// Gets or sets the Content
        /// </summary>
        public object Content
        {
            get => GetValue(ContentProperty);
            set => SetValue(ContentProperty, value);
        }

        /// <summary>
        /// The backing DependencyProperty for the Content property
        /// </summary>
        public static readonly DependencyProperty ContentProperty = DependencyProperty.Register(
            nameof(Content),
            typeof(object),
            typeof(SettingsExpander),
            new PropertyMetadata(defaultValue: null));

        /// <summary>
        /// Gets or sets the ItemsFooter
        /// </summary>
        public UIElement ItemsHeader
        {
            [DynamicWindowsRuntimeCast(typeof(UIElement))]
            get => (UIElement)GetValue(ItemsHeaderProperty);
            set => SetValue(ItemsHeaderProperty, value);
        }

        /// <summary>
        /// The backing DependencyProperty for the ItemsHeader property
        /// </summary>
        public static readonly DependencyProperty ItemsHeaderProperty = DependencyProperty.Register(
            nameof(ItemsHeader),
            typeof(UIElement),
            typeof(SettingsExpander),
            new PropertyMetadata(defaultValue: null));

        /// <summary>
        /// Gets or sets the ItemsFooter
        /// </summary>
        public UIElement ItemsFooter
        {
            [DynamicWindowsRuntimeCast(typeof(UIElement))]
            get => (UIElement)GetValue(ItemsFooterProperty);
            set => SetValue(ItemsFooterProperty, value);
        }

        /// <summary>
        /// The backing DependencyProperty for the ItemsFooter property
        /// </summary>
        public static readonly DependencyProperty ItemsFooterProperty = DependencyProperty.Register(
            nameof(ItemsFooter),
            typeof(UIElement),
            typeof(SettingsExpander),
            new PropertyMetadata(defaultValue: null));

        /// <summary>
        /// Gets or sets the IsExpanded state
        /// </summary>
        public bool IsExpanded
        {
            get => (bool)GetValue(IsExpandedProperty);
            set => SetValue(IsExpandedProperty, value);
        }

        /// <summary>
        /// The backing DependencyProperty for the IsExpanded property
        /// </summary>
        public static readonly DependencyProperty IsExpandedProperty = DependencyProperty.Register(
            nameof(IsExpanded),
            typeof(bool),
            typeof(SettingsExpander),
            new PropertyMetadata(defaultValue: false, (d, e) => ((SettingsExpander)d).OnIsExpandedPropertyChanged((bool)e.OldValue, (bool)e.NewValue)));

        /// <summary>
        /// Gets or sets the collection of items to display.
        /// </summary>
        public IList<object> Items
        {
            get { return (IList<object>)GetValue(ItemsProperty); }
            set { SetValue(ItemsProperty, value); }
        }

        /// <summary>
        /// Identifies the Items DependencyProperty
        /// </summary>
        public static readonly DependencyProperty ItemsProperty = DependencyProperty.Register(nameof(Items), typeof(IList<object>), typeof(SettingsExpander), new PropertyMetadata(null, OnItemsConnectedPropertyChanged));

        /// <summary>
        /// Gets or sets the value to use for the inner ItemsRepeater.ItemsSource
        /// </summary>
        public object ItemsSource
        {
            get { return GetValue(ItemsSourceProperty); }
            set { SetValue(ItemsSourceProperty, value); }
        }

        /// <summary>
        /// Identifies the ItemsSource DependencyProperty
        /// </summary>
        public static readonly DependencyProperty ItemsSourceProperty = DependencyProperty.Register(nameof(ItemsSource), typeof(object), typeof(SettingsExpander), new PropertyMetadata(null, OnItemsConnectedPropertyChanged));

        /// <summary>
        /// Gets or sets the value to use for the inner ItemsRepeater.ItemTemplate
        /// </summary>
        public object ItemTemplate
        {
            get { return GetValue(ItemTemplateProperty); }
            set { SetValue(ItemTemplateProperty, value); }
        }

        /// <summary>
        /// Identifies the ItemTemplate DependencyProperty
        /// </summary>
        public static readonly DependencyProperty ItemTemplateProperty = DependencyProperty.Register(nameof(ItemTemplate), typeof(object), typeof(SettingsExpander), new PropertyMetadata(null));

        /// <summary>
        /// Gets or sets the value to use for the ItemContainerStyle applied to the inner ItemsRepeater
        /// </summary>
        public StyleSelector ItemContainerStyleSelector
        {
            [DynamicWindowsRuntimeCast(typeof(StyleSelector))]
            get { return (StyleSelector)GetValue(ItemContainerStyleSelectorProperty); }
            set { SetValue(ItemContainerStyleSelectorProperty, value); }
        }

        /// <summary>
        /// Identifies the ItemContainerStyleSelector DependencyProperty.
        /// </summary>
        public static readonly DependencyProperty ItemContainerStyleSelectorProperty = DependencyProperty.Register(nameof(ItemContainerStyleSelector), typeof(StyleSelector), typeof(SettingsExpander), new PropertyMetadata(null));

        /// <summary>
        /// Fires when the SettingsExpander is opened
        /// </summary>
        public event EventHandler Expanded;

        /// <summary>
        /// Fires when the expander is closed
        /// </summary>
        public event EventHandler Collapsed;

        /// <summary>
        /// The SettingsExpander is a collapsable control to host multiple SettingsCards.
        /// </summary>
        internal SettingsExpander()
        {
            DefaultStyleKey = typeof(SettingsExpander);
            Items = [];
        }

        /// <inheritdoc/>
        protected virtual void OnIsExpandedPropertyChanged(bool oldValue, bool newValue)
        {
            OnIsExpandedChanged(oldValue, newValue);

            if (newValue)
            {
                Expanded?.Invoke(this, EventArgs.Empty);
            }
            else
            {
                Collapsed?.Invoke(this, EventArgs.Empty);
            }
        }

        [DynamicWindowsRuntimeCast(typeof(ItemsRepeater))]
        protected override void OnApplyTemplate()
        {
            base.OnApplyTemplate();
            SetAccessibleName();

            _itemsRepeater?.ElementPrepared -= ItemsRepeater_ElementPrepared;
            _itemsRepeater = GetTemplateChild(PART_ItemsRepeater) as ItemsRepeater;

            if (_itemsRepeater is not null)
            {
                _itemsRepeater.ElementPrepared += ItemsRepeater_ElementPrepared;

                // Update it's source based on our current items properties
                OnItemsConnectedPropertyChanged(this, null!); // Can't get it to accept type here? (DependencyPropertyChangedEventArgs)EventArgs.Empty
            }
        }

        private void SetAccessibleName()
        {
            if (string.IsNullOrEmpty(AutomationProperties.GetName(this)))
            {
                if (Header is string headerString && !string.IsNullOrEmpty(headerString))
                {
                    AutomationProperties.SetName(this, headerString);
                }
            }
        }

        /// <summary>
        /// Creates AutomationPeer
        /// </summary>
        /// <returns>An automation peer for SettingsExpander</returns>
        protected override AutomationPeer OnCreateAutomationPeer()
        {
            return new SettingsExpanderAutomationPeer(this);
        }

        private void OnIsExpandedChanged(bool oldValue, bool newValue)
        {
            SettingsExpanderAutomationPeer peer = FrameworkElementAutomationPeer.FromElement(this) as SettingsExpanderAutomationPeer;
            peer?.RaiseExpandedChangedEvent(newValue);
        }

        private static void OnItemsConnectedPropertyChanged(DependencyObject dependencyObject, DependencyPropertyChangedEventArgs args)
        {
            if (dependencyObject is SettingsExpander expander && expander._itemsRepeater is not null)
            {
                object datasource = expander.ItemsSource;
                datasource ??= expander.Items;
                expander._itemsRepeater.ItemsSource = datasource;
            }
        }

        [DynamicWindowsRuntimeCast(typeof(FrameworkElement))]
        private void ItemsRepeater_ElementPrepared(ItemsRepeater sender, ItemsRepeaterElementPreparedEventArgs args)
        {
            if (ItemContainerStyleSelector is not null && args.Element is FrameworkElement element && element.ReadLocalValue(StyleProperty) == DependencyProperty.UnsetValue)
            {
                // TODO: Get item from args.Index?
                element.Style = ItemContainerStyleSelector.SelectStyle(null, element);
            }
        }
    }
}
