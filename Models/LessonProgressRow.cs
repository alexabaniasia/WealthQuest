using Newtonsoft.Json;
using Postgrest.Attributes;
using Postgrest.Models;

namespace WealthQuest.Models;

[Table("lesson_progress")]
public class LessonProgressRow : BaseModel
{
    [PrimaryKey("id")] public Guid Id { get; set; }
    [Column("user_id")] public Guid UserId { get; set; }
    [Column("skill_id")] public int SkillId { get; set; }
    [Column("mini_lesson_index")] public int MiniLessonIndex { get; set; }
    [Column("completed")] public bool Completed { get; set; }
    [Column("net_profit_loss")] public decimal NetProfitLoss { get; set; }
}
