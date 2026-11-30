using System.Globalization;
using Sakan.DAL.Enums.Finance;

namespace Sakan.BLL.ViewModels.Finance;

// Dropdown values for the filters (so the PL never touches DAL enums)
public static class FinanceOptions
{
    public static readonly string[] TransactionTypes = Enum.GetNames<TransactionType>();
    public static readonly string[] TransactionStatuses = Enum.GetNames<TransactionStatus>();
    public static readonly string[] PayoutStatuses = Enum.GetNames<PayoutStatus>();
    public static readonly string[] PayoutTypes = Enum.GetNames<PayoutType>();
    public static readonly string[] PenaltyStatuses = Enum.GetNames<HostPenaltyStatus>();
    public static readonly string[] DepositStatuses = Enum.GetNames<SecurityDepositStatus>();
}

public static class MoneyExtensions
{
    // 1,234.50 EGP
    public static string ToMoney(this decimal value, string currency = "EGP") =>
        value.ToString("N2", CultureInfo.InvariantCulture) + " " + currency;
}
