using System;
using System.Collections.Generic;
using System.Linq;

namespace Mazandasht.Core.Domain
{
    public enum CommissionEditSource
    {
        Percentage = 0,
        Amount = 1
    }

    public enum GradeAnalysisStatus
    {
        Preliminary = 0,
        ReadyNoApprovedThreshold = 1,
        WithinApprovedTolerance = 2,
        DownwardGradeSignal = 3
    }

    public sealed class SettlementLineAmountInput
    {
        public decimal NetWeightKg { get; set; }
        public long UnitPriceRial { get; set; }
    }

    public sealed class SettlementExpenseInput
    {
        public string Description { get; set; }
        public long AmountRial { get; set; }
    }

    public sealed class SettlementFinancialSummary
    {
        public long GrossSalesRial { get; set; }
        public decimal? CommissionPercent { get; set; }
        public long? CommissionAmountRial { get; set; }
        public long FreightRial { get; set; }
        public long OtherExpensesRial { get; set; }
        public long? CalculatedNetSettlementRial { get; set; }
        public long? AnnouncedSettlementRial { get; set; }
        public long? VarianceRial { get; set; }
    }

    public sealed class OutgoingGradeWeight
    {
        public int ProductId { get; set; }
        public int GradeRank { get; set; }
        public decimal NetWeightKg { get; set; }
    }

    public sealed class SettlementGradeWeight
    {
        public int? ProductId { get; set; }
        public int? GradeRank { get; set; }
        public decimal NetWeightKg { get; set; }
    }

    public sealed class GradeBoundaryExcess
    {
        public int ProductId { get; set; }
        public int BoundaryRank { get; set; }
        public decimal OutgoingLowGradeWeightKg { get; set; }
        public decimal SettlementLowGradeWeightKg { get; set; }
        public decimal ExcessKg { get; set; }
    }

    public sealed class GradeAllocationBound
    {
        public int ProductId { get; set; }
        public int SourceGradeRank { get; set; }
        public int? SettlementGradeRank { get; set; }
        public decimal MinimumKg { get; set; }
        public decimal MaximumKg { get; set; }
    }

    public sealed class ProductGradeAnalysis
    {
        public int ProductId { get; set; }
        public decimal OutgoingWeightKg { get; set; }
        public decimal SettlementWeightKg { get; set; }
        public decimal WeightDeltaKg { get; set; }
        public decimal UnclassifiedWeightKg { get; set; }
        public bool IsExactlyMassBalanced { get; set; }
        public decimal? MinimumDownwardShiftKg { get; set; }
        public decimal? MaximumDownwardShiftKg { get; set; }
        public decimal? ApprovedWeightToleranceKg { get; set; }
        public decimal? ApprovedDownwardShiftToleranceKg { get; set; }
        public bool IsDefinitive { get; set; }
        public bool IsDownwardGradeSignal { get; set; }
        public GradeAnalysisStatus Status { get; set; }
        public IList<GradeBoundaryExcess> Boundaries { get; set; }
        public IList<GradeAllocationBound> AllocationBounds { get; set; }
        public string StatusReason { get; set; }
    }

    public sealed class GradeDistributionAnalysis
    {
        public IList<ProductGradeAnalysis> Products { get; set; }
        public decimal UnassignedProductWeightKg { get; set; }
        public bool IsProductAssignmentComplete { get; set; }
    }

    /// <summary>
    /// Exact financial calculations and weight-distribution analysis for seller settlements.
    /// Grade ranks are supplied by the approved outbound/product hierarchy; prices and row labels
    /// are deliberately not used as implicit grade identities.
    /// </summary>
    public static class SalesSettlementMath
    {
        public static SettlementFinancialSummary CalculateFinancials(
            IEnumerable<SettlementLineAmountInput> lines,
            CommissionEditSource commissionSource,
            decimal? commissionPercent,
            long? commissionAmountRial,
            long freightRial,
            IEnumerable<SettlementExpenseInput> otherExpenses,
            long? announcedSettlementRial)
        {
            if (lines == null) throw new ArgumentNullException(nameof(lines));
            if (!Enum.IsDefined(typeof(CommissionEditSource), commissionSource)) throw new ArgumentOutOfRangeException(nameof(commissionSource));
            if (freightRial < 0) throw new ArgumentOutOfRangeException(nameof(freightRial));

            decimal grossUnrounded = 0m;
            foreach (var line in lines)
            {
                if (line == null) continue;
                if (line.NetWeightKg < 0m) throw new ArgumentOutOfRangeException(nameof(line.NetWeightKg));
                if (line.UnitPriceRial < 0) throw new ArgumentOutOfRangeException(nameof(line.UnitPriceRial));
                grossUnrounded = checked(grossUnrounded + line.NetWeightKg * line.UnitPriceRial);
            }
            long gross = MoneyMath.RoundFinalRial(grossUnrounded);

            long otherTotal = 0;
            if (otherExpenses != null)
            {
                foreach (var expense in otherExpenses)
                {
                    if (expense == null) continue;
                    if (expense.AmountRial < 0) throw new ArgumentOutOfRangeException(nameof(expense.AmountRial));
                    otherTotal = checked(otherTotal + expense.AmountRial);
                }
            }

            long? commissionAmount;
            decimal? effectivePercent;
            if (commissionSource == CommissionEditSource.Amount)
            {
                commissionAmount = commissionAmountRial;
                if (commissionAmount.HasValue && commissionAmount.Value < 0) throw new ArgumentOutOfRangeException(nameof(commissionAmountRial));
                effectivePercent = commissionAmount.HasValue && gross != 0
                    ? (decimal?)(commissionAmount.Value * 100m / gross)
                    : null;
            }
            else
            {
                if (commissionPercent.HasValue && commissionPercent.Value < 0m) throw new ArgumentOutOfRangeException(nameof(commissionPercent));
                effectivePercent = commissionPercent;
                commissionAmount = commissionPercent.HasValue
                    ? (long?)MoneyMath.RoundFinalRial(gross * commissionPercent.Value / 100m)
                    : null;
            }

            long? net = commissionAmount.HasValue
                ? (long?)checked(gross - commissionAmount.Value - freightRial - otherTotal)
                : null;
            long? variance = announcedSettlementRial.HasValue && net.HasValue
                ? (long?)checked(net.Value - announcedSettlementRial.Value)
                : null;

            return new SettlementFinancialSummary
            {
                GrossSalesRial = gross,
                CommissionPercent = effectivePercent,
                CommissionAmountRial = commissionAmount,
                FreightRial = freightRial,
                OtherExpensesRial = otherTotal,
                CalculatedNetSettlementRial = net,
                AnnouncedSettlementRial = announcedSettlementRial,
                VarianceRial = variance
            };
        }

        public static GradeDistributionAnalysis AnalyzeGradeDistribution(
            IEnumerable<OutgoingGradeWeight> outgoing,
            IEnumerable<SettlementGradeWeight> settlement,
            decimal? approvedWeightToleranceKg,
            decimal? approvedDownwardShiftToleranceKg)
        {
            if (outgoing == null) throw new ArgumentNullException(nameof(outgoing));
            if (settlement == null) throw new ArgumentNullException(nameof(settlement));
            if (approvedWeightToleranceKg.HasValue && approvedWeightToleranceKg.Value < 0m)
                throw new ArgumentOutOfRangeException(nameof(approvedWeightToleranceKg));
            if (approvedDownwardShiftToleranceKg.HasValue && approvedDownwardShiftToleranceKg.Value < 0m)
                throw new ArgumentOutOfRangeException(nameof(approvedDownwardShiftToleranceKg));

            var outgoingRows = outgoing.ToList();
            var settlementRows = settlement.ToList();
            foreach (var row in outgoingRows)
            {
                if (row == null) continue;
                if (row.ProductId <= 0) throw new ArgumentOutOfRangeException(nameof(outgoing));
                if (row.GradeRank <= 0) throw new ArgumentOutOfRangeException(nameof(outgoing), "Grade ranks must be positive and approved.");
                if (row.NetWeightKg < 0m) throw new ArgumentOutOfRangeException(nameof(outgoing));
            }
            foreach (var row in settlementRows)
            {
                if (row == null) continue;
                if (row.ProductId.HasValue && row.ProductId.Value <= 0) throw new ArgumentOutOfRangeException(nameof(settlement));
                if (row.GradeRank.HasValue && row.GradeRank.Value <= 0) throw new ArgumentOutOfRangeException(nameof(settlement));
                if (row.NetWeightKg < 0m) throw new ArgumentOutOfRangeException(nameof(settlement));
            }

            var outgoingByProduct = outgoingRows.Where(x => x != null)
                .GroupBy(x => x.ProductId).ToDictionary(g => g.Key, g => g.ToList());
            var settlementByProduct = settlementRows.Where(x => x != null && x.ProductId.HasValue)
                .GroupBy(x => x.ProductId.Value).ToDictionary(g => g.Key, g => g.ToList());
            decimal unassigned = settlementRows.Where(x => x != null && !x.ProductId.HasValue)
                .Sum(x => x.NetWeightKg);

            var productIds = outgoingByProduct.Keys.Union(settlementByProduct.Keys).OrderBy(x => x).ToList();
            var results = new List<ProductGradeAnalysis>();
            foreach (int productId in productIds)
            {
                List<OutgoingGradeWeight> sent;
                List<SettlementGradeWeight> sold;
                outgoingByProduct.TryGetValue(productId, out sent);
                settlementByProduct.TryGetValue(productId, out sold);
                sent = sent ?? new List<OutgoingGradeWeight>();
                sold = sold ?? new List<SettlementGradeWeight>();
                results.Add(AnalyzeProduct(productId, sent, sold, approvedWeightToleranceKg, approvedDownwardShiftToleranceKg));
            }

            return new GradeDistributionAnalysis
            {
                Products = results,
                UnassignedProductWeightKg = unassigned,
                IsProductAssignmentComplete = unassigned == 0m
            };
        }

        private static ProductGradeAnalysis AnalyzeProduct(
            int productId,
            IList<OutgoingGradeWeight> outgoing,
            IList<SettlementGradeWeight> settlement,
            decimal? weightTolerance,
            decimal? shiftTolerance)
        {
            var sentByRank = outgoing.GroupBy(x => x.GradeRank)
                .ToDictionary(g => g.Key, g => g.Sum(x => x.NetWeightKg));
            decimal totalOutgoing = sentByRank.Values.Sum();
            var settlementRanks = settlement.Where(x => x.GradeRank.HasValue)
                .Select(x => x.GradeRank.Value);
            var ranks = sentByRank.Keys.Union(settlementRanks).Distinct().OrderBy(x => x).ToList();
            var settlementByRank = new Dictionary<int, decimal>();
            decimal unknownWeight = 0m;
            foreach (var row in settlement)
            {
                if (!row.GradeRank.HasValue)
                {
                    unknownWeight += row.NetWeightKg;
                    continue;
                }
                decimal current;
                settlementByRank.TryGetValue(row.GradeRank.Value, out current);
                settlementByRank[row.GradeRank.Value] = current + row.NetWeightKg;
            }

            decimal totalSettlement = settlement.Sum(x => x.NetWeightKg);
            decimal delta = totalSettlement - totalOutgoing;
            bool exactMassBalance = delta == 0m;
            var boundaries = new List<GradeBoundaryExcess>();
            decimal classifiedLowExcess = 0m;
            if (ranks.Count > 1)
            {
                decimal outgoingCumulative = 0m;
                decimal settlementCumulative = 0m;
                for (int index = 0; index < ranks.Count - 1; index++)
                {
                    int rank = ranks[index];
                    decimal sentAtRank;
                    decimal soldAtRank;
                    sentByRank.TryGetValue(rank, out sentAtRank);
                    settlementByRank.TryGetValue(rank, out soldAtRank);
                    outgoingCumulative += sentAtRank;
                    settlementCumulative += soldAtRank;
                    decimal excess = Math.Max(0m, settlementCumulative - outgoingCumulative);
                    classifiedLowExcess = Math.Max(classifiedLowExcess, excess);
                    boundaries.Add(new GradeBoundaryExcess
                    {
                        ProductId = productId,
                        BoundaryRank = rank,
                        OutgoingLowGradeWeightKg = outgoingCumulative,
                        SettlementLowGradeWeightKg = settlementCumulative,
                        ExcessKg = excess
                    });
                }
            }

            decimal? minimumShift = null;
            decimal? maximumShift = null;
            IList<GradeAllocationBound> allocations = new List<GradeAllocationBound>();
            if (exactMassBalance && ranks.Count > 0)
            {
                minimumShift = classifiedLowExcess;
                maximumShift = unknownWeight == 0m
                    ? classifiedLowExcess
                    : CalculateMaxPossibleDownwardShift(ranks, sentByRank, settlementByRank, unknownWeight);
                allocations = BuildAllocationBounds(productId, ranks, sentByRank, settlementByRank, unknownWeight, totalOutgoing);
            }

            bool allClassified = unknownWeight == 0m;
            bool hasWeightPolicy = weightTolerance.HasValue;
            bool insideWeightTolerance = hasWeightPolicy && Math.Abs(delta) <= weightTolerance.Value;
            bool isDefinitive = exactMassBalance && allClassified && hasWeightPolicy;
            bool signal = isDefinitive && shiftTolerance.HasValue && minimumShift.HasValue && minimumShift.Value > shiftTolerance.Value;
            GradeAnalysisStatus status;
            string reason;
            if (!exactMassBalance)
            {
                status = insideWeightTolerance ? GradeAnalysisStatus.WithinApprovedTolerance : GradeAnalysisStatus.Preliminary;
                reason = insideWeightTolerance
                    ? "اختلاف وزن در محدوده تلورانس است، اما باقیمانده برای تحلیل گرید صریح نگه داشته شده و نتیجه گرید قطعی نیست."
                    : "وزن کل ارسال و صافی برابر نیست؛ تحلیل گرید مقدماتی است.";
            }
            else if (!allClassified)
            {
                status = GradeAnalysisStatus.Preliminary;
                reason = "وزن نوع/گرید نامشخص وجود دارد؛ بازه نشان داده می‌شود و تخصیص قطعی انجام نشده است.";
            }
            else if (!hasWeightPolicy || !shiftTolerance.HasValue)
            {
                status = GradeAnalysisStatus.ReadyNoApprovedThreshold;
                reason = "توزیع قابل مقایسه است، اما آستانه‌های مصوب وزن/گرید برای اعلام مغایرت قطعی موجود نیست.";
            }
            else if (signal)
            {
                status = GradeAnalysisStatus.DownwardGradeSignal;
                reason = "حداقل جابه‌جایی تجمعی از آستانه مصوب عبور کرده است.";
            }
            else
            {
                status = GradeAnalysisStatus.WithinApprovedTolerance;
                reason = "حداقل جابه‌جایی از آستانه مصوب بیشتر نیست.";
            }

            return new ProductGradeAnalysis
            {
                ProductId = productId,
                OutgoingWeightKg = totalOutgoing,
                SettlementWeightKg = totalSettlement,
                WeightDeltaKg = delta,
                UnclassifiedWeightKg = unknownWeight,
                IsExactlyMassBalanced = exactMassBalance,
                MinimumDownwardShiftKg = minimumShift,
                MaximumDownwardShiftKg = maximumShift,
                ApprovedWeightToleranceKg = weightTolerance,
                ApprovedDownwardShiftToleranceKg = shiftTolerance,
                IsDefinitive = isDefinitive,
                IsDownwardGradeSignal = signal,
                Status = status,
                Boundaries = boundaries,
                AllocationBounds = allocations,
                StatusReason = reason
            };
        }

        private static decimal CalculateMaxPossibleDownwardShift(
            IList<int> ranks,
            IDictionary<int, decimal> sentByRank,
            IDictionary<int, decimal> settlementByRank,
            decimal unknownWeight)
        {
            if (ranks.Count < 2) return 0m;
            decimal sentCumulative = 0m;
            decimal soldCumulative = 0m;
            decimal maximum = 0m;
            for (int index = 0; index < ranks.Count - 1; index++)
            {
                int rank = ranks[index];
                decimal sent;
                decimal sold;
                sentByRank.TryGetValue(rank, out sent);
                settlementByRank.TryGetValue(rank, out sold);
                sentCumulative += sent;
                soldCumulative += sold;
                // For each boundary independently, all unclassified weight could fall at or below it.
                // This is a conservative upper bound, not a claimed physical allocation.
                maximum = Math.Max(maximum, Math.Max(0m, soldCumulative + unknownWeight - sentCumulative));
            }
            return maximum;
        }

        private static IList<GradeAllocationBound> BuildAllocationBounds(
            int productId,
            IList<int> ranks,
            IDictionary<int, decimal> sentByRank,
            IDictionary<int, decimal> settlementByRank,
            decimal unknownWeight,
            decimal totalWeight)
        {
            var output = new List<GradeAllocationBound>();
            var settlementBuckets = ranks.Select(rank =>
            {
                decimal weight;
                settlementByRank.TryGetValue(rank, out weight);
                return new { Rank = (int?)rank, Weight = weight };
            }).ToList();
            if (unknownWeight > 0m) settlementBuckets.Add(new { Rank = (int?)null, Weight = unknownWeight });

            foreach (int sourceRank in ranks)
            {
                decimal sourceWeight;
                sentByRank.TryGetValue(sourceRank, out sourceWeight);
                foreach (var bucket in settlementBuckets)
                {
                    decimal min = Math.Max(0m, sourceWeight + bucket.Weight - totalWeight);
                    decimal max = Math.Min(sourceWeight, bucket.Weight);
                    output.Add(new GradeAllocationBound
                    {
                        ProductId = productId,
                        SourceGradeRank = sourceRank,
                        SettlementGradeRank = bucket.Rank,
                        MinimumKg = min,
                        MaximumKg = max
                    });
                }
            }
            return output;
        }
    }
}
