using BunBot.App.Controls;
using BunBot.App.Views.Dialogs;
using BunBot.Models;
using BunBot.Services.Chat;
using BunBot.ViewModels;
using MaterialDesignThemes.Wpf;
using Microsoft.Win32;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace BunBot.App.Views.Settings
{
    public partial class SettingsWindow : Window
    {
        private bool _isCompact;
        private bool _isOpeningFolderDialog;
        private readonly SettingsViewModel _vm;
        private RippleButton? _activeNavButton;

        public SettingsWindow() : this(isCompact: false)
        {
        }

        public SettingsWindow(bool isCompact)
        {
            _isCompact = isCompact;
            InitializeComponent();

            _vm = ServiceLocator.Get<SettingsViewModel>();
            DataContext = _vm;

            ApplyResponsiveLayout();

            RootCard.SizeChanged += (_, _) =>
            {
                RootCard.Clip = new RectangleGeometry(
                    new Rect(0, 0, RootCard.ActualWidth, RootCard.ActualHeight), 28, 28);
            };

            _vm.CloseRequested += OnCloseRequested;
            _vm.ExportDataRequested += OnExportDataRequested;
            _vm.ImportDataRequested += OnImportDataRequested;
            _vm.DeleteAllChatsRequested += OnDeleteAllChatsRequested;
            _vm.DeleteModelRequested += OnDeleteModelRequested;
            _vm.DownloadModelRequested += OnDownloadModelRequested;
            _vm.ChangeModelsDirectoryRequested += OnChangeModelsDirectoryRequested;

            Closed += (_, _) =>
            {
                _vm.CloseRequested -= OnCloseRequested;
                _vm.ExportDataRequested -= OnExportDataRequested;
                _vm.ImportDataRequested -= OnImportDataRequested;
                _vm.DeleteAllChatsRequested -= OnDeleteAllChatsRequested;
                _vm.DeleteModelRequested -= OnDeleteModelRequested;
                _vm.DownloadModelRequested -= OnDownloadModelRequested;
                _vm.ChangeModelsDirectoryRequested -= OnChangeModelsDirectoryRequested;
            };

            Loaded += (_, _) =>
            {
                AnimateOpen();
                ApplyInitialNavigationState();
            };
        }

        public void SetCompactMode(bool isCompact)
        {
            if (_isCompact == isCompact)
                return;

            _isCompact = isCompact;

            // Keep sub-page header full-width if a sub-page is currently open
            if (PageInstalled.Visibility == Visibility.Visible || PageDownload.Visibility == Visibility.Visible)
            {
                Width = _isCompact ? 320 : 600;
                Height = 480;
                PageInstalled.ShowDescription = !_isCompact;
                PageDownload.ShowDescription = !_isCompact;
                return;
            }

            ApplyResponsiveLayout();
        }

        private void ApplyResponsiveLayout()
        {
            if (_isCompact)
            {
                Width = 320;
                Height = 480;
                NavPanel.Visibility = Visibility.Collapsed;
                NavColumn.Width = new GridLength(0);
                GapColumn.Width = new GridLength(0);
                TopTabsBar.Visibility = Visibility.Visible;
                PageInstalled.ShowDescription = false;
                PageDownload.ShowDescription = false;
            }
            else
            {
                Width = 600;
                Height = 480;
                NavPanel.Visibility = Visibility.Visible;
                NavColumn.Width = new GridLength(176);
                GapColumn.Width = new GridLength(32);
                TopTabsBar.Visibility = Visibility.Collapsed;
                PageInstalled.ShowDescription = true;
                PageDownload.ShowDescription = true;
            }
        }

        private void OnCloseRequested() => CloseButton_Click(this, new RoutedEventArgs());
        private async void OnExportDataRequested() => await OnExportDataRequestedAsync();
        private async void OnImportDataRequested() => await OnImportDataRequestedAsync();
        private async void OnDeleteAllChatsRequested() => await OnDeleteAllChatsRequestedAsync();
        private async void OnDeleteModelRequested(ModelMetadata model) => await OnDeleteModelRequestedAsync(_vm, model);
        private async void OnDownloadModelRequested(ModelMetadata model) => await OnDownloadModelRequestedAsync(_vm, model);
        private async void OnChangeModelsDirectoryRequested() => await OnChangeModelsDirectoryRequestedAsync();

        #region Settings Actions

        private async Task OnExportDataRequestedAsync()
        {
            var dlg = new SaveFileDialog
            {
                Title = "Export chats",
                Filter = "JSON files (*.json)|*.json|All files (*.*)|*.*",
                FileName = "bunbot-export.json"
            };
            if (dlg.ShowDialog() == true)
            {
                await ServiceLocator.Get<DataTransferService>().ExportChatsAsync(dlg.FileName);
            }
        }

        private async Task OnImportDataRequestedAsync()
        {
            var dlg = new OpenFileDialog
            {
                Title = "BunBot - Import chats",
                Filter = "JSON files (*.json)|*.json|All files (*.*)|*.*"
            };
            if (dlg.ShowDialog() == true)
            {
                await ServiceLocator.Get<DataTransferService>().ImportChatsAsync(dlg.FileName);
                await ServiceLocator.Get<MainViewModel>().Sidebar.LoadChatsAsync();
            }
        }

        private async Task OnDeleteAllChatsRequestedAsync()
        {
            var res = await DialogHost.Show(new DeleteAllChatsDialog(), "SettingsDialog");
            if (res is string s && s == "DeleteAll")
            {
                await ServiceLocator.Get<ChatService>().DeleteAllChatsAsync();
                await ServiceLocator.Get<MainViewModel>().Sidebar.LoadChatsAsync();
            }
        }

        private async Task OnDeleteModelRequestedAsync(SettingsViewModel vm, ModelMetadata model)
        {
            var res = await DialogHost.Show(new DeleteInstalledModelDialog(model.Name), "SettingsDialog");
            if (res is string s && s == "Delete")
            {
                await vm.ConfirmDeleteModelAsync(model);
                await ServiceLocator.Get<MainViewModel>().ModelSelector.LoadInstalledModelsAsync();
            }
        }

        private async Task OnDownloadModelRequestedAsync(SettingsViewModel vm, ModelMetadata model)
        {
            var sizeText = model.SizeBytes > 0 ? model.FormattedSize : string.Empty;
            var dialog = new DownloadModelDialog(model.Name, model.ParameterSize, sizeText);
            var res = await DialogHost.Show(dialog, "SettingsDialog");
            if (res is string s && s == "Download")
            {
                await vm.DownloadModelAsync(model);
                await ServiceLocator.Get<MainViewModel>().ModelSelector.LoadInstalledModelsAsync();
            }
        }

        private async Task OnChangeModelsDirectoryRequestedAsync()
        {
            if (_isOpeningFolderDialog)
                return;

            _isOpeningFolderDialog = true;
            try
            {
                var safeInitialDir = await ResolveSafeInitialDirectoryAsync(_vm.ModelsDirectory);

                var dlg = new OpenFolderDialog
                {
                    Title = "Select default models download folder"
                };

                if (!string.IsNullOrEmpty(safeInitialDir))
                    dlg.InitialDirectory = safeInitialDir;

                if (dlg.ShowDialog(this) == true && !string.IsNullOrWhiteSpace(dlg.FolderName))
                {
                    try
                    {
                        await _vm.SetModelsDirectoryAsync(dlg.FolderName);
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show(
                            this,
                            $"Could not use the selected folder:\n{ex.Message}",
                            "Download location",
                            MessageBoxButton.OK,
                            MessageBoxImage.Warning);
                    }
                }
            }
            finally
            {
                _isOpeningFolderDialog = false;
            }
        }

        private static async Task<string?> ResolveSafeInitialDirectoryAsync(string? preferredPath)
        {
            var candidates = new List<string>();

            if (!string.IsNullOrWhiteSpace(preferredPath))
            {
                candidates.Add(preferredPath);
                try
                {
                    var parent = System.IO.Path.GetDirectoryName(preferredPath.TrimEnd(System.IO.Path.DirectorySeparatorChar, System.IO.Path.AltDirectorySeparatorChar));
                    if (!string.IsNullOrWhiteSpace(parent))
                        candidates.Add(parent);
                }
                catch
                {
                    // Ignore malformed saved paths and fall back below.
                }
            }

            var defaultModelsDir = System.IO.Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "BunBot", "Models");
            candidates.Add(defaultModelsDir);

            var documentsDir = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            if (!string.IsNullOrWhiteSpace(documentsDir))
                candidates.Add(documentsDir);

            var userProfileDir = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            if (!string.IsNullOrWhiteSpace(userProfileDir))
                candidates.Add(userProfileDir);

            var checkedUnreachableRoots = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var candidate in candidates.Distinct(StringComparer.OrdinalIgnoreCase))
            {
                string? root = null;
                try
                {
                    root = System.IO.Path.GetPathRoot(candidate);
                }
                catch
                {
                    continue;
                }

                if (!string.IsNullOrWhiteSpace(root) && checkedUnreachableRoots.Contains(root))
                    continue;

                var reachable = await ProbeDirectoryExistsAsync(candidate, TimeSpan.FromMilliseconds(750));
                if (reachable)
                    return candidate;

                // Avoid stalling again on other paths from the same disconnected drive/share.
                if (!string.IsNullOrWhiteSpace(root))
                {
                    var rootReachable = await ProbeDirectoryExistsAsync(root, TimeSpan.FromMilliseconds(500));
                    if (!rootReachable)
                        checkedUnreachableRoots.Add(root);
                }
            }

            return null;
        }

        private static async Task<bool> ProbeDirectoryExistsAsync(string path, TimeSpan timeout)
        {
            var probeTask = Task.Run(() =>
            {
                try
                {
                    return System.IO.Directory.Exists(path);
                }
                catch
                {
                    return false;
                }
            });

            var completed = await Task.WhenAny(probeTask, Task.Delay(timeout));
            return completed == probeTask && await probeTask;
        }

        #endregion

        #region Open / Close Events & Properites

        //  Open / Close animations
        private void AnimateOpen()
        {
            var card = (Border)Content;

            // Fade in
            card.BeginAnimation(OpacityProperty, Anim(0, 1));

            // Slide up
            CardTranslate.BeginAnimation(TranslateTransform.YProperty, Anim(24, 0));
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            var card = (Border)Content;
            var fade = Anim(1, 0);
            var slide = Anim(0, 24);

            fade.Completed += (_, _) =>
            {
                // Notify MainWindow to hide scrim and restore focus before closing
                RaiseEvent(new RoutedEventArgs(ClosingAnimationCompleteEvent));
                Owner?.Activate();
                Close();
            };

            card.BeginAnimation(OpacityProperty, fade);
            CardTranslate.BeginAnimation(TranslateTransform.YProperty, slide);
        }

        //  Custom routed event — MainWindow listens this to fade out the scrim at the right time
        public static readonly RoutedEvent ClosingAnimationCompleteEvent =
            EventManager.RegisterRoutedEvent(
                "ClosingAnimationComplete",
                RoutingStrategy.Bubble,
                typeof(RoutedEventHandler),
                typeof(SettingsWindow));

        public event RoutedEventHandler ClosingAnimationComplete
        {
            add => AddHandler(ClosingAnimationCompleteEvent, value);
            remove => RemoveHandler(ClosingAnimationCompleteEvent, value);
        }

        #endregion

        #region Tab navigation

        private void NavGeneral_Click(object sender, RoutedEventArgs e)
            => SelectTab(NavGeneral);

        private void NavModels_Click(object sender, RoutedEventArgs e)
            => SelectTab(NavModels);

        private void NavData_Click(object sender, RoutedEventArgs e)
            => SelectTab(NavData);

        private void NavAbout_Click(object sender, RoutedEventArgs e)
            => SelectTab(NavAbout);

        private void ApplyInitialNavigationState()
        {
            var initialTab = _vm.ActiveTab switch
            {
                SettingsTab.Models => NavModels,
                SettingsTab.Data => NavData,
                SettingsTab.About => NavAbout,
                _ => NavGeneral
            };
            SelectTab(initialTab);

            if (_vm.ActiveTab == SettingsTab.Models)
            {
                if (_vm.ModelsSubPage == ModelsSubPage.Download)
                {
                    OpenSubPage(
                        PageDownload,
                        (TranslateTransform?)PageDownload.RenderTransform ?? new TranslateTransform(),
                        "Download models",
                        animate: false);
                }
                else if (_vm.ModelsSubPage == ModelsSubPage.Installed)
                {
                    OpenSubPage(
                        PageInstalled,
                        (TranslateTransform?)PageInstalled.RenderTransform ?? new TranslateTransform(),
                        "Installed models",
                        animate: false);
                }
            }
        }

        private void SelectTab(RippleButton navBtn)
        {
            if (_activeNavButton != null)
                _activeNavButton.IsToggled = false;

            navBtn.IsToggled = true;
            _activeNavButton = navBtn;

            _vm.ActiveTab = navBtn == NavModels ? SettingsTab.Models
                : navBtn == NavData ? SettingsTab.Data
                : navBtn == NavAbout ? SettingsTab.About
                : SettingsTab.General;

            TabGeneral.Visibility = navBtn == NavGeneral ? Visibility.Visible : Visibility.Collapsed;
            TabModels.Visibility = navBtn == NavModels ? Visibility.Visible : Visibility.Collapsed;
            TabData.Visibility = navBtn == NavData ? Visibility.Visible : Visibility.Collapsed;
            TabAbout.Visibility = navBtn == NavAbout ? Visibility.Visible : Visibility.Collapsed;

            UpdateTopTabIndicator(navBtn);
        }

        private void UpdateTopTabIndicator(RippleButton activeBtn)
        {
            var primary = (Brush)FindResource("PrimaryBrush");
            var onSurface = (Brush)FindResource("OnSurfaceBrush");
            var onSurfaceVariant = (Brush)FindResource("OnSurfaceVariantBrush");

            var tabs = new[]
            {
                (NavGeneral, TopTabGeneralBorder, TopTabGeneralText),
                (NavModels, TopTabModelsBorder, TopTabModelsText),
                (NavData, TopTabDataBorder, TopTabDataText),
                (NavAbout, TopTabAboutBorder, TopTabAboutText),
            };

            foreach (var (btn, border, text) in tabs)
            {
                bool active = btn == activeBtn;
                border.BorderBrush = active ? primary : Brushes.Transparent;
                text.Foreground = active ? onSurface : onSurfaceVariant;
            }
        }


        // Sub-page navigation
        // Called by ModelsTab via events
        private void TabModels_InstalledRequested(object sender, RoutedEventArgs e)
        {
            _vm.NavigateModelsSubPageCommand.Execute(ModelsSubPage.Installed);
            OpenSubPage(PageInstalled, (TranslateTransform?)PageInstalled.RenderTransform ?? new TranslateTransform(), "Installed models");
        }

        private void TabModels_DownloadRequested(object sender, RoutedEventArgs e)
        {
            _vm.NavigateModelsSubPageCommand.Execute(ModelsSubPage.Download);
            OpenSubPage(PageDownload, (TranslateTransform?)PageDownload.RenderTransform ?? new TranslateTransform(), "Download models");
        }

        private void OpenSubPage(UIElement page, TranslateTransform translate, string title, bool animate = true)
        {
            // Switch heading
            TitleText.Visibility = Visibility.Collapsed;
            SubPageHeader.Visibility = Visibility.Visible;
            SubPageTitle.Text = title;

            // Collapse nav & top tabs
            NavPanel.Visibility = Visibility.Collapsed;
            TopTabsBar.Visibility = Visibility.Collapsed;
            NavColumn.Width = new GridLength(0);
            GapColumn.Width = new GridLength(0);

            // Show page (slide in when navigating interactively, snap directly when deep-linking)
            page.Visibility = Visibility.Visible;
            if (animate)
            {
                translate.BeginAnimation(TranslateTransform.XProperty, Anim(600, 0));
            }
            else
            {
                translate.BeginAnimation(TranslateTransform.XProperty, null);
                translate.X = 0;
            }
        }

        private void BackButton_Click(object sender, RoutedEventArgs e)
        {
            _vm.ModelsSubPage = ModelsSubPage.None;

            // Slide out whichever sub-page is visible
            if (PageInstalled.Visibility == Visibility.Visible)
                CloseSubPage(PageInstalled, (TranslateTransform?)PageInstalled.RenderTransform ?? new TranslateTransform());

            else if (PageDownload.Visibility == Visibility.Visible)
                CloseSubPage(PageDownload, (TranslateTransform?)PageDownload.RenderTransform ?? new TranslateTransform());

            // Restore heading
            TitleText.Visibility = Visibility.Visible;
            SubPageHeader.Visibility = Visibility.Collapsed;

            // Restore nav for active layout mode
            if (_isCompact)
            {
                TopTabsBar.Visibility = Visibility.Visible;
            }
            else
            {
                NavPanel.Visibility = Visibility.Visible;
                NavColumn.Width = new GridLength(176);
                GapColumn.Width = new GridLength(32);
            }
        }

        private void CloseSubPage(UIElement page, TranslateTransform translate)
        {
            var anim = Anim(0, 600);
            anim.Completed += (_, _) => page.Visibility = Visibility.Collapsed;
            translate.BeginAnimation(TranslateTransform.XProperty, anim);
        }

        #endregion

        #region Help Function

        //  Animation factory

        //  M3 animation: 400ms, cubic-bezier(0.2, 0, 0, 1)
        private const double Duration = 0.4;
        private static readonly KeySpline M3 = new(0.2, 0, 0, 1);
        private static DoubleAnimationUsingKeyFrames Anim(double from, double to)
        {
            var a = new DoubleAnimationUsingKeyFrames();
            a.KeyFrames.Add(new SplineDoubleKeyFrame(
                from, KeyTime.FromTimeSpan(TimeSpan.Zero)));
            a.KeyFrames.Add(new SplineDoubleKeyFrame(
                to,
                KeyTime.FromTimeSpan(TimeSpan.FromSeconds(Duration)),
                M3));
            return a;
        }

        #endregion

    }
}
