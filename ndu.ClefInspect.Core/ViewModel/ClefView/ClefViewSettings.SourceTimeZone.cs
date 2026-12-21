using System.ComponentModel;

namespace ndu.ClefInspect.ViewModel.ClefView
{
    public partial class ClefViewSettings
    {
        public class SourceTimeZone : INotifyPropertyChanged
        {
            readonly ClefViewSettings _clefViewSettings;
            public SourceTimeZone(string timezone, ClefViewSettings clefViewSettings)
            {
                TimeZone = timezone;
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

            public string TimeZone
            {
                get;
                set
                {
                    if (field != value)
                    {
                        field = value;
                        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(TimeZone)));
                    }
                }
            }
            public bool Active
            {
                get => _clefViewSettings.SourceTimeZoneConfig == TimeZone;
                set
                {
                    _clefViewSettings.SourceTimeZoneConfig = TimeZone;
                }
            }

            public event PropertyChangedEventHandler? PropertyChanged;
        }
    }
}
