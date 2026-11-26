using Portfolio.Domain.Enums;

namespace Portfolio.Application.Models;

/// <summary>
/// Intermediate representation of a single imported broker record prior to classification and domain mapping.
/// <para>
/// Operates in one of two distinct modes:
/// <list type="bullet">
///   <item>
///     <term>Trade Execution Mode (<see cref="TransactionType"/> is <c>null</c>)</term>
///     <description>
///       Represents security buy/sell orders (Swap transactions).
///       <see cref="Quantity"/> represents signed units traded (positive = buy, negative = sell),
///       and fields such as <see cref="Exchange"/>, <see cref="PricePerUnit"/>, <see cref="FxRate"/>,
///       and <see cref="FeeEur"/> reflect execution terms.
///     </description>
///   </item>
///   <item>
///     <term>Account Cash Mode (<see cref="TransactionType"/> is non-null)</term>
///     <description>
///       Represents cash transactions such as deposits, withdrawals, dividends (<see cref="TransactionType.Reward"/>),
///       or connectivity/ADR fees (<see cref="TransactionType.Loss"/>).
///       <see cref="TotalAmount"/> carries the signed cash variation in <see cref="TotalCurrency"/>,
///       <see cref="FxRate"/> captures the optional conversion rate if present, and trade-specific fields
///       (<see cref="Quantity"/>, <see cref="PricePerUnit"/>, <see cref="PriceCurrency"/>, <see cref="FeeEur"/>) are <c>null</c>.
///     </description>
///   </item>
/// </list>
/// </para>
/// </summary>
public record ImportedTransactionRow(
    DateTime Date,
    string ProductName,
    string Isin,
    string Exchange,
    decimal? Quantity,           // positive = buy, negative = sell; null for cash movements
    decimal? PricePerUnit,
    string? PriceCurrency,       // e.g. "USD", "EUR"; null for cash movements
    decimal? FxRate,
    decimal? FeeEur,
    decimal TotalAmount,
    string TotalCurrency,
    string BrokerTransactionId,
    TransactionType? TransactionType = null
);
