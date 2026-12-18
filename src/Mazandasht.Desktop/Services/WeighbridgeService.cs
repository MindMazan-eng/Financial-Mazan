using System;
using System.Collections.Generic;
using System.Data.SQLite;
using System.Globalization;
using Mazandasht.Core.Domain;

namespace Mazandasht.Desktop.Services
{
    public sealed class WeighTicketRow
    {
        public int DocumentId { get; set; }
        public string DocumentNo { get; set; }
        public string DocumentDate { get; set; }
        public string PartyName { get; set; }
        public string VehicleNo { get; set; }
        public string DriverName { get; set; }
        public string ProductName { get; set; }
        public string Direction { get; set; }
        public string GradeName { get; set; }
        public decimal GrossKg { get; set; }
        public decimal TareKg { get; set; }
        public decimal NetKg { get; set; }
        public string Status { get; set; }
    }

    /// <summary>Atomic weigh-ticket intake. The ticket is REVIEW and has no stock or accounting posting.</summary>
    public static class WeighbridgeService
    {
        [Obsolete("Pass an explicit INBOUND or OUTBOUND direction and the approved grade where required.", true)]
        public static string CreateTicket(int partyId, int productId, string vehicleNo, string driverName,
            decimal grossKg, decimal tareKg, DateTime ticketDate, string notes)
        {
            throw new InvalidOperationException("ثبت قبض جدید بدون جهت صریح ورود/خروج مجاز نیست.");
        }

        public static string CreateTicket(int partyId, int productId, string vehicleNo, string driverName,
            decimal grossKg, decimal tareKg, DateTime ticketDate, string direction, int? gradeId, string notes)
        {
            return CreateTicketCore(partyId, productId, vehicleNo, driverName, grossKg, tareKg,
                ticketDate, direction, gradeId, notes);
        }

        private static string CreateTicketCore(int partyId, int productId, string vehicleNo, string driverName,
            decimal grossKg, decimal tareKg, DateTime ticketDate, string direction, int? gradeId, string notes)
        {
            if (partyId <= 0) throw new ArgumentException("طرف حساب انتخاب نشده است.");
            if (productId <= 0) throw new ArgumentException("محصول انتخاب نشده است.");
            if (string.IsNullOrWhiteSpace(vehicleNo)) throw new ArgumentException("شماره خودرو الزامی است.");
            direction = (direction ?? "").Trim().ToUpperInvariant();
            if (direction != "INBOUND" && direction != "OUTBOUND")
                throw new ArgumentException("جهت قبض را صریحاً ورود یا خروج انتخاب کنید.");
            if (direction == "OUTBOUND" && !gradeId.HasValue) throw new ArgumentException("برای خروج، گرید مرجع محصول الزامی است.");
            if (gradeId.HasValue)
            {
                using (var c = Database.Open())
                using (var cmd = new SQLiteCommand("SELECT COUNT(*) FROM ProductGrades WHERE Id=@g AND ProductId=@p AND IsActive=1", c))
                {
                    cmd.Parameters.AddWithValue("@g", gradeId.Value); cmd.Parameters.AddWithValue("@p", productId);
                    if (Convert.ToInt32(cmd.ExecuteScalar(), CultureInfo.InvariantCulture) != 1)
                        throw new ArgumentException("گرید باید از مرجع فعال همین محصول انتخاب شود.");
                }
            }
            decimal netKg = WeightMath.Net(grossKg, tareKg);
            using (var c = Database.Open())
            using (var tx = c.BeginTransaction())
            {
                int year = new PersianCalendar().GetYear(ticketDate);
                string key = "DOC:WEIGH:" + year.ToString(CultureInfo.InvariantCulture);
                using (var cmd = new SQLiteCommand("INSERT OR IGNORE INTO NumberSequences(SequenceKey,LastValue) VALUES(@k,0)", c, tx))
                { cmd.Parameters.AddWithValue("@k", key); cmd.ExecuteNonQuery(); }
                using (var cmd = new SQLiteCommand("UPDATE NumberSequences SET LastValue=LastValue+1 WHERE SequenceKey=@k", c, tx))
                { cmd.Parameters.AddWithValue("@k", key); cmd.ExecuteNonQuery(); }
                long sequence;
                using (var cmd = new SQLiteCommand("SELECT LastValue FROM NumberSequences WHERE SequenceKey=@k", c, tx))
                { cmd.Parameters.AddWithValue("@k", key); sequence = Convert.ToInt64(cmd.ExecuteScalar(), CultureInfo.InvariantCulture); }

                string number = "WEIGH-" + year.ToString(CultureInfo.InvariantCulture) + "-" + sequence.ToString("D6", CultureInfo.InvariantCulture);
                using (var cmd = new SQLiteCommand(@"INSERT INTO Documents(DocumentNo,DocumentType,DocumentDate,Status,PartyId,AmountRial,Notes,CreatedBy,CreatedAt,IdempotencyKey)
VALUES(@no,'WEIGH',@date,'REVIEW',@party,0,@notes,@user,@created,@key)", c, tx))
                {
                    cmd.Parameters.AddWithValue("@no", number);
                    cmd.Parameters.AddWithValue("@date", ticketDate.ToString("o", CultureInfo.InvariantCulture));
                    cmd.Parameters.AddWithValue("@party", partyId);
                    cmd.Parameters.AddWithValue("@notes", notes ?? "");
                    cmd.Parameters.AddWithValue("@user", Session.UserId);
                    cmd.Parameters.AddWithValue("@created", DateTime.Now.ToString("o", CultureInfo.InvariantCulture));
                    cmd.Parameters.AddWithValue("@key", Guid.NewGuid().ToString("N"));
                    cmd.ExecuteNonQuery();
                }
                int documentId;
                using (var cmd = new SQLiteCommand("SELECT last_insert_rowid()", c, tx))
                    documentId = Convert.ToInt32(cmd.ExecuteScalar(), CultureInfo.InvariantCulture);

                using (var cmd = new SQLiteCommand(@"INSERT INTO WeighTickets(DocumentId,VehicleNo,DriverName,ProductId,GrossKg,TareKg,NetKg,Direction,GradeId)
VALUES(@id,@vehicle,@driver,@product,@gross,@tare,@net,@direction,@grade)", c, tx))
                {
                    cmd.Parameters.AddWithValue("@id", documentId);
                    cmd.Parameters.AddWithValue("@vehicle", vehicleNo.Trim());
                    cmd.Parameters.AddWithValue("@driver", driverName ?? "");
                    cmd.Parameters.AddWithValue("@product", productId);
                    cmd.Parameters.AddWithValue("@gross", grossKg.ToString(CultureInfo.InvariantCulture));
                    cmd.Parameters.AddWithValue("@tare", tareKg.ToString(CultureInfo.InvariantCulture));
                    cmd.Parameters.AddWithValue("@net", netKg.ToString(CultureInfo.InvariantCulture));
                    cmd.Parameters.AddWithValue("@direction", direction);
                    cmd.Parameters.AddWithValue("@grade", gradeId.HasValue ? (object)gradeId.Value : DBNull.Value);
                    cmd.ExecuteNonQuery();
                }

                using (var cmd = new SQLiteCommand(@"INSERT INTO AuditEvents(ActorUserId,Action,EntityType,EntityId,EventAt,Details)
VALUES(@u,'CREATE_REVIEW','WeighTicket',@id,@t,@d)", c, tx))
                {
                    cmd.Parameters.AddWithValue("@u", Session.UserId);
                    cmd.Parameters.AddWithValue("@id", documentId.ToString(CultureInfo.InvariantCulture));
                    cmd.Parameters.AddWithValue("@t", DateTime.Now.ToString("o", CultureInfo.InvariantCulture));
                    cmd.Parameters.AddWithValue("@d", "Created " + number + "; Direction=" + direction + "; GradeId=" + (gradeId.HasValue ? gradeId.Value.ToString(CultureInfo.InvariantCulture) : "none") + "; no posting effect");
                    cmd.ExecuteNonQuery();
                }
                tx.Commit();
                return number;
            }
        }

        public static List<WeighTicketRow> GetRecentTickets(int limit)
        {
            if (limit < 1 || limit > 1000) limit = 200;
            var rows = new List<WeighTicketRow>();
            using (var c = Database.Open())
            using (var cmd = new SQLiteCommand(@"SELECT d.Id,d.DocumentNo,d.DocumentDate,p.Name,w.VehicleNo,w.DriverName,pr.Name,w.Direction,COALESCE(g.DisplayName,''),w.GrossKg,w.TareKg,w.NetKg,d.Status
FROM WeighTickets w
JOIN Documents d ON d.Id=w.DocumentId
JOIN Parties p ON p.Id=d.PartyId
JOIN Products pr ON pr.Id=w.ProductId
LEFT JOIN ProductGrades g ON g.Id=w.GradeId
ORDER BY d.Id DESC LIMIT @limit", c))
            {
                cmd.Parameters.AddWithValue("@limit", limit);
                using (var r = cmd.ExecuteReader())
                    while (r.Read())
                    {
                        rows.Add(new WeighTicketRow {
                            DocumentId=r.GetInt32(0), DocumentNo=r.GetString(1), DocumentDate=DateFormattingService.ToPersianDateTime(r.GetString(2)),
                            PartyName=r.GetString(3), VehicleNo=r.GetString(4), DriverName=r.GetString(5),
                            ProductName=r.GetString(6), Direction=r.GetString(7), GradeName=r.GetString(8),
                            GrossKg=decimal.Parse(r.GetString(9), CultureInfo.InvariantCulture),
                            TareKg=decimal.Parse(r.GetString(10), CultureInfo.InvariantCulture),
                            NetKg=decimal.Parse(r.GetString(11), CultureInfo.InvariantCulture), Status=r.GetString(12)
                        });
                    }
            }
            return rows;
        }
    }
}
