using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Abp.Domain.Entities;

namespace TOEIC.Exams;

public class PublishedExamVersion : Entity<long>
{
    public long ExamId { get; set; }
    public Exam Exam { get; set; }

    public int VersionNumber { get; set; }

    public DateTime PublishedAt { get; set; }

    public bool IsActive { get; set; }

    public ICollection<PublishedQuestionOrder> QuestionOrders { get; set; } = new List<PublishedQuestionOrder>();
}

public class PublishedQuestionOrder : Entity<long>
{
    public long PublishedExamVersionId { get; set; }
    public PublishedExamVersion PublishedExamVersion { get; set; }

    public long QuestionId { get; set; }
    public Question Question { get; set; }

    public int DisplayOrder { get; set; } // 1..100

    public int DisplayQuestionNumber { get; set; } // 101..200

    [Required]
    public string OptionOrderJson { get; set; }
}
