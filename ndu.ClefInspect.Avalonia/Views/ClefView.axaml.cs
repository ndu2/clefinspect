using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Layout;
using Avalonia.Markup.Xaml;
using Avalonia.Media;
using Avalonia.VisualTree;
using ndu.ClefInspect.Avalonia.Converters;
using ndu.ClefInspect.Model;
using ndu.ClefInspect.ViewModel.ClefView;

namespace ndu.ClefInspect.Avalonia.Views
{
    public partial class ClefView : UserControl
    {
        private readonly Dictionary<string, DataGridColumn> _customColumns = [];
        private ClefViewModel? _vm;

        // Pin colour palette, mirroring the WPF Tools/context "Pin" submenu.
        private static readonly (string Name, ClefColor Color)[] PinPalette =
        [
            ("Default", ClefColor.GrayText), ("White", ClefColor.Parse("White")), ("Black", ClefColor.Parse("Black")),
            ("Yellow", ClefColor.Parse("Yellow")), ("GreenYellow", ClefColor.Parse("GreenYellow")),
            ("LimeGreen", ClefColor.Parse("LimeGreen")), ("Red", ClefColor.Parse("Red")),
            ("DeepPink", ClefColor.Parse("DeepPink")), ("Orange", ClefColor.Parse("Orange")),
            ("Salmon", ClefColor.Parse("Salmon")), ("Aqua", ClefColor.Parse("Aqua")),
            ("DarkTurquoise", ClefColor.Parse("DarkTurquoise")), ("DodgerBlue", ClefColor.Parse("DodgerBlue")),
            ("Teal", ClefColor.Parse("Teal")), ("DarkViolet", ClefColor.Parse("DarkViolet")),
        ];

        public ClefView()
        {
            InitializeComponent();
            BuildFixedColumns();
            EventsGrid.ContextMenu = BuildContextMenu();
            DataContextChanged += OnDataContextChanged;
        }

        private static IBrush? ToBrush(object? color)
            => ClefColorToBrushConverter.Instance.Convert(color, typeof(IBrush), null, System.Globalization.CultureInfo.CurrentCulture) as IBrush;

        // ---- column construction --------------------------------------------------------------

        private void BuildFixedColumns()
        {
            EventsGrid.Columns.Add(new DataGridTemplateColumn
            {
                Header = "Pin / Hide",
                Width = new DataGridLength(110),
                CellTemplate = new FuncDataTemplate<ClefLineViewModel>((_, _) =>
                {
                    StackPanel sp = new() { Orientation = Orientation.Horizontal, Spacing = 1 };

                    ToggleButton pin = new() { Content = "📌", Padding = new Thickness(3, 0) };
                    pin.Bind(ToggleButton.IsCheckedProperty, new Binding(nameof(ClefLineViewModel.Pin)) { Mode = BindingMode.TwoWay });
                    pin.Bind(TemplatedControl.ForegroundProperty, new Binding(nameof(ClefLineViewModel.PinForeground)) { Converter = ClefColorToBrushConverter.Instance });

                    ToggleButton hide = new() { Content = "🚫", Padding = new Thickness(3, 0) };
                    hide.Bind(ToggleButton.IsCheckedProperty, new Binding(nameof(ClefLineViewModel.Hidden)) { Mode = BindingMode.TwoWay });

                    TextBlock preset = new() { Text = "📌", VerticalAlignment = VerticalAlignment.Center };
                    preset.Bind(TextBlock.ForegroundProperty, new Binding(nameof(ClefLineViewModel.PinPresetForeground)) { Converter = ClefColorToBrushConverter.Instance });
                    preset.Bind(IsVisibleProperty, new Binding(nameof(ClefLineViewModel.PinPreset)));

                    sp.Children.Add(pin);
                    sp.Children.Add(hide);
                    sp.Children.Add(preset);
                    return sp;
                }),
            });

            EventsGrid.Columns.Add(new DataGridTextColumn { Header = "Date", Binding = new Binding(nameof(ClefLineViewModel.Time)), Width = new DataGridLength(150) });
            EventsGrid.Columns.Add(new DataGridTextColumn { Header = "Delta (ms)", Binding = new Binding(nameof(ClefLineViewModel.DeltaTime)), Width = new DataGridLength(80) });

            EventsGrid.Columns.Add(new DataGridTemplateColumn
            {
                Header = "Level",
                Width = new DataGridLength(90),
                CellTemplate = new FuncDataTemplate<ClefLineViewModel>((_, _) =>
                {
                    TextBlock tb = new() { Padding = new Thickness(3, 1), Foreground = Brushes.Black };
                    tb.Bind(TextBlock.TextProperty, new Binding(nameof(ClefLineViewModel.Level)));
                    tb.Bind(TextBlock.BackgroundProperty, new Binding(nameof(ClefLineViewModel.LevelBackground)) { Converter = ClefColorToBrushConverter.Instance });
                    return tb;
                }),
            });

            EventsGrid.Columns.Add(new DataGridTextColumn
            {
                Header = "Log",
                Binding = new Binding(nameof(ClefLineViewModel.Message)),
                Width = new DataGridLength(1, DataGridLengthUnitType.Star),
            });
        }

        private void SyncDynamicColumns()
        {
            if (_vm is null)
            {
                return;
            }
            // remove columns no longer present
            foreach (string key in _customColumns.Keys.ToList())
            {
                if (!_vm.DataColumns.Any(c => c.Header == key))
                {
                    RemoveColumn(key);
                }
            }
            // add/remove based on Enabled
            foreach (ClefViewModel.DataColumnView col in _vm.DataColumns)
            {
                if (col.Enabled)
                {
                    AddColumn(col.Header);
                }
                else
                {
                    RemoveColumn(col.Header);
                }
            }
        }

        private void AddColumn(string key)
        {
            if (_customColumns.ContainsKey(key))
            {
                return;
            }
            DataGridTextColumn col = new() { Header = key, Binding = new Binding($"[{key}]"), Width = new DataGridLength(120) };
            EventsGrid.Columns.Add(col);
            _customColumns.Add(key, col);
        }

        private void RemoveColumn(string key)
        {
            if (_customColumns.TryGetValue(key, out DataGridColumn? col))
            {
                _customColumns.Remove(key);
                EventsGrid.Columns.Remove(col);
            }
        }

        // ---- data context wiring --------------------------------------------------------------

        private void OnDataContextChanged(object? sender, EventArgs e)
        {
            if (_vm is not null)
            {
                _vm.Reloaded -= OnReloaded;
                _vm.UserActionHandler -= OnUserAction;
                _vm.DataColumnEnabledChanged -= SyncDynamicColumns;
            }
            _vm = DataContext as ClefViewModel;
            if (_vm is not null)
            {
                _vm.Reloaded += OnReloaded;
                _vm.UserActionHandler += OnUserAction;
                _vm.DataColumnEnabledChanged += SyncDynamicColumns;
                SyncDynamicColumns();
            }
        }

        private void OnReloaded(bool scroll)
        {
            if (scroll && _vm?.SelectedItem is { } item)
            {
                EventsGrid.ScrollIntoView(item, null);
            }
        }

        // ---- selection helpers ----------------------------------------------------------------

        private List<ClefLineViewModel> GetSelectedInOrder()
        {
            List<ClefLineViewModel> selected = [];
            foreach (object? item in EventsGrid.SelectedItems)
            {
                if (item is ClefLineViewModel line)
                {
                    selected.Add(line);
                }
            }
            selected.Sort((x, y) => Math.Sign(x.Sort - y.Sort));
            return selected;
        }

        private async void CopyToClipboard(string text)
        {
            IClipboard? clipboard = TopLevel.GetTopLevel(this)?.Clipboard;
            if (clipboard != null && text.Length > 0)
            {
                await clipboard.SetTextAsync(text);
            }
        }

        private void CopySelected()
        {
            List<string> columns = [.. _customColumns.Keys];
            System.Text.StringBuilder sb = new();
            foreach (ClefLineViewModel line in GetSelectedInOrder())
            {
                sb.AppendLine(line.ToString(columns));
            }
            CopyToClipboard(sb.ToString());
        }

        private void CopySelectedClef()
        {
            System.Text.StringBuilder sb = new();
            foreach (ClefLineViewModel line in GetSelectedInOrder())
            {
                sb.AppendLine(line.Json);
            }
            CopyToClipboard(sb.ToString());
        }
        private void CopySelectedRefs()
        {
            System.Text.StringBuilder sb = new();
            foreach (ClefLineViewModel line in GetSelectedInOrder())
            {
                sb.AppendLine(line.Ref);
            }
            CopyToClipboard(sb.ToString());
        }

        private void PinSelected(ClefColor? fg)
        {
            foreach (object? item in EventsGrid.SelectedItems)
            {
                if (item is ClefLineViewModel line)
                {
                    line.Pin = true;
                    if (fg.HasValue)
                    {
                        line.PinForeground = fg.Value;
                    }
                }
            }
        }

        private void UnpinSelected()
        {
            foreach (object? item in EventsGrid.SelectedItems)
            {
                if (item is ClefLineViewModel line)
                {
                    line.Pin = false;
                }
            }
        }

        private void HideSelected()
        {
            foreach (object? item in EventsGrid.SelectedItems)
            {
                if (item is ClefLineViewModel line)
                {
                    line.Hide = true;
                }
            }
            _vm?.ApplyFilter.Execute(this);
        }

        private void HideAllFromSelected()
        {
            if (EventsGrid.SelectedItem is ClefLineViewModel line)
            {
                _vm?.HideAllEventIds.Execute(line.EventId);
            }
        }

        private void ShowSelected()
        {
            foreach (object? item in EventsGrid.SelectedItems)
            {
                if (item is ClefLineViewModel line)
                {
                    line.Hidden = false;
                }
            }
            _vm?.ApplyFilter.Execute(this);
        }

        // ---- keyboard shortcut routing from MainWindow ----------------------------------------

        private void OnUserAction(ClefViewModel.UserAction action, object? parameter)
        {
            switch (action)
            {
                case ClefViewModel.UserAction.Copy: CopySelected(); break;
                case ClefViewModel.UserAction.CopyClef: CopySelectedClef(); break;
                case ClefViewModel.UserAction.CopyRefs: CopySelectedRefs(); break;
                case ClefViewModel.UserAction.Pin: PinSelected(parameter as ClefColor?); break;
                case ClefViewModel.UserAction.Unpin: UnpinSelected(); break;
                case ClefViewModel.UserAction.Hide: HideSelected(); break;
                case ClefViewModel.UserAction.HideAllFromSelected: HideAllFromSelected(); break;
                case ClefViewModel.UserAction.Show: ShowSelected(); break;
                case ClefViewModel.UserAction.ToggleIgnoreFilter: if (_vm != null) _vm.Settings.ShowFiltered ^= true; break;
                case ClefViewModel.UserAction.ToggleIgnorePinned: if (_vm != null) _vm.Settings.ShowPinned ^= true; break;
                case ClefViewModel.UserAction.ToggleShowHiddenEvents: if (_vm != null) _vm.Settings.ShowHiddenEvents ^= true; break;
                case ClefViewModel.UserAction.ToggleFilterAll: if (_vm != null) _vm.Settings.FilterAll ^= true; break;
                case ClefViewModel.UserAction.FocusFilter: TextFilter.Focus(); break;
                case ClefViewModel.UserAction.FocusSearch: TextSearch.Focus(); break;
            }
        }

        // ---- context menu ---------------------------------------------------------------------

        private ContextMenu BuildContextMenu()
        {
            MenuItem pinMenu = new() { Header = "Pin Selected Entries" };
            foreach ((string name, ClefColor color) in PinPalette)
            {
                MenuItem mi = new() { Header = name, Foreground = ToBrush(color) };
                mi.Click += (_, _) => PinSelected(color);
                pinMenu.Items.Add(mi);
            }

            MenuItem copy = new() { Header = "Copy Selected Entries to Clipboard" };
            copy.Click += (_, _) => CopySelected();
            MenuItem copyClef = new() { Header = "Copy Selected Entries to Clipboard (clef format)" };
            copyClef.Click += (_, _) => CopySelectedClef();
            MenuItem copyRefs = new() { Header = "Copy References to Selected Entries (@filename:line)" };
            copyRefs.Click += (_, _) => CopySelectedRefs();
            MenuItem unpin = new() { Header = "Unpin Selected Entries" };
            unpin.Click += (_, _) => UnpinSelected();
            MenuItem hide = new() { Header = "Hide Selected Entries" };
            hide.Click += (_, _) => HideSelected();
            MenuItem hideAll = new() { Header = "Hide All Entries of the selected Event Type" };
            hideAll.Click += (_, _) => HideAllFromSelected();
            MenuItem show = new() { Header = "Show Selected Entries" };
            show.Click += (_, _) => ShowSelected();

            ContextMenu menu = new();
            menu.Items.Add(copy);
            menu.Items.Add(copyClef);
            menu.Items.Add(copyRefs);
            menu.Items.Add(pinMenu);
            menu.Items.Add(unpin);
            menu.Items.Add(hide);
            menu.Items.Add(hideAll);
            menu.Items.Add(show);
            return menu;
        }

        // ---- filter / search text boxes -------------------------------------------------------

        private void TextFilter_KeyDown(object? sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter && _vm != null)
            {
                _vm.TextFilter = TextFilter.Text;
                _vm.ApplyFilter.Execute(this);
            }
        }

        private void ButtonApplyTextFilter_Click(object? sender, global::Avalonia.Interactivity.RoutedEventArgs e)
        {
            if (_vm != null)
            {
                _vm.TextFilter = TextFilter.Text;
                _vm.ApplyFilter.Execute(this);
            }
        }

        private void TextDatePosition_KeyDown(object? sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter && _vm != null)
            {
                try
                {
                    _vm.DatePosition = TextDatePosition.Text;
                    DataValidationErrors.SetError(TextDatePosition, null);
                }
                catch (Exception ex) when (ex is FormatException or ArgumentOutOfRangeException)
                {
                    // not a valid timestamp (or out of range): mark the input, like WPF's ValidatesOnExceptions
                    DataValidationErrors.SetError(TextDatePosition, ex);
                }
            }
        }

        private void TextDatePosition_TextChanged(object? sender, TextChangedEventArgs e)
        {
            // the user edits the input or a new position is displayed: the error no longer applies
            DataValidationErrors.SetError(TextDatePosition, null);
        }

        private void TextSearch_KeyDown(object? sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter && _vm != null)
            {
                _vm.TextSearch = TextSearch.Text;
                bool up = e.KeyModifiers.HasFlag(KeyModifiers.Shift);
                _vm.Search.Execute(up ? ClefViewModel.SearchDirection.Up : ClefViewModel.SearchDirection.Down);
            }
        }

        private void ButtonTextSearchDown_Click(object? sender, global::Avalonia.Interactivity.RoutedEventArgs e)
        {
            if (_vm != null)
            {
                _vm.TextSearch = TextSearch.Text;
                _vm.Search.Execute(ClefViewModel.SearchDirection.Down);
            }
        }

        private void ButtonTextSearchUp_Click(object? sender, global::Avalonia.Interactivity.RoutedEventArgs e)
        {
            if (_vm != null)
            {
                _vm.TextSearch = TextSearch.Text;
                _vm.Search.Execute(ClefViewModel.SearchDirection.Up);
            }
        }
    }
}
