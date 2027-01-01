using BunBot.App.Services;
using BunBot.App.Views.Dialogs;
using BunBot.App.Views.Settings;
using BunBot.App.Views.UserControls;
using BunBot.Models;
using BunBot.Services.Runtime;
using BunBot.Services.Updates;
using BunBot.ViewModels;
using BunBot.ViewModels.Base;
using MaterialDesignThemes.Wpf;
using Microsoft.Win32;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace BunBot.App.Views
{
    public partial class MainWindow : Window
    {
        private const double SmallBreakpoint = 800;

        private readonly MainViewModel _mainViewModel;
        private readonly TrayService _trayService;
        private readonly DispatcherTimer _toastTimer;
        private readonly TranslateTransform _sidebarTranslate = new();
        private bool _isSmallLayout;
        private bool _isDrawerOpen;
        private bool _isSearchOpen;
        private bool _isExplicitExit;

        public MainWindow()
        {
            InitializeComponent();
            ClampInitialWindowSizeToWorkArea();

            _mainViewModel = ServiceLocator.Get<MainViewModel>();
            DataContext = _mainViewModel;
            SideBar.RenderTransform = _sidebarTranslate;

            _trayService = new TrayService();
            _trayService.RestoreRequested += () => Dispatcher.Invoke(RestoreFromTray);
            _trayService.ExitRequested += () => Dispatcher.Invoke(() =>
            {
                _isExplicitExit = true;
                Close();
            });

            _toastTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(4) };
            _toastTimer.Tick += (_, _) =>
            {
                _toastTimer.Stop();
                ToastBanner.Visibility = Visibility.Collapsed;
            };

            WireEvents();

            Loaded += async (_, _) =>
            {
                UpdateResponsiveLayout(ActualWidth);
                await _mainViewModel.InitializeAsync();
                SyncChatViewState();
                SyncTopBarState();
                _ = CheckStartupUpdateAsync();
            };

            SizeChanged += (_, _) => UpdateResponsiveLayout(ActualWidth);
        }

        private void ClampInitialWindowSizeToWorkArea()
        {
            var workArea = SystemParameters.WorkArea;
            if (workArea.Width <= 0 || workArea.Height <= 0)
                return;

            var maxWidth = Math.Max(MinWidth, workArea.Width * 0.92);
            var maxHeight = Math.Max(MinHeight, workArea.Height * 0.92);

            if (Width > maxWidth)
                Width = maxWidth;
            if (Height > maxHeight)
                Height = maxHeight;

            WindowStartupLocation = WindowStartupLocation.Manual;
            Left = workArea.Left + Math.Max(0, (workArea.Width - Width) / 2.0);
            Top = workArea.Top + Math.Max(0, (workArea.Height - Height) / 2.0);
        }

        private void WireEvents()
        {
            _mainViewModel.SettingsWindowRequested += OpenSettingsWindow;

            _mainViewModel.Chat.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName is nameof(ChatViewModel.CurrentChat)
                    or nameof(ChatViewModel.IsTemporaryMode)
                    or nameof(ChatViewModel.IsNewChat))
                {
                    SyncChatViewState();
                    SyncTopBarState();
                }
            };

            _mainViewModel.Chat.Messages.CollectionChanged += (_, _) => SyncChatViewState();

            _mainViewModel.ModelSelector.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName == nameof(ModelSelectorViewModel.ActiveModel))
                    SyncTopBarState();
            };

            _mainViewModel.Settings.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName is nameof(SettingsViewModel.ActiveDownloadSummary)
                    or nameof(SettingsViewModel.HasActiveDownloads))
                {
                    _trayService.UpdateStatus(_mainViewModel.Settings.ActiveDownloadSummary);
                }
            };

            _mainViewModel.Chat.AttachFileRequested += OnAttachFileRequested;
            _mainViewModel.Chat.NotificationRequested += ShowToast;

            // Sidebar commands & drawer closing
            SideBar.SearchCommand = new RelayCommand(OpenSearchPopup);
            SideBar.DeleteChatCommand = new AsyncRelayCommand(async p =>
            {
                var chatId = p as string ?? (p as Chat)?.Id;
                if (!string.IsNullOrEmpty(chatId))
                    await ConfirmAndDeleteChatAsync(chatId);
            });
            SideBar.CloseDrawerRequested += CloseDrawer;

            _mainViewModel.Sidebar.ChatSelected += _ =>
            {
                if (_isDrawerOpen)
                    CloseDrawer();
            };
            _mainViewModel.Sidebar.NewChatRequested += () =>
            {
                if (_isDrawerOpen)
                    CloseDrawer();
            };

            // TopBar events
            TopBarControl.HamburgerClicked += OpenDrawer;
            TopBarControl.DeleteChatCommand = new AsyncRelayCommand(async _ =>
            {
                if (_mainViewModel.Chat.CurrentChat is { } chat)
                    await ConfirmAndDeleteChatAsync(chat.Id);
            });

            // SearchPopup events
            SearchPopupControl.CloseRequested += CloseSearchPopup;
            SearchPopupControl.ChatSelected += chat =>
            {
                _mainViewModel.Sidebar.SelectedChat = chat;
            };
        }

        #region Chat & TopBar State

        private void SyncChatViewState()
        {
            var chat = _mainViewModel.Chat;
            TemporaryChatViewControl.Visibility = chat.IsTemporaryMode ? Visibility.Visible : Visibility.Collapsed;
            var hasActiveConversation = chat.CurrentChat != null || chat.Messages.Count > 0;
            ChatViewControl.Visibility = !chat.IsTemporaryMode && hasActiveConversation ? Visibility.Visible : Visibility.Collapsed;
            NewChatViewControl.Visibility = !chat.IsTemporaryMode && !hasActiveConversation ? Visibility.Visible : Visibility.Collapsed;
        }

        private void SyncTopBarState()
        {
            var chatVm = _mainViewModel.Chat;
            var selectorVm = _mainViewModel.ModelSelector;

            if (chatVm.IsTemporaryMode)
            {
                TopBarControl.Mode = TopBarMode.TemporaryActive;
                TopBarControl.IsModelLocked = false;
                TopBarControl.SelectedModel = selectorVm.ActiveModel;
            }
            else if (chatVm.CurrentChat != null)
            {
                TopBarControl.Mode = TopBarMode.ExistingChat;
                TopBarControl.IsModelLocked = true;

                var boundModel = selectorVm.InstalledModels
                    .FirstOrDefault(m => m.Id == chatVm.CurrentChat.ModelId);
                TopBarControl.SelectedModel = boundModel ?? new ModelMetadata
                {
                    Id = chatVm.CurrentChat.ModelId,
                    Name = chatVm.CurrentChat.ModelId
                };
            }
            else
            {
                TopBarControl.Mode = TopBarMode.NewChat;
                TopBarControl.IsModelLocked = false;
                TopBarControl.SelectedModel = selectorVm.ActiveModel;
            }
        }

        private async Task ConfirmAndDeleteChatAsync(string chatId)
        {
            var res = await DialogHost.Show(new DeleteChatDialog(), "RootDialog");
            if (res is string s && s == "Delete")
            {
                _mainViewModel.Sidebar.DeleteChatCommand.Execute(chatId);
                if (_mainViewModel.Chat.CurrentChat?.Id == chatId)
                    _mainViewModel.Chat.ClearChat();
            }
        }

        private void OnAttachFileRequested()
        {
            var dlg = new OpenFileDialog
            {
                Title = "Attach documents",
                Multiselect = true,
                Filter = "Supported Documents (*.pdf;*.docx;*.txt;*.md)|*.pdf;*.docx;*.txt;*.md|All Files (*.*)|*.*"
            };

            if (dlg.ShowDialog(this) == true)
                _mainViewModel.Chat.AddAttachments(dlg.FileNames);
        }

        private void ShowToast(string message)
        {
            ToastText.Text = message;
            ToastBanner.Visibility = Visibility.Visible;
            _toastTimer.Stop();
            _toastTimer.Start();
        }

        private void DownloadPill_Click(object sender, MouseButtonEventArgs e)
        {
            if (_mainViewModel.OpenDownloadModelsCommand.CanExecute(null))
                _mainViewModel.OpenDownloadModelsCommand.Execute(null);
        }

        private void RestoreFromTray()
        {
            Show();
            if (WindowState == WindowState.Minimized)
                WindowState = WindowState.Normal;
            Activate();
        }

        private async Task CheckStartupUpdateAsync()
        {
            try
            {
                var updateService = ServiceLocator.Get<IAppUpdateService>();
                var update = await updateService.CheckForUpdatesAsync();
                if (update == null || DialogHost.IsDialogOpen("RootDialog"))
                    return;

                await DialogHost.Show(new UpdateAvailableDialog(update, updateService), "RootDialog");
            }
            catch
            {
                // Ignore update failures offline or when running unpackaged
            }
        }

        protected override void OnClosing(CancelEventArgs e)
        {
            if (!_isExplicitExit && _mainViewModel.Settings.HasActiveDownloads)
            {
                e.Cancel = true;
                Hide();
                _trayService.ShowBalloon("BunBot", "Model download continues in the background. Click the tray icon to reopen.");
                return;
            }

            _mainViewModel.Settings.CancelAllDownloads();
            ServiceLocator.Get<IModelRuntime>().UnloadModel();
            _trayService.Dispose();
            base.OnClosing(e);
        }

        #endregion

        #region Responsive Layout, Drawer & Search Popup

        private void UpdateResponsiveLayout(double width)
        {
            bool small = width > 0 && width < SmallBreakpoint;
            if (small == _isSmallLayout && IsLoaded)
                return;

            _isSmallLayout = small;
            TopBarControl.ShowHamburger = small;

            if (small)
            {
                SidebarColumn.Width = new GridLength(0);
                Grid.SetColumnSpan(SideBar, 2);
                SideBar.IsOverlayMode = true;

                if (!_isDrawerOpen)
                {
                    SideBar.Visibility = Visibility.Collapsed;
                    _sidebarTranslate.X = -280;
                }
            }
            else
            {
                _isDrawerOpen = false;
                SidebarColumn.Width = GridLength.Auto;
                Grid.SetColumnSpan(SideBar, 1);
                Panel.SetZIndex(SideBar, 0);
                SideBar.IsOverlayMode = false;
                SideBar.Visibility = Visibility.Visible;
                _sidebarTranslate.BeginAnimation(TranslateTransform.XProperty, null);
                _sidebarTranslate.X = 0;

                if (!_isSearchOpen && !_mainViewModel.IsSettingsOpened)
                    HideScrim();
            }
        }

        private void OpenDrawer()
        {
            if (!_isSmallLayout || _isDrawerOpen) return;

            _isDrawerOpen = true;
            ShowScrim();
            Panel.SetZIndex(SideBar, 20);
            SideBar.Visibility = Visibility.Visible;

            var anim = new DoubleAnimation(-280, 0, TimeSpan.FromMilliseconds(220))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            };
            _sidebarTranslate.BeginAnimation(TranslateTransform.XProperty, anim);
        }

        private void CloseDrawer()
        {
            if (!_isDrawerOpen) return;

            _isDrawerOpen = false;
            var anim = new DoubleAnimation(_sidebarTranslate.X, -280, TimeSpan.FromMilliseconds(180))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseIn }
            };
            anim.Completed += (_, _) =>
            {
                if (!_isDrawerOpen)
                {
                    Panel.SetZIndex(SideBar, 0);
                    if (_isSmallLayout)
                        SideBar.Visibility = Visibility.Collapsed;
                }
            };
            _sidebarTranslate.BeginAnimation(TranslateTransform.XProperty, anim);

            if (!_isSearchOpen && !_mainViewModel.IsSettingsOpened)
                HideScrim();
        }

        private void OpenSearchPopup()
        {
            if (_isDrawerOpen)
                CloseDrawer();

            _isSearchOpen = true;
            ShowScrim();
            SearchPopupControl.Visibility = Visibility.Visible;
        }

        private void CloseSearchPopup()
        {
            if (!_isSearchOpen) return;

            _isSearchOpen = false;
            SearchPopupControl.Visibility = Visibility.Collapsed;
            _mainViewModel.Sidebar.SearchQuery = string.Empty;

            if (!_isDrawerOpen && !_mainViewModel.IsSettingsOpened)
                HideScrim();
        }

        private void ScrimOverlay_Click(object sender, MouseButtonEventArgs e)
        {
            if (_isSearchOpen)
                CloseSearchPopup();
            else if (_isDrawerOpen)
                CloseDrawer();
        }

        private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key != Key.Escape) return;

            if (_isSearchOpen)
            {
                e.Handled = true;
                CloseSearchPopup();
            }
            else if (_isDrawerOpen)
            {
                e.Handled = true;
                CloseDrawer();
            }
        }

        #endregion

        #region Settings Window & Scrim

        private void OpenSettingsWindow()
        {
            if (_isDrawerOpen)
                CloseDrawer();

            ShowScrim();

            var settingsWindow = new SettingsWindow(isCompact: ActualWidth < SmallBreakpoint)
            {
                Owner = this,
                WindowStartupLocation = WindowStartupLocation.Manual
            };

            void OnMainBoundsChanged(object? sender, EventArgs e)
            {
                settingsWindow.SetCompactMode(ActualWidth < SmallBreakpoint);
                CenterSettingsWindow(settingsWindow);
            }

            SizeChanged += OnMainBoundsChanged;
            LocationChanged += OnMainBoundsChanged;

            settingsWindow.ClosingAnimationComplete += (_, _) =>
            {
                if (!_isSearchOpen && !_isDrawerOpen)
                    HideScrim();
            };
            settingsWindow.Closed += (_, _) =>
            {
                SizeChanged -= OnMainBoundsChanged;
                LocationChanged -= OnMainBoundsChanged;
                if (!_isSearchOpen && !_isDrawerOpen)
                    HideScrim();
                _mainViewModel.NotifySettingsClosed();

                if (WindowState == WindowState.Minimized)
                    WindowState = WindowState.Normal;
                Activate();
            };

            CenterSettingsWindow(settingsWindow);
            settingsWindow.Show();
        }

        private void CenterSettingsWindow(SettingsWindow settingsWindow)
        {
            var source = PresentationSource.FromVisual(this);
            if (source?.CompositionTarget == null)
                return;

            var screenCenter = PointToScreen(new Point(ActualWidth / 2.0, ActualHeight / 2.0));
            var dipCenter = source.CompositionTarget.TransformFromDevice.Transform(screenCenter);

            settingsWindow.Left = dipCenter.X - (settingsWindow.Width / 2.0);
            settingsWindow.Top = dipCenter.Y - (settingsWindow.Height / 2.0);
        }

        private void ShowScrim()
        {
            ScrimOverlay.Visibility = Visibility.Visible;
            var anim = new DoubleAnimation(ScrimOverlay.Opacity, 0.32, TimeSpan.FromMilliseconds(200))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            };
            ScrimOverlay.BeginAnimation(OpacityProperty, anim);
        }

        private void HideScrim()
        {
            if (ScrimOverlay.Visibility != Visibility.Visible)
                return;

            var anim = new DoubleAnimation(ScrimOverlay.Opacity, 0, TimeSpan.FromMilliseconds(200))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseIn }
            };
            anim.Completed += (_, _) => ScrimOverlay.Visibility = Visibility.Collapsed;
            ScrimOverlay.BeginAnimation(OpacityProperty, anim);
        }

        #endregion
    }
}