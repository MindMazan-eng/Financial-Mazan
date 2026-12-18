using System;
using System.Globalization;
using System.Windows;
using Mazandasht.Desktop.Services;

namespace Mazandasht.Desktop.Views
{
    public partial class ProductGradeQuickAddWindow : WorkspaceForm
    {
        public string CreatedCode { get; private set; }

        public ProductGradeQuickAddWindow()
        {
            InitializeComponent();
            ProductBox.ItemsSource = MasterDataService.GetProducts();
            if (ProductBox.Items.Count > 0) ProductBox.SelectedIndex = 0;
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
            return value.Trim();
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (ProductBox.SelectedValue == null) throw new InvalidOperationException("محصول را انتخاب کنید.");
                int rank;
                if (!int.TryParse(NormalizeDigits(RankBox.Text), NumberStyles.Integer, CultureInfo.InvariantCulture, out rank) || rank <= 0)
                    throw new ArgumentException("رتبه باید عدد صحیح مثبت باشد.");
                CreatedCode = SalesWorkflowService.CreateProductGrade(
                    Convert.ToInt32(ProductBox.SelectedValue, CultureInfo.InvariantCulture),
                    CodeBox.Text, NameBox.Text, rank, ConfirmReferenceBox.IsChecked == true);
                Complete();
            }
            catch (Exception ex) { ErrorText.Text = ex.Message; }
        }
    }
}
