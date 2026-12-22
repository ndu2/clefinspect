using ndu.ClefInspect.Model;
using System.ComponentModel;

namespace ndu.ClefInspect.ViewModel.ClefView
{
    public partial class ClefViewSettings
    {
        public class SourceTimeZone : INotifyPropertyChanged
        {
            readonly ClefViewSettings _clefViewSettings;
            public SourceTimeZone(string key, ClefViewSettings clefViewSettings)
            {
                Key = key;
                Label = TimeZones.GetLabel(key);
                _clefViewSettings = clefViewSettings;
                clefViewSettings.PropertyChanged += ClefViewSettingsPropertyChanged;
            }

            private void ClefViewSettingsPropertyChanged(object? sender, PropertyChangedEventArgs e)
            {
                if(sender == _clefViewSettings && e.PropertyName == nameof(_clefViewSettings.SourceTimeZoneConfig))
                {
                    PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Active)));
                }
            }

            public string Key { get; }

            public string Label { get; }
            public bool Active
            {
                get => _clefViewSettings.SourceTimeZoneConfig == Key;
                set
                {
                    _clefViewSettings.SourceTimeZoneConfig = Key;
                }
            }

            public event PropertyChangedEventHandler? PropertyChanged;
        }
    }
}
