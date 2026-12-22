using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Abp.Domain.Entities;

namespace TOEIC.Exams;

public class ExamPart : Entity<long>
{
    public const int MaxTitleLength = 128;
    public const int MaxDirectionsLength = 2000;

    public long ExamId { get; set; }
    public Exam Exam { get; set; }

    public int PartNumber { get; set; } // 5, 6, or 7

    [Required]
    [MaxLength(MaxTitleLength)]
    public string Title { get; set; }

    [MaxLength(MaxDirectionsLength)]
    public string Directions { get; set; }

    public ICollection<PassageGroup> PassageGroups { get; set; } = new List<PassageGroup>();
    public ICollection<Question> Questions { get; set; } = new List<Question>();
}
