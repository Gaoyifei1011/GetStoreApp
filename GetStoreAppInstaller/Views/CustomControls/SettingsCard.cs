using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Input;
using Windows.System;
using WinRT;

// 抑制 CA1822 警告
#pragma warning disable CA1822

namespace GetStoreAppInstaller.Views.CustomControls
{
    /// <summary>
    /// This is the base control to create consistent settings experiences, inline with the Windows 11 design language
    /// A SettingsCard can also be hosted within a SettingsExpander
    /// </summary>

    [TemplatePart(Name = ActionIconPresenterHolder, Type = typeof(Viewbox))]
    [TemplatePart(Name = HeaderPresenter, Type = typeof(ContentPresenter))]
    [TemplatePart(Name = DescriptionPresenter, Type = typeof(ContentPresenter))]
    [TemplatePart(Name = HeaderIconPresenterHolder, Type = typeof(Viewbox))]
    [TemplateVisualState(Name = NormalState, GroupName = CommonStates)]
    [TemplateVisualState(Name = PointerOverState, GroupName = CommonStates)]
    [TemplateVisualState(Name = PressedState, GroupName = CommonStates)]
    [TemplateVisualState(Name = DisabledState, GroupName = CommonStates)]
    [TemplateVisualState(Name = BitmapHeaderIconEnabledState, GroupName = BitmapHeaderIconStates)]
    [TemplateVisualState(Name = BitmapHeaderIconDisabledState, GroupName = BitmapHeaderIconStates)]
    [TemplateVisualState(Name = RightState, GroupName = ContentAlignmentStates)]
    [TemplateVisualState(Name = RightWrappedState, GroupName = ContentAlignmentStates)]
    [TemplateVisualState(Name = RightWrappedNoIconState, GroupName = ContentAlignmentStates)]
    [TemplateVisualState(Name = LeftState, GroupName = ContentAlignmentStates)]
    [TemplateVisualState(Name = VerticalState, GroupName = ContentAlignmentStates)]
    [TemplateVisualState(Name = NoContentSpacingState, GroupName = ContentSpacingStates)]
    [TemplateVisualState(Name = ContentSpacingState, GroupName = ContentSpacingStates)]
    internal partial class SettingsCard : ButtonBase
    {
        private const string CommonStates = "CommonStates";
        private const string NormalState = "Normal";
        private const string PointerOverState = "PointerOver";
        private const string PressedState = "Pressed";
        private const string DisabledState = "Disabled";

        private const string BitmapHeaderIconStates = "BitmapHeaderIconStates";
        private const string BitmapHeaderIconEnabledState = "BitmapHeaderIconEnabled";
        private const string BitmapHeaderIconDisabledState = "BitmapHeaderIconDisabled";

        private const string ContentAlignmentStates = "ContentAlignmentStates";
        private const string RightState = "Right";
        private const string RightWrappedState = "RightWrapped";
        private const string RightWrappedNoIconState = "RightWrappedNoIcon";
        private const string LeftState = "Left";
        private const string VerticalState = "Vertical";

        private const string ContentSpacingStates = "ContentSpacingStates";
        private const string NoContentSpacingState = "NoContentSpacing";
        private const string ContentSpacingState = "ContentSpacing";

        private const string ActionIconPresenterHolder = "PART_ActionIconPresenterHolder";
        private const string HeaderPresenter = "PART_HeaderPresenter";
        private const string DescriptionPresenter = "PART_DescriptionPresenter";
        private const string HeaderIconPresenterHolder = "PART_HeaderIconPresenterHolder";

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
            typeof(SettingsCard),
            new PropertyMetadata(null, (d, e) => ((SettingsCard)d).OnHeaderPropertyChanged(e.OldValue, e.NewValue)));

        /// <summary>
        /// Gets or sets the description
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
            typeof(SettingsCard),
            new PropertyMetadata(null, (d, e) => ((SettingsCard)d).OnDescriptionPropertyChanged(e.OldValue, e.NewValue)));

        /// <summary>
        /// Gets or sets the icon on the left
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
        [DynamicWindowsRuntimeCast(typeof(IconElement))]
        public static readonly DependencyProperty HeaderIconProperty = DependencyProperty.Register(
            nameof(HeaderIcon),
            typeof(IconElement),
            typeof(SettingsCard),
            new PropertyMetadata(null, (d, e) => ((SettingsCard)d).OnHeaderIconPropertyChanged((IconElement)e.OldValue, (IconElement)e.NewValue)));

        /// <summary>
        /// Gets or sets the icon that is shown when IsClickEnabled is set to true
        /// </summary>
        public IconElement ActionIcon
        {
            [DynamicWindowsRuntimeCast(typeof(IconElement))]
            get => (IconElement)GetValue(ActionIconProperty);
            set => SetValue(ActionIconProperty, value);
        }

        /// <summary>
        /// The backing DependencyProperty for the ActionIcon property
        /// </summary>
        public static readonly DependencyProperty ActionIconProperty = DependencyProperty.Register(
            nameof(ActionIcon),
            typeof(IconElement),
            typeof(SettingsCard),
            new PropertyMetadata(null));

        /// <summary>
        /// Gets or sets the tooltip of the ActionIcon
        /// </summary>
        public string ActionIconToolTip
        {
            get => (string)GetValue(ActionIconToolTipProperty);
            set => SetValue(ActionIconToolTipProperty, value);
        }

        /// <summary>
        /// The backing DependencyProperty for the ActionIconToolTip property
        /// </summary>
        public static readonly DependencyProperty ActionIconToolTipProperty = DependencyProperty.Register(
            nameof(ActionIconToolTip),
            typeof(string),
            typeof(SettingsCard),
            new PropertyMetadata(null));

        /// <summary>
        /// Gets or sets if the card can be clicked
        /// </summary>
        public bool IsClickEnabled
        {
            get => (bool)GetValue(IsClickEnabledProperty);
            set => SetValue(IsClickEnabledProperty, value);
        }

        /// <summary>
        /// The backing DependencyProperty for the IsClickEnabled property
        /// </summary>
        public static readonly DependencyProperty IsClickEnabledProperty = DependencyProperty.Register(
            nameof(IsClickEnabled),
            typeof(bool),
            typeof(SettingsCard),
            new PropertyMetadata(false, (d, e) => ((SettingsCard)d).OnIsClickEnabledPropertyChanged((bool)e.OldValue, (bool)e.NewValue)));

        /// <summary>
        /// Gets or sets the alignment of the Content
        /// </summary>
        public ContentAlignment ContentAlignment
        {
            get => (ContentAlignment)GetValue(ContentAlignmentProperty);
            set => SetValue(ContentAlignmentProperty, value);
        }

        /// <summary>
        /// The backing DependencyProperty for the ContentAlignment property
        /// </summary>
        public static readonly DependencyProperty ContentAlignmentProperty = DependencyProperty.Register(
            nameof(ContentAlignment),
            typeof(ContentAlignment),
            typeof(SettingsCard),
            new PropertyMetadata(ContentAlignment.Right));

        /// <summary>
        /// Gets or sets if the ActionIcon is shown
        /// </summary>
        public bool IsActionIconVisible
        {
            get => (bool)GetValue(IsActionIconVisibleProperty);
            set => SetValue(IsActionIconVisibleProperty, value);
        }

        /// <summary>
        /// The backing DependencyProperty for the IsActionIconVisible property
        /// </summary>
        public static readonly DependencyProperty IsActionIconVisibleProperty = DependencyProperty.Register(
            nameof(IsActionIconVisible),
            typeof(bool),
            typeof(SettingsCard),
            new PropertyMetadata(true, (d, e) => ((SettingsCard)d).OnIsActionIconVisiblePropertyChanged((bool)e.OldValue, (bool)e.NewValue)));

        /// <summary>
        /// Creates a new instance of the SettingsCard class
        /// </summary>
        internal SettingsCard()
        {
            DefaultStyleKey = typeof(SettingsCard);

            // This is perhaps indicative of an issue with the action icon requiring a concrete FontElement instead of a template
            ActionIcon = new FontIcon { Glyph = "\ue974", MirroredWhenRightToLeft = true };
        }

        /// <summary>
        /// Called when the IsClickEnabled property changes
        /// </summary>
        protected virtual void OnIsClickEnabledPropertyChanged(bool oldValue, bool newValue)
        {
            OnIsClickEnabledChanged();
        }

        /// <summary>
        /// Called when the HeaderIcon property changes
        /// </summary>
        protected virtual void OnHeaderIconPropertyChanged(IconElement oldValue, IconElement newValue)
        {
            OnHeaderIconChanged();
        }

        /// <summary>
        /// Called when the Header property changes
        /// </summary>
        protected virtual void OnHeaderPropertyChanged(object oldValue, object newValue)
        {
            OnHeaderChanged();
        }

        /// <summary>
        /// Called when the Description property changes
        /// </summary>
        protected virtual void OnDescriptionPropertyChanged(object oldValue, object newValue)
        {
            OnDescriptionChanged();
        }

        /// <summary>
        /// Called when the IsActionIconVisible property changes
        /// </summary>
        protected virtual void OnIsActionIconVisiblePropertyChanged(bool oldValue, bool newValue)
        {
            OnActionIconChanged();
        }

        protected override void OnApplyTemplate()
        {
            base.OnApplyTemplate();
            IsEnabledChanged -= OnIsEnabledChanged;
            OnActionIconChanged();
            OnHeaderChanged();
            OnHeaderIconChanged();
            OnDescriptionChanged();
            OnIsClickEnabledChanged();
            CheckInitialVisualState();
            SetAccessibleContentName();
            RegisterPropertyChangedCallback(ContentProperty, OnContentChanged);
            IsEnabledChanged += OnIsEnabledChanged;
        }

        /// <summary>
        /// Creates AutomationPeer
        /// </summary>
        /// <returns>An automation peer for SettingsCard</returns>
        protected override AutomationPeer OnCreateAutomationPeer()
        {
            return new SettingsCardAutomationPeer(this);
        }

        /// <summary>
        /// Handles the PointerPressed event.
        /// </summary>
        protected override void OnPointerPressed(PointerRoutedEventArgs args)
        {
            if (IsClickEnabled)
            {
                base.OnPointerPressed(args);
                VisualStateManager.GoToState(this, PressedState, true);
            }
        }

        /// <summary>
        /// Handles the PointerReleased event.
        /// </summary>
        protected override void OnPointerReleased(PointerRoutedEventArgs args)
        {
            if (IsClickEnabled)
            {
                base.OnPointerReleased(args);
                VisualStateManager.GoToState(this, NormalState, true);
            }
        }

        [DynamicWindowsRuntimeCast(typeof(VisualStateGroup))]
        private void CheckInitialVisualState()
        {
            VisualStateManager.GoToState(this, IsEnabled ? NormalState : DisabledState, true);

            if (GetTemplateChild("ContentAlignmentStates") is VisualStateGroup contentAlignmentStatesGroup)
            {
                contentAlignmentStatesGroup.CurrentStateChanged -= this.ContentAlignmentStates_Changed;
                CheckVerticalSpacingState(contentAlignmentStatesGroup.CurrentState);
                contentAlignmentStatesGroup.CurrentStateChanged += this.ContentAlignmentStates_Changed;
            }

            CheckHeaderIconState();
        }

        // We automatically set the AutomationProperties.Name of the Content if not configured
        [DynamicWindowsRuntimeCast(typeof(UIElement))]
        private void SetAccessibleContentName()
        {
            if (Header is string headerString && headerString != string.Empty)
            {
                // We don't want to override an AutomationProperties.Name that is manually set, or if the Content basetype is of type ButtonBase (the ButtonBase.Content will be used then)
                if (Content is UIElement element && string.IsNullOrEmpty(AutomationProperties.GetName(element)) && element.GetType().BaseType != typeof(ButtonBase) && element.GetType() != typeof(TextBlock))
                {
                    AutomationProperties.SetName(element, headerString);
                }
            }
        }

        private void EnableButtonInteraction()
        {
            DisableButtonInteraction();

            IsTabStop = true;
            PointerEntered += Control_PointerEntered;
            PointerExited += Control_PointerExited;
            PointerCaptureLost += Control_PointerCaptureLost;
            PointerCanceled += Control_PointerCanceled;
            PreviewKeyDown += Control_PreviewKeyDown;
            PreviewKeyUp += Control_PreviewKeyUp;
        }

        private void DisableButtonInteraction()
        {
            IsTabStop = false;
            PointerEntered -= Control_PointerEntered;
            PointerExited -= Control_PointerExited;
            PointerCaptureLost -= Control_PointerCaptureLost;
            PointerCanceled -= Control_PointerCanceled;
            PreviewKeyDown -= Control_PreviewKeyDown;
            PreviewKeyUp -= Control_PreviewKeyUp;
        }

        private void Control_PreviewKeyUp(object sender, KeyRoutedEventArgs args)
        {
            if (args.Key is VirtualKey.Enter || args.Key is VirtualKey.Space || args.Key is VirtualKey.GamepadA)
            {
                VisualStateManager.GoToState(this, NormalState, true);
            }
        }

        private void Control_PreviewKeyDown(object sender, KeyRoutedEventArgs args)
        {
            if (args.Key is VirtualKey.Enter || args.Key is VirtualKey.Space || args.Key is VirtualKey.GamepadA)
            {
                // Check if the active focus is on the card itself - only then we show the pressed state
                if (GetFocusedElement() is SettingsCard)
                {
                    VisualStateManager.GoToState(this, PressedState, true);
                }
            }
        }

        /// <summary>
        /// Handles the PointerEntered event
        /// </summary>
        private void Control_PointerEntered(object sender, PointerRoutedEventArgs args)
        {
            base.OnPointerEntered(args);
            VisualStateManager.GoToState(this, PointerOverState, true);
        }

        /// <summary>
        /// Handles the PointerExited event.
        /// </summary>
        private void Control_PointerExited(object sender, PointerRoutedEventArgs args)
        {
            base.OnPointerExited(args);
            VisualStateManager.GoToState(this, NormalState, true);
        }

        private void Control_PointerCaptureLost(object sender, PointerRoutedEventArgs args)
        {
            base.OnPointerCaptureLost(args);
            VisualStateManager.GoToState(this, NormalState, true);
        }

        private void Control_PointerCanceled(object sender, PointerRoutedEventArgs args)
        {
            base.OnPointerCanceled(args);
            VisualStateManager.GoToState(this, NormalState, true);
        }

        private void OnIsClickEnabledChanged()
        {
            OnActionIconChanged();
            if (IsClickEnabled)
            {
                EnableButtonInteraction();
            }
            else
            {
                DisableButtonInteraction();
            }
        }

        private void OnIsEnabledChanged(object sender, DependencyPropertyChangedEventArgs args)
        {
            VisualStateManager.GoToState(this, IsEnabled ? NormalState : DisabledState, true);

            CheckHeaderIconState();
        }

        [DynamicWindowsRuntimeCast(typeof(BitmapIcon))]
        private void CheckHeaderIconState()
        {
            // The Disabled visual state will only set the right Foreground brush, but for images we need to lower the opacity so it looks disabled.

            if (HeaderIcon is BitmapIcon)
            {
                VisualStateManager.GoToState(this, IsEnabled ? BitmapHeaderIconEnabledState : BitmapHeaderIconDisabledState, true);
            }
        }

        [DynamicWindowsRuntimeCast(typeof(FrameworkElement))]
        private void OnActionIconChanged()
        {
            if (GetTemplateChild(ActionIconPresenterHolder) is FrameworkElement actionIconPresenter)
            {
                actionIconPresenter.Visibility = IsClickEnabled && IsActionIconVisible ? Visibility.Visible : Visibility.Collapsed;
            }
        }

        [DynamicWindowsRuntimeCast(typeof(FrameworkElement))]
        private void OnHeaderIconChanged()
        {
            if (GetTemplateChild(HeaderIconPresenterHolder) is FrameworkElement headerIconPresenter)
            {
                headerIconPresenter.Visibility = HeaderIcon is not null ? Visibility.Visible : Visibility.Collapsed;
            }
        }

        [DynamicWindowsRuntimeCast(typeof(FrameworkElement))]
        private void OnDescriptionChanged()
        {
            if (GetTemplateChild(DescriptionPresenter) is FrameworkElement descriptionPresenter)
            {
                descriptionPresenter.Visibility = IsNullOrEmptyString(Description) ? Visibility.Collapsed : Visibility.Visible;
            }
        }

        [DynamicWindowsRuntimeCast(typeof(FrameworkElement))]
        private void OnHeaderChanged()
        {
            if (GetTemplateChild(HeaderPresenter) is FrameworkElement headerPresenter)
            {
                headerPresenter.Visibility = IsNullOrEmptyString(Header) ? Visibility.Collapsed : Visibility.Visible;
            }
        }

        private void ContentAlignmentStates_Changed(object sender, VisualStateChangedEventArgs args)
        {
            CheckVerticalSpacingState(args.NewState);
        }

        private void CheckVerticalSpacingState(VisualState state)
        {
            // On state change, checking if the Content should be wrapped (args.g. when the card is made smaller or the ContentAlignment is set to Vertical). If the Content and the Header or Description are not null, we add spacing between the Content and the Header/Description
            if (state is not null && (state.Name is RightWrappedState || state.Name is RightWrappedNoIconState || state.Name is VerticalState) && (Content is not null) && (!IsNullOrEmptyString(Header) || !IsNullOrEmptyString(Description)))
            {
                VisualStateManager.GoToState(this, ContentSpacingState, true);
            }
            else
            {
                VisualStateManager.GoToState(this, NoContentSpacingState, true);
            }
        }

        [DynamicWindowsRuntimeCast(typeof(FrameworkElement))]
        private FrameworkElement GetFocusedElement()
        {
            return XamlRoot is not null ? FocusManager.GetFocusedElement(XamlRoot) as FrameworkElement : null;
        }

        private static bool IsNullOrEmptyString(object obj)
        {
            if (obj is null)
            {
                return true;
            }

            if (obj is string objString && objString == string.Empty)
            {
                return true;
            }

            return false;
        }
    }
}
