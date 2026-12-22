using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Abp.Domain.Entities;

namespace TOEIC.Exams;

public class Question : Entity<long>
{
    public long ExamId { get; set; }
    public Exam Exam { get; set; }

    public long ExamPartId { get; set; }
    public ExamPart ExamPart { get; set; }

    public long? PassageGroupId { get; set; }
    public PassageGroup PassageGroup { get; set; }

    public int QuestionNumber { get; set; } // 101..200

    public string Content { get; set; }

    [Required]
    [MaxLength(1)]
    public string CorrectOptionKey { get; set; } // A, B, C, D

    public string Hint { get; set; }

    public bool AllowShuffleQuestion { get; set; }

    public bool AllowShuffleAnswer { get; set; }

    public ICollection<QuestionOption> Options { get; set; } = new List<QuestionOption>();
}
