using System;
using System.Globalization;
using System.Windows;
using Mazandasht.Desktop.Services;

namespace Mazandasht.Desktop.Views
{
    public partial class SalesInvoiceEditorWindow : WorkspaceForm
    {
        private readonly int _invoiceDocumentId;
        private SalesInvoiceRow _invoice;

        public SalesInvoiceEditorWindow(int invoiceDocumentId)
        {
            InitializeComponent();
            _invoiceDocumentId = invoiceDocumentId;
            LoadInvoice();
        }

        private void LoadInvoice()
        {
            _invoice = SalesWorkflowService.GetSalesInvoice(_invoiceDocumentId);
            DocumentNoText.Text = _invoice.DocumentNo;
            DateText.Text = _invoice.DocumentDate;
            PartyText.Text = _invoice.PartyName;
            OutboundText.Text = _invoice.OutboundDocumentNo;
            ProductText.Text = _invoice.ProductName;
            GradeText.Text = _invoice.GradeNameSnapshot + " · رتبه " + _invoice.GradeRankSnapshot.ToString(CultureInfo.InvariantCulture);
            WeightText.Text = _invoice.OutboundNetWeightKg.ToString("N3", CultureInfo.GetCultureInfo("fa-IR"));
            PriceText.Text = _invoice.ProvisionalUnitPriceRial.ToString("N0", CultureInfo.GetCultureInfo("fa-IR"));
            AmountText.Text = _invoice.ProvisionalAmountRial.ToString("N0", CultureInfo.GetCultureInfo("fa-IR"));
            InvoiceStatusText.Text = _invoice.Status;
            LatestSettlementText.Text = _invoice.LatestSettlementDocumentId.HasValue
                ? "آخرین نسخه صافی: " + _invoice.SettlementDisplayStatus + " · شناسه سند " + _invoice.LatestSettlementDocumentId.Value.ToString(CultureInfo.InvariantCulture)
                : "هنوز نسخه صافی ثبت نشده است.";
            OpenLatestSettlementButton.IsEnabled = _invoice.LatestSettlementDocumentId.HasValue;
            var versions = SalesWorkflowService.GetSettlementVersions(_invoiceDocumentId);
            SettlementVersionsBox.ItemsSource = versions;
            if (_invoice.LatestSettlementDocumentId.HasValue) SettlementVersionsBox.SelectedValue = _invoice.LatestSettlementDocumentId.Value;
            else if (versions.Count > 0) SettlementVersionsBox.SelectedIndex = 0;
            OpenSelectedSettlementVersionButton.IsEnabled = versions.Count > 0;
            ApproveInvoiceButton.Visibility = SalesWorkflowService.CanApprove ? Visibility.Visible : Visibility.Collapsed;
            ApproveInvoiceButton.IsEnabled = _invoice.Status == "REVIEW";
            CreateSettlementButton.IsEnabled = _invoice.Status == "REVIEW" || _invoice.Status == "APPROVED";
        }

        private void CreateSettlement_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                int settlementDocumentId = SalesWorkflowService.CreateSettlementDraft(_invoiceDocumentId);
                OpenRelated("اعلام صافی · " + _invoice.DocumentNo, new SalesSettlementEditorWindow(settlementDocumentId), LoadInvoice);
            }
            catch (Exception ex) { StatusText.Text = ex.Message; }
        }

        private void OpenLatestSettlement_Click(object sender, RoutedEventArgs e)
        {
            if (!_invoice.LatestSettlementDocumentId.HasValue) return;
            OpenRelated("اعلام صافی · " + _invoice.DocumentNo, new SalesSettlementEditorWindow(_invoice.LatestSettlementDocumentId.Value), LoadInvoice);
        }

        private void OpenSelectedSettlementVersion_Click(object sender, RoutedEventArgs e)
        {
            var version = SettlementVersionsBox.SelectedItem as SalesSettlementVersionRow;
            if (version == null) return;
            OpenRelated("صافی فاکتور " + _invoice.DocumentNo + " · نسخه " + version.RevisionNo.ToString(CultureInfo.InvariantCulture),
                new SalesSettlementEditorWindow(version.DocumentId), LoadInvoice);
        }

        private void ApproveInvoice_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                SalesWorkflowService.ApproveSalesInvoice(_invoiceDocumentId);
                StatusText.Text = "فاکتور تأیید و خروج به‌صورت یکتا قفل شد؛ Posting انجام نشده است.";
                LoadInvoice();
            }
            catch (Exception ex) { StatusText.Text = ex.Message; }
        }
    }
}
