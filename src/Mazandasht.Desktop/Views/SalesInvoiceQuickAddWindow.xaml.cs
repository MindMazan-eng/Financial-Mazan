using System;
using System.Globalization;
using System.Windows;
using Mazandasht.Desktop.Services;

namespace Mazandasht.Desktop.Views
{
    public partial class SalesInvoiceQuickAddWindow : WorkspaceForm
    {
        public int CreatedDocumentId { get; private set; }

        public SalesInvoiceQuickAddWindow()
        {
            InitializeComponent();
            OutboundBox.ItemsSource = SalesWorkflowService.GetApprovedOutbounds();
            if (OutboundBox.Items.Count > 0) OutboundBox.SelectedIndex = 0;
            else
            {
                CreateButton.IsEnabled = false;
                ErrorText.Text = "خروج تأییدشدهٔ آزاد پیدا نشد. ابتدا گرید مصوب را تعریف، قبض خروج را ثبت و آن را از صف مدیر تأیید کنید.";
            }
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

        private void Create_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (OutboundBox.SelectedValue == null) throw new InvalidOperationException("خروج مرجع را انتخاب کنید.");
                long price;
                if (!long.TryParse(NormalizeDigits(ProvisionalPriceBox.Text), NumberStyles.Integer, CultureInfo.InvariantCulture, out price) || price < 0)
                    throw new ArgumentException("فی موقت باید عدد صحیح نامنفی به ریال باشد.");
                CreatedDocumentId = SalesWorkflowService.CreateSalesInvoiceFromOutbound(
                    Convert.ToInt32(OutboundBox.SelectedValue, CultureInfo.InvariantCulture), price, NotesBox.Text);
                Complete();
            }
            catch (Exception ex) { ErrorText.Text = ex.Message; }
        }
    }
}
