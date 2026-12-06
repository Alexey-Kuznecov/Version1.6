
namespace UnityCommander.Settings.Core
{
    public sealed class SettingChangedEventArgs : EventArgs
    {
        public SettingDefinition Definition { get; }
        public object? OldValue { get; }
        public object? NewValue { get; }

        public SettingChangedEventArgs(
            SettingDefinition definition,
            object? oldValue,
            object? newValue)
        {
            Definition = definition;
            OldValue = oldValue;
            NewValue = newValue;
        }
    }
}
