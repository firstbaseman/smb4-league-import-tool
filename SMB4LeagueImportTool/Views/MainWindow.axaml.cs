using Avalonia;
using Avalonia.Controls;
using Avalonia.Data.Converters;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Threading;
using SMB4LeagueImportTool.ViewModels;
using System.ComponentModel;

namespace SMB4LeagueImportTool.Views
{
    public sealed partial class MainWindow : Window
    {
        /// <summary>Arrow for the sorted column: up for ascending, nothing when unsorted.</summary>
        public static readonly FuncValueConverter<bool?, Geometry?> SortGlyph = new(ascending =>
            ascending switch
            {
                true => Geometry.Parse("M0,5 L4,0 L8,5 Z"),
                false => Geometry.Parse("M0,0 L8,0 L4,5 Z"),
                null => null
            });

        private MainWindowViewModel? _viewModel;
        private IInputElement? _focusBeforeBusy;
        private bool _closeConfirmed;

        public MainWindow()
        {
            InitializeComponent();
            AddHandler(KeyDownEvent, WindowShortcut, RoutingStrategies.Tunnel);
            SizeChanged += (_, e) =>
            {
                bool compact = IsCompact(e.NewSize);
                Classes.Set("compact", compact);
                Classes.Set("medium", !compact && e.NewSize.Width < 1120);
                bool wasCompact = IsCompact(e.PreviousSize);
                if (_viewModel != null && compact && (!wasCompact || e.PreviousSize.Width == 0))
                    _viewModel.DetailsOpen = false;
            };

            LeaguesTable.ContainerPrepared += (_, e) =>
                e.Container.Classes.Set("locked", e.Container.DataContext is LeagueGridRow { IsDefaultLeague: true });
            LeaguesTable.AddHandler(Button.ClickEvent, LeaguesTable_Click);
            LeaguesTable.AddHandler(KeyDownEvent, LeaguesTable_KeyDown, RoutingStrategies.Tunnel);
        }

        private static bool IsCompact(Size size) => size.Width < 960 || size.Height < 590;

        private void WindowShortcut(object? sender, KeyEventArgs e)
        {
            if (_viewModel is not { IsIdle: true, IsDataLoaded: true } model)
                return;

            if (e.Key == Key.Escape && e.KeyModifiers == KeyModifiers.None)
            {
                if (model.ShowMissingOnly)
                    model.ToggleMissingCommand.Execute(null);
                else if (model.CanSearch && model.Search.Length > 0)
                    model.Search = string.Empty;
                else if (model.HasNotice)
                    model.DismissNoticeCommand.Execute(null);
                else
                    return;

                e.Handled = true;
                return;
            }

            if (e.Key != Key.F || e.KeyModifiers != KeyModifiers.Control ||
                !SearchBox.IsEffectivelyEnabled || !SearchBox.IsEffectivelyVisible)
                return;

            SearchBox.Focus();
            SearchBox.SelectAll();
            e.Handled = true;
        }

        private void CloseDetails(object? sender, RoutedEventArgs e)
        {
            if (_viewModel != null) _viewModel.DetailsOpen = false;
        }

        private void ShowDetails(object? sender, RoutedEventArgs e)
        {
            if (_viewModel != null) _viewModel.DetailsOpen = true;
        }

        private async void CopyGuid(object? sender, RoutedEventArgs e)
        {
            if (_viewModel?.SelectedRow is { Unreadable: false } row && Clipboard != null)
            {
                await Clipboard.SetTextAsync(row.DisplayGuid);
                _viewModel?.AnnounceCopy($"Copied the GUID for {row.Name}.");
            }
        }

        private async void CopyFileName(object? sender, RoutedEventArgs e)
        {
            if (_viewModel?.SelectedRow is { Missing: false } row && Clipboard != null)
            {
                await Clipboard.SetTextAsync(row.Model.Info.SaveFileName);
                _viewModel?.AnnounceCopy($"Copied the filename for {row.Name}.");
            }
        }

        protected override void OnDataContextChanged(EventArgs e)
        {
            base.OnDataContextChanged(e);

            if (_viewModel is not null)
            {
                _viewModel.CloseRequested -= ViewModel_CloseRequested;
                _viewModel.PropertyChanged -= ViewModel_PropertyChanged;
            }

            _viewModel = DataContext as MainWindowViewModel;

            if (_viewModel is not null)
            {
                if (IsCompact(new Size(Width, Height)))
                    _viewModel.DetailsOpen = false;
                _viewModel.CloseRequested += ViewModel_CloseRequested;
                _viewModel.PropertyChanged += ViewModel_PropertyChanged;
            }
        }

        // Runs after the window is visible, so startup warnings appear on top of it.
        protected override async void OnOpened(EventArgs e)
        {
            base.OnOpened(e);

            // Leave room for window chrome on small desktops and handhelds.
            if (Screens.ScreenFromWindow(this) is { } screen)
            {
                Width = Math.Min(Width, Math.Max(MinWidth, screen.WorkingArea.Width / screen.Scaling - 32));
                Height = Math.Min(Height, Math.Max(MinHeight, screen.WorkingArea.Height / screen.Scaling - 72));
            }

            if (_viewModel is not null)
                await _viewModel.InitializeAsync();
        }

        protected override async void OnClosing(WindowClosingEventArgs e)
        {
            base.OnClosing(e);

            if (e.Cancel || _closeConfirmed || _viewModel is null)
                return;

            var closing = _viewModel.TryCloseAsync();

            if (closing.IsCompletedSuccessfully)
            {
                e.Cancel = !closing.Result;
                return;
            }

            // A dialog is open. Keep the window until it is answered, then close again.
            e.Cancel = true;

            if (await closing)
            {
                _closeConfirmed = true;
                Close();
            }
        }

        private void ViewModel_CloseRequested(object? sender, EventArgs e) => Close();

        // Controls are disabled while busy, which drops keyboard focus. Put it back afterwards.
        private void ViewModel_PropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(MainWindowViewModel.SelectedRow))
                DetailsScroll.ScrollToHome();

            if (e.PropertyName == nameof(MainWindowViewModel.IsDataLoaded) && _viewModel!.IsDataLoaded)
                Dispatcher.UIThread.Post(() => SearchBox.Focus());

            if (e.PropertyName != nameof(MainWindowViewModel.IsBusy))
                return;

            if (_viewModel!.IsBusy)
            {
                _focusBeforeBusy = FocusManager?.GetFocusedElement();
                return;
            }

            Dispatcher.UIThread.Post(() =>
            {
                if (_focusBeforeBusy is null || FocusManager?.GetFocusedElement() is not (null or MainWindow))
                    return;

                if (!_focusBeforeBusy.Focus())
                    FocusSelectedRow();

                _focusBeforeBusy = null;
            });
        }

        // The checkbox handles the click itself, so the row would not become selected.
        private void LeaguesTable_Click(object? sender, RoutedEventArgs e)
        {
            if (e.Source is CheckBox { DataContext: LeagueGridRow row })
            {
                if (_viewModel?.VisibleRows.Contains(row) == true) LeaguesTable.SelectedItem = row;
                FocusSelectedRow();
            }
        }

        private async void LeaguesTable_KeyDown(object? sender, KeyEventArgs e)
        {
            // The header button keeps its own keyboard handling.
            if (e.Source is Button || LeaguesTable.SelectedItem is not LeagueGridRow row)
                return;

            if (e.Key == Key.Space && e.KeyModifiers == KeyModifiers.None)
            {
                e.Handled = true;

                if (row.CanToggleRegistration)
                    row.IsRegistered = !row.IsRegistered;
            }
            else if (Application.Current?.PlatformSettings?.HotkeyConfiguration.Copy
                         .Any(gesture => gesture.Matches(e)) == true)
            {
                e.Handled = true;

                if (Clipboard is not null)
                {
                    await Clipboard.SetTextAsync(row.ClipboardText);
                    _viewModel?.AnnounceCopy($"Copied the row for {row.Name}.");
                }
            }
        }

        private void FocusSelectedRow()
        {
            if (LeaguesTable.SelectedIndex >= 0)
                LeaguesTable.ContainerFromIndex(LeaguesTable.SelectedIndex)?.Focus();
        }
    }
}
