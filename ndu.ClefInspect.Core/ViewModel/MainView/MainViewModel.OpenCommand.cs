using ndu.ClefInspect.Services;
using System.IO;

namespace ndu.ClefInspect.ViewModel.MainView
{
    public partial class MainViewModel
    {
        public class OpenCommand(MainViewModel mainViewModel) : AbstractCanAlwaysExecuteCommand
        {
            private readonly MainViewModel mainViewModel = mainViewModel;

            public override async void Execute(object? parameter)
            {
                if (parameter is string file)
                {
                    List<FileInfo> fileInfo = file.Split(MainViewSettings.Fsep).Select(s => new FileInfo(s)).ToList();
                    mainViewModel.OpenFile(fileInfo);
                }
                else
                {
                    IReadOnlyList<string>? fileNames = await FileDialogService.Instance.PickFilesToOpenAsync();
                    if (fileNames != null && fileNames.Count > 0)
                    {
                        string[] files = [.. fileNames];
                        if (files.Length == 1)
                        {
                            this.mainViewModel.OpenFiles(files);
                        }
                        else
                        {
                            this.mainViewModel.SetSelectedFilesSorted(files);
                        }
                    }
                }
            }
        }
    }
}