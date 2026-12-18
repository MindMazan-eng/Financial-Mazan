using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media.Imaging;
using Microsoft.Win32;
using Mazandasht.Core.Domain;
using Mazandasht.Desktop.Services;

namespace Mazandasht.Desktop.Views
{
    public sealed class GradeSelectionOption
    {
        public int? GradeRank { get; set; }
        public string DisplayText { get; set; }
    }

    public partial class SalesSettlementEditorWindow : WorkspaceForm
    {
        private readonly int _settlementDocumentId;
        private readonly ObservableCollection<SettlementLineDraft> _lines = new ObservableCollection<SettlementLineDraft>();
        private readonly ObservableCollection<SettlementCostDraft> _costs = new ObservableCollection<SettlementCostDraft>();
        private readonly List<string> _temporaryPreviewFiles = new List<string>();
        private SalesSettlementEditorData _data;
        private CommissionEditSource _commissionSource;
        private byte[] _stagedFileBytes;
        private string _stagedFileName;
        private string _stagedFileMimeType;
        private string _stagedFileSha256;
        private bool _loading;
        private bool _synchronizingCommission;

        public ObservableCollection<GradeSelectionOption> GradeOptions { get; private set; }

        public SalesSettlementEditorWindow(int settlementDocumentId)
        {
            InitializeComponent();
            _settlementDocumentId = settlementDocumentId;
            DataContext = this;
            BuildLineColumns();
            LinesGrid.ItemsSource = _lines;
            CostsGrid.ItemsSource = _costs;
            Unloaded += SalesSettlementEditorWindow_Unloaded;
            LoadData();
        }

        private void BuildLineColumns()
        {
            LinesGrid.Columns.Add(new DataGridTextColumn { Header = "ردیف", Binding = OneWay("RowNumber"), IsReadOnly = true, Width = 55 });
            LinesGrid.Columns.Add(new DataGridTextColumn { Header = "نوع (شناسه نمایشی)", Binding = OneWay("TypeLabel"), IsReadOnly = true, Width = 135 });
            LinesGrid.Columns.Add(new DataGridTextColumn { Header = "تعداد سبد", Binding = Editable("BasketCount"), Width = 85 });
            LinesGrid.Columns.Add(new DataGridTextColumn { Header = "وزن کل kg", Binding = Editable("GrossWeightKg"), Width = 100 });
            LinesGrid.Columns.Add(new DataGridTextColumn { Header = "وزن تار kg", Binding = Editable("TareWeightKg"), Width = 95 });
            LinesGrid.Columns.Add(new DataGridTextColumn { Header = "افت ٪", Binding = Editable("LossPercent"), Width = 80 });
            LinesGrid.Columns.Add(new DataGridTextColumn { Header = "وزن خالص kg *", Binding = Editable("NetWeightKg"), Width = 110 });
            LinesGrid.Columns.Add(new DataGridTextColumn { Header = "میانگین سبد kg", Binding = OneWay("AverageBasketWeightKg"), IsReadOnly = true, Width = 105 });

            GradeOptions = new ObservableCollection<GradeSelectionOption> { new GradeSelectionOption { GradeRank = null, DisplayText = "نامشخص" } };
            LinesGrid.Columns.Add(new DataGridComboBoxColumn
            {
                Header = "رتبه گرید تأییدشده",
                ItemsSource = GradeOptions,
                DisplayMemberPath = "DisplayText",
                SelectedValuePath = "GradeRank",
                SelectedValueBinding = Editable("GradeRank"),
                Width = 145
            });
            LinesGrid.Columns.Add(new DataGridTextColumn { Header = "فی فروش (ریال/kg) *", Binding = Editable("UnitPriceRial"), Width = 135 });
            LinesGrid.Columns.Add(new DataGridTextColumn { Header = "مبلغ اعلامی (ریال)", Binding = Editable("ReportedAmountRial"), Width = 130 });
            LinesGrid.Columns.Add(new DataGridTextColumn { Header = "مبلغ محاسباتی (ریال)", Binding = OneWay("CalculatedAmountRial"), IsReadOnly = true, Width = 145 });
        }

        private static Binding Editable(string path)
        {
            return new Binding(path) { Mode = BindingMode.TwoWay, UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged, ValidatesOnExceptions = true };
        }

        private static Binding OneWay(string path)
        {
            return new Binding(path) { Mode = BindingMode.OneWay, UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged };
        }

        private void LoadData()
        {
            _loading = true;
            try
            {
                _data = SalesWorkflowService.GetSettlementEditor(_settlementDocumentId);
                HistoryGrid.ItemsSource = _data.History;
                DocumentStatusText.Text = StatusName(_data.Status) + " · نسخه " + _data.RevisionNo.ToString(CultureInfo.InvariantCulture);
                InvoiceReferenceText.Text = "فاکتور " + _data.Invoice.DocumentNo + " · بارفروش " + _data.Invoice.PartyName +
                    " · خروج " + _data.Invoice.OutboundDocumentNo + " · محصول " + _data.Invoice.ProductName +
                    " · گرید ارسالی " + _data.Invoice.GradeNameSnapshot + " (رتبه " + _data.Invoice.GradeRankSnapshot.ToString(CultureInfo.InvariantCulture) + ") · " +
                    _data.Invoice.OutboundNetWeightKg.ToString("0.###", CultureInfo.InvariantCulture) + " kg · فی موقت " +
                    _data.Invoice.ProvisionalUnitPriceRial.ToString("N0", CultureInfo.GetCultureInfo("fa-IR")) + " ریال/kg";

                GradeOptions.Clear();
                GradeOptions.Add(new GradeSelectionOption { GradeRank = null, DisplayText = "نامشخص" });
                var grades = SalesWorkflowService.GetProductGrades(_data.Invoice.ProductId);
                foreach (var grade in grades)
                    GradeOptions.Add(new GradeSelectionOption { GradeRank = grade.GradeRank, DisplayText = grade.GradeRank.ToString(CultureInfo.InvariantCulture) + " · " + grade.DisplayName });
                var combo = LinesGrid.Columns.OfType<DataGridComboBoxColumn>().FirstOrDefault();
                if (combo != null) combo.ItemsSource = GradeOptions;

                _lines.Clear();
                foreach (var line in _data.Lines) _lines.Add(line);
                _costs.Clear();
                foreach (var cost in _data.Costs) _costs.Add(cost);
                _commissionSource = _data.CommissionSource;
                CommissionPercentBox.Text = _data.CommissionPercent.HasValue ? _data.CommissionPercent.Value.ToString(CultureInfo.InvariantCulture) : "";
                CommissionAmountBox.Text = _data.CommissionAmountRial.HasValue ? _data.CommissionAmountRial.Value.ToString(CultureInfo.InvariantCulture) : "";
                FreightBox.Text = _data.FreightRial.ToString(CultureInfo.InvariantCulture);
                AnnouncedBox.Text = _data.AnnouncedSettlementRial.HasValue ? _data.AnnouncedSettlementRial.Value.ToString(CultureInfo.InvariantCulture) : "";
                _stagedFileBytes = null; _stagedFileName = null; _stagedFileMimeType = null; _stagedFileSha256 = null;
                RenderOriginalFile(_data.OriginalFileBytes, _data.OriginalFileName, _data.OriginalFileMimeType, _data.OriginalFileSha256, false);
                ApplyStatusPermissions();
            }
            finally { _loading = false; }
            RefreshCalculatedViews();
        }

        private void ApplyStatusPermissions()
        {
            bool draft = _data.Status == "DRAFT";
            bool reviewing = _data.Status == "REVIEW";
            LinesGrid.IsReadOnly = !draft;
            CostsGrid.IsReadOnly = !draft;
            AddLineButton.IsEnabled = draft;
            RemoveLineButton.IsEnabled = draft;
            AddCostButton.IsEnabled = draft;
            CommissionPercentBox.IsEnabled = draft;
            CommissionAmountBox.IsEnabled = draft;
            FreightBox.IsEnabled = draft;
            AnnouncedBox.IsEnabled = draft;
            SaveDraftButton.IsEnabled = draft;
            SubmitReviewButton.IsEnabled = draft;
            ChooseFileButton.IsEnabled = draft && _data.OriginalFileBytes == null;
            ClearStagedFileButton.IsEnabled = draft && _stagedFileBytes != null;
            ApproveFinalButton.Visibility = reviewing && SalesWorkflowService.CanApprove ? Visibility.Visible : Visibility.Collapsed;
            ReturnReasonBox.Visibility = reviewing && SalesWorkflowService.CanApprove ? Visibility.Visible : Visibility.Collapsed;
            ReturnToDraftButton.Visibility = reviewing && SalesWorkflowService.CanApprove ? Visibility.Visible : Visibility.Collapsed;
            OpenPdfPreviewButton.IsEnabled = IsPdf(_stagedFileMimeType ?? _data.OriginalFileMimeType) &&
                (_stagedFileBytes != null || _data.OriginalFileBytes != null);
        }

        private static string StatusName(string status)
        {
            switch (status)
            {
                case "DRAFT": return "پیش‌نویس";
                case "REVIEW": return "در انتظار بررسی مدیر";
                case "APPROVED": return "تأییدشده؛ بدون Posting";
                default: return status ?? "نامشخص";
            }
        }

        private void AddLine_Click(object sender, RoutedEventArgs e)
        {
            if (_data.Status != "DRAFT") return;
            int next = _lines.Count == 0 ? 1 : _lines.Max(x => x.RowNumber) + 1;
            _lines.Add(new SettlementLineDraft
            {
                RowNumber = next,
                TypeLabel = "نوع " + next.ToString(CultureInfo.InvariantCulture),
                ProductId = _data.Invoice.ProductId
            });
            RefreshCalculatedViews();
        }

        private void RemoveLine_Click(object sender, RoutedEventArgs e)
        {
            var line = LinesGrid.SelectedItem as SettlementLineDraft;
            if (line == null) { StatusText.Text = "ابتدا یک ردیف را انتخاب کنید."; return; }
            _lines.Remove(line);
            RefreshCalculatedViews();
        }

        private void AddCost_Click(object sender, RoutedEventArgs e)
        {
            if (_data.Status != "DRAFT") return;
            int next = _costs.Count == 0 ? 1 : _costs.Max(x => x.RowNumber) + 1;
            _costs.Add(new SettlementCostDraft { RowNumber = next, Description = "" });
        }

        private void LinesGrid_CellEditEnding(object sender, DataGridCellEditEndingEventArgs e)
        {
            Dispatcher.BeginInvoke(new Action(RefreshCalculatedViews), System.Windows.Threading.DispatcherPriority.Background);
        }

        private void CostsGrid_CellEditEnding(object sender, DataGridCellEditEndingEventArgs e)
        {
            Dispatcher.BeginInvoke(new Action(RefreshCalculatedViews), System.Windows.Threading.DispatcherPriority.Background);
        }

        private void CommissionPercentBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (_loading || _synchronizingCommission) return;
            _commissionSource = CommissionEditSource.Percentage;
            RefreshCalculatedViews();
        }

        private void CommissionAmountBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (_loading || _synchronizingCommission) return;
            _commissionSource = CommissionEditSource.Amount;
            RefreshCalculatedViews();
        }

        private void FinancialInput_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (!_loading && !_synchronizingCommission) RefreshCalculatedViews();
        }

        private void RefreshCalculatedViews()
        {
            if (_data == null) return;
            LinesGrid.Items.Refresh();
            int incompleteLines = _lines.Count(x => !x.NetWeightKg.HasValue || !x.UnitPriceRial.HasValue);
            int visibleCosts = _costs.Count(x => !string.IsNullOrWhiteSpace(x.Description) || x.AmountRial.HasValue);
            int incompleteCosts = _costs.Count(x => (!string.IsNullOrWhiteSpace(x.Description) || x.AmountRial.HasValue) &&
                (string.IsNullOrWhiteSpace(x.Description) || !x.AmountRial.HasValue));
            LineCompletenessText.Text = _lines.Count == 0
                ? "هنوز ردیفی ثبت نشده است؛ خانه‌های خالی دست‌نخورده و نامشخص می‌مانند."
                : "ردیف‌ها: " + _lines.Count.ToString(CultureInfo.InvariantCulture) + " · ناقص برای محاسبه: " + incompleteLines.ToString(CultureInfo.InvariantCulture) +
                  " · هزینه‌های ناقص: " + incompleteCosts.ToString(CultureInfo.InvariantCulture) + (visibleCosts == 0 ? " · سایر هزینه‌ای وارد نشده است." : "");

            var mismatches = _lines.Where(x => x.ReportedAmountRial.HasValue && x.CalculatedAmountRial.HasValue &&
                x.ReportedAmountRial.Value != x.CalculatedAmountRial.Value).ToList();
            AmountComparisonText.Text = mismatches.Count == 0
                ? "مبلغ ثبت‌شده/اعلامی و محاسباتی: اختلافی در مقادیر فعلی دیده نشد؛ هیچ مبلغ اعلامی با محاسبه جایگزین نمی‌شود."
                : "اختلاف مبلغ در " + mismatches.Count.ToString(CultureInfo.InvariantCulture) + " ردیف: " +
                  string.Join("؛ ", mismatches.Select(x => x.TypeLabel + " اعلامی=" + x.ReportedAmountRial.Value.ToString(CultureInfo.InvariantCulture) +
                      " / محاسبه=" + x.CalculatedAmountRial.Value.ToString(CultureInfo.InvariantCulture)));

            decimal? percentInput = TryDecimal(CommissionPercentBox.Text);
            long? amountInput = TryLong(CommissionAmountBox.Text);
            long? freight = TryLong(FreightBox.Text);
            long? announced = TryLong(AnnouncedBox.Text);
            bool rowsComplete = _lines.Count > 0 && incompleteLines == 0;
            bool costsComplete = incompleteCosts == 0;
            var lineAmounts = _lines.Where(x => x.NetWeightKg.HasValue && x.UnitPriceRial.HasValue)
                .Select(x => new SettlementLineAmountInput { NetWeightKg=x.NetWeightKg.Value, UnitPriceRial=x.UnitPriceRial.Value }).ToList();
            var expenses = _costs.Where(x => !string.IsNullOrWhiteSpace(x.Description) && x.AmountRial.HasValue)
                .Select(x => new SettlementExpenseInput { Description=x.Description, AmountRial=x.AmountRial.Value }).ToList();

            SettlementFinancialSummary summary = null;
            string inputProblem = null;
            try
            {
                if (!freight.HasValue) throw new ArgumentException("کرایه باید عدد صحیح نامنفی باشد؛ صفر مجاز است.");
                summary = SalesSettlementMath.CalculateFinancials(lineAmounts, _commissionSource,
                    _commissionSource == CommissionEditSource.Percentage ? percentInput : null,
                    _commissionSource == CommissionEditSource.Amount ? amountInput : null,
                    freight.Value, expenses, announced);
            }
            catch (Exception ex) { inputProblem = ex.Message; }

            if (summary != null)
            {
                _synchronizingCommission = true;
                try
                {
                    if (_commissionSource == CommissionEditSource.Percentage)
                        CommissionAmountBox.Text = percentInput.HasValue && rowsComplete && summary.CommissionAmountRial.HasValue
                            ? summary.CommissionAmountRial.Value.ToString(CultureInfo.InvariantCulture) : "";
                    else
                        CommissionPercentBox.Text = amountInput.HasValue && rowsComplete && summary.CommissionPercent.HasValue
                            ? summary.CommissionPercent.Value.ToString("0.####", CultureInfo.InvariantCulture) : "";
                }
                finally { _synchronizingCommission = false; }
            }

            bool commissionComplete = _commissionSource == CommissionEditSource.Percentage ? percentInput.HasValue : amountInput.HasValue;
            GrossTotalText.Text = rowsComplete && summary != null ? Rial(summary.GrossSalesRial) : "—";
            CommissionTotalText.Text = summary != null && summary.CommissionAmountRial.HasValue &&
                (_commissionSource == CommissionEditSource.Amount || rowsComplete) ? Rial(summary.CommissionAmountRial.Value) : "—";
            FreightTotalText.Text = freight.HasValue ? Rial(freight.Value) : "—";
            OtherCostsTotalText.Text = costsComplete && summary != null ? Rial(summary.OtherExpensesRial) : "—";
            long? net = rowsComplete && costsComplete && commissionComplete && summary != null ? summary.CalculatedNetSettlementRial : null;
            NetSettlementText.Text = net.HasValue ? Rial(net.Value) : "—";
            AnnouncedTotalText.Text = announced.HasValue ? Rial(announced.Value) : "—";
            VarianceText.Text = net.HasValue && announced.HasValue ? Rial(checked(net.Value - announced.Value)) : "—";
            FinancialHintText.Text = inputProblem ?? (net.HasValue
                ? "مثبت: بارفروش به شرکت بدهکار است؛ منفی: شرکت به بارفروش بدهکار است. مبلغ اعلامی جدا نگه داشته شده است."
                : "جمع نهایی تا تکمیل وزن/فی، کمیسیون و هزینه‌های درج‌شده نمایش داده نمی‌شود؛ خالی به صفر تبدیل نشده است.");

            UpdateGradeAnalysis();
            ApplyStatusPermissions();
        }

        private void UpdateGradeAnalysis()
        {
            GradeReferenceText.Text = "مبنای خروج: " + _data.Invoice.ProductName + " · " + _data.Invoice.GradeNameSnapshot +
                " رتبه " + _data.Invoice.GradeRankSnapshot.ToString(CultureInfo.InvariantCulture) + " · " +
                _data.Invoice.OutboundNetWeightKg.ToString("0.###", CultureInfo.InvariantCulture) + " kg";
            var outgoing = new[]
            {
                new OutgoingGradeWeight { ProductId=_data.Invoice.ProductId, GradeRank=_data.Invoice.GradeRankSnapshot, NetWeightKg=_data.Invoice.OutboundNetWeightKg }
            };
            var settlement = _lines.Where(x => x.NetWeightKg.HasValue).Select(x => new SettlementGradeWeight
            {
                ProductId = x.ProductId,
                GradeRank = x.GradeRank,
                NetWeightKg = x.NetWeightKg.Value
            }).ToList();
            GradeDistributionAnalysis analysis;
            try { analysis = SalesSettlementMath.AnalyzeGradeDistribution(outgoing, settlement, null, null); }
            catch (Exception ex) { GradeAnalysisText.Text = "تحلیل در دسترس نیست: " + ex.Message; BoundaryAnalysisText.Text = ""; AllocationAnalysisText.Text = ""; return; }
            var product = analysis.Products.FirstOrDefault(x => x.ProductId == _data.Invoice.ProductId);
            if (product == null)
            {
                GradeAnalysisText.Text = "وزن محصول صافی تخصیص داده‌نشده: " + Fmt(analysis.UnassignedProductWeightKg) + " kg · تحلیل مقدماتی";
                BoundaryAnalysisText.Text = "";
                AllocationAnalysisText.Text = "";
                return;
            }
            GradeAnalysisText.Text = "وزن خروج " + Fmt(product.OutgoingWeightKg) + " kg · وزن صافی " + Fmt(product.SettlementWeightKg) +
                " kg · اختلاف صافی−خروج " + Fmt(product.WeightDeltaKg) + " kg · وزن گرید نامشخص " + Fmt(product.UnclassifiedWeightKg) +
                " kg · حداقل جابه‌جایی تجمعی " + (product.MinimumDownwardShiftKg.HasValue ? Fmt(product.MinimumDownwardShiftKg.Value) : "—") +
                " kg · بیشینه قابل‌دفاع " + (product.MaximumDownwardShiftKg.HasValue ? Fmt(product.MaximumDownwardShiftKg.Value) : "—") + " kg · " + product.StatusReason;
            BoundaryAnalysisText.Text = product.Boundaries.Count == 0 ? "برای این snapshot مرز تجمعی دیگری وجود ندارد." :
                "مرزها: " + string.Join("؛ ", product.Boundaries.Select(x => "تا رتبه " + x.BoundaryRank.ToString(CultureInfo.InvariantCulture) +
                    "، Excess=" + Fmt(x.ExcessKg) + " kg"));
            AllocationAnalysisText.Text = product.AllocationBounds.Count == 0
                ? "بازه ماتریس تخصیص تا تطبیق دقیق وزن کل محاسبه نمی‌شود؛ باقیمانده صریح است."
                : "بازه‌های جریان ممکن (مبدأ خروج→رتبه صافی): " + string.Join("؛ ", product.AllocationBounds.Select(x =>
                    "رتبه " + x.SourceGradeRank.ToString(CultureInfo.InvariantCulture) + "→" +
                    (x.SettlementGradeRank.HasValue ? x.SettlementGradeRank.Value.ToString(CultureInfo.InvariantCulture) : "نامشخص") +
                    " [" + Fmt(x.MinimumKg) + ", " + Fmt(x.MaximumKg) + "] kg")) +
                  " · این ماتریس دامنه ممکن را نشان می‌دهد، نه ترکیب فیزیکی قطعی.";
        }

        private void ChooseFile_Click(object sender, RoutedEventArgs e)
        {
            if (_data.Status != "DRAFT" || _data.OriginalFileBytes != null) return;
            var dialog = new OpenFileDialog
            {
                Title = "انتخاب اصل صافی برای پیش‌نمایش",
                Filter = "تصویر یا PDF|*.jpg;*.jpeg;*.png;*.gif;*.bmp;*.tif;*.tiff;*.pdf|همه فایل‌ها|*.*",
                CheckFileExists = true,
                Multiselect = false
            };
            if (dialog.ShowDialog() != true) return;
            try
            {
                byte[] bytes = File.ReadAllBytes(dialog.FileName);
                var preview = SalesWorkflowService.InspectOriginalFile(dialog.FileName, bytes);
                CleanupTemporaryPreviewFiles();
                _stagedFileBytes = bytes; _stagedFileName = preview.FileName; _stagedFileMimeType = preview.MimeType; _stagedFileSha256 = preview.Sha256;
                RenderOriginalFile(_stagedFileBytes, _stagedFileName, _stagedFileMimeType, _stagedFileSha256, true);
                ClearStagedFileButton.IsEnabled = true;
                OpenPdfPreviewButton.IsEnabled = IsPdf(_stagedFileMimeType);
                StatusText.Text = "پیش‌نمایش آماده است؛ تا «ذخیره پیش‌نویس» هیچ بایتی در پایگاه داده ثبت نشده است.";
            }
            catch (Exception ex) { StatusText.Text = "فایل برای پیش‌نمایش پذیرفته نشد: " + ex.Message; }
        }

        private void RenderOriginalFile(byte[] bytes, string name, string mimeType, string hash, bool staged)
        {
            if (bytes == null || bytes.Length == 0)
            {
                OriginalFileStatusText.Text = "پیش‌نویس بدون پیوست مجاز است؛ برای ارسال به بررسی و تأیید نهایی اصل فایل لازم است.";
                ImagePreviewBorder.Visibility = Visibility.Collapsed;
                OriginalImagePreview.Source = null;
                OpenPdfPreviewButton.IsEnabled = false;
                return;
            }
            OriginalFileStatusText.Text = (staged ? "پیش‌نمایش موقت؛ ذخیره‌نشده: " : "اصل پیوست‌شده به این نسخه: ") +
                name + " · " + mimeType + " · " + bytes.LongLength.ToString("N0", CultureInfo.GetCultureInfo("fa-IR")) +
                " بایت · SHA-256 " + hash;
            if (mimeType != null && mimeType.StartsWith("image/", StringComparison.OrdinalIgnoreCase))
            {
                try
                {
                    using (var stream = new MemoryStream(bytes))
                    {
                        var image = new BitmapImage();
                        image.BeginInit(); image.CacheOption = BitmapCacheOption.OnLoad; image.StreamSource = stream; image.EndInit(); image.Freeze();
                        OriginalImagePreview.Source = image;
                        ImagePreviewBorder.Visibility = Visibility.Visible;
                    }
                }
                catch (Exception ex)
                {
                    OriginalImagePreview.Source = null; ImagePreviewBorder.Visibility = Visibility.Collapsed;
                    OriginalFileStatusText.Text += " · تصویر قابل نمایش نیست: " + ex.Message;
                }
                OpenPdfPreviewButton.IsEnabled = false;
            }
            else
            {
                ImagePreviewBorder.Visibility = Visibility.Collapsed;
                OriginalImagePreview.Source = null;
                OpenPdfPreviewButton.IsEnabled = IsPdf(mimeType);
            }
        }

        private void OpenPdfPreview_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                byte[] bytes = _stagedFileBytes ?? _data.OriginalFileBytes;
                if (bytes == null) throw new InvalidOperationException("فایل PDF پیدا نشد.");
                string path = Path.Combine(Path.GetTempPath(), "MindMazan-PDF-preview-" + Guid.NewGuid().ToString("N") + ".pdf");
                File.WriteAllBytes(path, bytes);
                _temporaryPreviewFiles.Add(path);
                Process.Start(new ProcessStartInfo { FileName = path, UseShellExecute = true });
                StatusText.Text = "نسخه موقت Preview در نمایشگر PDF سیستم باز شد؛ اصل ذخیره‌شده در پایگاه داده تغییر نکرد.";
            }
            catch (Exception ex) { StatusText.Text = "نمایش PDF در این سیستم در دسترس نیست: " + ex.Message; }
        }

        private void ClearStagedFile_Click(object sender, RoutedEventArgs e)
        {
            if (_data.OriginalFileBytes != null) return;
            CleanupTemporaryPreviewFiles();
            _stagedFileBytes = null; _stagedFileName = null; _stagedFileMimeType = null; _stagedFileSha256 = null;
            RenderOriginalFile(null, null, null, null, true);
            ClearStagedFileButton.IsEnabled = false;
            StatusText.Text = "انتخاب موقت لغو شد؛ بایتی در پایگاه داده ذخیره نشده بود.";
        }

        private void SaveDraft_Click(object sender, RoutedEventArgs e)
        {
            try { SaveCurrentDraft(); StatusText.Text = "پیش‌نویس ذخیره شد؛ هنوز Posting مالی/انباری ندارد."; }
            catch (Exception ex) { StatusText.Text = "ذخیره پیش‌نویس انجام نشد: " + ex.Message; }
        }

        private void SaveCurrentDraft()
        {
            CommitGridEdits();
            long freight;
            if (!TryParseLong(FreightBox.Text, out freight) || freight < 0) throw new ArgumentException("کرایه باید عدد صحیح نامنفی به ریال باشد؛ صفر مجاز است.");
            decimal? percent = TryDecimal(CommissionPercentBox.Text);
            long? amount = TryLong(CommissionAmountBox.Text);
            long? announced = TryLong(AnnouncedBox.Text);
            if (!string.IsNullOrWhiteSpace(CommissionPercentBox.Text) && !percent.HasValue) throw new ArgumentException("درصد کمیسیون معتبر نیست.");
            if (!string.IsNullOrWhiteSpace(CommissionAmountBox.Text) && !amount.HasValue) throw new ArgumentException("مبلغ کمیسیون باید عدد صحیح به ریال باشد.");
            if (!string.IsNullOrWhiteSpace(AnnouncedBox.Text) && !announced.HasValue) throw new ArgumentException("مبلغ اعلامی باید عدد صحیح به ریال باشد.");

            SalesWorkflowService.SaveSettlementDraft(new SettlementDraftSaveRequest
            {
                SettlementDocumentId = _settlementDocumentId,
                CommissionSource = _commissionSource,
                CommissionPercent = _commissionSource == CommissionEditSource.Percentage ? percent : null,
                CommissionAmountRial = _commissionSource == CommissionEditSource.Amount ? amount : null,
                FreightRial = freight,
                AnnouncedSettlementRial = announced,
                Lines = _lines.ToList(),
                Costs = _costs.ToList(),
                OriginalFileName = _stagedFileName,
                OriginalFileMimeType = _stagedFileMimeType,
                OriginalFileBytes = _stagedFileBytes,
                RawOcrJson = _data.RawOcrJson
            });
            LoadData();
        }

        private void SubmitReview_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                SaveCurrentDraft();
                SalesWorkflowService.SubmitSettlementForReview(_settlementDocumentId);
                LoadData();
                StatusText.Text = "برای بررسی مدیر ارسال شد. تأیید نهایی بدون اصل فایل پیوست‌شده مسدود خواهد بود.";
            }
            catch (Exception ex) { StatusText.Text = "ارسال برای بررسی انجام نشد: " + ex.Message; }
        }

        private void ReturnToDraft_Click(object sender, RoutedEventArgs e)
        {
            if (MessageBox.Show("نسخه برای اصلاح به پیش‌نویس بازگردد؟ تصمیم و دلیل ثبت می‌شود و هیچ Posting ایجاد نشده است.",
                "بازگرداندن صافی", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;
            try
            {
                SalesWorkflowService.ReturnSettlementToDraft(_settlementDocumentId, ReturnReasonBox.Text);
                Complete();
                MessageBox.Show("نسخه صافی برای اصلاح به پیش‌نویس بازگشت؛ دلیل در تاریخچه ثبت شد.",
                    "بازگرداندن انجام شد", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex) { StatusText.Text = ex.Message; }
        }

        private void ApproveFinal_Click(object sender, RoutedEventArgs e)
        {
            if (MessageBox.Show("صافی پس از بررسی نهایی تأیید شود؟ اصل فایل و Hash آن کنترل می‌شود؛ در این نسخه Posting انجام نمی‌شود.",
                "تأیید نهایی صافی", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;
            try
            {
                SalesWorkflowService.ApproveSettlement(_settlementDocumentId);
                LoadData();
                StatusText.Text = "صافی تأیید شد و اصل فایل در همین نسخه محفوظ است؛ Posting ایجاد نشده است.";
                Complete();
            }
            catch (Exception ex) { StatusText.Text = ex.Message; }
        }

        private void CommitGridEdits()
        {
            LinesGrid.CommitEdit(DataGridEditingUnit.Cell, true);
            LinesGrid.CommitEdit(DataGridEditingUnit.Row, true);
            CostsGrid.CommitEdit(DataGridEditingUnit.Cell, true);
            CostsGrid.CommitEdit(DataGridEditingUnit.Row, true);
        }

        private void SalesSettlementEditorWindow_Unloaded(object sender, RoutedEventArgs e)
        {
            CleanupTemporaryPreviewFiles();
        }

        private void CleanupTemporaryPreviewFiles()
        {
            foreach (string path in _temporaryPreviewFiles.ToList())
            {
                try { if (File.Exists(path)) File.Delete(path); }
                catch { /* temporary preview cleanup is best-effort; stored original remains in SQLite */ }
            }
            _temporaryPreviewFiles.Clear();
        }

        private static bool IsPdf(string mimeType) { return string.Equals(mimeType, "application/pdf", StringComparison.OrdinalIgnoreCase); }
        private static string Rial(long value) { return value.ToString("N0", CultureInfo.GetCultureInfo("fa-IR")) + " ریال"; }
        private static string Fmt(decimal value) { return value.ToString("0.###", CultureInfo.GetCultureInfo("fa-IR")); }

        private static decimal? TryDecimal(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return null;
            decimal value;
            return decimal.TryParse(NormalizeDigits(text), NumberStyles.Number, CultureInfo.InvariantCulture, out value) ? (decimal?)value : null;
        }

        private static long? TryLong(string text)
        {
            long value;
            return long.TryParse(NormalizeDigits(text), NumberStyles.Integer, CultureInfo.InvariantCulture, out value) ? (long?)value : null;
        }

        private static bool TryParseLong(string text, out long value)
        {
            return long.TryParse(NormalizeDigits(text), NumberStyles.Integer, CultureInfo.InvariantCulture, out value);
        }

        private static string NormalizeDigits(string value)
        {
            if (value == null) return "";
            const string fa = "۰۱۲۳۴۵۶۷۸۹";
            const string ar = "٠١٢٣٤٥٦٧٨٩";
            for (int i = 0; i < 10; i++)
            {
                value = value.Replace(fa[i], (char)('0' + i));
                value = value.Replace(ar[i], (char)('0' + i));
            }
            return value.Replace("٬", "").Replace(",", "").Trim();
        }
    }
}
