using Microsoft.UI.Xaml;
using System.Collections;
using System.Collections.Specialized;
using Windows.Foundation.Collections;

namespace GetStoreAppInstaller.Views.CustomControls
{
    /// <summary>
    /// Enables a state if an Object is null or a String/IEnumerable is empty
    /// </summary>
    internal class IsNullOrEmptyStateTrigger : StateTriggerBase
    {
        /// <summary>
        /// Gets or sets the value used to check for null or empty
        /// </summary>
        public object Value
        {
            get { return GetValue(ValueProperty); }
            set { SetValue(ValueProperty, value); }
        }

        /// <summary>
        /// Identifies the Value DependencyProperty
        /// </summary>
        public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(nameof(Value), typeof(object), typeof(IsNullOrEmptyStateTrigger), new PropertyMetadata(null, OnValuePropertyChanged));

        private static void OnValuePropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs args)
        {
            IsNullOrEmptyStateTrigger obj = (IsNullOrEmptyStateTrigger)d;
            obj.UpdateTrigger();
        }

        /// <summary>
        /// Creates a new instance of IsNullOrEmptyStateTrigger
        /// </summary>
        internal IsNullOrEmptyStateTrigger()
        {
            UpdateTrigger();
        }

        private void UpdateTrigger()
        {
            object val = Value;

            SetActive(IsNullOrEmpty(val));

            if (val is null)
            {
                return;
            }

            // Try to listen for various notification events Starting with INorifyCollectionChanged
            INotifyCollectionChanged valNotifyCollection = val as INotifyCollectionChanged;
            if (valNotifyCollection is not null)
            {
                WeakEventListener<IsNullOrEmptyStateTrigger, object, NotifyCollectionChangedEventArgs> weakEvent = new(this)
                {
                    OnEventAction = static (instance, source, args) => instance.SetActive(IsNullOrEmpty(source)),
                    OnDetachAction = (weakEventListener) => valNotifyCollection.CollectionChanged -= weakEventListener.OnEvent
                };

                valNotifyCollection.CollectionChanged += weakEvent.OnEvent;
                return;
            }

            // Not INotifyCollectionChanged, try IObservableVector
            if (val is IObservableVector<object> valObservableVector)
            {
                WeakEventListener<IsNullOrEmptyStateTrigger, object, IVectorChangedEventArgs> weakEvent = new(this)
                {
                    OnEventAction = static (instance, source, args) => instance.SetActive(IsNullOrEmpty(source)),
                    OnDetachAction = (weakEventListener) => valObservableVector.VectorChanged -= weakEventListener.OnEvent
                };

                valObservableVector.VectorChanged += weakEvent.OnEvent;
                return;
            }

            // Not INotifyCollectionChanged, try IObservableMap
            if (val is IObservableMap<object, object> valObservableMap)
            {
                WeakEventListener<IsNullOrEmptyStateTrigger, object, IMapChangedEventArgs<object>> weakEvent = new(this)
                {
                    OnEventAction = static (instance, source, args) => instance.SetActive(IsNullOrEmpty(source)),
                    OnDetachAction = (weakEventListener) => valObservableMap.MapChanged -= weakEventListener.OnEvent
                };

                valObservableMap.MapChanged += weakEvent.OnEvent;
            }
        }

        private static bool IsNullOrEmpty(object val)
        {
            if (val is null)
            {
                return true;
            }

            // Object is not null, check for an empty string
            if (val is string valString)
            {
                return valString.Length is 0;
            }

            // Object is not a string, check for an empty ICollection (faster)
            if (val is ICollection valCollection)
            {
                return valCollection.Count is 0;
            }

            // Object is not an ICollection, check for an empty IEnumerable
            if (val is IEnumerable valEnumerable)
            {
                foreach (object _ in valEnumerable)
                {
                    // Found an item, not empty
                    return false;
                }

                return true;
            }

            // Not null and not a known type to test for emptiness
            return false;
        }
    }
}
