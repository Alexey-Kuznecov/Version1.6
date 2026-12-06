
using UnityCommander.Abstractions.Settings;
using UnityCommander.Settings.Abstactions;

namespace UnityCommander.Settings.Core
{
    public sealed class SettingsService : ISettingsService
    {
        public event EventHandler<SettingChangedEventArgs>? SettingChanged;

        private readonly ISettingsStore _store;

        private readonly Dictionary<string, SettingDefinition> _definitions;

        private Dictionary<string, object?> _values;

        public SettingsService(
            ISettingsStore store,
            IEnumerable<ISettingsProvider> providers)
        {
            _store = store;

            _definitions = providers
                .SelectMany(p => p.GetDefinitions())
                .ToDictionary(x => x.Key.Value);

            var storedValues = _store.Load(_definitions);

            _values = new Dictionary<string, object?>();

            foreach (var definition in _definitions.Values)
            {
                if (storedValues.TryGetValue(
                        definition.Key,
                        out var value))
                {
                    _values[definition.Key] = value;
                }
                else
                {
                    _values[definition.Key] = definition.DefaultValue;
                }
            }
        }

        public IEnumerable<SettingDefinition> GetDefinitions()
            => _definitions.Values;

        public IEnumerable<SettingDefinition<T>> GetDefinitions<T>()
            => _definitions.Values
                    .OfType<SettingDefinition<T>>();

        public T Get<T>(SettingDefinition<T> definition)
        {
            if (_values.TryGetValue(definition.Key, out var value))
                return (T)value!;

            throw new Exception("Value missing (bootstrap broken)");
        }

        public object Get(SettingDefinition def)
        {
            if (_values.TryGetValue(def.Key, out var value))
                return value!;

            return def.DefaultValue;
        }

        public void Set<T>(SettingDefinition<T> definition, T value)
        {
            _values[definition.Key] = value;
            _store.Save(_values);
        }

        public void Set(SettingDefinition definition, object value)
        {
            var oldValue = Get(definition);

            if (Equals(oldValue, value))
                return;

            _values[definition.Key] = value;
            _store.Save(_values);

            SettingChanged?.Invoke(
                this,
                new SettingChangedEventArgs(definition, oldValue, value));
        }

        public void Reset<T>(SettingDefinition<T> definition)
        {
            _values[definition.Key] = definition.DefaultValue;
            _store.Save(_values);
        }
    }
}
