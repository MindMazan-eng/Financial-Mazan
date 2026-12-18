using System;
using System.Collections.Generic;
using System.Data.SQLite;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using Mazandasht.Core.Domain;

namespace Mazandasht.Desktop.Services
{
    public sealed class ProductGradeOption
    {
        public int Id { get; set; }
        public int ProductId { get; set; }
        public string ProductName { get; set; }
        public string Code { get; set; }
        public string DisplayName { get; set; }
        public int GradeRank { get; set; }
        public string DisplayText { get { return GradeRank.ToString(CultureInfo.InvariantCulture) + " · " + DisplayName; } }
    }

    public sealed class OutboundCandidateRow
    {
        public int DocumentId { get; set; }
        public string DocumentNo { get; set; }
        public string DocumentDate { get; set; }
        public int PartyId { get; set; }
        public string PartyName { get; set; }
        public int ProductId { get; set; }
        public string ProductName { get; set; }
        public int GradeId { get; set; }
        public int GradeRank { get; set; }
        public string GradeName { get; set; }
        public decimal NetWeightKg { get; set; }
        public string DisplayText { get; set; }
    }

    public sealed class SalesInvoiceRow
    {
        public int DocumentId { get; set; }
        public string DocumentNo { get; set; }
        public string DocumentDate { get; set; }
        public string Status { get; set; }
        public string PartyName { get; set; }
        public int OutboundDocumentId { get; set; }
        public string OutboundDocumentNo { get; set; }
        public int ProductId { get; set; }
        public string ProductName { get; set; }
        public int GradeId { get; set; }
        public int GradeRankSnapshot { get; set; }
        public string GradeNameSnapshot { get; set; }
        public string GradeDisplay { get { return GradeRankSnapshot.ToString(CultureInfo.InvariantCulture) + " · " + GradeNameSnapshot; } }
        public decimal OutboundNetWeightKg { get; set; }
        public long ProvisionalUnitPriceRial { get; set; }
        public long ProvisionalAmountRial { get; set; }
        public int? LatestSettlementDocumentId { get; set; }
        public string LatestSettlementStatus { get; set; }
        public int? LatestSettlementRevisionNo { get; set; }
        public string SettlementDisplayStatus { get; set; }
    }

    public sealed class SalesSettlementVersionRow
    {
        public int DocumentId { get; set; }
        public int RevisionNo { get; set; }
        public string Status { get; set; }
        public string CreatedAt { get; set; }
        public string OriginalFileName { get; set; }
        public string DisplayText
        {
            get
            {
                string file = string.IsNullOrWhiteSpace(OriginalFileName) ? "بدون فایل" : OriginalFileName;
                string status = Status == "DRAFT" ? "پیش‌نویس" : Status == "REVIEW" ? "در انتظار بررسی" :
                    Status == "APPROVED" ? "تأییدشده" : Status;
                return "نسخه " + RevisionNo.ToString(CultureInfo.InvariantCulture) + " · " + status + " · " + CreatedAt + " · " + file;
            }
        }
    }

    public sealed class SettlementLineDraft
    {
        public long? Id { get; set; }
        public int RowNumber { get; set; }
        public string TypeLabel { get; set; }
        public int? ProductId { get; set; }
        public int? GradeRank { get; set; }
        public int? BasketCount { get; set; }
        public decimal? GrossWeightKg { get; set; }
        public decimal? TareWeightKg { get; set; }
        public decimal? LossPercent { get; set; }
        public decimal? NetWeightKg { get; set; }
        public long? UnitPriceRial { get; set; }
        public long? ReportedAmountRial { get; set; }
        public string RawOcrJson { get; set; }
        public int? CorrectedBy { get; set; }
        public string CorrectedAt { get; set; }
        public bool IsDeleted { get; set; }

        public decimal? AverageBasketWeightKg
        {
            get { return BasketCount.HasValue && BasketCount.Value > 0 && GrossWeightKg.HasValue ? (decimal?)(GrossWeightKg.Value / BasketCount.Value) : null; }
        }

        public long? CalculatedAmountRial
        {
            get
            {
                if (!NetWeightKg.HasValue || !UnitPriceRial.HasValue) return null;
                return MoneyMath.RoundFinalRial(NetWeightKg.Value * UnitPriceRial.Value);
            }
        }
    }

    public sealed class SettlementCostDraft
    {
        public long? Id { get; set; }
        public int RowNumber { get; set; }
        public string Description { get; set; }
        public long? AmountRial { get; set; }
        public bool IsDeleted { get; set; }
    }

    public sealed class OriginalFilePreviewInfo
    {
        public string FileName { get; set; }
        public string MimeType { get; set; }
        public long Length { get; set; }
        public string Sha256 { get; set; }
    }

    public sealed class SalesSettlementHistoryRow
    {
        public int RevisionNo { get; set; }
        public string ChangedAt { get; set; }
        public string EntityLabel { get; set; }
        public string FieldLabel { get; set; }
        public string PreviousValue { get; set; }
        public string NewValue { get; set; }
        public string ChangedBy { get; set; }
    }

    public sealed class SettlementDraftSaveRequest
    {
        public int SettlementDocumentId { get; set; }
        public CommissionEditSource CommissionSource { get; set; }
        public decimal? CommissionPercent { get; set; }
        public long? CommissionAmountRial { get; set; }
        public long FreightRial { get; set; }
        public long? AnnouncedSettlementRial { get; set; }
        public IList<SettlementLineDraft> Lines { get; set; }
        public IList<SettlementCostDraft> Costs { get; set; }
        public string OriginalFileName { get; set; }
        public string OriginalFileMimeType { get; set; }
        public byte[] OriginalFileBytes { get; set; }
        public string RawOcrJson { get; set; }
    }

    public sealed class SalesSettlementEditorData
    {
        public int SettlementDocumentId { get; set; }
        public int SettlementId { get; set; }
        public int RevisionNo { get; set; }
        public string Status { get; set; }
        public SalesInvoiceRow Invoice { get; set; }
        public CommissionEditSource CommissionSource { get; set; }
        public decimal? CommissionPercent { get; set; }
        public long? CommissionAmountRial { get; set; }
        public long FreightRial { get; set; }
        public long? AnnouncedSettlementRial { get; set; }
        public long? GrossSalesRial { get; set; }
        public long? OtherExpensesRial { get; set; }
        public long? CalculatedNetSettlementRial { get; set; }
        public long? VarianceRial { get; set; }
        public string OriginalFileName { get; set; }
        public string OriginalFileMimeType { get; set; }
        public string OriginalFileSha256 { get; set; }
        public byte[] OriginalFileBytes { get; set; }
        public string RawOcrJson { get; set; }
        public string InputHash { get; set; }
        public string AnalysisJson { get; set; }
        public IList<SettlementLineDraft> Lines { get; set; }
        public IList<SettlementCostDraft> Costs { get; set; }
        public GradeDistributionAnalysis GradeAnalysis { get; set; }
        public int IncompleteLineCount { get; set; }
        public int IncompleteCostCount { get; set; }
        public bool IsFinancialSummaryComplete { get; set; }
        public IList<SalesSettlementHistoryRow> History { get; set; }
    }

    /// <summary>
    /// Sales invoice and seller-settlement application service. This foundation records source-linked
    /// operational data and review history only; it deliberately does not create inventory or journal postings.
    /// </summary>
    public static class SalesWorkflowService
    {
        private const string SettlementAlgorithmVersion = "grade-weight-v1";

        private sealed class SettlementHeaderSnapshot
        {
            public int CommissionSource { get; set; }
            public bool CommissionSpecified { get; set; }
            public string CommissionPercent { get; set; }
            public long? CommissionAmountRial { get; set; }
            public long FreightRial { get; set; }
            public long? GrossSalesRial { get; set; }
            public long? OtherExpensesRial { get; set; }
            public long? CalculatedNetSettlementRial { get; set; }
            public long? AnnouncedSettlementRial { get; set; }
            public long? VarianceRial { get; set; }
            public string OriginalFileName { get; set; }
            public string OriginalFileMimeType { get; set; }
            public string OriginalFileSha256 { get; set; }
            public string RawOcrJson { get; set; }
            public string InputHash { get; set; }
            public string AlgorithmVersion { get; set; }
        }

        private static bool IsManager
        {
            get { return Session.IsAdministrator || string.Equals(Session.Role, "MANAGER", StringComparison.OrdinalIgnoreCase); }
        }

        public static bool CanApprove { get { return IsManager; } }

        private static void RequireSignedIn()
        {
            if (Session.UserId <= 0) throw new UnauthorizedAccessException("کاربر واردشده معتبر نیست.");
        }

        private static void RequireManager()
        {
            RequireSignedIn();
            if (!IsManager) throw new UnauthorizedAccessException("این اقدام فقط برای مدیر یا مدیر اصلی مجاز است.");
        }

        public static List<ProductGradeOption> GetProductGrades(int productId)
        {
            var rows = new List<ProductGradeOption>();
            using (var c = Database.Open())
            using (var cmd = new SQLiteCommand(@"SELECT g.Id,g.ProductId,p.Name,g.Code,g.DisplayName,g.GradeRank
FROM ProductGrades g JOIN Products p ON p.Id=g.ProductId
WHERE g.ProductId=@p AND g.IsActive=1 AND p.IsActive=1 ORDER BY g.GradeRank", c))
            {
                cmd.Parameters.AddWithValue("@p", productId);
                using (var r = cmd.ExecuteReader())
                    while (r.Read()) rows.Add(ReadGrade(r));
            }
            return rows;
        }

        public static List<ProductGradeOption> GetAllProductGrades()
        {
            var rows = new List<ProductGradeOption>();
            using (var c = Database.Open())
            using (var cmd = new SQLiteCommand(@"SELECT g.Id,g.ProductId,p.Name,g.Code,g.DisplayName,g.GradeRank
FROM ProductGrades g JOIN Products p ON p.Id=g.ProductId
WHERE g.IsActive=1 AND p.IsActive=1 ORDER BY p.Name,g.GradeRank", c))
            using (var r = cmd.ExecuteReader())
                while (r.Read()) rows.Add(ReadGrade(r));
            return rows;
        }

        private static ProductGradeOption ReadGrade(SQLiteDataReader r)
        {
            return new ProductGradeOption
            {
                Id = r.GetInt32(0), ProductId = r.GetInt32(1), ProductName = r.GetString(2),
                Code = r.GetString(3), DisplayName = r.GetString(4), GradeRank = r.GetInt32(5)
            };
        }

        public static string CreateProductGrade(int productId, string code, string displayName, int gradeRank, bool rankOrderConfirmed)
        {
            RequireManager();
            if (productId <= 0) throw new ArgumentOutOfRangeException(nameof(productId));
            if (string.IsNullOrWhiteSpace(code)) throw new ArgumentException("کد ثابت گرید الزامی است.");
            if (string.IsNullOrWhiteSpace(displayName)) throw new ArgumentException("نام نمایشی گرید الزامی است.");
            if (gradeRank <= 0) throw new ArgumentOutOfRangeException(nameof(gradeRank), "رتبه باید عدد مثبت باشد.");
            if (!rankOrderConfirmed) throw new InvalidOperationException("مدیر باید صریحاً ترتیب رتبه گرید این محصول را تأیید کند.");

            using (var c = Database.Open())
            using (var tx = c.BeginTransaction())
            {
                using (var cmd = new SQLiteCommand("SELECT COUNT(*) FROM Products WHERE Id=@p AND IsActive=1", c, tx))
                { cmd.Parameters.AddWithValue("@p", productId); if (Convert.ToInt32(cmd.ExecuteScalar(), CultureInfo.InvariantCulture) != 1) throw new InvalidOperationException("محصول فعال پیدا نشد."); }
                using (var cmd = new SQLiteCommand(@"INSERT INTO ProductGrades(ProductId,Code,DisplayName,GradeRank,CreatedAt,CreatedBy)
VALUES(@p,@c,@n,@r,@t,@u)", c, tx))
                {
                    cmd.Parameters.AddWithValue("@p", productId);
                    cmd.Parameters.AddWithValue("@c", code.Trim().ToUpperInvariant());
                    cmd.Parameters.AddWithValue("@n", displayName.Trim());
                    cmd.Parameters.AddWithValue("@r", gradeRank);
                    cmd.Parameters.AddWithValue("@t", Now());
                    cmd.Parameters.AddWithValue("@u", Session.UserId);
                    cmd.ExecuteNonQuery();
                }
                int id = Convert.ToInt32(LastInsertId(c, tx), CultureInfo.InvariantCulture);
                WriteAudit(c, tx, "CONFIRM_PRODUCT_GRADE_RANK", "ProductGrade", id.ToString(CultureInfo.InvariantCulture),
                    "ProductId=" + productId.ToString(CultureInfo.InvariantCulture) + "; Code=" + code.Trim() + "; Rank=" + gradeRank.ToString(CultureInfo.InvariantCulture));
                tx.Commit();
                return code.Trim().ToUpperInvariant();
            }
        }

        public static List<OutboundCandidateRow> GetApprovedOutbounds()
        {
            var rows = new List<OutboundCandidateRow>();
            using (var c = Database.Open())
            using (var cmd = new SQLiteCommand(@"SELECT d.Id,d.DocumentNo,d.DocumentDate,d.PartyId,p.Name,w.ProductId,pr.Name,
 g.Id,g.GradeRank,g.DisplayName,w.NetKg
FROM WeighTickets w
JOIN Documents d ON d.Id=w.DocumentId
JOIN Parties p ON p.Id=d.PartyId
JOIN Products pr ON pr.Id=w.ProductId
JOIN ProductGrades g ON g.Id=w.GradeId AND g.ProductId=w.ProductId AND g.IsActive=1
WHERE w.Direction='OUTBOUND' AND d.Status='APPROVED' AND pr.IsActive=1
  AND NOT EXISTS(SELECT 1 FROM SalesInvoices si WHERE si.OutboundDocumentId=d.Id)
ORDER BY d.DocumentDate DESC,d.Id DESC", c))
            using (var r = cmd.ExecuteReader())
                while (r.Read())
                {
                    decimal net = decimal.Parse(r.GetString(10), NumberStyles.Number, CultureInfo.InvariantCulture);
                    var row = new OutboundCandidateRow
                    {
                        DocumentId = r.GetInt32(0), DocumentNo = r.GetString(1),
                        DocumentDate = DateFormattingService.ToPersianDateTime(r.GetString(2)), PartyId = r.GetInt32(3),
                        PartyName = r.GetString(4), ProductId = r.GetInt32(5), ProductName = r.GetString(6),
                        GradeId = r.GetInt32(7), GradeRank = r.GetInt32(8), GradeName = r.GetString(9), NetWeightKg = net
                    };
                    row.DisplayText = row.DocumentNo + " · " + row.PartyName + " · " + row.ProductName + " · رتبه " +
                        row.GradeRank.ToString(CultureInfo.InvariantCulture) + " · " + net.ToString("0.###", CultureInfo.InvariantCulture) + " kg";
                    rows.Add(row);
                }
            return rows;
        }

        public static int CreateSalesInvoiceFromOutbound(int outboundDocumentId, long provisionalUnitPriceRial, string notes)
        {
            RequireSignedIn();
            if (outboundDocumentId <= 0) throw new ArgumentOutOfRangeException(nameof(outboundDocumentId));
            if (provisionalUnitPriceRial < 0) throw new ArgumentOutOfRangeException(nameof(provisionalUnitPriceRial));

            using (var c = Database.Open())
            using (var tx = c.BeginTransaction())
            {
                int partyId, productId, gradeId, gradeRank;
                string outboundNo, gradeName, netText;
                using (var cmd = new SQLiteCommand(@"SELECT d.PartyId,d.DocumentNo,w.ProductId,g.Id,g.GradeRank,g.DisplayName,w.NetKg
FROM Documents d
JOIN WeighTickets w ON w.DocumentId=d.Id
JOIN Products pr ON pr.Id=w.ProductId AND pr.IsActive=1
JOIN ProductGrades g ON g.Id=w.GradeId AND g.ProductId=w.ProductId
WHERE d.Id=@id AND d.DocumentType='WEIGH' AND d.Status='APPROVED' AND w.Direction='OUTBOUND' AND g.IsActive=1", c, tx))
                {
                    cmd.Parameters.AddWithValue("@id", outboundDocumentId);
                    using (var r = cmd.ExecuteReader())
                    {
                        if (!r.Read()) throw new InvalidOperationException("فقط قبض خروج تأییدشده با محصول و گرید معتبر قابل اتصال به فاکتور است.");
                        partyId = r.GetInt32(0); outboundNo = r.GetString(1); productId = r.GetInt32(2);
                        gradeId = r.GetInt32(3); gradeRank = r.GetInt32(4); gradeName = r.GetString(5); netText = r.GetString(6);
                    }
                }
                using (var cmd = new SQLiteCommand("SELECT COUNT(*) FROM SalesInvoices WHERE OutboundDocumentId=@id", c, tx))
                { cmd.Parameters.AddWithValue("@id", outboundDocumentId); if (Convert.ToInt32(cmd.ExecuteScalar(), CultureInfo.InvariantCulture) != 0) throw new InvalidOperationException("این خروج قبلاً به یک فاکتور متصل شده است؛ برای اصلاح از گردش نسخه/اصلاحیه استفاده کنید."); }

                decimal netKg = decimal.Parse(netText, NumberStyles.Number, CultureInfo.InvariantCulture);
                long provisionalAmount = MoneyMath.RoundFinalRial(netKg * provisionalUnitPriceRial);
                DateTime now = DateTime.Now;
                string fullNotes = "OUTBOUND=" + outboundNo + "; قیمت فاکتور موقت است و این مرحله Posting مالی/انباری ندارد.";
                if (!string.IsNullOrWhiteSpace(notes)) fullNotes += " " + notes.Trim();
                int documentId = CreateDocument(c, tx, "SALES_INVOICE", "SINV", now, partyId, provisionalAmount, fullNotes, "REVIEW");
                using (var cmd = new SQLiteCommand(@"INSERT INTO SalesInvoices(DocumentId,OutboundDocumentId,ProductId,GradeId,GradeRankSnapshot,GradeNameSnapshot,
OutboundNetWeightKg,ProvisionalUnitPriceRial,ProvisionalAmountRial,IsFinalized,CreatedAt)
VALUES(@d,@o,@p,@g,@r,@gn,@w,@price,@amount,0,@t)", c, tx))
                {
                    cmd.Parameters.AddWithValue("@d", documentId); cmd.Parameters.AddWithValue("@o", outboundDocumentId);
                    cmd.Parameters.AddWithValue("@p", productId); cmd.Parameters.AddWithValue("@g", gradeId);
                    cmd.Parameters.AddWithValue("@r", gradeRank); cmd.Parameters.AddWithValue("@gn", gradeName);
                    cmd.Parameters.AddWithValue("@w", netKg.ToString(CultureInfo.InvariantCulture));
                    cmd.Parameters.AddWithValue("@price", provisionalUnitPriceRial); cmd.Parameters.AddWithValue("@amount", provisionalAmount);
                    cmd.Parameters.AddWithValue("@t", Now()); cmd.ExecuteNonQuery();
                }
                WriteAudit(c, tx, "CREATE_SALES_INVOICE_REVIEW", "SalesInvoice", documentId.ToString(CultureInfo.InvariantCulture),
                    "OutboundDocumentId=" + outboundDocumentId.ToString(CultureInfo.InvariantCulture) + "; provisional unit price retained; no posting");
                tx.Commit();
                return documentId;
            }
        }

        public static List<SalesInvoiceRow> GetSalesInvoices()
        {
            using (var c = Database.Open()) return QueryInvoices(c, null);
        }

        public static SalesInvoiceRow GetSalesInvoice(int documentId)
        {
            using (var c = Database.Open())
            {
                var rows = QueryInvoices(c, documentId);
                if (rows.Count == 0) throw new InvalidOperationException("فاکتور فروش پیدا نشد.");
                return rows[0];
            }
        }

        public static List<SalesSettlementVersionRow> GetSettlementVersions(int invoiceDocumentId)
        {
            RequireSignedIn();
            if (invoiceDocumentId <= 0) throw new ArgumentOutOfRangeException(nameof(invoiceDocumentId));
            var rows = new List<SalesSettlementVersionRow>();
            using (var c = Database.Open())
            using (var cmd = new SQLiteCommand(@"SELECT ss.SettlementDocumentId,ss.RevisionNo,d.Status,d.CreatedAt,ss.OriginalFileName
FROM SalesSettlements ss JOIN Documents d ON d.Id=ss.SettlementDocumentId
WHERE ss.InvoiceDocumentId=@i ORDER BY ss.RevisionNo DESC", c))
            {
                cmd.Parameters.AddWithValue("@i", invoiceDocumentId);
                using (var r = cmd.ExecuteReader())
                    while (r.Read()) rows.Add(new SalesSettlementVersionRow
                    {
                        DocumentId = r.GetInt32(0), RevisionNo = r.GetInt32(1), Status = r.GetString(2),
                        CreatedAt = DateFormattingService.ToPersianDateTime(r.GetString(3)),
                        OriginalFileName = r.IsDBNull(4) ? null : r.GetString(4)
                    });
            }
            return rows;
        }

        private static List<SalesInvoiceRow> QueryInvoices(SQLiteConnection c, int? documentId)
        {
            var rows = new List<SalesInvoiceRow>();
            string filter = documentId.HasValue ? " AND d.Id=@id" : "";
            using (var cmd = new SQLiteCommand(@"SELECT d.Id,d.DocumentNo,d.DocumentDate,d.Status,COALESCE(p.Name,''),
 si.OutboundDocumentId,od.DocumentNo,si.ProductId,pr.Name,si.GradeId,si.GradeRankSnapshot,si.GradeNameSnapshot,
 si.OutboundNetWeightKg,si.ProvisionalUnitPriceRial,si.ProvisionalAmountRial,
 ss.SettlementDocumentId,sd.Status,ss.RevisionNo
FROM Documents d JOIN SalesInvoices si ON si.DocumentId=d.Id
JOIN Documents od ON od.Id=si.OutboundDocumentId
JOIN Parties p ON p.Id=d.PartyId JOIN Products pr ON pr.Id=si.ProductId
LEFT JOIN SalesSettlements ss ON ss.Id=(SELECT ss2.Id FROM SalesSettlements ss2 WHERE ss2.InvoiceDocumentId=d.Id ORDER BY ss2.RevisionNo DESC LIMIT 1)
LEFT JOIN Documents sd ON sd.Id=ss.SettlementDocumentId
WHERE d.DocumentType='SALES_INVOICE'" + filter + " ORDER BY d.Id DESC", c))
            {
                if (documentId.HasValue) cmd.Parameters.AddWithValue("@id", documentId.Value);
                using (var r = cmd.ExecuteReader())
                    while (r.Read())
                    {
                        var row = new SalesInvoiceRow
                        {
                            DocumentId = r.GetInt32(0), DocumentNo = r.GetString(1),
                            DocumentDate = DateFormattingService.ToPersianDateTime(r.GetString(2)), Status = r.GetString(3),
                            PartyName = r.GetString(4), OutboundDocumentId = r.GetInt32(5), OutboundDocumentNo = r.GetString(6),
                            ProductId = r.GetInt32(7), ProductName = r.GetString(8), GradeId = r.GetInt32(9),
                            GradeRankSnapshot = r.GetInt32(10), GradeNameSnapshot = r.GetString(11),
                            OutboundNetWeightKg = decimal.Parse(r.GetString(12), NumberStyles.Number, CultureInfo.InvariantCulture),
                            ProvisionalUnitPriceRial = r.GetInt64(13), ProvisionalAmountRial = r.GetInt64(14),
                            LatestSettlementDocumentId = r.IsDBNull(15) ? (int?)null : r.GetInt32(15),
                            LatestSettlementStatus = r.IsDBNull(16) ? null : r.GetString(16),
                            LatestSettlementRevisionNo = r.IsDBNull(17) ? (int?)null : r.GetInt32(17)
                        };
                        row.SettlementDisplayStatus = row.LatestSettlementStatus == null
                            ? "بدون صافی"
                            : "نسخه " + row.LatestSettlementRevisionNo.GetValueOrDefault().ToString(CultureInfo.InvariantCulture) + " · " + row.LatestSettlementStatus;
                        rows.Add(row);
                    }
            }
            return rows;
        }

        public static void ApproveSalesInvoice(int documentId)
        {
            RequireManager();
            using (var c = Database.Open())
            using (var tx = c.BeginTransaction())
            {
                using (var cmd = new SQLiteCommand(@"UPDATE SalesInvoices SET IsFinalized=1 WHERE DocumentId=@id AND IsFinalized=0
AND EXISTS(SELECT 1 FROM Documents d WHERE d.Id=SalesInvoices.DocumentId AND d.DocumentType='SALES_INVOICE' AND d.Status='REVIEW')", c, tx))
                {
                    cmd.Parameters.AddWithValue("@id", documentId);
                    if (cmd.ExecuteNonQuery() != 1) throw new InvalidOperationException("فاکتور در وضعیت بررسی نیست، قبلاً نهایی شده یا خروج آن قبلاً به فاکتور قطعی دیگری متصل شده است.");
                }
                using (var cmd = new SQLiteCommand(@"UPDATE Documents SET Status='APPROVED',ApprovedBy=@u,ApprovedAt=@t
WHERE Id=@id AND DocumentType='SALES_INVOICE' AND Status='REVIEW'", c, tx))
                {
                    cmd.Parameters.AddWithValue("@u", Session.UserId); cmd.Parameters.AddWithValue("@t", Now()); cmd.Parameters.AddWithValue("@id", documentId);
                    if (cmd.ExecuteNonQuery() != 1) throw new InvalidOperationException("فاکتور فروش قابل تأیید نیست.");
                }
                WriteAudit(c, tx, "APPROVE_SALES_INVOICE_NO_POSTING", "SalesInvoice", documentId.ToString(CultureInfo.InvariantCulture),
                    "Approved outbound link and locked provisional-price snapshot; no inventory/accounting posting");
                tx.Commit();
            }
        }

        public static int CreateSettlementDraft(int invoiceDocumentId)
        {
            RequireSignedIn();
            using (var c = Database.Open())
            using (var tx = c.BeginTransaction())
            {
                int partyId;
                string invoiceNo, status;
                using (var cmd = new SQLiteCommand(@"SELECT d.PartyId,d.DocumentNo,d.Status
FROM Documents d JOIN SalesInvoices si ON si.DocumentId=d.Id
WHERE d.Id=@id AND d.DocumentType='SALES_INVOICE'", c, tx))
                {
                    cmd.Parameters.AddWithValue("@id", invoiceDocumentId);
                    using (var r = cmd.ExecuteReader())
                    {
                        if (!r.Read()) throw new InvalidOperationException("فاکتور فروش پیدا نشد.");
                        partyId = r.GetInt32(0); invoiceNo = r.GetString(1); status = r.GetString(2);
                    }
                }
                if (status != "REVIEW" && status != "APPROVED") throw new InvalidOperationException("برای این وضعیت فاکتور پیش‌نویس صافی ساخته نمی‌شود.");
                int? activeSettlementDocumentId = null;
                string activeSettlementStatus = null;
                using (var cmd = new SQLiteCommand(@"SELECT ss.SettlementDocumentId,sd.Status FROM SalesSettlements ss
JOIN Documents sd ON sd.Id=ss.SettlementDocumentId
WHERE ss.InvoiceDocumentId=@i AND sd.Status IN ('DRAFT','REVIEW')
ORDER BY CASE sd.Status WHEN 'REVIEW' THEN 0 ELSE 1 END,ss.RevisionNo DESC LIMIT 1", c, tx))
                {
                    cmd.Parameters.AddWithValue("@i", invoiceDocumentId);
                    using (var r = cmd.ExecuteReader())
                        if (r.Read())
                        {
                            activeSettlementDocumentId = r.GetInt32(0);
                            activeSettlementStatus = r.GetString(1);
                        }
                }
                if (activeSettlementDocumentId.HasValue)
                {
                    if (activeSettlementStatus == "REVIEW")
                        throw new InvalidOperationException("یک نسخه صافی همین فاکتور در صف بررسی است؛ تا تعیین تکلیف آن نسخه اصلاحی تازه نسازید.");
                    tx.Commit();
                    return activeSettlementDocumentId.Value;
                }

                int revision;
                long? previousSettlementId;
                using (var cmd = new SQLiteCommand("SELECT COALESCE(MAX(RevisionNo),0)+1, (SELECT Id FROM SalesSettlements WHERE InvoiceDocumentId=@i ORDER BY RevisionNo DESC LIMIT 1) FROM SalesSettlements WHERE InvoiceDocumentId=@i", c, tx))
                {
                    cmd.Parameters.AddWithValue("@i", invoiceDocumentId);
                    using (var r = cmd.ExecuteReader())
                    {
                        r.Read(); revision = r.GetInt32(0); previousSettlementId = r.IsDBNull(1) ? (long?)null : r.GetInt64(1);
                    }
                }
                int docId = CreateDocument(c, tx, "SALES_SETTLEMENT", "SSET", DateTime.Now, partyId, 0,
                    "پیش‌نویس صافی نسخه " + revision.ToString(CultureInfo.InvariantCulture) + " برای فاکتور " + invoiceNo, "DRAFT");
                using (var cmd = new SQLiteCommand(@"INSERT INTO SalesSettlements(SettlementDocumentId,InvoiceDocumentId,RevisionNo,PreviousSettlementId,
CommissionSource,CommissionSpecified,FreightRial,AnalysisJson,AnalysisAlgorithmVersion,CreatedAt,UpdatedAt)
VALUES(@d,@i,@r,@prev,0,0,0,'{}',@alg,@t,@t)", c, tx))
                {
                    cmd.Parameters.AddWithValue("@d", docId); cmd.Parameters.AddWithValue("@i", invoiceDocumentId);
                    cmd.Parameters.AddWithValue("@r", revision); cmd.Parameters.AddWithValue("@prev", previousSettlementId.HasValue ? (object)previousSettlementId.Value : DBNull.Value);
                    cmd.Parameters.AddWithValue("@alg", SettlementAlgorithmVersion); cmd.Parameters.AddWithValue("@t", Now()); cmd.ExecuteNonQuery();
                }
                WriteAudit(c, tx, "CREATE_SETTLEMENT_DRAFT", "SalesSettlement", docId.ToString(CultureInfo.InvariantCulture),
                    "InvoiceDocumentId=" + invoiceDocumentId.ToString(CultureInfo.InvariantCulture) + "; Revision=" + revision.ToString(CultureInfo.InvariantCulture) + "; no attachment/posting yet");
                tx.Commit();
                return docId;
            }
        }

        public static SalesSettlementEditorData GetSettlementEditor(int settlementDocumentId)
        {
            var data = new SalesSettlementEditorData { Lines = new List<SettlementLineDraft>(), Costs = new List<SettlementCostDraft>() };
            int invoiceDocumentId;
            using (var c = Database.Open())
            using (var headerCommand = new SQLiteCommand(@"SELECT ss.Id,ss.SettlementDocumentId,ss.InvoiceDocumentId,ss.RevisionNo,d.Status,
 ss.CommissionSource,ss.CommissionSpecified,ss.CommissionPercent,ss.CommissionAmountRial,ss.FreightRial,
 ss.AnnouncedSettlementRial,ss.GrossSalesRial,ss.OtherExpensesRial,ss.CalculatedNetSettlementRial,ss.VarianceRial,
 ss.OriginalFileName,ss.OriginalFileMimeType,ss.OriginalFileSha256,ss.OriginalFileBytes,ss.RawOcrJson,ss.InputHash,ss.AnalysisJson
FROM SalesSettlements ss JOIN Documents d ON d.Id=ss.SettlementDocumentId WHERE ss.SettlementDocumentId=@id AND d.DocumentType='SALES_SETTLEMENT'", c))
            {
                headerCommand.Parameters.AddWithValue("@id", settlementDocumentId);
                using (var r = headerCommand.ExecuteReader())
                {
                    if (!r.Read()) throw new InvalidOperationException("پیش‌نویس صافی پیدا نشد.");
                    data.SettlementId = r.GetInt32(0); data.SettlementDocumentId = r.GetInt32(1);
                    invoiceDocumentId = r.GetInt32(2); data.RevisionNo = r.GetInt32(3); data.Status = r.GetString(4);
                    data.CommissionSource = (CommissionEditSource)r.GetInt32(5);
                    bool commissionSpecified = r.GetInt32(6) == 1;
                    data.CommissionPercent = r.IsDBNull(7) ? (decimal?)null : decimal.Parse(r.GetString(7), NumberStyles.Number, CultureInfo.InvariantCulture);
                    data.CommissionAmountRial = !commissionSpecified || r.IsDBNull(8) ? (long?)null : r.GetInt64(8);
                    data.FreightRial = r.GetInt64(9);
                    data.AnnouncedSettlementRial = r.IsDBNull(10) ? (long?)null : r.GetInt64(10);
                    data.GrossSalesRial = r.IsDBNull(11) ? (long?)null : r.GetInt64(11);
                    data.OtherExpensesRial = r.IsDBNull(12) ? (long?)null : r.GetInt64(12);
                    data.CalculatedNetSettlementRial = r.IsDBNull(13) ? (long?)null : r.GetInt64(13);
                    data.VarianceRial = r.IsDBNull(14) ? (long?)null : r.GetInt64(14);
                    data.OriginalFileName = r.IsDBNull(15) ? null : r.GetString(15);
                    data.OriginalFileMimeType = r.IsDBNull(16) ? null : r.GetString(16);
                    data.OriginalFileSha256 = r.IsDBNull(17) ? null : r.GetString(17);
                    data.OriginalFileBytes = r.IsDBNull(18) ? null : (byte[])r.GetValue(18);
                    data.RawOcrJson = r.IsDBNull(19) ? null : r.GetString(19);
                    data.InputHash = r.IsDBNull(20) ? null : r.GetString(20);
                    data.AnalysisJson = r.IsDBNull(21) ? "{}" : r.GetString(21);
                }

                using (var lineCommand = new SQLiteCommand(@"SELECT Id,RowNumber,TypeLabel,ProductId,GradeRank,BasketCount,GrossWeightKg,TareWeightKg,LossPercent,NetWeightKg,UnitPriceRial,ReportedAmountRial,RawOcrJson,CorrectedBy,CorrectedAt
FROM SalesSettlementLines WHERE SettlementId=@s AND IsDeleted=0 ORDER BY RowNumber", c))
                {
                    lineCommand.Parameters.AddWithValue("@s", data.SettlementId);
                    using (var r = lineCommand.ExecuteReader())
                        while (r.Read()) data.Lines.Add(new SettlementLineDraft
                        {
                            Id = r.GetInt64(0), RowNumber = r.GetInt32(1), TypeLabel = r.GetString(2),
                            ProductId = r.IsDBNull(3) ? (int?)null : r.GetInt32(3), GradeRank = r.IsDBNull(4) ? (int?)null : r.GetInt32(4),
                            BasketCount = r.IsDBNull(5) ? (int?)null : r.GetInt32(5),
                            GrossWeightKg = ReadNullableDecimal(r, 6), TareWeightKg = ReadNullableDecimal(r, 7),
                            LossPercent = ReadNullableDecimal(r, 8), NetWeightKg = ReadNullableDecimal(r, 9),
                            UnitPriceRial = r.IsDBNull(10) ? (long?)null : r.GetInt64(10),
                            ReportedAmountRial = r.IsDBNull(11) ? (long?)null : r.GetInt64(11),
                            RawOcrJson = r.IsDBNull(12) ? null : r.GetString(12),
                            CorrectedBy = r.IsDBNull(13) ? (int?)null : r.GetInt32(13),
                            CorrectedAt = r.IsDBNull(14) ? null : r.GetString(14)
                        });
                }
                using (var costCommand = new SQLiteCommand("SELECT Id,RowNumber,Description,AmountRial FROM SalesSettlementCosts WHERE SettlementId=@s AND IsDeleted=0 ORDER BY RowNumber", c))
                {
                    costCommand.Parameters.AddWithValue("@s", data.SettlementId);
                    using (var r = costCommand.ExecuteReader())
                        while (r.Read()) data.Costs.Add(new SettlementCostDraft
                        {
                            Id = r.GetInt64(0), RowNumber = r.GetInt32(1), Description = r.GetString(2),
                            AmountRial = r.IsDBNull(3) ? (long?)null : r.GetInt64(3)
                        });
                }
            }

            data.Invoice = GetSalesInvoice(invoiceDocumentId);
            data.IncompleteLineCount = data.Lines.Count(x => !x.NetWeightKg.HasValue || !x.UnitPriceRial.HasValue);
            data.IncompleteCostCount = data.Costs.Count(x => string.IsNullOrWhiteSpace(x.Description) || !x.AmountRial.HasValue);
            data.IsFinancialSummaryComplete = data.Lines.Count > 0 && data.IncompleteLineCount == 0 && data.IncompleteCostCount == 0 &&
                (data.CommissionSource == CommissionEditSource.Percentage ? data.CommissionPercent.HasValue : data.CommissionAmountRial.HasValue);
            data.GradeAnalysis = Analyze(data.Invoice, data.Lines);
            data.History = GetSettlementHistory(settlementDocumentId);
            return data;
        }

        public static OriginalFilePreviewInfo InspectOriginalFile(string fileName, byte[] bytes)
        {
            if (bytes == null || bytes.Length == 0) throw new ArgumentException("فایل انتخاب‌شده خالی است.");
            string safeName = Path.GetFileName(fileName ?? "");
            string mime = ValidateOriginalFile(safeName, bytes, null);
            return new OriginalFilePreviewInfo { FileName=safeName, MimeType=mime, Length=bytes.LongLength, Sha256=Sha256(bytes) };
        }

        public static List<SalesSettlementHistoryRow> GetSettlementHistory(int settlementDocumentId)
        {
            RequireSignedIn();
            int invoiceDocumentId;
            using (var c = Database.Open())
            using (var cmd = new SQLiteCommand(@"SELECT InvoiceDocumentId FROM SalesSettlements WHERE SettlementDocumentId=@id", c))
            {
                cmd.Parameters.AddWithValue("@id", settlementDocumentId);
                object value = cmd.ExecuteScalar();
                if (value == null || value == DBNull.Value) throw new InvalidOperationException("نسخه صافی پیدا نشد.");
                invoiceDocumentId = Convert.ToInt32(value, CultureInfo.InvariantCulture);
            }

            var history = new List<SalesSettlementHistoryRow>();
            using (var c = Database.Open())
            using (var cmd = new SQLiteCommand(@"SELECT RevisionNo,ChangedAt,EntityCode,FieldName,PreviousValue,NewValue,ChangedBy
FROM (
 SELECT ss.RevisionNo,h.ChangedAt,'HEADER' AS EntityCode,h.FieldName,h.PreviousValue,h.NewValue,
        COALESCE(u.DisplayName,u.Username,'') AS ChangedBy
 FROM SalesSettlementHeaderHistory h JOIN SalesSettlements ss ON ss.Id=h.SettlementId
 LEFT JOIN AppUsers u ON u.Id=h.ChangedBy WHERE ss.InvoiceDocumentId=@i
 UNION ALL
 SELECT ss.RevisionNo,h.ChangedAt,'LINE ' || CAST(sl.RowNumber AS TEXT),h.FieldName,h.PreviousValue,h.NewValue,
        COALESCE(u.DisplayName,u.Username,'')
 FROM SalesSettlementLineHistory h JOIN SalesSettlementLines sl ON sl.Id=h.SettlementLineId
 JOIN SalesSettlements ss ON ss.Id=sl.SettlementId LEFT JOIN AppUsers u ON u.Id=h.ChangedBy
 WHERE ss.InvoiceDocumentId=@i
 UNION ALL
 SELECT ss.RevisionNo,h.ChangedAt,'COST ' || CAST(sc.RowNumber AS TEXT),h.FieldName,h.PreviousValue,h.NewValue,
        COALESCE(u.DisplayName,u.Username,'')
 FROM SalesSettlementCostHistory h JOIN SalesSettlementCosts sc ON sc.Id=h.SettlementCostId
 JOIN SalesSettlements ss ON ss.Id=sc.SettlementId LEFT JOIN AppUsers u ON u.Id=h.ChangedBy
 WHERE ss.InvoiceDocumentId=@i
 UNION ALL
 SELECT ss.RevisionNo,ae.EventAt,'WORKFLOW',ae.Action,NULL,ae.Details,
        COALESCE(u.DisplayName,u.Username,'')
 FROM SalesSettlements ss JOIN AuditEvents ae ON ae.EntityType='SalesSettlement'
      AND ae.EntityId=CAST(ss.SettlementDocumentId AS TEXT)
 LEFT JOIN AppUsers u ON u.Id=ae.ActorUserId WHERE ss.InvoiceDocumentId=@i
) ORDER BY ChangedAt DESC,RevisionNo DESC", c))
            {
                cmd.Parameters.AddWithValue("@i", invoiceDocumentId);
                using (var r = cmd.ExecuteReader())
                    while (r.Read())
                    {
                        string field = r.GetString(3);
                        string entityCode = r.GetString(2);
                        history.Add(new SalesSettlementHistoryRow
                        {
                            RevisionNo = r.GetInt32(0),
                            ChangedAt = DateFormattingService.ToPersianDateTime(r.GetString(1)),
                            EntityLabel = HistoryEntityLabel(entityCode),
                            FieldLabel = HistoryFieldLabel(field),
                            PreviousValue = FormatHistoryValue(field, r.IsDBNull(4) ? null : r.GetString(4)),
                            NewValue = FormatHistoryValue(field, r.IsDBNull(5) ? null : r.GetString(5)),
                            ChangedBy = r.IsDBNull(6) ? "" : r.GetString(6)
                        });
                    }
            }
            return history;
        }

        private static string HistoryEntityLabel(string entityCode)
        {
            if (entityCode == "HEADER") return "سرفصل صافی";
            if (entityCode.StartsWith("LINE ", StringComparison.Ordinal)) return "ردیف " + entityCode.Substring(5);
            if (entityCode.StartsWith("COST ", StringComparison.Ordinal)) return "هزینه " + entityCode.Substring(5);
            return "گردش";
        }

        private static string HistoryFieldLabel(string field)
        {
            switch (field)
            {
                case "CommissionSource": return "مبنای کمیسیون";
                case "CommissionSpecified": return "ورود کمیسیون";
                case "CommissionPercent": return "درصد کمیسیون";
                case "CommissionAmountRial": return "مبلغ کمیسیون (ریال)";
                case "FreightRial": return "کرایه (ریال)";
                case "GrossSalesRial": return "فروش ناخالص (ریال)";
                case "OtherExpensesRial": return "سایر هزینه‌ها (ریال)";
                case "CalculatedNetSettlementRial": return "صافی محاسباتی (ریال)";
                case "AnnouncedSettlementRial": return "مبلغ اعلامی (ریال)";
                case "VarianceRial": return "مابه‌التفاوت (ریال)";
                case "OriginalFileName": return "نام فایل اصل";
                case "OriginalFileMimeType": return "نوع فایل اصل";
                case "OriginalFileSha256": return "SHA-256 فایل اصل";
                case "RawOcrJson": return "داده خام OCR";
                case "InputHash": return "Hash ورودی محاسبات";
                case "AnalysisAlgorithmVersion": return "نسخه الگوریتم تحلیل";
                case "BasketCount": return "تعداد سبد";
                case "GrossWeightKg": return "وزن کل (kg)";
                case "TareWeightKg": return "وزن تار (kg)";
                case "LossPercent": return "افت (%)";
                case "NetWeightKg": return "وزن خالص (kg)";
                case "UnitPriceRial": return "فی فروش (ریال/kg)";
                case "ReportedAmountRial": return "مبلغ اعلامی ردیف (ریال)";
                case "ProductId": return "محصول";
                case "GradeRank": return "رتبه گرید";
                case "Description": return "شرح هزینه";
                case "AmountRial": return "مبلغ هزینه (ریال)";
                case "IsDeleted": return "وضعیت حذف نرم";
                case "CREATE_SETTLEMENT_DRAFT": return "ایجاد پیش‌نویس";
                case "SAVE_SETTLEMENT_DRAFT": return "ذخیره پیش‌نویس";
                case "SUBMIT_SETTLEMENT_FOR_REVIEW": return "ارسال برای بررسی";
                case "APPROVE_SETTLEMENT_NO_POSTING": return "تأیید بدون Posting";
                case "RETURN_SETTLEMENT_TO_DRAFT": return "بازگرداندن برای اصلاح";
                default: return field;
            }
        }

        private static string FormatHistoryValue(string field, string value)
        {
            if (value == null) return "—";
            if (field == "CommissionSource")
            {
                int source;
                if (int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out source))
                    return source == (int)CommissionEditSource.Percentage ? "درصد" : source == (int)CommissionEditSource.Amount ? "مبلغ" : value;
            }
            if (field == "CommissionSpecified") return value == "1" ? "بله" : "خیر";
            if (field == "IsDeleted") return value == "1" ? "حذف‌شده" : "فعال";
            return value;
        }

        public static void SaveSettlementDraft(SettlementDraftSaveRequest request)
        {
            RequireSignedIn();
            if (request == null) throw new ArgumentNullException(nameof(request));
            if (request.SettlementDocumentId <= 0) throw new ArgumentOutOfRangeException(nameof(request.SettlementDocumentId));
            if (request.FreightRial < 0) throw new ArgumentOutOfRangeException(nameof(request.FreightRial));
            if (!Enum.IsDefined(typeof(CommissionEditSource), request.CommissionSource)) throw new ArgumentOutOfRangeException(nameof(request.CommissionSource));
            ValidateSettlementLines(request.Lines);
            ValidateCosts(request.Costs);

            string attachmentHash = null;
            string fileName = null;
            string mimeType = null;
            if (request.OriginalFileBytes != null)
            {
                if (request.OriginalFileBytes.Length == 0) throw new ArgumentException("فایل انتخاب‌شده خالی است.");
                fileName = Path.GetFileName(request.OriginalFileName ?? "");
                mimeType = ValidateOriginalFile(fileName, request.OriginalFileBytes, request.OriginalFileMimeType);
                attachmentHash = Sha256(request.OriginalFileBytes);
            }

            using (var c = Database.Open())
            using (var tx = c.BeginTransaction())
            {
                int settlementId, invoiceId;
                string status;
                SettlementHeaderSnapshot previous;
                using (var cmd = new SQLiteCommand(@"SELECT ss.Id,ss.InvoiceDocumentId,d.Status,ss.CommissionSource,ss.CommissionSpecified,
ss.CommissionPercent,ss.CommissionAmountRial,ss.FreightRial,ss.GrossSalesRial,ss.OtherExpensesRial,
ss.CalculatedNetSettlementRial,ss.AnnouncedSettlementRial,ss.VarianceRial,ss.OriginalFileName,ss.OriginalFileMimeType,
ss.OriginalFileSha256,ss.RawOcrJson,ss.InputHash,ss.AnalysisAlgorithmVersion
FROM SalesSettlements ss JOIN Documents d ON d.Id=ss.SettlementDocumentId
WHERE ss.SettlementDocumentId=@id AND d.DocumentType='SALES_SETTLEMENT'", c, tx))
                {
                    cmd.Parameters.AddWithValue("@id", request.SettlementDocumentId);
                    using (var r = cmd.ExecuteReader())
                    {
                        if (!r.Read()) throw new InvalidOperationException("پیش‌نویس صافی پیدا نشد.");
                        settlementId = r.GetInt32(0); invoiceId = r.GetInt32(1); status = r.GetString(2);
                        previous = new SettlementHeaderSnapshot
                        {
                            CommissionSource = r.GetInt32(3), CommissionSpecified = r.GetInt32(4) == 1,
                            CommissionPercent = r.IsDBNull(5) ? null : r.GetString(5),
                            CommissionAmountRial = r.IsDBNull(6) ? (long?)null : r.GetInt64(6), FreightRial = r.GetInt64(7),
                            GrossSalesRial = r.IsDBNull(8) ? (long?)null : r.GetInt64(8),
                            OtherExpensesRial = r.IsDBNull(9) ? (long?)null : r.GetInt64(9),
                            CalculatedNetSettlementRial = r.IsDBNull(10) ? (long?)null : r.GetInt64(10),
                            AnnouncedSettlementRial = r.IsDBNull(11) ? (long?)null : r.GetInt64(11),
                            VarianceRial = r.IsDBNull(12) ? (long?)null : r.GetInt64(12),
                            OriginalFileName = r.IsDBNull(13) ? null : r.GetString(13),
                            OriginalFileMimeType = r.IsDBNull(14) ? null : r.GetString(14),
                            OriginalFileSha256 = r.IsDBNull(15) ? null : r.GetString(15),
                            RawOcrJson = r.IsDBNull(16) ? null : r.GetString(16),
                            InputHash = r.IsDBNull(17) ? null : r.GetString(17),
                            AlgorithmVersion = r.IsDBNull(18) ? null : r.GetString(18)
                        };
                    }
                }
                if (status != "DRAFT") throw new InvalidOperationException("فقط پیش‌نویس قابل ویرایش است؛ نسخه تأییدشده را بازنویسی نکنید.");
                if (previous.OriginalFileSha256 != null && attachmentHash != null &&
                    !string.Equals(previous.OriginalFileSha256, attachmentHash, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException("اصل پیوست این نسخه قابل جایگزینی نیست؛ برای فایل اصلاحی یک نسخه جدید صافی بسازید.");

                var invoice = GetSalesInvoice(invoiceId);
                var savedLines = SaveLines(c, tx, settlementId, invoice.ProductId, request.Lines ?? new List<SettlementLineDraft>());
                var savedCosts = SaveCosts(c, tx, settlementId, request.Costs ?? new List<SettlementCostDraft>());
                int incompleteLineCount = savedLines.Count(x => !x.NetWeightKg.HasValue || !x.UnitPriceRial.HasValue);
                int incompleteCostCount = savedCosts.Count(x => string.IsNullOrWhiteSpace(x.Description) || !x.AmountRial.HasValue);
                var completeAmounts = savedLines.Where(x => x.NetWeightKg.HasValue && x.UnitPriceRial.HasValue)
                    .Select(x => new SettlementLineAmountInput { NetWeightKg = x.NetWeightKg.Value, UnitPriceRial = x.UnitPriceRial.Value }).ToList();
                var completeCosts = savedCosts.Where(x => !string.IsNullOrWhiteSpace(x.Description) && x.AmountRial.HasValue)
                    .Select(x => new SettlementExpenseInput { Description = x.Description, AmountRial = x.AmountRial.Value }).ToList();
                var financials = SalesSettlementMath.CalculateFinancials(completeAmounts, request.CommissionSource,
                    request.CommissionPercent, request.CommissionAmountRial, request.FreightRial, completeCosts, request.AnnouncedSettlementRial);
                bool linesComplete = savedLines.Count > 0 && incompleteLineCount == 0;
                bool costsComplete = incompleteCostCount == 0;
                long? gross = linesComplete ? (long?)financials.GrossSalesRial : null;
                long? commissionAmount = linesComplete ? financials.CommissionAmountRial :
                    request.CommissionSource == CommissionEditSource.Amount ? request.CommissionAmountRial : null;
                decimal? percent = linesComplete ? financials.CommissionPercent : request.CommissionPercent;
                long? other = costsComplete ? (long?)financials.OtherExpensesRial : null;
                long? net = linesComplete && costsComplete ? financials.CalculatedNetSettlementRial : null;
                long? variance = net.HasValue && request.AnnouncedSettlementRial.HasValue
                    ? (long?)checked(net.Value - request.AnnouncedSettlementRial.Value) : null;
                var analysis = Analyze(invoice, savedLines);
                string savedFileHash = attachmentHash ?? previous.OriginalFileSha256;
                string savedFileName = previous.OriginalFileName ?? fileName;
                string savedMimeType = previous.OriginalFileMimeType ?? mimeType;
                string savedRawOcrJson = previous.RawOcrJson ?? request.RawOcrJson;
                bool commissionSpecified = request.CommissionSource == CommissionEditSource.Percentage
                    ? request.CommissionPercent.HasValue : request.CommissionAmountRial.HasValue;
                string inputHash = HashSettlementInputs(invoice, savedLines, savedCosts, request, savedRawOcrJson, gross, net, variance, savedFileHash);
                string analysisJson = SerializeAnalysis(analysis, inputHash);
                string now = Now();

                WriteSettlementHeaderHistory(c, tx, settlementId, "CommissionSource", previous.CommissionSource, (int)request.CommissionSource);
                WriteSettlementHeaderHistory(c, tx, settlementId, "CommissionSpecified", previous.CommissionSpecified, commissionSpecified);
                WriteSettlementHeaderHistory(c, tx, settlementId, "CommissionPercent", previous.CommissionPercent, percent);
                WriteSettlementHeaderHistory(c, tx, settlementId, "CommissionAmountRial", previous.CommissionAmountRial, commissionAmount);
                WriteSettlementHeaderHistory(c, tx, settlementId, "FreightRial", previous.FreightRial, request.FreightRial);
                WriteSettlementHeaderHistory(c, tx, settlementId, "GrossSalesRial", previous.GrossSalesRial, gross);
                WriteSettlementHeaderHistory(c, tx, settlementId, "OtherExpensesRial", previous.OtherExpensesRial, other);
                WriteSettlementHeaderHistory(c, tx, settlementId, "CalculatedNetSettlementRial", previous.CalculatedNetSettlementRial, net);
                WriteSettlementHeaderHistory(c, tx, settlementId, "AnnouncedSettlementRial", previous.AnnouncedSettlementRial, request.AnnouncedSettlementRial);
                WriteSettlementHeaderHistory(c, tx, settlementId, "VarianceRial", previous.VarianceRial, variance);
                WriteSettlementHeaderHistory(c, tx, settlementId, "OriginalFileName", previous.OriginalFileName, savedFileName);
                WriteSettlementHeaderHistory(c, tx, settlementId, "OriginalFileMimeType", previous.OriginalFileMimeType, savedMimeType);
                WriteSettlementHeaderHistory(c, tx, settlementId, "OriginalFileSha256", previous.OriginalFileSha256, savedFileHash);
                WriteSettlementHeaderHistory(c, tx, settlementId, "RawOcrJson", previous.RawOcrJson, savedRawOcrJson);
                WriteSettlementHeaderHistory(c, tx, settlementId, "InputHash", previous.InputHash, inputHash);
                WriteSettlementHeaderHistory(c, tx, settlementId, "AnalysisAlgorithmVersion", previous.AlgorithmVersion, SettlementAlgorithmVersion);

                using (var cmd = new SQLiteCommand(@"UPDATE SalesSettlements SET
GrossSalesRial=@gross,CommissionSource=@source,CommissionSpecified=@specified,CommissionPercent=@percent,
CommissionAmountRial=@commission,FreightRial=@freight,OtherExpensesRial=@other,
CalculatedNetSettlementRial=@net,AnnouncedSettlementRial=@announced,VarianceRial=@variance,
OriginalFileName=COALESCE(OriginalFileName,@fileName),OriginalFileMimeType=COALESCE(OriginalFileMimeType,@mime),
OriginalFileSha256=COALESCE(OriginalFileSha256,@hash),OriginalFileBytes=COALESCE(OriginalFileBytes,@bytes),
RawOcrJson=COALESCE(RawOcrJson,@rawOcr),AnalysisJson=@analysis,AnalysisAlgorithmVersion=@algorithm,
InputHash=@inputHash,UpdatedAt=@now WHERE Id=@id", c, tx))
                {
                    cmd.Parameters.AddWithValue("@gross", Db(gross)); cmd.Parameters.AddWithValue("@source", (int)request.CommissionSource);
                    cmd.Parameters.AddWithValue("@specified", commissionSpecified ? 1 : 0);
                    cmd.Parameters.AddWithValue("@percent", Db(percent?.ToString(CultureInfo.InvariantCulture)));
                    cmd.Parameters.AddWithValue("@commission", Db(commissionAmount)); cmd.Parameters.AddWithValue("@freight", request.FreightRial);
                    cmd.Parameters.AddWithValue("@other", Db(other)); cmd.Parameters.AddWithValue("@net", Db(net));
                    cmd.Parameters.AddWithValue("@announced", Db(request.AnnouncedSettlementRial)); cmd.Parameters.AddWithValue("@variance", Db(variance));
                    cmd.Parameters.AddWithValue("@fileName", Db(fileName)); cmd.Parameters.AddWithValue("@mime", Db(mimeType));
                    cmd.Parameters.AddWithValue("@hash", Db(attachmentHash)); cmd.Parameters.AddWithValue("@bytes", Db(request.OriginalFileBytes));
                    cmd.Parameters.AddWithValue("@rawOcr", Db(request.RawOcrJson)); cmd.Parameters.AddWithValue("@analysis", analysisJson);
                    cmd.Parameters.AddWithValue("@algorithm", SettlementAlgorithmVersion); cmd.Parameters.AddWithValue("@inputHash", inputHash);
                    cmd.Parameters.AddWithValue("@now", now); cmd.Parameters.AddWithValue("@id", settlementId);
                    if (cmd.ExecuteNonQuery() != 1) throw new InvalidOperationException("پیش‌نویس صافی در زمان ذخیره تغییر کرده است.");
                }
                WriteAudit(c, tx, "SAVE_SETTLEMENT_DRAFT", "SalesSettlement", request.SettlementDocumentId.ToString(CultureInfo.InvariantCulture),
                    "Lines=" + savedLines.Count.ToString(CultureInfo.InvariantCulture) + "; costs=" + savedCosts.Count.ToString(CultureInfo.InvariantCulture) +
                    "; attachment=" + (savedFileHash ?? "none") + "; inputHash=" + inputHash +
                    "; incompleteLines=" + incompleteLineCount.ToString(CultureInfo.InvariantCulture));
                tx.Commit();
            }
        }

        public static void SubmitSettlementForReview(int settlementDocumentId)
        {
            RequireSignedIn();
            using (var c = Database.Open())
            using (var tx = c.BeginTransaction())
            {
                int invoiceId;
                using (var cmd = new SQLiteCommand(@"SELECT ss.InvoiceDocumentId FROM SalesSettlements ss JOIN Documents d ON d.Id=ss.SettlementDocumentId
WHERE ss.SettlementDocumentId=@id AND d.DocumentType='SALES_SETTLEMENT' AND d.Status='DRAFT'", c, tx))
                {
                    cmd.Parameters.AddWithValue("@id", settlementDocumentId);
                    object value = cmd.ExecuteScalar();
                    if (value == null || value == DBNull.Value) throw new InvalidOperationException("فقط پیش‌نویس قابل ارسال به بررسی است.");
                    invoiceId = Convert.ToInt32(value, CultureInfo.InvariantCulture);
                }
                string invoiceStatus;
                using (var cmd = new SQLiteCommand("SELECT Status FROM Documents WHERE Id=@id AND DocumentType='SALES_INVOICE'", c, tx))
                { cmd.Parameters.AddWithValue("@id", invoiceId); invoiceStatus = Convert.ToString(cmd.ExecuteScalar(), CultureInfo.InvariantCulture); }
                if (invoiceStatus != "APPROVED") throw new InvalidOperationException("ابتدا فاکتور فروش و خروج مرجع را تأیید کنید.");

                var editor = GetSettlementEditor(settlementDocumentId);
                if (editor.OriginalFileBytes == null || string.IsNullOrWhiteSpace(editor.OriginalFileSha256))
                    throw new InvalidOperationException("پیش‌نویس بدون فایل اصل قابل ذخیره است، اما برای ارسال به صف بررسی باید اصل صافی را پیوست کنید.");
                if (!string.Equals(Sha256(editor.OriginalFileBytes), editor.OriginalFileSha256, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException("یکپارچگی فایل اصل صافی تأیید نشد؛ ارسال برای بررسی متوقف شد.");
                if (editor.Lines.Count == 0) throw new InvalidOperationException("حداقل یک ردیف صافی لازم است.");
                if (editor.IncompleteLineCount > 0) throw new InvalidOperationException("وزن خالص و فی فروش همه ردیف‌ها باید تکمیل شود؛ مقدار خالی صفر فرض نمی‌شود.");
                if (editor.IncompleteCostCount > 0) throw new InvalidOperationException("شرح و مبلغ هزینه‌های ثبت‌شده را کامل کنید یا ردیف خالی را حذف کنید.");
                if (editor.CommissionSource == CommissionEditSource.Percentage && !editor.CommissionPercent.HasValue)
                    throw new InvalidOperationException("درصد کمیسیون را وارد کنید یا فیلد مبلغ کمیسیون را مبنا قرار دهید.");
                if (editor.CommissionSource == CommissionEditSource.Amount && !editor.CommissionAmountRial.HasValue)
                    throw new InvalidOperationException("مبلغ کمیسیون را وارد کنید یا فیلد درصد کمیسیون را مبنا قرار دهید.");

                using (var cmd = new SQLiteCommand("UPDATE Documents SET Status='REVIEW' WHERE Id=@id AND Status='DRAFT'", c, tx))
                { cmd.Parameters.AddWithValue("@id", settlementDocumentId); if (cmd.ExecuteNonQuery() != 1) throw new InvalidOperationException("تغییر وضعیت صافی انجام نشد."); }
                using (var cmd = new SQLiteCommand("UPDATE SalesSettlements SET UpdatedAt=@t WHERE SettlementDocumentId=@id", c, tx))
                { cmd.Parameters.AddWithValue("@t", Now()); cmd.Parameters.AddWithValue("@id", settlementDocumentId); cmd.ExecuteNonQuery(); }
                WriteAudit(c, tx, "SUBMIT_SETTLEMENT_FOR_REVIEW", "SalesSettlement", settlementDocumentId.ToString(CultureInfo.InvariantCulture), "No accounting or inventory posting");
                tx.Commit();
            }
        }

        public static void ReturnSettlementToDraft(int settlementDocumentId, string reason)
        {
            RequireManager();
            if (string.IsNullOrWhiteSpace(reason)) throw new ArgumentException("دلیل بازگرداندن برای اصلاح الزامی است.");
            using (var c = Database.Open())
            using (var tx = c.BeginTransaction())
            {
                using (var cmd = new SQLiteCommand(@"UPDATE Documents SET Status='DRAFT',ApprovedBy=NULL,ApprovedAt=NULL
WHERE Id=@id AND DocumentType='SALES_SETTLEMENT' AND Status='REVIEW'
AND EXISTS(SELECT 1 FROM SalesSettlements WHERE SettlementDocumentId=Documents.Id)", c, tx))
                {
                    cmd.Parameters.AddWithValue("@id", settlementDocumentId);
                    if (cmd.ExecuteNonQuery() != 1) throw new InvalidOperationException("فقط نسخه صافیِ در صف بررسی را می‌توان برای اصلاح بازگرداند.");
                }
                using (var cmd = new SQLiteCommand("UPDATE SalesSettlements SET UpdatedAt=@t WHERE SettlementDocumentId=@id", c, tx))
                { cmd.Parameters.AddWithValue("@t", Now()); cmd.Parameters.AddWithValue("@id", settlementDocumentId); cmd.ExecuteNonQuery(); }
                WriteAudit(c, tx, "RETURN_SETTLEMENT_TO_DRAFT", "SalesSettlement", settlementDocumentId.ToString(CultureInfo.InvariantCulture),
                    "Reason=" + reason.Trim() + "; no posting was created");
                tx.Commit();
            }
        }

        public static void ApproveSettlement(int settlementDocumentId)
        {
            RequireManager();
            using (var c = Database.Open())
            using (var tx = c.BeginTransaction())
            {
                long bytesLength;
                string expectedHash;
                int invoiceId;
                using (var cmd = new SQLiteCommand(@"SELECT ss.InvoiceDocumentId,ss.OriginalFileBytes,ss.OriginalFileSha256
FROM SalesSettlements ss JOIN Documents d ON d.Id=ss.SettlementDocumentId
WHERE ss.SettlementDocumentId=@id AND d.DocumentType='SALES_SETTLEMENT' AND d.Status='REVIEW'", c, tx))
                {
                    cmd.Parameters.AddWithValue("@id", settlementDocumentId);
                    using (var r = cmd.ExecuteReader())
                    {
                        if (!r.Read()) throw new InvalidOperationException("صافی در وضعیت بررسی نیست یا قبلاً تأیید شده است.");
                        invoiceId = r.GetInt32(0);
                        if (r.IsDBNull(1) || r.IsDBNull(2)) throw new InvalidOperationException("تأیید نهایی بدون فایل اصل صافی پیوست‌شده به همین فاکتور مجاز نیست.");
                        var bytes = (byte[])r.GetValue(1); expectedHash = r.GetString(2); bytesLength = bytes.LongLength;
                        if (bytesLength <= 0 || !string.Equals(Sha256(bytes), expectedHash, StringComparison.OrdinalIgnoreCase))
                            throw new InvalidOperationException("یکپارچگی فایل اصل صافی تأیید نشد؛ تأیید متوقف شد.");
                    }
                }
                using (var cmd = new SQLiteCommand("SELECT COUNT(*) FROM Documents WHERE Id=@id AND DocumentType='SALES_INVOICE' AND Status='APPROVED'", c, tx))
                { cmd.Parameters.AddWithValue("@id", invoiceId); if (Convert.ToInt32(cmd.ExecuteScalar(), CultureInfo.InvariantCulture) != 1) throw new InvalidOperationException("فاکتور فروش باید ابتدا تأیید شود."); }
                using (var cmd = new SQLiteCommand(@"UPDATE Documents SET Status='APPROVED',ApprovedBy=@u,ApprovedAt=@t
WHERE Id=@id AND DocumentType='SALES_SETTLEMENT' AND Status='REVIEW'", c, tx))
                {
                    cmd.Parameters.AddWithValue("@u", Session.UserId); cmd.Parameters.AddWithValue("@t", Now()); cmd.Parameters.AddWithValue("@id", settlementDocumentId);
                    if (cmd.ExecuteNonQuery() != 1) throw new InvalidOperationException("تأیید صافی انجام نشد؛ وضعیت سند تغییر کرده است.");
                }
                WriteAudit(c, tx, "APPROVE_SETTLEMENT_NO_POSTING", "SalesSettlement", settlementDocumentId.ToString(CultureInfo.InvariantCulture),
                    "InvoiceDocumentId=" + invoiceId.ToString(CultureInfo.InvariantCulture) + "; attachment SHA256=" + expectedHash + "; no posting rules approved");
                tx.Commit();
            }
        }

        private static List<SettlementLineDraft> SaveLines(SQLiteConnection c, SQLiteTransaction tx, int settlementId, int invoiceProductId, IList<SettlementLineDraft> requested)
        {
            var existing = new Dictionary<long, SettlementLineDraft>();
            int nextRow;
            using (var cmd = new SQLiteCommand("SELECT COALESCE(MAX(RowNumber),0)+1 FROM SalesSettlementLines WHERE SettlementId=@s", c, tx))
            { cmd.Parameters.AddWithValue("@s", settlementId); nextRow = Convert.ToInt32(cmd.ExecuteScalar(), CultureInfo.InvariantCulture); }
            using (var cmd = new SQLiteCommand(@"SELECT Id,RowNumber,TypeLabel,ProductId,GradeRank,BasketCount,GrossWeightKg,TareWeightKg,LossPercent,NetWeightKg,UnitPriceRial,ReportedAmountRial,RawOcrJson
FROM SalesSettlementLines WHERE SettlementId=@s AND IsDeleted=0", c, tx))
            {
                cmd.Parameters.AddWithValue("@s", settlementId);
                using (var r = cmd.ExecuteReader())
                    while (r.Read()) existing[r.GetInt64(0)] = new SettlementLineDraft
                    {
                        Id = r.GetInt64(0), RowNumber = r.GetInt32(1), TypeLabel = r.GetString(2),
                        ProductId = r.IsDBNull(3) ? (int?)null : r.GetInt32(3), GradeRank = r.IsDBNull(4) ? (int?)null : r.GetInt32(4),
                        BasketCount = r.IsDBNull(5) ? (int?)null : r.GetInt32(5), GrossWeightKg = ReadNullableDecimal(r, 6),
                        TareWeightKg = ReadNullableDecimal(r, 7), LossPercent = ReadNullableDecimal(r, 8), NetWeightKg = ReadNullableDecimal(r, 9),
                        UnitPriceRial = r.IsDBNull(10) ? (long?)null : r.GetInt64(10), ReportedAmountRial = r.IsDBNull(11) ? (long?)null : r.GetInt64(11),
                        RawOcrJson = r.IsDBNull(12) ? null : r.GetString(12)
                    };
            }

            var approvedRanks = new HashSet<int>();
            using (var cmd = new SQLiteCommand("SELECT GradeRank FROM ProductGrades WHERE ProductId=@p AND IsActive=1", c, tx))
            {
                cmd.Parameters.AddWithValue("@p", invoiceProductId);
                using (var r = cmd.ExecuteReader()) while (r.Read()) approvedRanks.Add(r.GetInt32(0));
            }
            var result = new List<SettlementLineDraft>();
            var retainedIds = new HashSet<long>();
            foreach (var item in requested.Where(x => x != null && !x.IsDeleted))
            {
                var line = CloneLine(item);
                if (!line.ProductId.HasValue) line.ProductId = invoiceProductId;
                if (line.ProductId.Value != invoiceProductId) throw new InvalidOperationException("محصول این صافی باید با محصول خروج مرجع یکسان باشد.");
                if (line.GradeRank.HasValue && !approvedRanks.Contains(line.GradeRank.Value))
                    throw new InvalidOperationException("رتبه صافی باید از مرجع گرید تأییدشده همین محصول انتخاب شود یا نامشخص بماند.");
                bool isNewLine = !line.Id.HasValue || line.Id.Value <= 0;
                if (isNewLine)
                {
                    line.RowNumber = nextRow++;
                    line.TypeLabel = "نوع " + line.RowNumber.ToString(CultureInfo.InvariantCulture);
                }
                else if (line.RowNumber <= 0) throw new InvalidOperationException("شماره ردیف ذخیره‌شده معتبر نیست.");

                SettlementLineDraft previous = null;
                if (line.Id.HasValue && line.Id.Value > 0)
                {
                    if (!existing.TryGetValue(line.Id.Value, out previous)) throw new InvalidOperationException("ردیف صافی به این پیش‌نویس تعلق ندارد یا قبلاً حذف شده است.");
                    if (!retainedIds.Add(line.Id.Value)) throw new InvalidOperationException("شناسه یک ردیف بیش از یک‌بار ارسال شده است.");
                    line.RawOcrJson = previous.RawOcrJson;
                    WriteLineHistory(c, tx, line.Id.Value, previous, line);
                    UpdateLine(c, tx, settlementId, line, previous.RawOcrJson);
                }
                else
                {
                    line.Id = InsertLine(c, tx, settlementId, line);
                    retainedIds.Add(line.Id.Value);
                }
                result.Add(line);
            }

            foreach (var row in existing.Values)
            {
                if (!row.Id.HasValue || retainedIds.Contains(row.Id.Value)) continue;
                WriteFieldHistory(c, tx, row.Id.Value, "IsDeleted", false, true, row.RawOcrJson);
                using (var cmd = new SQLiteCommand("UPDATE SalesSettlementLines SET IsDeleted=1,CorrectedBy=@u,CorrectedAt=@t WHERE Id=@id AND SettlementId=@s", c, tx))
                { cmd.Parameters.AddWithValue("@u", Session.UserId); cmd.Parameters.AddWithValue("@t", Now()); cmd.Parameters.AddWithValue("@id", row.Id.Value); cmd.Parameters.AddWithValue("@s", settlementId); cmd.ExecuteNonQuery(); }
                WriteAudit(c, tx, "DELETE_DRAFT_SETTLEMENT_LINE", "SalesSettlementLine", row.Id.Value.ToString(CultureInfo.InvariantCulture), "Soft-deleted from draft; history preserved");
            }
            return result;
        }

        private static long InsertLine(SQLiteConnection c, SQLiteTransaction tx, int settlementId, SettlementLineDraft line)
        {
            using (var cmd = new SQLiteCommand(@"INSERT INTO SalesSettlementLines(SettlementId,RowNumber,TypeLabel,ProductId,GradeRank,BasketCount,GrossWeightKg,TareWeightKg,LossPercent,NetWeightKg,UnitPriceRial,ReportedAmountRial,RawOcrJson,CorrectedBy,CorrectedAt)
VALUES(@s,@r,@type,@p,@grade,@baskets,@gross,@tare,@loss,@net,@price,@reported,@raw,@u,@t)", c, tx))
            {
                BindLine(cmd, settlementId, line, line.RawOcrJson);
                cmd.Parameters.AddWithValue("@u", Session.UserId); cmd.Parameters.AddWithValue("@t", Now());
                cmd.ExecuteNonQuery();
            }
            long id = LastInsertId(c, tx);
            WriteAudit(c, tx, "CREATE_SETTLEMENT_LINE", "SalesSettlementLine", id.ToString(CultureInfo.InvariantCulture), "Row=" + line.RowNumber.ToString(CultureInfo.InvariantCulture) + "; label=" + line.TypeLabel);
            return id;
        }

        private static void UpdateLine(SQLiteConnection c, SQLiteTransaction tx, int settlementId, SettlementLineDraft line, string rawOcrJson)
        {
            using (var cmd = new SQLiteCommand(@"UPDATE SalesSettlementLines SET RowNumber=@r,TypeLabel=@type,ProductId=@p,GradeRank=@grade,BasketCount=@baskets,
GrossWeightKg=@gross,TareWeightKg=@tare,LossPercent=@loss,NetWeightKg=@net,UnitPriceRial=@price,ReportedAmountRial=@reported,RawOcrJson=@raw,
CorrectedBy=@u,CorrectedAt=@t WHERE Id=@id AND SettlementId=@s AND IsDeleted=0", c, tx))
            {
                BindLine(cmd, settlementId, line, rawOcrJson);
                cmd.Parameters.AddWithValue("@u", Session.UserId); cmd.Parameters.AddWithValue("@t", Now());
                cmd.Parameters.AddWithValue("@id", line.Id.Value);
                if (cmd.ExecuteNonQuery() != 1) throw new InvalidOperationException("به‌روزرسانی ردیف صافی انجام نشد.");
            }
        }

        private static void BindLine(SQLiteCommand cmd, int settlementId, SettlementLineDraft line, string rawOcrJson)
        {
            cmd.Parameters.AddWithValue("@s", settlementId); cmd.Parameters.AddWithValue("@r", line.RowNumber);
            cmd.Parameters.AddWithValue("@type", line.TypeLabel); cmd.Parameters.AddWithValue("@p", Db(line.ProductId));
            cmd.Parameters.AddWithValue("@grade", Db(line.GradeRank)); cmd.Parameters.AddWithValue("@baskets", Db(line.BasketCount));
            cmd.Parameters.AddWithValue("@gross", Db(Format(line.GrossWeightKg))); cmd.Parameters.AddWithValue("@tare", Db(Format(line.TareWeightKg)));
            cmd.Parameters.AddWithValue("@loss", Db(Format(line.LossPercent))); cmd.Parameters.AddWithValue("@net", Db(Format(line.NetWeightKg)));
            cmd.Parameters.AddWithValue("@price", Db(line.UnitPriceRial)); cmd.Parameters.AddWithValue("@reported", Db(line.ReportedAmountRial));
            cmd.Parameters.AddWithValue("@raw", Db(rawOcrJson));
        }

        private static void WriteLineHistory(SQLiteConnection c, SQLiteTransaction tx, long lineId, SettlementLineDraft oldLine, SettlementLineDraft newLine)
        {
            string rawValue = newLine.RawOcrJson ?? oldLine.RawOcrJson;
            WriteFieldHistory(c, tx, lineId, "BasketCount", oldLine.BasketCount, newLine.BasketCount, rawValue);
            WriteFieldHistory(c, tx, lineId, "GrossWeightKg", oldLine.GrossWeightKg, newLine.GrossWeightKg, rawValue);
            WriteFieldHistory(c, tx, lineId, "TareWeightKg", oldLine.TareWeightKg, newLine.TareWeightKg, rawValue);
            WriteFieldHistory(c, tx, lineId, "LossPercent", oldLine.LossPercent, newLine.LossPercent, rawValue);
            WriteFieldHistory(c, tx, lineId, "NetWeightKg", oldLine.NetWeightKg, newLine.NetWeightKg, rawValue);
            WriteFieldHistory(c, tx, lineId, "UnitPriceRial", oldLine.UnitPriceRial, newLine.UnitPriceRial, rawValue);
            WriteFieldHistory(c, tx, lineId, "ReportedAmountRial", oldLine.ReportedAmountRial, newLine.ReportedAmountRial, rawValue);
            WriteFieldHistory(c, tx, lineId, "ProductId", oldLine.ProductId, newLine.ProductId, rawValue);
            WriteFieldHistory(c, tx, lineId, "GradeRank", oldLine.GradeRank, newLine.GradeRank, rawValue);
        }

        private static void WriteFieldHistory(SQLiteConnection c, SQLiteTransaction tx, long lineId, string field, object oldValue, object newValue, string raw)
        {
            string oldText = ValueText(oldValue), newText = ValueText(newValue);
            if (string.Equals(oldText, newText, StringComparison.Ordinal)) return;
            using (var cmd = new SQLiteCommand(@"INSERT INTO SalesSettlementLineHistory(SettlementLineId,FieldName,PreviousValue,NewValue,RawValue,ChangedBy,ChangedAt)
VALUES(@id,@field,@old,@new,@raw,@u,@t)", c, tx))
            {
                cmd.Parameters.AddWithValue("@id", lineId); cmd.Parameters.AddWithValue("@field", field);
                cmd.Parameters.AddWithValue("@old", Db(oldText)); cmd.Parameters.AddWithValue("@new", Db(newText));
                cmd.Parameters.AddWithValue("@raw", Db(raw)); cmd.Parameters.AddWithValue("@u", Session.UserId); cmd.Parameters.AddWithValue("@t", Now());
                cmd.ExecuteNonQuery();
            }
        }

        private static List<SettlementCostDraft> SaveCosts(SQLiteConnection c, SQLiteTransaction tx, int settlementId, IList<SettlementCostDraft> requested)
        {
            var existing = new Dictionary<long, SettlementCostDraft>();
            int nextRow;
            using (var cmd = new SQLiteCommand("SELECT COALESCE(MAX(RowNumber),0)+1 FROM SalesSettlementCosts WHERE SettlementId=@s", c, tx))
            { cmd.Parameters.AddWithValue("@s", settlementId); nextRow = Convert.ToInt32(cmd.ExecuteScalar(), CultureInfo.InvariantCulture); }
            using (var cmd = new SQLiteCommand("SELECT Id,RowNumber,Description,AmountRial FROM SalesSettlementCosts WHERE SettlementId=@s AND IsDeleted=0", c, tx))
            {
                cmd.Parameters.AddWithValue("@s", settlementId);
                using (var r = cmd.ExecuteReader())
                    while (r.Read()) existing[r.GetInt64(0)] = new SettlementCostDraft
                    { Id=r.GetInt64(0), RowNumber=r.GetInt32(1), Description=r.GetString(2), AmountRial=r.IsDBNull(3)?(long?)null:r.GetInt64(3) };
            }
            var result = new List<SettlementCostDraft>();
            var retained = new HashSet<long>();
            foreach (var item in requested.Where(x => x != null && !x.IsDeleted))
            {
                var cost = new SettlementCostDraft { Id=item.Id, RowNumber=item.RowNumber, Description=item.Description ?? "", AmountRial=item.AmountRial };
                if (string.IsNullOrWhiteSpace(cost.Description) && !cost.AmountRial.HasValue) continue;
                if (cost.AmountRial.HasValue && cost.AmountRial.Value < 0) throw new ArgumentOutOfRangeException(nameof(cost.AmountRial));
                bool isNewCost = !cost.Id.HasValue || cost.Id.Value <= 0;
                if (isNewCost) cost.RowNumber = nextRow++;
                else if (cost.RowNumber <= 0) throw new InvalidOperationException("شماره ردیف هزینه ذخیره‌شده معتبر نیست.");
                if (cost.Id.HasValue && cost.Id.Value > 0)
                {
                    SettlementCostDraft old;
                    if (!existing.TryGetValue(cost.Id.Value, out old)) throw new InvalidOperationException("هزینه به این پیش‌نویس تعلق ندارد.");
                    if (!retained.Add(cost.Id.Value)) throw new InvalidOperationException("شناسه یک هزینه بیش از یک‌بار ارسال شده است.");
                    WriteCostHistory(c, tx, cost.Id.Value, old, cost);
                    using (var cmd = new SQLiteCommand("UPDATE SalesSettlementCosts SET RowNumber=@r,Description=@d,AmountRial=@a WHERE Id=@id AND SettlementId=@s AND IsDeleted=0", c, tx))
                    {
                        cmd.Parameters.AddWithValue("@r", cost.RowNumber); cmd.Parameters.AddWithValue("@d", cost.Description);
                        cmd.Parameters.AddWithValue("@a", Db(cost.AmountRial)); cmd.Parameters.AddWithValue("@id", cost.Id.Value); cmd.Parameters.AddWithValue("@s", settlementId);
                        cmd.ExecuteNonQuery();
                    }
                }
                else
                {
                    using (var cmd = new SQLiteCommand("INSERT INTO SalesSettlementCosts(SettlementId,RowNumber,Description,AmountRial) VALUES(@s,@r,@d,@a)", c, tx))
                    {
                        cmd.Parameters.AddWithValue("@s", settlementId); cmd.Parameters.AddWithValue("@r", cost.RowNumber);
                        cmd.Parameters.AddWithValue("@d", cost.Description); cmd.Parameters.AddWithValue("@a", Db(cost.AmountRial)); cmd.ExecuteNonQuery();
                    }
                    cost.Id = LastInsertId(c, tx); retained.Add(cost.Id.Value);
                }
                result.Add(cost);
            }
            foreach (var old in existing.Values)
            {
                if (!old.Id.HasValue || retained.Contains(old.Id.Value)) continue;
                WriteCostField(c, tx, old.Id.Value, "IsDeleted", false, true);
                using (var cmd = new SQLiteCommand("UPDATE SalesSettlementCosts SET IsDeleted=1 WHERE Id=@id AND SettlementId=@s", c, tx))
                { cmd.Parameters.AddWithValue("@id", old.Id.Value); cmd.Parameters.AddWithValue("@s", settlementId); cmd.ExecuteNonQuery(); }
                WriteAudit(c, tx, "DELETE_DRAFT_SETTLEMENT_COST", "SalesSettlementCost", old.Id.Value.ToString(CultureInfo.InvariantCulture), "Soft-deleted from draft; history preserved");
            }
            return result;
        }

        private static void WriteCostHistory(SQLiteConnection c, SQLiteTransaction tx, long id, SettlementCostDraft oldCost, SettlementCostDraft newCost)
        {
            WriteCostField(c, tx, id, "Description", oldCost.Description, newCost.Description);
            WriteCostField(c, tx, id, "AmountRial", oldCost.AmountRial, newCost.AmountRial);
        }

        private static void WriteCostField(SQLiteConnection c, SQLiteTransaction tx, long id, string field, object previous, object current)
        {
            string oldText = ValueText(previous), newText = ValueText(current);
            if (oldText == newText) return;
            using (var cmd = new SQLiteCommand(@"INSERT INTO SalesSettlementCostHistory(SettlementCostId,FieldName,PreviousValue,NewValue,ChangedBy,ChangedAt)
VALUES(@id,@field,@old,@new,@u,@t)", c, tx))
            {
                cmd.Parameters.AddWithValue("@id", id); cmd.Parameters.AddWithValue("@field", field);
                cmd.Parameters.AddWithValue("@old", Db(oldText)); cmd.Parameters.AddWithValue("@new", Db(newText));
                cmd.Parameters.AddWithValue("@u", Session.UserId); cmd.Parameters.AddWithValue("@t", Now()); cmd.ExecuteNonQuery();
            }
        }

        private static void WriteSettlementHeaderHistory(SQLiteConnection c, SQLiteTransaction tx, int settlementId,
            string field, object previous, object current)
        {
            string oldText = ValueText(previous), newText = ValueText(current);
            if (string.Equals(oldText, newText, StringComparison.Ordinal)) return;
            using (var cmd = new SQLiteCommand(@"INSERT INTO SalesSettlementHeaderHistory(SettlementId,FieldName,PreviousValue,NewValue,ChangedBy,ChangedAt)
VALUES(@id,@field,@old,@new,@u,@t)", c, tx))
            {
                cmd.Parameters.AddWithValue("@id", settlementId); cmd.Parameters.AddWithValue("@field", field);
                cmd.Parameters.AddWithValue("@old", Db(oldText)); cmd.Parameters.AddWithValue("@new", Db(newText));
                cmd.Parameters.AddWithValue("@u", Session.UserId); cmd.Parameters.AddWithValue("@t", Now());
                cmd.ExecuteNonQuery();
            }
        }

        private static GradeDistributionAnalysis Analyze(SalesInvoiceRow invoice, IList<SettlementLineDraft> lines)
        {
            var outgoing = new[]
            {
                new OutgoingGradeWeight { ProductId=invoice.ProductId, GradeRank=invoice.GradeRankSnapshot, NetWeightKg=invoice.OutboundNetWeightKg }
            };
            var settlement = lines.Where(x => x.NetWeightKg.HasValue).Select(x => new SettlementGradeWeight
            {
                ProductId = x.ProductId,
                GradeRank = x.GradeRank,
                NetWeightKg = x.NetWeightKg.Value
            }).ToList();
            // No unapproved weight/discrepancy tolerance is supplied; calculations remain preliminary.
            return SalesSettlementMath.AnalyzeGradeDistribution(outgoing, settlement, null, null);
        }

        private static string SerializeAnalysis(GradeDistributionAnalysis analysis, string inputHash)
        {
            var text = new StringBuilder();
            text.Append("{\"algorithm\":\"").Append(SettlementAlgorithmVersion).Append("\",\"inputHash\":\"").Append(inputHash).Append("\",");
            text.Append("\"unassignedProductWeightKg\":").Append(analysis.UnassignedProductWeightKg.ToString(CultureInfo.InvariantCulture)).Append(',');
            text.Append("\"products\":[");
            for (int i = 0; i < analysis.Products.Count; i++)
            {
                var product = analysis.Products[i];
                if (i > 0) text.Append(',');
                text.Append("{\"productId\":").Append(product.ProductId.ToString(CultureInfo.InvariantCulture));
                text.Append(",\"outgoingWeightKg\":").Append(product.OutgoingWeightKg.ToString(CultureInfo.InvariantCulture));
                text.Append(",\"settlementWeightKg\":").Append(product.SettlementWeightKg.ToString(CultureInfo.InvariantCulture));
                text.Append(",\"weightDeltaKg\":").Append(product.WeightDeltaKg.ToString(CultureInfo.InvariantCulture));
                text.Append(",\"unclassifiedWeightKg\":").Append(product.UnclassifiedWeightKg.ToString(CultureInfo.InvariantCulture));
                text.Append(",\"minimumDownwardShiftKg\":").Append(NullableDecimalJson(product.MinimumDownwardShiftKg));
                text.Append(",\"maximumDownwardShiftKg\":").Append(NullableDecimalJson(product.MaximumDownwardShiftKg));
                text.Append(",\"status\":").Append(((int)product.Status).ToString(CultureInfo.InvariantCulture));
                text.Append(",\"boundaries\":[");
                for (int j = 0; j < product.Boundaries.Count; j++)
                {
                    var boundary = product.Boundaries[j];
                    if (j > 0) text.Append(',');
                    text.Append("{\"rank\":").Append(boundary.BoundaryRank.ToString(CultureInfo.InvariantCulture));
                    text.Append(",\"excessKg\":").Append(boundary.ExcessKg.ToString(CultureInfo.InvariantCulture)).Append('}');
                }
                text.Append("],\"allocationBounds\":[");
                for (int j = 0; j < product.AllocationBounds.Count; j++)
                {
                    var bound = product.AllocationBounds[j];
                    if (j > 0) text.Append(',');
                    text.Append("{\"sourceRank\":").Append(bound.SourceGradeRank.ToString(CultureInfo.InvariantCulture));
                    text.Append(",\"settlementRank\":").Append(bound.SettlementGradeRank.HasValue ? bound.SettlementGradeRank.Value.ToString(CultureInfo.InvariantCulture) : "null");
                    text.Append(",\"minimumKg\":").Append(bound.MinimumKg.ToString(CultureInfo.InvariantCulture));
                    text.Append(",\"maximumKg\":").Append(bound.MaximumKg.ToString(CultureInfo.InvariantCulture)).Append('}');
                }
                text.Append("]}");
            }
            text.Append("]}");
            return text.ToString();
        }

        private static string HashSettlementInputs(SalesInvoiceRow invoice, IList<SettlementLineDraft> lines,
            IList<SettlementCostDraft> costs, SettlementDraftSaveRequest request, string savedRawOcrJson,
            long? gross, long? net, long? variance, string originalFileHash)
        {
            var canonical = new StringBuilder();
            AppendCanonicalField(canonical, "algorithm", SettlementAlgorithmVersion);
            AppendCanonicalField(canonical, "invoice.documentId", invoice.DocumentId);
            AppendCanonicalField(canonical, "invoice.outboundDocumentId", invoice.OutboundDocumentId);
            AppendCanonicalField(canonical, "invoice.productId", invoice.ProductId);
            AppendCanonicalField(canonical, "invoice.gradeId", invoice.GradeId);
            AppendCanonicalField(canonical, "invoice.gradeRank", invoice.GradeRankSnapshot);
            AppendCanonicalField(canonical, "invoice.gradeName", invoice.GradeNameSnapshot);
            AppendCanonicalField(canonical, "invoice.outboundNetWeightKg", invoice.OutboundNetWeightKg);
            AppendCanonicalField(canonical, "invoice.provisionalUnitPriceRial", invoice.ProvisionalUnitPriceRial);
            AppendCanonicalField(canonical, "invoice.provisionalAmountRial", invoice.ProvisionalAmountRial);
            AppendCanonicalField(canonical, "commission.source", (int)request.CommissionSource);
            AppendCanonicalField(canonical, "commission.percent", request.CommissionPercent);
            AppendCanonicalField(canonical, "commission.amountRial", request.CommissionAmountRial);
            AppendCanonicalField(canonical, "freightRial", request.FreightRial);
            AppendCanonicalField(canonical, "announcedSettlementRial", request.AnnouncedSettlementRial);
            AppendCanonicalField(canonical, "grossSalesRial", gross);
            AppendCanonicalField(canonical, "calculatedNetRial", net);
            AppendCanonicalField(canonical, "varianceRial", variance);
            AppendCanonicalField(canonical, "rawOcrJson", savedRawOcrJson);
            AppendCanonicalField(canonical, "originalFileSha256", originalFileHash);

            var orderedLines = lines.OrderBy(x => x.RowNumber).ToList();
            AppendCanonicalField(canonical, "line.count", orderedLines.Count);
            foreach (var line in orderedLines)
            {
                AppendCanonicalField(canonical, "line.begin", line.RowNumber);
                AppendCanonicalField(canonical, "line.id", line.Id);
                AppendCanonicalField(canonical, "line.productId", line.ProductId);
                AppendCanonicalField(canonical, "line.gradeRank", line.GradeRank);
                AppendCanonicalField(canonical, "line.basketCount", line.BasketCount);
                AppendCanonicalField(canonical, "line.grossWeightKg", line.GrossWeightKg);
                AppendCanonicalField(canonical, "line.tareWeightKg", line.TareWeightKg);
                AppendCanonicalField(canonical, "line.lossPercent", line.LossPercent);
                AppendCanonicalField(canonical, "line.netWeightKg", line.NetWeightKg);
                AppendCanonicalField(canonical, "line.unitPriceRial", line.UnitPriceRial);
                AppendCanonicalField(canonical, "line.reportedAmountRial", line.ReportedAmountRial);
                AppendCanonicalField(canonical, "line.typeLabel", line.TypeLabel);
                AppendCanonicalField(canonical, "line.rawOcrJson", line.RawOcrJson);
                AppendCanonicalField(canonical, "line.end", null);
            }

            var orderedCosts = costs.OrderBy(x => x.RowNumber).ToList();
            AppendCanonicalField(canonical, "cost.count", orderedCosts.Count);
            foreach (var cost in orderedCosts)
            {
                AppendCanonicalField(canonical, "cost.begin", cost.RowNumber);
                AppendCanonicalField(canonical, "cost.id", cost.Id);
                AppendCanonicalField(canonical, "cost.description", cost.Description);
                AppendCanonicalField(canonical, "cost.amountRial", cost.AmountRial);
                AppendCanonicalField(canonical, "cost.end", null);
            }
            return Sha256(Encoding.UTF8.GetBytes(canonical.ToString()));
        }

        private static void AppendCanonicalField(StringBuilder target, string name, object value)
        {
            AppendLengthPrefixed(target, name);
            AppendLengthPrefixed(target, ValueText(value));
        }

        private static void AppendLengthPrefixed(StringBuilder target, string value)
        {
            if (value == null) target.Append("-1:");
            else target.Append(value.Length.ToString(CultureInfo.InvariantCulture)).Append(':').Append(value);
        }

        private static void ValidateSettlementLines(IList<SettlementLineDraft> lines)
        {
            if (lines == null) return;
            foreach (var line in lines)
            {
                if (line == null) continue;
                if (line.BasketCount.HasValue && line.BasketCount.Value < 0) throw new ArgumentOutOfRangeException(nameof(line.BasketCount));
                if (line.GrossWeightKg.HasValue && line.GrossWeightKg.Value < 0m) throw new ArgumentOutOfRangeException(nameof(line.GrossWeightKg));
                if (line.TareWeightKg.HasValue && line.TareWeightKg.Value < 0m) throw new ArgumentOutOfRangeException(nameof(line.TareWeightKg));
                if (line.LossPercent.HasValue && (line.LossPercent.Value < 0m || line.LossPercent.Value > 100m)) throw new ArgumentOutOfRangeException(nameof(line.LossPercent));
                if (line.NetWeightKg.HasValue && line.NetWeightKg.Value < 0m) throw new ArgumentOutOfRangeException(nameof(line.NetWeightKg));
                if (line.UnitPriceRial.HasValue && line.UnitPriceRial.Value < 0L) throw new ArgumentOutOfRangeException(nameof(line.UnitPriceRial));
                if (line.ReportedAmountRial.HasValue && line.ReportedAmountRial.Value < 0L) throw new ArgumentOutOfRangeException(nameof(line.ReportedAmountRial));
                if (line.GradeRank.HasValue && line.GradeRank.Value <= 0) throw new ArgumentOutOfRangeException(nameof(line.GradeRank));
            }
        }

        private static void ValidateCosts(IList<SettlementCostDraft> costs)
        {
            if (costs == null) return;
            foreach (var cost in costs)
                if (cost != null && cost.AmountRial.HasValue && cost.AmountRial.Value < 0L) throw new ArgumentOutOfRangeException(nameof(cost.AmountRial));
        }

        private static SettlementLineDraft CloneLine(SettlementLineDraft line)
        {
            return new SettlementLineDraft
            {
                Id = line.Id, RowNumber = line.RowNumber, TypeLabel = line.TypeLabel, ProductId = line.ProductId,
                GradeRank = line.GradeRank, BasketCount = line.BasketCount, GrossWeightKg = line.GrossWeightKg,
                TareWeightKg = line.TareWeightKg, LossPercent = line.LossPercent, NetWeightKg = line.NetWeightKg,
                UnitPriceRial = line.UnitPriceRial, ReportedAmountRial = line.ReportedAmountRial,
                RawOcrJson = line.RawOcrJson, CorrectedBy = line.CorrectedBy, CorrectedAt = line.CorrectedAt
            };
        }

        private static string ValidateOriginalFile(string fileName, byte[] bytes, string claimedMime)
        {
            if (string.IsNullOrWhiteSpace(fileName)) throw new ArgumentException("نام فایل اصل صافی مشخص نیست.");
            string extension = Path.GetExtension(fileName).ToLowerInvariant();
            string mime;
            if (extension == ".pdf")
            {
                if (bytes.Length < 5 || Encoding.ASCII.GetString(bytes, 0, 5) != "%PDF-") throw new ArgumentException("محتوای فایل با PDF معتبر سازگار نیست.");
                mime = "application/pdf";
            }
            else if (extension == ".jpg" || extension == ".jpeg")
            {
                if (bytes.Length < 3 || bytes[0] != 0xFF || bytes[1] != 0xD8 || bytes[2] != 0xFF) throw new ArgumentException("محتوای فایل با JPEG معتبر سازگار نیست.");
                mime = "image/jpeg";
            }
            else if (extension == ".png")
            {
                byte[] signature = { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };
                if (bytes.Length < signature.Length || !signature.SequenceEqual(bytes.Take(signature.Length))) throw new ArgumentException("محتوای فایل با PNG معتبر سازگار نیست.");
                mime = "image/png";
            }
            else if (extension == ".gif")
            {
                string signature = bytes.Length >= 6 ? Encoding.ASCII.GetString(bytes, 0, 6) : "";
                if (signature != "GIF87a" && signature != "GIF89a") throw new ArgumentException("محتوای فایل با GIF معتبر سازگار نیست.");
                mime = "image/gif";
            }
            else if (extension == ".bmp")
            {
                if (bytes.Length < 2 || bytes[0] != (byte)'B' || bytes[1] != (byte)'M') throw new ArgumentException("محتوای فایل با BMP معتبر سازگار نیست.");
                mime = "image/bmp";
            }
            else if (extension == ".tif" || extension == ".tiff")
            {
                bool little = bytes.Length >= 4 && bytes[0] == (byte)'I' && bytes[1] == (byte)'I' && bytes[2] == 42 && bytes[3] == 0;
                bool big = bytes.Length >= 4 && bytes[0] == (byte)'M' && bytes[1] == (byte)'M' && bytes[2] == 0 && bytes[3] == 42;
                if (!little && !big) throw new ArgumentException("محتوای فایل با TIFF معتبر سازگار نیست.");
                mime = "image/tiff";
            }
            else throw new ArgumentException("فقط تصویرهای JPG, PNG, GIF, BMP, TIFF یا فایل PDF پذیرفته می‌شوند.");

            if (!string.IsNullOrWhiteSpace(claimedMime) && !string.Equals(claimedMime, mime, StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("نوع اعلام‌شده فایل با محتوای واقعی آن یکسان نیست.");
            return mime;
        }

        private static int CreateDocument(SQLiteConnection c, SQLiteTransaction tx, string type, string numberPrefix,
            DateTime date, int? partyId, long amountRial, string notes, string status)
        {
            int year = new PersianCalendar().GetYear(date);
            string key = "DOC:" + numberPrefix + ":" + year.ToString(CultureInfo.InvariantCulture);
            using (var cmd = new SQLiteCommand("INSERT OR IGNORE INTO NumberSequences(SequenceKey,LastValue) VALUES(@k,0)", c, tx))
            { cmd.Parameters.AddWithValue("@k", key); cmd.ExecuteNonQuery(); }
            using (var cmd = new SQLiteCommand("UPDATE NumberSequences SET LastValue=LastValue+1 WHERE SequenceKey=@k", c, tx))
            { cmd.Parameters.AddWithValue("@k", key); cmd.ExecuteNonQuery(); }
            long sequence;
            using (var cmd = new SQLiteCommand("SELECT LastValue FROM NumberSequences WHERE SequenceKey=@k", c, tx))
            { cmd.Parameters.AddWithValue("@k", key); sequence = Convert.ToInt64(cmd.ExecuteScalar(), CultureInfo.InvariantCulture); }
            string number = numberPrefix + "-" + year.ToString(CultureInfo.InvariantCulture) + "-" + sequence.ToString("D6", CultureInfo.InvariantCulture);
            using (var cmd = new SQLiteCommand(@"INSERT INTO Documents(DocumentNo,DocumentType,DocumentDate,Status,PartyId,AmountRial,Notes,CreatedBy,CreatedAt,IdempotencyKey)
VALUES(@no,@type,@date,@status,@party,@amount,@notes,@user,@created,@key)", c, tx))
            {
                cmd.Parameters.AddWithValue("@no", number); cmd.Parameters.AddWithValue("@type", type);
                cmd.Parameters.AddWithValue("@date", date.ToString("o", CultureInfo.InvariantCulture)); cmd.Parameters.AddWithValue("@status", status);
                cmd.Parameters.AddWithValue("@party", partyId.HasValue ? (object)partyId.Value : DBNull.Value);
                cmd.Parameters.AddWithValue("@amount", amountRial); cmd.Parameters.AddWithValue("@notes", notes ?? "");
                cmd.Parameters.AddWithValue("@user", Session.UserId); cmd.Parameters.AddWithValue("@created", Now()); cmd.Parameters.AddWithValue("@key", Guid.NewGuid().ToString("N"));
                cmd.ExecuteNonQuery();
            }
            int id = checked((int)LastInsertId(c, tx));
            WriteAudit(c, tx, "CREATE_REVIEW_DOCUMENT", "Document", id.ToString(CultureInfo.InvariantCulture), type + "; " + number);
            return id;
        }

        private static void WriteAudit(SQLiteConnection c, SQLiteTransaction tx, string action, string entity, string id, string details)
        {
            using (var cmd = new SQLiteCommand(@"INSERT INTO AuditEvents(ActorUserId,Action,EntityType,EntityId,EventAt,Details)
VALUES(@u,@a,@e,@id,@t,@d)", c, tx))
            {
                cmd.Parameters.AddWithValue("@u", Session.UserId); cmd.Parameters.AddWithValue("@a", action);
                cmd.Parameters.AddWithValue("@e", entity); cmd.Parameters.AddWithValue("@id", id);
                cmd.Parameters.AddWithValue("@t", Now()); cmd.Parameters.AddWithValue("@d", details ?? ""); cmd.ExecuteNonQuery();
            }
        }

        private static long LastInsertId(SQLiteConnection c, SQLiteTransaction tx)
        {
            using (var cmd = new SQLiteCommand("SELECT last_insert_rowid()", c, tx))
                return Convert.ToInt64(cmd.ExecuteScalar(), CultureInfo.InvariantCulture);
        }

        private static string Now() { return DateTime.Now.ToString("o", CultureInfo.InvariantCulture); }
        private static object Db(object value) { return value ?? DBNull.Value; }
        private static string Format(decimal? value) { return value.HasValue ? value.Value.ToString(CultureInfo.InvariantCulture) : null; }
        private static decimal? ReadNullableDecimal(SQLiteDataReader r, int ordinal)
        { return r.IsDBNull(ordinal) ? (decimal?)null : decimal.Parse(r.GetString(ordinal), NumberStyles.Number, CultureInfo.InvariantCulture); }
        private static string ValueText(object value)
        {
            if (value == null) return null;
            if (value is decimal) return ((decimal)value).ToString(CultureInfo.InvariantCulture);
            if (value is int) return ((int)value).ToString(CultureInfo.InvariantCulture);
            if (value is long) return ((long)value).ToString(CultureInfo.InvariantCulture);
            if (value is bool) return (bool)value ? "1" : "0";
            return Convert.ToString(value, CultureInfo.InvariantCulture);
        }
        private static object Db(string value) { return value == null ? (object)DBNull.Value : value; }
        private static object Db(long? value) { return value.HasValue ? (object)value.Value : DBNull.Value; }
        private static object Db(int? value) { return value.HasValue ? (object)value.Value : DBNull.Value; }
        private static object Db(byte[] value) { return value == null ? (object)DBNull.Value : value; }
        private static object Db(decimal? value) { return value.HasValue ? (object)value.Value.ToString(CultureInfo.InvariantCulture) : DBNull.Value; }

        private static string NullableDecimalJson(decimal? value)
        { return value.HasValue ? value.Value.ToString(CultureInfo.InvariantCulture) : "null"; }

        private static string Sha256(byte[] bytes)
        {
            using (var sha = SHA256.Create())
                return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", "").ToLowerInvariant();
        }

        private static string Sha256(string value) { return Sha256(Encoding.UTF8.GetBytes(value ?? "")); }
    }
}
