using ndu.ClefInspect.Services;

namespace ndu.ClefInspect.ViewModel.MainView
{
    public partial class MainViewModel
    {
        private class OpenFromClipboardCommand(MainViewModel mainViewModel) : AbstractCanAlwaysExecuteCommand
        {
            public override async void Execute(object? parameter)
            {
                string? clipboardText = await ClipboardService.Instance.GetTextAsync();
                if (!string.IsNullOrEmpty(clipboardText))
                {
                    mainViewModel.OpenText(clipboardText);
                }
            }
        }
    }
}
