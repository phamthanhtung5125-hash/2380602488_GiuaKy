using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Abp.Domain.Entities;

namespace TOEIC.Exams;

public class PassageGroup : Entity<long>
{
    public const int MaxTitleLength = 256;

    public long ExamPartId { get; set; }
    public ExamPart ExamPart { get; set; }

    public int GroupOrder { get; set; }

    [MaxLength(MaxTitleLength)]
    public string Title { get; set; }

    public string ContentText { get; set; }

    public string ImageUrlsJson { get; set; }

    public ICollection<Question> Questions { get; set; } = new List<Question>();
}
