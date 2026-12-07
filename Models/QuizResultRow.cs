using Newtonsoft.Json;
using Postgrest.Attributes;
using Postgrest.Models;

namespace WealthQuest.Models;

[Table("quiz_results")]
public class QuizResultRow : BaseModel
{
    [PrimaryKey("id")] public Guid Id { get; set; }
    [Column("user_id")] public Guid UserId { get; set; }
    [Column("skill_id")] public int SkillId { get; set; }
    [Column("perfect")] public bool Perfect { get; set; }
}
