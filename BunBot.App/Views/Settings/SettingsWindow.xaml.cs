using BunBot.App.Controls;
using BunBot.App.Views.Dialogs;
using BunBot.Data.Repositories.Interfaces;
using BunBot.Models;
using BunBot.Services.Chat;
using BunBot.ViewModels;
using MaterialDesignThemes.Wpf;
using Microsoft.Win32;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace BunBot.App.Views.Settings
{
    public partial class SettingsWindow : Window
    {

        // Which nav item is selected
        private RippleButton? _activeNavButton;

        public SettingsWindow()
        {
            InitializeComponent();
            DataContext = ServiceLocator.Get<SettingsViewModel>();

            if (DataContext is SettingsViewModel vm)
            {
                vm.CloseRequested += () => CloseButton_Click(this, new RoutedEventArgs());

                vm.ExportDataRequested += async () => await OnExportDataRequestedAsync();
                vm.ImportDataRequested += async () => await OnImportDataRequestedAsync();
                vm.DeleteAllChatsRequested += async () => await OnDeleteAllChatsRequestedAsync();
                vm.DeleteModelRequested += async (model) => await OnDeleteModelRequestedAsync(vm, model);
                vm.DownloadModelRequested += async (model) => await OnDownloadModelRequestedAsync(vm, model);
            }

            Loaded += (_, _) =>
            {
                AnimateOpen();
                SelectTab(NavGeneral);
            };
        }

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
                var chatService = ServiceLocator.Get<ChatService>();
                var chats = await chatService.GetAllChatsAsync();
                var json = JsonSerializer.Serialize(chats);
                await File.WriteAllTextAsync(dlg.FileName, json);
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
                var json = await File.ReadAllTextAsync(dlg.FileName);
                var imported = JsonSerializer.Deserialize<IEnumerable<Chat>>(json);

                if (imported is not null)
                {
                    var repo = ServiceLocator.Get<IChatRepository>();
                    foreach (var c in imported)
                    {
                        await repo.AddAsync(c);
                    }
                }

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
            // TODO: Make implmenetation on this after adding the default folder path for registering models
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
                // Notify MainWindow to hide scrim
                RaiseEvent(new RoutedEventArgs(ClosingAnimationCompleteEvent));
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

        private void SelectTab(RippleButton navBtn)
        {
            if (_activeNavButton != null)
                _activeNavButton.IsToggled = false;

            navBtn.IsToggled = true;
            _activeNavButton = navBtn;

            TabGeneral.Visibility = navBtn == NavGeneral ? Visibility.Visible : Visibility.Collapsed;
            TabModels.Visibility = navBtn == NavModels ? Visibility.Visible : Visibility.Collapsed;
            TabData.Visibility = navBtn == NavData ? Visibility.Visible : Visibility.Collapsed;
            TabAbout.Visibility = navBtn == NavAbout ? Visibility.Visible : Visibility.Collapsed;

        }


        // Sub-page navigation
        // Called by ModelsTab via events
        private void TabModels_InstalledRequested(object sender, RoutedEventArgs e)
            => OpenSubPage(PageInstalled, (TranslateTransform?)PageInstalled.RenderTransform ?? new TranslateTransform(), "Installed models");

        private void TabModels_DownloadRequested(object sender, RoutedEventArgs e)
            => OpenSubPage(PageDownload, (TranslateTransform?)PageDownload.RenderTransform ?? new TranslateTransform(), "Download models");

        private void OpenSubPage(UIElement page, TranslateTransform translate, string title)
        {
            // Switch heading
            TitleText.Visibility = Visibility.Collapsed;
            SubPageHeader.Visibility = Visibility.Visible;
            SubPageTitle.Text = title;

            // Collapse left nav
            NavPanel.Visibility = Visibility.Collapsed;
            NavColumn.Width = new GridLength(0);

            // Remove the gap between nav and content
            ContentGrid.ColumnDefinitions[1].Width = new GridLength(0);

            // Slide in
            page.Visibility = Visibility.Visible;
            translate.BeginAnimation(TranslateTransform.XProperty, Anim(600, 0));
        }

        private void BackButton_Click(object sender, RoutedEventArgs e)
        {
            // Slide out whichever sub-page is visible
            if (PageInstalled.Visibility == Visibility.Visible)
                CloseSubPage(PageInstalled, (TranslateTransform?)PageInstalled.RenderTransform ?? new TranslateTransform());

            else if (PageDownload.Visibility == Visibility.Visible)
                CloseSubPage(PageDownload, (TranslateTransform?)PageDownload.RenderTransform ?? new TranslateTransform());

            // Restore heading
            TitleText.Visibility = Visibility.Visible;
            SubPageHeader.Visibility = Visibility.Collapsed;

            // Restore nav
            NavPanel.Visibility = Visibility.Visible;
            NavColumn.Width = new GridLength(176);
        }

        private void CloseSubPage(UIElement page, TranslateTransform translate)
        {
            var anim = Anim(0, 600);
            anim.Completed += (_, _) => page.Visibility = Visibility.Collapsed;
            translate.BeginAnimation(TranslateTransform.XProperty, anim);

            // Restore the gap between nav and content
            ContentGrid.ColumnDefinitions[1].Width = new GridLength(32);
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
