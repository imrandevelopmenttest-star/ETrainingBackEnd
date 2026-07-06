namespace ELearning.Core.Entities;

public class Answer : BaseEntity
{
    public Guid QuestionId { get; set; }
    public string AnswerText { get; set; } = string.Empty;
    public bool IsCorrect { get; set; }
    public int OrderIndex { get; set; }

    // Navigation properties
    public virtual Question Question { get; set; } = null!;
    public virtual ICollection<Question> BranchQuestions { get; set; } = new List<Question>();
    public virtual ICollection<UserAnswer> UserAnswers { get; set; } = new List<UserAnswer>();
}
