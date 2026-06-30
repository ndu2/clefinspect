using ndu.ClefInspect.Services;
using ndu.ClefInspect.ViewModel.ClefView;

namespace ndu.ClefInspect.ViewModel.MainView
{
    public partial class MainViewModel
    {
        private class SaveViewDefaultsCommand(MainViewModel mainViewModel) : AbstractRunExecuteWhenActiveTabSetCommand(mainViewModel)
        {
            public override void Execute(object? parameter)
            {
                ClefTab? tab = _mainViewModel.ActiveTab;
                if (tab != null)
                {
                    List<string> colsEnabled = [];
                    foreach (ClefViewModel.DataColumnView dcv in tab.ClefViewModel.DataColumns.Where(c => c.Enabled))
                    {
                        colsEnabled.Add(dcv.Header);
                    }
                    tab.ClefViewModel.Settings.SetVisibleColumnDefaults(colsEnabled);
                    List<string> filters = [];
                    foreach (ClefFilterViewModel fvm in tab.ClefViewModel.VisibleFilters)
                    {
                        filters.Add(fvm.Name);
                    }
                    tab.ClefViewModel.Settings.SetVisibleFilterDefaults(filters);
                    tab.ClefViewModel.Settings.StoreAsDefaults();
                }
                try
                {
                    _mainViewModel.Settings.Persist();
                }
                catch (Exception e)
                {
                    MessageService.Instance.ShowError(e.Message, "Error saving settings");
                }
            }
        }
    }
}
