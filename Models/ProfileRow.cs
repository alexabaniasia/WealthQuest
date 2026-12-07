using Newtonsoft.Json;
using Postgrest.Attributes;
using Postgrest.Models;

namespace WealthQuest.Models;

[Table("profiles")]
public class ProfileRow : BaseModel
{
    [PrimaryKey("id", true)] public Guid Id { get; set; }
    [Column("username")] public string Username { get; set; } = "";
    [Column("avatar_url")] public string? AvatarUrl { get; set; }
    [Column("virtual_balance")] public decimal VirtualBalance { get; set; }
    [Column("xp")] public int Xp { get; set; }
    [Column("level")] public int Level { get; set; }
    [Column("streak_days")] public int StreakDays { get; set; }
    [Column("last_login_date")] public DateTime? LastLoginDate { get; set; }
    [Column("portfolio")] public string? Portfolio { get; set; }
    [Column("savings")] public decimal Savings { get; set; }
    [Column("savings_at")] public DateTime? SavingsAt { get; set; }
    [Column("loan_balance")] public decimal LoanBalance { get; set; }
    [Column("loan_apr")] public decimal LoanApr { get; set; }
    [Column("loan_payment")] public decimal LoanPayment { get; set; }
    [Column("loan_at")] public DateTime? LoanAt { get; set; }
    [Column("credit_score")] public int CreditScore { get; set; } = 650;
    [Column("net_worth")] public decimal NetWorth { get; set; }
    // Times saved as plain Unix seconds, so time zones can never shift them.
    [Column("savings_ts")] public long? SavingsTs { get; set; }
    [Column("loan_ts")] public long? LoanTs { get; set; }
    [Column("claim_ts")] public long? ClaimTs { get; set; }
}
