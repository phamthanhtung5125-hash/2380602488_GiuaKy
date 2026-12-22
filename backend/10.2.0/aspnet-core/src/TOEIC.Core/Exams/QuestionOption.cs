using System.ComponentModel.DataAnnotations;
using Abp.Domain.Entities;

namespace TOEIC.Exams;

public class QuestionOption : Entity<long>
{
    public const int MaxContentLength = 1000;

    public long QuestionId { get; set; }
    public Question Question { get; set; }

    [Required]
    [MaxLength(1)]
    public string OptionKey { get; set; } // A, B, C, D

    [Required]
    [MaxLength(MaxContentLength)]
    public string Content { get; set; }

    public bool IsCorrect { get; set; }
}
