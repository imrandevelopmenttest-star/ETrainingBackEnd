using ELearning.Core.Enums;

namespace ELearning.Core.Entities;

public class Question : BaseEntity
{
    public Guid? TrainingId { get; set; }
    public Guid? SectionId { get; set; }
    public Guid? SourceQuestionId { get; set; } // Reference to original question in Full Bank
    public string QuestionText { get; set; } = string.Empty;
    public QuestionType QuestionType { get; set; }
    public Guid? ParentQuestionId { get; set; }
    public Guid? ParentAnswerId { get; set; }
    public int OrderIndex { get; set; }
    public bool IsMandatory { get; set; } = true;
    public bool IsScoring { get; set; } = true;

    // Organization scoping
    public Guid? OrganizationId { get; set; }

    // Navigation properties
    public virtual Organization? Organization { get; set; }
    public virtual Training? Training { get; set; }
    public virtual Section? Section { get; set; }
    public virtual Question? SourceQuestion { get; set; } // Original question
    public virtual Question? ParentQuestion { get; set; }
    public virtual Answer? ParentAnswer { get; set; }
    public virtual ICollection<Question> ChildQuestions { get; set; } = new List<Question>();
    public virtual ICollection<Question> Replicas { get; set; } = new List<Question>(); // Copies in sections
    public virtual ICollection<Answer> Answers { get; set; } = new List<Answer>();
    public virtual ICollection<UserAnswer> UserAnswers { get; set; } = new List<UserAnswer>();
    public virtual ICollection<SectionQuestion> SectionQuestions { get; set; } = new List<SectionQuestion>();
}
