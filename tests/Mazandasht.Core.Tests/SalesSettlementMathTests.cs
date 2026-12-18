using System;
using System.Collections.Generic;
using System.Linq;
using Mazandasht.Core.Domain;
using NUnit.Framework;

namespace Mazandasht.Core.Tests
{
    [TestFixture]
    public class SalesSettlementMathTests
    {
        [Test]
        public void WorksheetExampleCalculatesNetSettlementAndVariance()
        {
            var lines = new List<SettlementLineAmountInput>
            {
                new SettlementLineAmountInput { NetWeightKg = 2079m, UnitPriceRial = 70000 },
                new SettlementLineAmountInput { NetWeightKg = 1054.35m, UnitPriceRial = 60000 },
                new SettlementLineAmountInput { NetWeightKg = 970.2m, UnitPriceRial = 40000 },
                new SettlementLineAmountInput { NetWeightKg = 252.45m, UnitPriceRial = 50000 },
                new SettlementLineAmountInput { NetWeightKg = 247.5m, UnitPriceRial = 30000 }
            };
            var expenses = new List<SettlementExpenseInput>
            {
                new SettlementExpenseInput { Description = "هزینه ۱", AmountRial = 400000 }
            };

            var result = SalesSettlementMath.CalculateFinancials(
                lines, CommissionEditSource.Percentage, 7m, null, 31900000, expenses, 217750000);

            Assert.That(result.GrossSalesRial, Is.EqualTo(267646500));
            Assert.That(result.CommissionAmountRial, Is.EqualTo(18735255));
            Assert.That(result.FreightRial, Is.EqualTo(31900000));
            Assert.That(result.OtherExpensesRial, Is.EqualTo(400000));
            Assert.That(result.CalculatedNetSettlementRial, Is.EqualTo(216611245));
            Assert.That(result.VarianceRial, Is.EqualTo(-1138755));
        }

        [Test]
        public void CommissionAmountAndPercentageUseTheLastEditedField()
        {
            var lines = new[] { new SettlementLineAmountInput { NetWeightKg = 2m, UnitPriceRial = 500 } };
            var byPercent = SalesSettlementMath.CalculateFinancials(
                lines, CommissionEditSource.Percentage, 7m, null, 0, null, null);
            Assert.That(byPercent.CommissionAmountRial, Is.EqualTo(70));

            var byAmount = SalesSettlementMath.CalculateFinancials(
                lines, CommissionEditSource.Amount, null, 25, 0, null, null);
            Assert.That(byAmount.CommissionAmountRial, Is.EqualTo(25));
            Assert.That(byAmount.CommissionPercent, Is.EqualTo(2.5m));
        }

        [Test]
        public void InvalidCommissionSourceIsRejected()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => SalesSettlementMath.CalculateFinancials(
                new SettlementLineAmountInput[0], (CommissionEditSource)99, null, null, 0, null, null));
        }

        [Test]
        public void MissingCommissionInputDoesNotSilentlyBecomeZero()
        {
            var result = SalesSettlementMath.CalculateFinancials(
                new[] { new SettlementLineAmountInput { NetWeightKg = 1m, UnitPriceRial = 1000 } },
                CommissionEditSource.Percentage, null, null, 0, null, null);

            Assert.That(result.CommissionAmountRial, Is.Null);
            Assert.That(result.CalculatedNetSettlementRial, Is.Null);
        }

        [Test]
        public void ZeroGrossDoesNotDivideByZeroWhenAmountIsEntered()
        {
            var result = SalesSettlementMath.CalculateFinancials(
                new SettlementLineAmountInput[0], CommissionEditSource.Amount, null, 500, 0, null, null);
            Assert.That(result.GrossSalesRial, Is.EqualTo(0));
            Assert.That(result.CommissionAmountRial, Is.EqualTo(500));
            Assert.That(result.CommissionPercent, Is.Null);
            Assert.That(result.CalculatedNetSettlementRial, Is.EqualTo(-500));
        }

        [Test]
        public void FourOutboundGradesCompareAgainstManySettlementRowsByWeightNotRowCount()
        {
            var outgoing = new List<OutgoingGradeWeight>
            {
                new OutgoingGradeWeight { ProductId = 1, GradeRank = 1, NetWeightKg = 10m },
                new OutgoingGradeWeight { ProductId = 1, GradeRank = 2, NetWeightKg = 20m },
                new OutgoingGradeWeight { ProductId = 1, GradeRank = 3, NetWeightKg = 30m },
                new OutgoingGradeWeight { ProductId = 1, GradeRank = 4, NetWeightKg = 40m }
            };
            var settlement = new List<SettlementGradeWeight>();
            AddRows(settlement, 1, 30m, 15);
            AddRows(settlement, 2, 10m, 15);
            AddRows(settlement, 3, 30m, 15);
            AddRows(settlement, 4, 30m, 15);

            var result = SalesSettlementMath.AnalyzeGradeDistribution(outgoing, settlement, 0m, 0m).Products.Single();

            Assert.That(settlement.Count, Is.EqualTo(60));
            Assert.That(result.OutgoingWeightKg, Is.EqualTo(100m));
            Assert.That(result.SettlementWeightKg, Is.EqualTo(100m));
            Assert.That(result.MinimumDownwardShiftKg, Is.EqualTo(20m));
            Assert.That(result.Boundaries.Select(x => x.ExcessKg).ToArray(), Is.EqualTo(new[] { 20m, 10m, 10m }));
            Assert.That(result.IsDownwardGradeSignal, Is.True);
        }

        [Test]
        public void SettlementRowsMayBeSplitOrCombinedWithoutPhysicalRowMatching()
        {
            var outgoing = new[]
            {
                new OutgoingGradeWeight { ProductId = 1, GradeRank = 1, NetWeightKg = 60m },
                new OutgoingGradeWeight { ProductId = 1, GradeRank = 2, NetWeightKg = 40m }
            };
            var settlement = new[]
            {
                new SettlementGradeWeight { ProductId = 1, GradeRank = 1, NetWeightKg = 30m },
                new SettlementGradeWeight { ProductId = 1, GradeRank = 1, NetWeightKg = 20m },
                new SettlementGradeWeight { ProductId = 1, GradeRank = 1, NetWeightKg = 10m },
                new SettlementGradeWeight { ProductId = 1, GradeRank = 2, NetWeightKg = 10m },
                new SettlementGradeWeight { ProductId = 1, GradeRank = 2, NetWeightKg = 30m }
            };

            var result = SalesSettlementMath.AnalyzeGradeDistribution(outgoing, settlement, 0m, 0m).Products.Single();

            Assert.That(result.IsExactlyMassBalanced, Is.True);
            Assert.That(result.MinimumDownwardShiftKg, Is.EqualTo(0m));
            Assert.That(result.Status, Is.EqualTo(GradeAnalysisStatus.WithinApprovedTolerance));
        }

        [Test]
        public void HigherGradeSalesDoNotCreateDownwardGradeSignal()
        {
            var outgoing = new[]
            {
                new OutgoingGradeWeight { ProductId = 1, GradeRank = 1, NetWeightKg = 100m },
                new OutgoingGradeWeight { ProductId = 1, GradeRank = 2, NetWeightKg = 0m }
            };
            var settlement = new[]
            {
                new SettlementGradeWeight { ProductId = 1, GradeRank = 2, NetWeightKg = 100m }
            };

            var result = SalesSettlementMath.AnalyzeGradeDistribution(outgoing, settlement, 0m, 0m).Products.Single();

            Assert.That(result.MinimumDownwardShiftKg, Is.EqualTo(0m));
            Assert.That(result.IsDownwardGradeSignal, Is.False);
        }

        [Test]
        public void UnclassifiedWeightRemainsVisibleAsAFeasibleRange()
        {
            var outgoing = new[]
            {
                new OutgoingGradeWeight { ProductId = 1, GradeRank = 1, NetWeightKg = 10m },
                new OutgoingGradeWeight { ProductId = 1, GradeRank = 2, NetWeightKg = 90m }
            };
            var settlement = new[]
            {
                new SettlementGradeWeight { ProductId = 1, GradeRank = 1, NetWeightKg = 10m },
                new SettlementGradeWeight { ProductId = 1, GradeRank = null, NetWeightKg = 90m }
            };

            var result = SalesSettlementMath.AnalyzeGradeDistribution(outgoing, settlement, 0m, 0m).Products.Single();

            Assert.That(result.UnclassifiedWeightKg, Is.EqualTo(90m));
            Assert.That(result.MinimumDownwardShiftKg, Is.EqualTo(0m));
            Assert.That(result.MaximumDownwardShiftKg, Is.EqualTo(90m));
            Assert.That(result.IsDefinitive, Is.False);
            Assert.That(result.AllocationBounds.Any(x => x.SettlementGradeRank == null && x.MaximumKg > 0m), Is.True);
        }

        [Test]
        public void WeightMismatchIsNotSilentlyScaledIntoGradeTotals()
        {
            var outgoing = new[]
            {
                new OutgoingGradeWeight { ProductId = 1, GradeRank = 1, NetWeightKg = 60m },
                new OutgoingGradeWeight { ProductId = 1, GradeRank = 2, NetWeightKg = 40m }
            };
            var settlement = new[]
            {
                new SettlementGradeWeight { ProductId = 1, GradeRank = 1, NetWeightKg = 50m },
                new SettlementGradeWeight { ProductId = 1, GradeRank = 2, NetWeightKg = 49m }
            };

            var result = SalesSettlementMath.AnalyzeGradeDistribution(outgoing, settlement, 2m, 0m).Products.Single();

            Assert.That(result.WeightDeltaKg, Is.EqualTo(-1m));
            Assert.That(result.Status, Is.EqualTo(GradeAnalysisStatus.WithinApprovedTolerance));
            Assert.That(result.MinimumDownwardShiftKg, Is.Null);
            Assert.That(result.IsDefinitive, Is.False);
        }

        [Test]
        public void FullyClassifiedMassBalancedDistributionProducesCellWiseAllocationBounds()
        {
            var outgoing = new[]
            {
                new OutgoingGradeWeight { ProductId = 1, GradeRank = 1, NetWeightKg = 10m },
                new OutgoingGradeWeight { ProductId = 1, GradeRank = 2, NetWeightKg = 90m }
            };
            var settlement = new[]
            {
                new SettlementGradeWeight { ProductId = 1, GradeRank = 1, NetWeightKg = 20m },
                new SettlementGradeWeight { ProductId = 1, GradeRank = 2, NetWeightKg = 80m }
            };

            var result = SalesSettlementMath.AnalyzeGradeDistribution(outgoing, settlement, 0m, 0m).Products.Single();
            var cell = result.AllocationBounds.Single(x => x.SourceGradeRank == 1 && x.SettlementGradeRank == 1);

            Assert.That(cell.MinimumKg, Is.EqualTo(0m));
            Assert.That(cell.MaximumKg, Is.EqualTo(10m));
        }

        [Test]
        public void MissingApprovedToleranceCannotBecomeConfirmedDiscrepancy()
        {
            var outgoing = new[]
            {
                new OutgoingGradeWeight { ProductId = 1, GradeRank = 1, NetWeightKg = 10m },
                new OutgoingGradeWeight { ProductId = 1, GradeRank = 2, NetWeightKg = 90m }
            };
            var settlement = new[]
            {
                new SettlementGradeWeight { ProductId = 1, GradeRank = 1, NetWeightKg = 50m },
                new SettlementGradeWeight { ProductId = 1, GradeRank = 2, NetWeightKg = 50m }
            };

            var result = SalesSettlementMath.AnalyzeGradeDistribution(outgoing, settlement, null, null).Products.Single();

            Assert.That(result.MinimumDownwardShiftKg, Is.EqualTo(40m));
            Assert.That(result.IsDefinitive, Is.False);
            Assert.That(result.IsDownwardGradeSignal, Is.False);
            Assert.That(result.Status, Is.EqualTo(GradeAnalysisStatus.ReadyNoApprovedThreshold));
        }

        private static void AddRows(ICollection<SettlementGradeWeight> rows, int rank, decimal totalKg, int count)
        {
            decimal each = totalKg / count;
            for (int i = 0; i < count - 1; i++)
                rows.Add(new SettlementGradeWeight { ProductId = 1, GradeRank = rank, NetWeightKg = each });
            // Keep the fixture's aggregate exact when each share is a repeating decimal (for example, 10 / 15).
            rows.Add(new SettlementGradeWeight { ProductId = 1, GradeRank = rank, NetWeightKg = totalKg - each * (count - 1) });
        }
    }
}
