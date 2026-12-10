using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;

namespace GetStoreAppInstaller.Views.CustomControls
{
    /// <summary>
    /// AutomationPeer for SettingsCard
    /// </summary>
    /// <remarks>
    /// Initializes a new instance of the SettingsCard class.
    /// </remarks>
    /// <param name="owner">SettingsCard</param>
    internal partial class SettingsCardAutomationPeer(SettingsCard owner) : ButtonBaseAutomationPeer(owner)
    {
        /// <summary>
        /// Gets the control type for the element that is associated with the UI Automation peer
        /// </summary>
        /// <returns>The control type</returns>
        protected override AutomationControlType GetAutomationControlTypeCore()
        {
            return Owner is SettingsCard settingsCard && settingsCard.IsClickEnabled ? AutomationControlType.Button : AutomationControlType.Group;
        }

        /// <summary>
        /// Called by GetClassName that gets a human readable name that, in addition to AutomationControlType, differentiates the control represented by this AutomationPeer.
        /// </summary>
        /// <returns>The string that contains the name</returns>
        protected override string GetClassNameCore()
        {
            return Owner.GetType().Name;
        }

        /// <inheritdoc/>
        protected override string GetNameCore()
        {
            // We only want to announce the button card name if it is clickable, else it's just a regular card that does not receive focus
            if (Owner is SettingsCard owner && owner.IsClickEnabled)
            {
                string name = AutomationProperties.GetName(owner);
                if (!string.IsNullOrEmpty(name))
                {
                    return name;
                }
                else
                {
                    if (owner.Header is string headerString && !string.IsNullOrEmpty(headerString))
                    {
                        return headerString;
                    }
                }
            }

            return base.GetNameCore();
        }

        protected override object GetPatternCore(PatternInterface patternInterface)
        {
            if (patternInterface is PatternInterface.Invoke)
            {
                if (Owner is SettingsCard settingsCard && settingsCard.IsClickEnabled)
                {
                    // Only provide Invoke pattern if the card is clickable
                    return this;
                }
                else
                {
                    // Not clickable, do not provide Invoke pattern
                    return null;
                }
            }

            return base.GetPatternCore(patternInterface);
        }
    }
}
