using System;

namespace ELearning.Core.Entities
{
    public class SectionQuestion
    {
        public Guid Id { get; set; }
        public Guid SectionId { get; set; }
        public Guid QuestionId { get; set; }
        public int OrderIndex { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public virtual Section Section { get; set; } = null!;
        public virtual Question Question { get; set; } = null!;
    }
}
