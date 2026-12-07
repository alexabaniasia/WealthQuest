using Newtonsoft.Json;
using Postgrest.Attributes;
using Postgrest.Models;

namespace WealthQuest.Models;

[Table("transactions_log")]
public class TransactionRow : BaseModel
{
    [PrimaryKey("id")] public Guid Id { get; set; }
    [Column("user_id")] public Guid UserId { get; set; }
    [Column("title")] public string Title { get; set; } = "";
    [Column("amount_delta")] public decimal AmountDelta { get; set; }
    [Column("category")] public string Category { get; set; } = "";
    [Column("created_at", NullValueHandling.Ignore)] public DateTime? CreatedAt { get; set; }   // left out on insert so the database stamps the real time
}
