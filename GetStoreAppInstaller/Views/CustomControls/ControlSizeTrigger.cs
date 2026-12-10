using Microsoft.UI.Xaml;
using WinRT;

namespace GetStoreAppInstaller.Views.CustomControls
{
    /// <summary>
    /// A conditional state trigger that functions based on the target control's width or height
    /// </summary>
    internal class ControlSizeTrigger : StateTriggerBase
    {
        /// <summary>
        /// Gets or sets a value indicating whether this trigger will be active or not
        /// </summary>
        public bool CanTrigger
        {
            get => (bool)GetValue(CanTriggerProperty);
            set => SetValue(CanTriggerProperty, value);
        }

        /// <summary>
        /// Identifies the CanTrigger DependencyProperty
        /// </summary>
        public static readonly DependencyProperty CanTriggerProperty = DependencyProperty.Register(
            nameof(CanTrigger),
            typeof(bool),
            typeof(ControlSizeTrigger),
            new PropertyMetadata(true, (d, e) => ((ControlSizeTrigger)d).UpdateTrigger()));

        /// <summary>
        /// Gets or sets the max width at which to trigger
        /// This value is exclusive, meaning this trigger could be active if the value is less than MaxWidth.
        /// </summary>
        public double MaxWidth
        {
            get => (double)GetValue(MaxWidthProperty);
            set => SetValue(MaxWidthProperty, value);
        }

        /// <summary>
        /// Identifies the MaxWidth DependencyProperty
        /// </summary>
        public static readonly DependencyProperty MaxWidthProperty = DependencyProperty.Register(
            nameof(MaxWidth),
            typeof(double),
            typeof(ControlSizeTrigger),
            new PropertyMetadata(double.PositiveInfinity, (d, e) => ((ControlSizeTrigger)d).UpdateTrigger()));

        /// <summary>
        /// Gets or sets the min width at which to trigger
        /// This value is inclusive, meaning this trigger could be active if the value is >= MinWidth
        /// </summary>
        public double MinWidth
        {
            get => (double)GetValue(MinWidthProperty);
            set => SetValue(MinWidthProperty, value);
        }

        /// <summary>
        /// Identifies the MinWidth DependencyProperty
        /// </summary>
        public static readonly DependencyProperty MinWidthProperty = DependencyProperty.Register(
            nameof(MinWidth),
            typeof(double),
            typeof(ControlSizeTrigger),
            new PropertyMetadata(0.0, (d, e) => ((ControlSizeTrigger)d).UpdateTrigger()));

        /// <summary>
        /// Gets or sets the max height at which to trigger
        /// This value is exclusive, meaning this trigger could be active if the value is less than MaxHeight
        /// </summary>
        public double MaxHeight
        {
            get => (double)GetValue(MaxHeightProperty);
            set => SetValue(MaxHeightProperty, value);
        }

        /// <summary>
        /// Identifies the MaxHeight DependencyProperty
        /// </summary>
        public static readonly DependencyProperty MaxHeightProperty = DependencyProperty.Register(
            nameof(MaxHeight),
            typeof(double),
            typeof(ControlSizeTrigger),
            new PropertyMetadata(double.PositiveInfinity, (d, e) => ((ControlSizeTrigger)d).UpdateTrigger()));

        /// <summary>
        /// Gets or sets the min height at which to trigger
        /// This value is inclusive, meaning this trigger could be active if the value is >= MinHeight
        /// </summary>
        public double MinHeight
        {
            get => (double)GetValue(MinHeightProperty);
            set => SetValue(MinHeightProperty, value);
        }

        /// <summary>
        /// Identifies the MinHeight DependencyProperty
        /// </summary>
        public static readonly DependencyProperty MinHeightProperty = DependencyProperty.Register(
            nameof(MinHeight),
            typeof(double),
            typeof(ControlSizeTrigger),
            new PropertyMetadata(0.0, (d, e) => ((ControlSizeTrigger)d).UpdateTrigger()));

        /// <summary>
        /// Gets or sets the element whose width will observed for the trigger
        /// </summary>
        public FrameworkElement TargetElement
        {
            [DynamicWindowsRuntimeCast(typeof(FrameworkElement))]
            get => (FrameworkElement)GetValue(TargetElementProperty);
            set => SetValue(TargetElementProperty, value);
        }

        /// <summary>
        /// Identifies the TargetElement DependencyProperty
        /// </summary>
        /// <remarks>
        /// Using a DependencyProperty as the backing store for TargetElement. This enables animation, styling, binding, etc.
        /// </remarks>
        public static readonly DependencyProperty TargetElementProperty = DependencyProperty.Register(
            nameof(TargetElement),
            typeof(FrameworkElement),
            typeof(ControlSizeTrigger),
            new PropertyMetadata(null, OnTargetElementPropertyChanged));

        /// <summary>
        /// Gets a value indicating whether the trigger is active
        /// </summary>
        internal bool IsActive { get; private set; }

        [DynamicWindowsRuntimeCast(typeof(FrameworkElement))]
        private static void OnTargetElementPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs args)
        {
            ((ControlSizeTrigger)d).UpdateTargetElement((FrameworkElement)args.OldValue, (FrameworkElement)args.NewValue);
        }

        /// <summary>
        ///  Handle event to get current values
        /// </summary>
        private void OnTargetElementSizeChanged(object sender, SizeChangedEventArgs args)
        {
            UpdateTrigger();
        }

        private void UpdateTargetElement(FrameworkElement oldValue, FrameworkElement newValue)
        {
            oldValue?.SizeChanged -= OnTargetElementSizeChanged;
            newValue?.SizeChanged += OnTargetElementSizeChanged;

            UpdateTrigger();
        }

        /// <summary>
        /// Logic to evaluate and apply trigger value
        /// </summary>
        private void UpdateTrigger()
        {
            if (TargetElement is null || !CanTrigger)
            {
                SetActive(false);
                return;
            }

            bool activate = MinWidth <= TargetElement.ActualWidth &&
                            TargetElement.ActualWidth < MaxWidth &&
                            MinHeight <= TargetElement.ActualHeight &&
                            TargetElement.ActualHeight < MaxHeight;

            IsActive = activate;
            SetActive(activate);
        }
    }
}