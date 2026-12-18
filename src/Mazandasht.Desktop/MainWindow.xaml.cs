using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Win32;
using Mazandasht.Desktop.Models;
using Mazandasht.Desktop.Services;
using Mazandasht.Desktop.Views;

namespace Mazandasht.Desktop
{
    public partial class MainWindow : Window
    {
        private readonly Dictionary<TabItem, TabItem> previousWorkspaceTabs = new Dictionary<TabItem, TabItem>();
        private UserPreferences preferences;
        private DispatcherTimer clockTimer;
        private bool restoringWorkspaceState;

        public MainWindow()
        {
            InitializeComponent();
            preferences = UserPreferencesService.Load(Session.UserId);

            restoringWorkspaceState = true;
            ThemeService.Apply(preferences.Theme);
            HomeTabs.SelectedIndex = ClampTabIndex(preferences.HomeTabIndex, HomeTabs);
            CatalogTabs.SelectedIndex = ClampTabIndex(preferences.CatalogTabIndex, CatalogTabs);
            ScaleTabs.SelectedIndex = ClampTabIndex(preferences.ScaleTabIndex, ScaleTabs);
            SalesTabs.SelectedIndex = 0;
            ReportsTabs.SelectedIndex = ClampTabIndex(preferences.ReportsTabIndex, ReportsTabs);
            SettingsTabs.SelectedIndex = ClampTabIndex(preferences.SettingsTabIndex, SettingsTabs);
            CurrencySelector.SelectedIndex = preferences.ShowToman ? 1 : 0;
            WorkspaceTabs.SelectedItem = FindWorkspaceTab(preferences.SelectedSection) ?? HomeWorkspaceTab;
            restoringWorkspaceState = false;

            UserNameText.Text = Session.DisplayName;
            HeaderRoleText.Text = RoleDisplayName();
            SettingsUserText.Text = Session.DisplayName + " (" + Session.Username + ")";
            FooterUserText.Text = Session.DisplayName + "  ·  " + RoleDisplayName();
            DatabasePathText.Text = Database.DatabasePath;
            BackupFolderBox.Text = BackupService.GetBackupFolder();
            KeepPerMonthBox.Text = BackupService.GetKeepPerMonth().ToString(CultureInfo.InvariantCulture);
            MaxCopiesBox.Text = BackupService.GetMaxCopies().ToString(CultureInfo.InvariantCulture);
            TodayText.Text = PersianToday();
            UpdateClock();

            ApproveSelectedButton.IsEnabled = IsManager();
            ApproveSelectedButton.Visibility = IsManager() ? Visibility.Visible : Visibility.Collapsed;
            UserManagementButton.Visibility = Session.IsAdministrator ? Visibility.Visible : Visibility.Collapsed;
            ResetDatabaseButton.Visibility = Session.IsAdministrator ? Visibility.Visible : Visibility.Collapsed;

            clockTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(30) };
            clockTimer.Tick += (sender, args) => UpdateClock();
            clockTimer.Start();

            UpdateThemeButton();
            UpdateDatabaseStatus();
            UpdateMoneyDisplay();
            UpdateBackupStatus();
            UpdateShellContext();
        }

        private static int ClampTabIndex(int index, TabControl tabs)
        {
            if (tabs == null || tabs.Items.Count == 0) return 0;
            return Math.Max(0, Math.Min(index, tabs.Items.Count - 1));
        }

        private static bool IsManager()
        {
            return Session.IsAdministrator || Session.Role == "MANAGER";
        }

        private static string RoleDisplayName()
        {
            if (Session.Role == "ADMIN") return "مدیر سامانه";
            if (Session.Role == "MANAGER") return "مدیر";
            if (Session.Role == "ACCOUNTANT") return "حسابدار";
            return string.IsNullOrWhiteSpace(Session.Role) ? "کاربر" : Session.Role;
        }

        private static string PersianToday()
        {
            var pc = new PersianCalendar();
            var now = DateTime.Now;
            return string.Format(CultureInfo.GetCultureInfo("fa-IR"), "{0:0000}/{1:00}/{2:00}",
                pc.GetYear(now), pc.GetMonth(now), pc.GetDayOfMonth(now));
        }

        private void UpdateClock()
        {
            var culture = CultureInfo.GetCultureInfo("fa-IR");
            TodayText.Text = PersianToday();
            ClockText.Text = DateTime.Now.ToString("HH:mm", culture);
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            LoadDashboard();
            LoadParties();
            LoadBanks();
            LoadOperations();
            LoadProducts();
            LoadWeighTickets();
            LoadSalesInvoices();
            LoadPendingDocuments();
            UpdateBackupStatus();
            UpdateShellContext();
        }

        private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            if (clockTimer != null) clockTimer.Stop();
            PersistWorkspacePreferences();
        }

        private void WorkspaceTabs_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!ReferenceEquals(e.Source, WorkspaceTabs)) return;
            UpdateShellContext();
            if (!restoringWorkspaceState) PersistWorkspacePreferences();
        }

        private void SectionTabs_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            var tabs = sender as TabControl;
            if (!ReferenceEquals(e.Source, tabs)) return;
            if (ReferenceEquals(tabs, GetCurrentSectionTabs())) UpdateShellContext();
            if (!restoringWorkspaceState) PersistWorkspacePreferences();
        }

        private TabControl GetCurrentSectionTabs()
        {
            return GetSectionTabs(GetCurrentModuleKey());
        }

        private TabControl GetSectionTabs(string key)
        {
            switch (key)
            {
                case "Catalog": return CatalogTabs;
                case "Scale": return ScaleTabs;
                case "Sales": return SalesTabs;
                case "Reports": return ReportsTabs;
                case "Settings": return SettingsTabs;
                default: return HomeTabs;
            }
        }

        private TabItem FindWorkspaceTab(string key)
        {
            switch (key)
            {
                case "Catalog": return CatalogWorkspaceTab;
                case "Scale": return ScaleWorkspaceTab;
                case "Sales": return SalesWorkspaceTab;
                case "Reports": return ReportsWorkspaceTab;
                case "Settings": return SettingsWorkspaceTab;
                case "Home": return HomeWorkspaceTab;
                default: return null;
            }
        }

        private string GetCurrentModuleKey()
        {
            var tab = WorkspaceTabs.SelectedItem as TabItem;
            if (tab == null) return "Home";
            string owner = IsDynamicWorkspaceTab(tab) ? tab.Uid : tab.Tag as string;
            return IsKnownModule(owner) ? owner : "Home";
        }

        private static bool IsKnownModule(string key)
        {
            return key == "Home" || key == "Catalog" || key == "Scale" || key == "Sales" || key == "Reports" || key == "Settings";
        }

        private static bool IsDynamicWorkspaceTab(TabItem tab)
        {
            return tab != null && tab.Header is StackPanel;
        }

        private string GetModuleTitle(string key)
        {
            switch (key)
            {
                case "Catalog": return "اطلاعات پایه";
                case "Scale": return "ثبت و باسکول";
                case "Sales": return "فروش";
                case "Reports": return "گزارش‌ها";
                case "Settings": return "تنظیمات";
                default: return "میز کار";
            }
        }

        private string GetCurrentTabTitle(TabItem tab, string moduleKey)
        {
            if (IsDynamicWorkspaceTab(tab)) return tab.Tag as string ?? "فرم";
            if (moduleKey == "Home") return "داشبورد مدیریتی";
            var sectionTabs = GetSectionTabs(moduleKey);
            var innerTab = sectionTabs.SelectedItem as TabItem;
            return innerTab == null ? GetModuleTitle(moduleKey) : Convert.ToString(innerTab.Header, CultureInfo.CurrentCulture);
        }

        private void UpdateShellContext()
        {
            var currentTab = WorkspaceTabs.SelectedItem as TabItem;
            if (currentTab == null) return;

            string moduleKey = GetCurrentModuleKey();
            string title = GetCurrentTabTitle(currentTab, moduleKey);
            PageTitle.Text = title;
            string moduleTitle = GetModuleTitle(moduleKey);
            BreadcrumbText.Text = IsDynamicWorkspaceTab(currentTab)
                ? moduleTitle + "  /  " + title
                : moduleTitle + "  /  " + title;

            foreach (Button button in SectionButtons.Children)
            {
                string buttonKey = button.Tag as string;
                button.Background = (Brush)FindResource(buttonKey == moduleKey ? "Emerald" : "PanelLight");
                button.BorderBrush = (Brush)FindResource(buttonKey == moduleKey ? "Lime" : "Line");
            }

            UpdateCommandBar(moduleKey, currentTab);
        }

        private void UpdateCommandBar(string moduleKey, TabItem currentTab)
        {
            bool isEditor = IsDynamicWorkspaceTab(currentTab);
            bool isDashboard = ReferenceEquals(currentTab, HomeWorkspaceTab);
            CommandBar.Visibility = isDashboard ? Visibility.Collapsed : Visibility.Visible;
            if (isDashboard) return;

            NewCommandButton.Visibility = Visibility.Collapsed;
            ApproveCommandButton.Visibility = Visibility.Collapsed;
            BackupCommandButton.Visibility = Visibility.Collapsed;
            CloseCommandButton.Visibility = isEditor ? Visibility.Visible : Visibility.Collapsed;
            RefreshCommandButton.Visibility = isEditor ? Visibility.Collapsed : Visibility.Visible;

            if (isEditor)
            {
                CommandBarTitle.Text = "فرم فعال";
                return;
            }

            CommandBarTitle.Text = "فرمان‌های " + GetModuleTitle(moduleKey);
            if (moduleKey == "Catalog" && (CatalogTabs.SelectedIndex == 0 || CatalogTabs.SelectedIndex == 1))
            {
                NewCommandButton.Visibility = Visibility.Visible;
                NewCommandButton.ToolTip = CatalogTabs.SelectedIndex == 0 ? "ثبت طرف حساب جدید" : "ثبت محصول جدید";
            }
            else if (moduleKey == "Scale")
            {
                NewCommandButton.Visibility = Visibility.Visible;
                NewCommandButton.ToolTip = "ثبت قبض جدید";
            }
            else if (moduleKey == "Sales")
            {
                NewCommandButton.Visibility = Visibility.Visible;
                NewCommandButton.ToolTip = "ساخت فاکتور از خروج تأییدشده";
            }
            else if (moduleKey == "Reports" && IsManager())
            {
                ApproveCommandButton.Visibility = Visibility.Visible;
            }
            else if (moduleKey == "Settings")
            {
                BackupCommandButton.Visibility = Visibility.Visible;
            }
        }

        private void SelectSection(TabControl tabs)
        {
            if (tabs == null) return;
            string key = tabs == CatalogTabs ? "Catalog" : tabs == ScaleTabs ? "Scale" :
                tabs == SalesTabs ? "Sales" : tabs == ReportsTabs ? "Reports" : tabs == SettingsTabs ? "Settings" : "Home";
            var workspaceTab = FindWorkspaceTab(key);
            if (workspaceTab != null) WorkspaceTabs.SelectedItem = workspaceTab;
            if (tabs == ReportsTabs) LoadPendingDocuments();
            if (tabs == SalesTabs) LoadSalesInvoices();
            UpdateShellContext();
        }

        private void SelectSection(string key)
        {
            SelectSection(GetSectionTabs(key));
        }

        private void Section_Click(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            if (button != null) SelectSection(button.Tag as string);
        }

        internal void OpenEditor(string title, WorkspaceForm form, Action afterSave)
        {
            if (form == null) throw new ArgumentNullException(nameof(form));
            var previous = WorkspaceTabs.SelectedItem as TabItem ?? HomeWorkspaceTab;
            string moduleKey = GetCurrentModuleKey();
            var close = new Button
            {
                Content = "×",
                Style = (Style)FindResource("IconButtonStyle"),
                Width = 25,
                Height = 25,
                FontSize = 15,
                ToolTip = "بستن تب فرم",
                Margin = new Thickness(5, 0, 0, 0)
            };
            var header = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            header.Children.Add(new TextBlock { Text = title, Margin = new Thickness(2, 0, 2, 0), VerticalAlignment = VerticalAlignment.Center });
            header.Children.Add(close);
            var tab = new TabItem
            {
                Header = header,
                Tag = title,
                Uid = moduleKey,
                Content = new ScrollViewer { Content = form, VerticalScrollBarVisibility = ScrollBarVisibility.Auto }
            };

            previousWorkspaceTabs[tab] = previous;
            close.Click += (sender, args) => CloseWorkspaceTab(tab, true);
            form.Saved += () =>
            {
                CloseWorkspaceTab(tab, false);
                if (afterSave != null) afterSave();
                if (form is PartyQuickAddWindow) LoadParties();
                if (form is ProductQuickAddWindow || form is ProductGroupQuickAddWindow) LoadProducts();
            };
            WorkspaceTabs.Items.Add(tab);
            WorkspaceTabs.SelectedItem = tab;
        }

        private void CloseWorkspaceTab(TabItem tab, bool confirm)
        {
            if (tab == null || !IsDynamicWorkspaceTab(tab) || !WorkspaceTabs.Items.Contains(tab)) return;
            if (confirm && MessageBox.Show("این فرم بسته شود؟ اگر فرم اطلاعات ذخیره‌نشده داشته باشد، آن اطلاعات از دست می‌روند.",
                "بستن تب", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;

            TabItem previous;
            previousWorkspaceTabs.TryGetValue(tab, out previous);
            previousWorkspaceTabs.Remove(tab);
            WorkspaceTabs.Items.Remove(tab);
            if (previous != null && WorkspaceTabs.Items.Contains(previous)) WorkspaceTabs.SelectedItem = previous;
            else WorkspaceTabs.SelectedItem = HomeWorkspaceTab;
            UpdateShellContext();
        }

        private void LoadDashboard()
        {
            var stats = Database.GetDashboardStats();
            var culture = CultureInfo.GetCultureInfo("fa-IR");
            PendingDocsText.Text = stats.PendingDocuments.ToString("N0", culture);
            TodayWeighText.Text = stats.TodayWeighTickets.ToString("N0", culture);
            TodayWeightText.Text = stats.TodayNetKg.ToString("N2", culture) + " kg";
            PartyCountText.Text = stats.ActiveParties.ToString("N0", culture);
            LoadPendingDocuments();
        }

        private void LoadParties() { PartiesGrid.ItemsSource = Database.GetParties(); }
        private void LoadBanks() { BanksGrid.ItemsSource = Database.GetBanks(); }
        private void LoadOperations() { OperationsGrid.ItemsSource = Database.GetOperationTypes(); }

        private void LoadProducts()
        {
            ProductGroupsGrid.ItemsSource = MasterDataService.GetProductGroups();
            ProductsGrid.ItemsSource = MasterDataService.GetProducts();
            ProductGradesGrid.ItemsSource = SalesWorkflowService.GetAllProductGrades();
        }

        private void LoadWeighTickets() { WeighTicketsGrid.ItemsSource = WeighbridgeService.GetRecentTickets(200); }
        private void LoadSalesInvoices() { SalesInvoicesGrid.ItemsSource = SalesWorkflowService.GetSalesInvoices(); }

        private void LoadPendingDocuments()
        {
            var rows = DocumentService.GetPending();
            ReportGrid.ItemsSource = rows;
            PendingDocumentsGrid.ItemsSource = rows;
            UpdateNotificationBadge(rows.Count);
        }

        private void UpdateNotificationBadge(int? count = null)
        {
            int pending = count ?? DocumentService.GetPending().Count;
            var culture = CultureInfo.GetCultureInfo("fa-IR");
            NotificationCountText.Text = pending > 9 ? "۹+" : pending.ToString(culture);
            NotificationBadge.Visibility = pending > 0 ? Visibility.Visible : Visibility.Collapsed;
            NotificationsButton.ToolTip = "اسناد در انتظار بررسی: " + pending.ToString("N0", culture);
        }

        private void UpdateDatabaseStatus()
        {
            try
            {
                using (Database.Open()) { }
                DatabaseStatusText.Text = "●";
                DatabaseStatusText.Foreground = (Brush)FindResource("Lime");
                DatabaseStatusBorder.ToolTip = "پایگاه داده محلی متصل · " + Database.DatabasePath;
            }
            catch
            {
                DatabaseStatusText.Text = "!";
                DatabaseStatusText.Foreground = (Brush)FindResource("Error");
                DatabaseStatusBorder.ToolTip = "اتصال به پایگاه داده محلی برقرار نیست.";
            }
        }

        private void UpdateBackupStatus()
        {
            try
            {
                var folder = BackupService.GetBackupFolder();
                var latest = System.IO.Directory.Exists(folder)
                    ? System.IO.Directory.GetFiles(folder, "mazandasht_*.db")
                        .Select(path => new System.IO.FileInfo(path))
                        .OrderByDescending(info => info.LastWriteTimeUtc)
                        .FirstOrDefault()
                    : null;
                if (latest == null)
                {
                    FooterBackupText.Text = "آخرین پشتیبان: یافت نشد";
                    FooterBackupText.Foreground = (Brush)FindResource("Warning");
                    HeaderBackupText.Foreground = (Brush)FindResource("Warning");
                    BackupStatusBorder.ToolTip = "هنوز فایل پشتیبان در مقصد تنظیم‌شده وجود ندارد.";
                    return;
                }

                string when = DateFormattingService.ToPersianDateTime(latest.LastWriteTime.ToString("o", CultureInfo.InvariantCulture));
                FooterBackupText.Text = "آخرین پشتیبان: " + when;
                FooterBackupText.Foreground = (Brush)FindResource("TextMuted");
                HeaderBackupText.Foreground = (Brush)FindResource("Lime");
                BackupStatusBorder.ToolTip = "آخرین فایل پشتیبان: " + latest.Name + " · " + when;
            }
            catch
            {
                FooterBackupText.Text = "وضعیت پشتیبان نامشخص";
                FooterBackupText.Foreground = (Brush)FindResource("Warning");
                HeaderBackupText.Foreground = (Brush)FindResource("Warning");
                BackupStatusBorder.ToolTip = "وضعیت آخرین پشتیبان‌گیری قابل بررسی نیست.";
            }
        }

        private void UpdateMoneyDisplay()
        {
            bool showToman = CurrencySelector.SelectedIndex == 1;
            SetMoneyColumn(PendingDocumentsGrid, showToman);
            SetMoneyColumn(ReportGrid, showToman);
        }

        private static void SetMoneyColumn(DataGrid grid, bool showToman)
        {
            if (grid == null) return;
            var column = grid.Columns.OfType<DataGridTextColumn>()
                .FirstOrDefault(item => (item.Header as string ?? string.Empty).StartsWith("مبلغ", StringComparison.Ordinal));
            if (column == null) return;
            column.Header = showToman ? "مبلغ (تومان)" : "مبلغ (ریال)";
            column.Binding = new Binding("AmountRial") { Converter = new MoneyDisplayConverter(showToman) };
        }

        private sealed class MoneyDisplayConverter : IValueConverter
        {
            private readonly bool showToman;
            public MoneyDisplayConverter(bool showToman) { this.showToman = showToman; }

            public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
            {
                if (value == null || value == DBNull.Value) return string.Empty;
                decimal amount;
                try { amount = System.Convert.ToDecimal(value, CultureInfo.InvariantCulture); }
                catch { return string.Empty; }
                if (showToman) amount /= 10m;
                return amount.ToString(showToman ? "N1" : "N0", CultureInfo.GetCultureInfo("fa-IR"));
            }

            public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
            {
                throw new NotSupportedException();
            }
        }

        private void PersistWorkspacePreferences()
        {
            if (preferences == null || Session.UserId <= 0) return;
            preferences.SelectedSection = GetCurrentModuleKey();
            preferences.HomeTabIndex = HomeTabs.SelectedIndex;
            preferences.CatalogTabIndex = CatalogTabs.SelectedIndex;
            preferences.ScaleTabIndex = ScaleTabs.SelectedIndex;
            preferences.ReportsTabIndex = ReportsTabs.SelectedIndex;
            preferences.SettingsTabIndex = SettingsTabs.SelectedIndex;
            preferences.ShowToman = CurrencySelector.SelectedIndex == 1;
            preferences.Theme = ThemeService.CurrentTheme;
            try
            {
                UserPreferencesService.Save(Session.UserId, preferences);
                FooterUserText.ToolTip = null;
            }
            catch
            {
                FooterUserText.ToolTip = "ذخیره تنظیمات نمایش ناموفق بود.";
            }
        }

        private void UpdateThemeButton()
        {
            ThemeButton.Content = ThemeService.CurrentTheme == "Dark" ? "☼" : "◐";
            ThemeButton.ToolTip = ThemeService.CurrentTheme == "Dark" ? "تغییر به تم روشن" : "تغییر به تم تاریک";
        }

        private void ThemeToggle_Click(object sender, RoutedEventArgs e)
        {
            string nextTheme = ThemeService.CurrentTheme == "Dark" ? "Light" : "Dark";
            ThemeService.Apply(nextTheme);
            UpdateThemeButton();
            UpdateDatabaseStatus();
            UpdateShellContext();
            UpdateBackupStatus();
            if (!restoringWorkspaceState) PersistWorkspacePreferences();
        }

        private void CurrencySelector_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (CurrencySelector == null || CurrencySelector.SelectedIndex < 0) return;
            UpdateMoneyDisplay();
            if (!restoringWorkspaceState) PersistWorkspacePreferences();
        }

        private void GlobalSearchBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                e.Handled = true;
                ShowGlobalSearchResults();
            }
        }

        private void GlobalSearch_Click(object sender, RoutedEventArgs e)
        {
            ShowGlobalSearchResults();
        }

        private sealed class ShellSearchResult
        {
            public string Category { get; set; }
            public string Title { get; set; }
            public string Detail { get; set; }
            public Action Activate { get; set; }
        }

        private void ShowGlobalSearchResults()
        {
            string query = NormalizeSearch(GlobalSearchBox.Text);
            if (query.Length < 2)
            {
                MessageBox.Show("برای جستجو دست‌کم دو نویسه وارد کنید.", "جستجوی سراسری",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                GlobalSearchBox.Focus();
                return;
            }

            var results = new List<ShellSearchResult>();
            foreach (var party in Database.GetParties())
            {
                if (Matches(query, party.Name, party.Code, party.Phone))
                    results.Add(new ShellSearchResult
                    {
                        Category = "شخص",
                        Title = party.Name,
                        Detail = party.Code + (string.IsNullOrWhiteSpace(party.Phone) ? string.Empty : " · " + party.Phone),
                        Activate = () => NavigateToParty(party.Id)
                    });
            }
            foreach (var product in MasterDataService.GetProducts())
            {
                if (Matches(query, product.Name, product.Code, product.Category))
                    results.Add(new ShellSearchResult
                    {
                        Category = "محصول",
                        Title = product.Name,
                        Detail = product.Code + " · " + product.Category,
                        Activate = () => NavigateToProduct(product.Id)
                    });
            }
            foreach (var ticket in WeighbridgeService.GetRecentTickets(200))
            {
                if (Matches(query, ticket.DocumentNo, ticket.PartyName, ticket.ProductName, ticket.VehicleNo))
                    results.Add(new ShellSearchResult
                    {
                        Category = "قبض باسکول",
                        Title = ticket.DocumentNo,
                        Detail = ticket.PartyName + " · " + ticket.ProductName,
                        Activate = () => NavigateToTicket(ticket.DocumentId)
                    });
            }
            foreach (var document in DocumentService.GetPending())
            {
                if (Matches(query, document.DocumentNo, document.DocumentType, document.PartyName))
                    results.Add(new ShellSearchResult
                    {
                        Category = "سند در انتظار بررسی",
                        Title = document.DocumentNo,
                        Detail = document.DocumentType + " · " + document.PartyName,
                        Activate = () => NavigateToPendingDocument(document.Id)
                    });
            }

            var menu = new ContextMenu
            {
                FlowDirection = FlowDirection.RightToLeft,
                PlacementTarget = GlobalSearchBox,
                Placement = PlacementMode.Bottom,
                MinWidth = 280,
                MaxHeight = 420
            };
            if (results.Count == 0)
            {
                menu.Items.Add(new MenuItem { Header = "نتیجه‌ای پیدا نشد", IsEnabled = false });
            }
            else
            {
                foreach (var result in results.Take(12))
                {
                    var item = new MenuItem
                    {
                        Header = result.Category + "  ·  " + result.Title,
                        ToolTip = result.Detail,
                        Tag = result
                    };
                    item.Click += (sender, args) =>
                    {
                        var selected = ((MenuItem)sender).Tag as ShellSearchResult;
                        if (selected != null && selected.Activate != null) selected.Activate();
                    };
                    menu.Items.Add(item);
                }
            }
            menu.IsOpen = true;
        }

        private static string NormalizeSearch(string value)
        {
            return (value ?? string.Empty).Trim().Replace('ي', 'ی').Replace('ك', 'ک');
        }

        private static bool Matches(string query, params string[] values)
        {
            foreach (var value in values)
            {
                if (NormalizeSearch(value).IndexOf(query, StringComparison.CurrentCultureIgnoreCase) >= 0) return true;
            }
            return false;
        }

        private void NavigateToParty(int id)
        {
            SelectSection(CatalogTabs);
            CatalogTabs.SelectedIndex = 0;
            var row = PartiesGrid.Items.Cast<object>().OfType<PartyRow>().FirstOrDefault(item => item.Id == id);
            if (row != null) { PartiesGrid.SelectedItem = row; PartiesGrid.ScrollIntoView(row); }
        }

        private void NavigateToProduct(int id)
        {
            SelectSection(CatalogTabs);
            CatalogTabs.SelectedIndex = 1;
            var row = ProductsGrid.Items.Cast<object>().OfType<CatalogRow>().FirstOrDefault(item => item.Id == id);
            if (row != null) { ProductsGrid.SelectedItem = row; ProductsGrid.ScrollIntoView(row); }
        }

        private void NavigateToTicket(int id)
        {
            SelectSection(ScaleTabs);
            var row = WeighTicketsGrid.Items.Cast<object>().OfType<WeighTicketRow>().FirstOrDefault(item => item.DocumentId == id);
            if (row != null) { WeighTicketsGrid.SelectedItem = row; WeighTicketsGrid.ScrollIntoView(row); }
        }

        private void NavigateToPendingDocument(int id)
        {
            SelectSection(ReportsTabs);
            var row = ReportGrid.Items.Cast<object>().OfType<PendingDocumentRow>().FirstOrDefault(item => item.Id == id);
            if (row != null)
            {
                ReportGrid.SelectedItem = row;
                ReportGrid.ScrollIntoView(row);
                PendingDocumentsGrid.SelectedItem = row;
            }
        }

        private void Notifications_Click(object sender, RoutedEventArgs e)
        {
            SelectSection(ReportsTabs);
            ReportsTabs.SelectedIndex = 0;
        }

        private void NavBanks_Click(object sender, RoutedEventArgs e)
        {
            SelectSection(CatalogTabs);
            CatalogTabs.SelectedIndex = 2;
        }

        private void NavOperations_Click(object sender, RoutedEventArgs e)
        {
            SelectSection(CatalogTabs);
            CatalogTabs.SelectedIndex = 3;
        }

        private void QuickAdd_Click(object sender, RoutedEventArgs e)
        {
            var menu = new ContextMenu { PlacementTarget = (Button)sender, FlowDirection = FlowDirection.RightToLeft };
            AddAction(menu, "طرف حساب جدید", NewParty_Click);
            AddAction(menu, "محصول جدید", NewProduct_Click);
            AddAction(menu, "قبض باسکول", NewWeighTicket_Click);
            AddAction(menu, "سند برای بررسی", (s, args) =>
            {
                SelectSection(HomeTabs);
                OpenEditor("ثبت سند", new QuickDocumentWindow(), LoadDashboard);
            });
            menu.IsOpen = true;
        }

        private static void AddAction(ContextMenu menu, string title, RoutedEventHandler handler)
        {
            var item = new MenuItem { Header = title };
            item.Click += handler;
            menu.Items.Add(item);
        }

        private void NewCommand_Click(object sender, RoutedEventArgs e)
        {
            string module = GetCurrentModuleKey();
            if (module == "Catalog")
            {
                if (CatalogTabs.SelectedIndex == 0) NewParty_Click(sender, e);
                else if (CatalogTabs.SelectedIndex == 1) NewProduct_Click(sender, e);
            }
            else if (module == "Scale") NewWeighTicket_Click(sender, e);
            else if (module == "Sales") NewSalesInvoice_Click(sender, e);
        }

        private void RefreshCommand_Click(object sender, RoutedEventArgs e)
        {
            string module = GetCurrentModuleKey();
            if (module == "Home") LoadDashboard();
            else if (module == "Catalog")
            {
                if (CatalogTabs.SelectedIndex == 0) LoadParties();
                else if (CatalogTabs.SelectedIndex == 1) LoadProducts();
                else if (CatalogTabs.SelectedIndex == 2) LoadBanks();
                else if (CatalogTabs.SelectedIndex == 3) LoadOperations();
            }
            else if (module == "Scale") LoadWeighTickets();
            else if (module == "Sales") LoadSalesInvoices();
            else if (module == "Reports") LoadPendingDocuments();
            else if (module == "Settings") UpdateBackupStatus();
        }

        private void CloseCurrentTab_Click(object sender, RoutedEventArgs e)
        {
            CloseWorkspaceTab(WorkspaceTabs.SelectedItem as TabItem, true);
        }

        private void NewWeighTicket_Click(object sender, RoutedEventArgs e)
        {
            SelectSection(ScaleTabs);
            OpenEditor("ثبت قبض", new WeighTicketWindow(), () => { LoadWeighTickets(); LoadDashboard(); });
        }

        private void RefreshWeigh_Click(object sender, RoutedEventArgs e) { LoadWeighTickets(); }

        private void NewSalesInvoice_Click(object sender, RoutedEventArgs e)
        {
            SelectSection(SalesTabs);
            OpenEditor("فاکتور فروش جدید", new SalesInvoiceQuickAddWindow(), LoadSalesInvoices);
        }

        private void RefreshSales_Click(object sender, RoutedEventArgs e) { LoadSalesInvoices(); }

        private void OpenSelectedSalesInvoice_Click(object sender, RoutedEventArgs e)
        {
            var row = SalesInvoicesGrid.SelectedItem as SalesInvoiceRow;
            if (row == null) { MessageBox.Show("ابتدا یک فاکتور فروش را انتخاب کنید."); return; }
            OpenSalesInvoice(row);
        }

        private void SalesInvoicesGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            var row = SalesInvoicesGrid.SelectedItem as SalesInvoiceRow;
            if (row != null) OpenSalesInvoice(row);
        }

        private void OpenSalesInvoice(SalesInvoiceRow row)
        {
            OpenEditor("فاکتور " + row.DocumentNo + " · اعلام صافی", new SalesInvoiceEditorWindow(row.DocumentId), LoadSalesInvoices);
        }

        private void NewProductGrade_Click(object sender, RoutedEventArgs e)
        {
            if (!IsManager()) { MessageBox.Show("تعریف و رتبه‌بندی گرید فقط با تأیید مدیر مجاز است."); return; }
            SelectSection(CatalogTabs);
            CatalogTabs.SelectedIndex = 1;
            OpenEditor("تعریف مرجع گرید", new ProductGradeQuickAddWindow(), LoadProducts);
        }

        private void NewProduct_Click(object sender, RoutedEventArgs e)
        {
            SelectSection(CatalogTabs);
            CatalogTabs.SelectedIndex = 1;
            OpenEditor("تعریف محصول", new ProductQuickAddWindow(), () => { });
        }

        private void NewProductGroup_Click(object sender, RoutedEventArgs e)
        {
            SelectSection(CatalogTabs);
            CatalogTabs.SelectedIndex = 1;
            OpenEditor("تعریف گروه", new ProductGroupQuickAddWindow(), () => { });
        }

        private void ApproveSelected_Click(object sender, RoutedEventArgs e)
        {
            var row = GetCurrentModuleKey() == "Reports"
                ? ReportGrid.SelectedItem as PendingDocumentRow
                : PendingDocumentsGrid.SelectedItem as PendingDocumentRow;
            if (row == null) { MessageBox.Show("ابتدا یک سند از صف بررسی انتخاب کنید."); return; }
            if (!IsManager())
            { MessageBox.Show("مجوز تأیید سند را ندارید."); return; }
            if (row.DocumentType == "SALES_INVOICE")
            {
                try { OpenEditor("بازبینی فاکتور " + row.DocumentNo, new SalesInvoiceEditorWindow(row.Id), () => { LoadSalesInvoices(); LoadPendingDocuments(); }); }
                catch (Exception ex) { MessageBox.Show(ex.Message, "خطا در بازکردن فاکتور", MessageBoxButton.OK, MessageBoxImage.Error); }
                return;
            }
            if (row.DocumentType == "SALES_SETTLEMENT")
            {
                try { OpenEditor("بازبینی صافی " + row.DocumentNo, new SalesSettlementEditorWindow(row.Id), () => { LoadSalesInvoices(); LoadPendingDocuments(); }); }
                catch (Exception ex) { MessageBox.Show(ex.Message, "خطا در بازکردن صافی", MessageBoxButton.OK, MessageBoxImage.Error); }
                return;
            }
            if (MessageBox.Show("سند " + row.DocumentNo + " تأیید شود؟", "تأیید مدیر", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;
            try
            {
                DocumentService.Approve(row.Id);
                LoadDashboard();
                LoadSalesInvoices();
                MessageBox.Show("وضعیت سند تأیید شد. ثبت آثار مالی و انباری هر ماژول تا تکمیل Posting Engine جداگانه کنترل می‌شود.",
                    "MindMazand", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex) { MessageBox.Show(ex.Message, "خطا", MessageBoxButton.OK, MessageBoxImage.Error); }
        }

        private void NewParty_Click(object sender, RoutedEventArgs e)
        {
            SelectSection(CatalogTabs);
            CatalogTabs.SelectedIndex = 0;
            OpenEditor("تعریف طرف حساب", new PartyQuickAddWindow(), LoadDashboard);
        }

        private void RefreshParties_Click(object sender, RoutedEventArgs e) { LoadParties(); }
        private void Refresh_Click(object sender, RoutedEventArgs e) { LoadDashboard(); }

        private void ResetDatabase_Click(object sender, RoutedEventArgs e)
        {
            if (!Session.IsAdministrator) { MessageBox.Show("فقط مدیر اصلی مجاز است."); return; }
            OpenEditor("پاکسازی داده‌ها", new ResetPreviewWindow(), () =>
            {
                var editors = WorkspaceTabs.Items.Cast<object>().OfType<TabItem>().Where(IsDynamicWorkspaceTab).ToList();
                foreach (var editor in editors)
                {
                    previousWorkspaceTabs.Remove(editor);
                    WorkspaceTabs.Items.Remove(editor);
                }
                WorkspaceTabs.SelectedItem = SettingsWorkspaceTab;
                LoadDashboard();
                LoadParties();
                LoadProducts();
                LoadWeighTickets();
                LoadSalesInvoices();
                LoadBanks();
                LoadOperations();
                LoadPendingDocuments();
                UpdateBackupStatus();
                MessageBox.Show("پاکسازی با موفقیت انجام شد؛ Backup قبل از عملیات ذخیره شده است.", "MindMazand",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            });
        }

        private void UserManagement_Click(object sender, RoutedEventArgs e)
        {
            if (!Session.IsAdministrator) { MessageBox.Show("فقط مدیر اصلی مجاز است."); return; }
            OpenEditor("مدیریت کاربران", new UserManagementWindow(), () => { });
        }

        private void SaveBackupSettings_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                int perMonth, maxCopies;
                if (!int.TryParse(KeepPerMonthBox.Text, out perMonth) || !int.TryParse(MaxCopiesBox.Text, out maxCopies))
                    throw new ArgumentException("تعداد نسخه‌ها باید عدد صحیح باشد.");
                BackupService.SetBackupFolder(BackupFolderBox.Text);
                BackupService.SetRetention(perMonth, maxCopies);
                BackupStatusText.Text = "تنظیمات پشتیبان‌گیری ذخیره شد.";
                UpdateBackupStatus();
            }
            catch (Exception ex) { BackupStatusText.Text = "خطا: " + ex.Message; }
        }

        private void RestoreBackup_Click(object sender, RoutedEventArgs e)
        {
            if (!Session.IsAdministrator) { MessageBox.Show("فقط مدیر اصلی مجاز است."); return; }
            var dialog = new OpenFileDialog { Filter = "MindMazand SQLite Backup (*.db)|*.db", CheckFileExists = true, Multiselect = false };
            if (dialog.ShowDialog(this) != true) return;
            if (MessageBox.Show("دیتابیس جاری ابتدا Backup می‌شود و سپس با فایل انتخاب‌شده جایگزین خواهد شد. پس از بازیابی، برنامه برای ورود مجدد بسته می‌شود. ادامه می‌دهید؟",
                "تأیید بازیابی", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;
            try
            {
                var before = BackupService.RestoreBackup(dialog.FileName);
                MessageBox.Show("بازیابی انجام شد. نسخه قبل از بازیابی در مسیر زیر محفوظ است:\n" + before.FilePath +
                    "\n\nاکنون نرم‌افزار بسته می‌شود؛ برای ورود مجدد از اطلاعات حساب موجود در نسخه بازیابی‌شده استفاده کنید.",
                    "بازیابی موفق", MessageBoxButton.OK, MessageBoxImage.Information);
                Application.Current.Shutdown();
            }
            catch (Exception ex) { BackupStatusText.Text = "بازیابی ناموفق: " + ex.Message; }
        }

        private void BackupNow_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var result = BackupService.CreateBackup();
                BackupStatusText.Text = "پشتیبان معتبر ایجاد شد: " + result.FilePath + " | SHA-256: " + result.Sha256;
                UpdateBackupStatus();
            }
            catch (Exception ex) { BackupStatusText.Text = "پشتیبان‌گیری ناموفق: " + ex.Message; }
        }

        private void Exit_Click(object sender, RoutedEventArgs e)
        {
            if (MessageBox.Show("از نرم‌افزار خارج می‌شوید؟", "خروج", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
                Application.Current.Shutdown();
        }
    }
}
