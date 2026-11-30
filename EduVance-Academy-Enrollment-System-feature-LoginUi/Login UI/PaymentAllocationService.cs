using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;

namespace Login_UI
{
    internal sealed class FeeAllocationLine
    {
        public string Category;
        public decimal Amount;
    }

    internal sealed class FeeBalances
    {
        public decimal TuitionDue;
        public decimal MiscDue;
        public decimal OtherDue;
        public decimal TuitionRemaining;
        public decimal MiscRemaining;
        public decimal OtherRemaining;
        public decimal UnclassifiedHistoricalPaid;
        public decimal TotalRemaining
        {
            get { return TuitionRemaining + MiscRemaining + OtherRemaining; }
        }
    }

    internal static class PaymentAllocationService
    {
        private const string Tuition = "Tuition";
        private const string Misc = "Miscellaneous";
        private const string Other = "Other";
        private static readonly CultureInfo PhilippineMoney =
            CultureInfo.GetCultureInfo("en-PH");

        private static SqlCommand CreateCommand(
            string sql, SqlConnection connection, SqlTransaction transaction)
        {
            return transaction == null
                ? new SqlCommand(sql, connection)
                : new SqlCommand(sql, connection, transaction);
        }

        private static decimal Min(decimal a, decimal b)
        {
            return a < b ? a : b;
        }

        public static FeeBalances GetBalances(
            SqlConnection connection, SqlTransaction transaction, int assessmentId)
        {
            FeeBalances b = new FeeBalances();
            decimal tuition, misc, other, discount;
            using (SqlCommand cmd = CreateCommand(@"
SELECT TuitionFee,MiscellaneousFee,OtherFee,Discount
FROM dbo.Assessments WITH (UPDLOCK,HOLDLOCK)
WHERE AssessmentID=@AssessmentID", connection, transaction))
            {
                cmd.Parameters.Add("@AssessmentID", SqlDbType.Int).Value = assessmentId;
                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    if (!reader.Read())
                        throw new InvalidOperationException("Student assessment was not found.");
                    tuition = Convert.ToDecimal(reader[0]);
                    misc = Convert.ToDecimal(reader[1]);
                    other = Convert.ToDecimal(reader[2]);
                    discount = Convert.ToDecimal(reader[3]);
                }
            }

            // Deterministic discount allocation: tuition first, then miscellaneous, then other.
            decimal d = Min(discount, tuition);
            tuition -= d;
            discount -= d;
            d = Min(discount, misc);
            misc -= d;
            discount -= d;
            d = Min(discount, other);
            other -= d;
            discount -= d;
            if (discount > 0)
                throw new InvalidOperationException("Assessment discount exceeds the fees.");

            b.TuitionDue = tuition;
            b.MiscDue = misc;
            b.OtherDue = other;

            decimal tApplied = 0m, mApplied = 0m, oApplied = 0m;
            using (SqlCommand cmd = CreateCommand(@"
SELECT pa.FeeCategory, SUM(pa.AmountApplied)
FROM dbo.PaymentAllocations pa WITH (UPDLOCK,HOLDLOCK)
INNER JOIN dbo.AssessmentPayments p ON p.PaymentID=pa.PaymentID
WHERE p.AssessmentID=@AssessmentID
GROUP BY pa.FeeCategory", connection, transaction))
            {
                cmd.Parameters.Add("@AssessmentID", SqlDbType.Int).Value = assessmentId;
                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        string category = Convert.ToString(reader[0]);
                        decimal applied = Convert.ToDecimal(reader[1]);
                        if (category == Tuition) tApplied = applied;
                        else if (category == Misc) mApplied = applied;
                        else if (category == Other) oApplied = applied;
                    }
                }
            }

            decimal totalPaid;
            using (SqlCommand cmd = CreateCommand(@"
SELECT ISNULL(SUM(AmountChange),0)
FROM dbo.AssessmentPayments WITH (UPDLOCK,HOLDLOCK)
WHERE AssessmentID=@AssessmentID", connection, transaction))
            {
                cmd.Parameters.Add("@AssessmentID", SqlDbType.Int).Value = assessmentId;
                totalPaid = Convert.ToDecimal(cmd.ExecuteScalar());
            }
            if (totalPaid < 0m)
                throw new InvalidOperationException("Payment ledger has a negative total.");
            decimal legacy = totalPaid - (tApplied + mApplied + oApplied);
            if (legacy < 0m)
                throw new InvalidOperationException("Recorded fee allocations exceed the net payments.");
            b.UnclassifiedHistoricalPaid = legacy;

            // An assessment may be reduced AFTER a payment was recorded. Its original
            // fee allocation and receipt must remain unchanged. A historical category
            // may therefore exceed its CURRENT fee due; that is not a new payment.
            //
            // Calculate the excess only for CURRENT available-fee calculation.
            // We do not write or modify any payment or allocation rows here.
            decimal historicalExcess =
                Math.Max(0m, tApplied - tuition) +
                Math.Max(0m, mApplied - misc) +
                Math.Max(0m, oApplied - other);

            b.TuitionRemaining = Math.Max(0m, tuition - tApplied);
            b.MiscRemaining = Math.Max(0m, misc - mApplied);
            b.OtherRemaining = Math.Max(0m, other - oApplied);

            // Allocate historical excess and old unclassified payments to the CURRENT
            // available fee balances solely to determine what can be paid next.
            // Order: tuition, miscellaneous, other. The original receipt breakdown
            // remains exactly as recorded when payment occurred.
            decimal historicalCoverage = legacy + historicalExcess;
            d = Min(historicalCoverage, b.TuitionRemaining);
            b.TuitionRemaining -= d;
            historicalCoverage -= d;
            d = Min(historicalCoverage, b.MiscRemaining);
            b.MiscRemaining -= d;
            historicalCoverage -= d;
            d = Min(historicalCoverage, b.OtherRemaining);
            b.OtherRemaining -= d;
            historicalCoverage -= d;

            // Any leftover historicalCoverage is an account CREDIT, not a new
            // fee allocation. The Payment Module already displays credit as
            // max(0, totalPaid - current assessment total).
            decimal currentAssessmentTotal = tuition + misc + other;
            decimal expectedOutstanding = Math.Max(0m, currentAssessmentTotal - totalPaid);
            if (b.TotalRemaining != expectedOutstanding)
                throw new InvalidOperationException(
                    "Fee availability is inconsistent with the payment ledger. " +
                    "Review payments and reversals before recording a new payment.");
            return b;
        }

        public static List<FeeAllocationLine> Plan(
            SqlConnection connection, SqlTransaction transaction,
            int assessmentId, decimal amount, string selectedCategory)
        {
            if (amount <= 0m) throw new ArgumentException("Payment must be positive.");
            FeeBalances b = GetBalances(connection, transaction, assessmentId);
            List<FeeAllocationLine> lines = new List<FeeAllocationLine>();
            decimal left = amount;
            string category = selectedCategory ?? "Auto";

            if (category == "Auto")
            {
                Add(lines, Tuition, Min(left, b.TuitionRemaining));
                left -= Sum(lines);
                Add(lines, Misc, Min(left, b.MiscRemaining));
                left = amount - Sum(lines);
                Add(lines, Other, Min(left, b.OtherRemaining));
                left = amount - Sum(lines);
            }
            else
            {
                decimal available = category == Tuition ? b.TuitionRemaining
                    : category == Misc ? b.MiscRemaining
                    : category == Other ? b.OtherRemaining : -1m;
                if (available < amount)
                    throw new InvalidOperationException(
                        "Insufficient remaining balance for " + category
                        + ". Available: " + available.ToString("N2", PhilippineMoney));
                Add(lines, category, amount);
                left = 0m;
            }
            if (left != 0m)
                throw new InvalidOperationException(
                    "Payment is greater than available fee balances. Review the assessment.");
            return lines;
        }

        private static void Add(List<FeeAllocationLine> lines,string category,decimal amount)
        {
            if (amount > 0m)
                lines.Add(new FeeAllocationLine { Category=category, Amount=amount });
        }
        private static decimal Sum(List<FeeAllocationLine> lines)
        {
            decimal result = 0m;
            foreach (FeeAllocationLine line in lines) result += line.Amount;
            return result;
        }

        public static void Save(SqlConnection connection, SqlTransaction transaction,
            int paymentId, List<FeeAllocationLine> lines)
        {
            foreach (FeeAllocationLine line in lines)
            {
                using (SqlCommand cmd = new SqlCommand(@"
INSERT INTO dbo.PaymentAllocations(PaymentID,FeeCategory,AmountApplied)
VALUES(@PaymentID,@FeeCategory,@Amount)", connection, transaction))
                {
                    cmd.Parameters.Add("@PaymentID", SqlDbType.Int).Value = paymentId;
                    cmd.Parameters.Add("@FeeCategory", SqlDbType.NVarChar, 30).Value = line.Category;
                    SqlParameter p = cmd.Parameters.Add("@Amount", SqlDbType.Decimal);
                    p.Precision=18; p.Scale=2; p.Value=line.Amount;
                    cmd.ExecuteNonQuery();
                }
            }
        }

        public static void Reverse(SqlConnection connection, SqlTransaction transaction,
            int originalPaymentId,int reversalPaymentId)
        {
            // Legacy originals have no explicit allocation; their reversals also do not.
            using (SqlCommand cmd = new SqlCommand(@"
INSERT INTO dbo.PaymentAllocations(PaymentID,FeeCategory,AmountApplied)
SELECT @ReversalPaymentID,FeeCategory,-AmountApplied
FROM dbo.PaymentAllocations WITH (UPDLOCK,HOLDLOCK)
WHERE PaymentID=@OriginalPaymentID", connection, transaction))
            {
                cmd.Parameters.Add("@ReversalPaymentID", SqlDbType.Int).Value = reversalPaymentId;
                cmd.Parameters.Add("@OriginalPaymentID", SqlDbType.Int).Value = originalPaymentId;
                cmd.ExecuteNonQuery();
            }
        }

        public static string GetPaymentText(SqlConnection connection,int paymentId)
        {
            decimal tuition = 0m;
            decimal miscellaneous = 0m;
            decimal other = 0m;
            bool found = false;

            using (SqlCommand cmd = new SqlCommand(@"
SELECT FeeCategory, AmountApplied
FROM dbo.PaymentAllocations
WHERE PaymentID = @PaymentID", connection))
            {
                cmd.Parameters.Add("@PaymentID", SqlDbType.Int).Value = paymentId;
                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        found = true;
                        string category = Convert.ToString(reader[0]);
                        decimal amount = Convert.ToDecimal(reader[1]);

                        if (category == Tuition) tuition += amount;
                        else if (category == Misc) miscellaneous += amount;
                        else if (category == Other) other += amount;
                    }
                }
            }

            if (!found)
                return "Not recorded (older payment)";

            return "Tuition: ₱" + tuition.ToString("N2", PhilippineMoney)
                + "\nMiscellaneous: ₱" + miscellaneous.ToString("N2", PhilippineMoney)
                + "\nOther Fees: ₱" + other.ToString("N2", PhilippineMoney);
        }
        public static string GetPaymentText(int paymentId)
        {
            using(SqlConnection c = new SqlConnection(DatabaseConnection.ConnectionString))
            {
                c.Open();
                return GetPaymentText(c,paymentId);
            }
        }
    }
}
