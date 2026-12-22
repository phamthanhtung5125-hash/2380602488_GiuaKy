using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Abp.Application.Services;
using Abp.Authorization;
using Abp.Domain.Repositories;
using Abp.Runtime.Session;
using Abp.UI;
using Microsoft.EntityFrameworkCore;
using TOEIC.Exams.Dto;

namespace TOEIC.Exams;

[AbpAuthorize]
public class StudentExamAppService : ApplicationService
{
    private readonly IRepository<Exam, long> _examRepo;
    private readonly IRepository<PublishedExamVersion, long> _versionRepo;
    private readonly IRepository<ExamAttempt, long> _attemptRepo;
    private readonly IRepository<AttemptAnswer, long> _answerRepo;

    public StudentExamAppService(
        IRepository<Exam, long> examRepo,
        IRepository<PublishedExamVersion, long> versionRepo,
        IRepository<ExamAttempt, long> attemptRepo,
        IRepository<AttemptAnswer, long> answerRepo)
    {
        _examRepo = examRepo;
        _versionRepo = versionRepo;
        _attemptRepo = attemptRepo;
        _answerRepo = answerRepo;
    }

    public async Task<List<PublishedExamListDto>> GetPublishedExamsAsync()
    {
        var userId = AbpSession.GetUserId();
        var exams = await _examRepo.GetAll()
            .Where(e => e.Status == ExamStatus.Published)
            .OrderByDescending(e => e.PublishedAt)
            .ToListAsync();

        var myAttempts = await _attemptRepo.GetAll()
            .Where(a => a.UserId == userId && a.Status != AttemptStatus.InProgress)
            .GroupBy(a => a.ExamId)
            .Select(g => new
            {
                ExamId = g.Key,
                Count = g.Count(),
                BestScore = g.Max(x => (int?)x.Score)
            })
            .ToDictionaryAsync(x => x.ExamId);

        return exams.Select(e =>
        {
            myAttempts.TryGetValue(e.Id, out var stat);
            return new PublishedExamListDto
            {
                Id = e.Id,
                Title = e.Title,
                Description = e.Description,
                DurationMinutes = e.DurationMinutes,
                TotalQuestions = e.TotalQuestions,
                MaxScore = e.MaxScore,
                PublishedAt = e.PublishedAt,
                MyAttemptCount = stat?.Count ?? 0,
                BestScore = stat?.BestScore
            };
        }).ToList();
    }

    public async Task<StartExamOutput> StartExamAsync(long examId)
    {
        var userId = AbpSession.GetUserId();
        var exam = await _examRepo.FirstOrDefaultAsync(e => e.Id == examId && e.Status == ExamStatus.Published);
        if (exam == null)
        {
            throw new UserFriendlyException("Đề thi không tồn tại hoặc chưa được xuất bản.");
        }

        var version = await _versionRepo.GetAll().AsSplitQuery()
            .Include(v => v.QuestionOrders)
                .ThenInclude(qo => qo.Question)
                    .ThenInclude(q => q.ExamPart)
            .Include(v => v.QuestionOrders)
                .ThenInclude(qo => qo.Question)
                    .ThenInclude(q => q.PassageGroup)
            .FirstOrDefaultAsync(v => v.ExamId == examId && v.IsActive);

        if (version == null)
        {
            throw new UserFriendlyException("Chưa có phiên bản đề thi được xuất bản.");
        }

        var attempt = new ExamAttempt
        {
            ExamId = exam.Id,
            PublishedExamVersionId = version.Id,
            UserId = userId,
            StartedAt = DateTime.UtcNow,
            Status = AttemptStatus.InProgress
        };
        await _attemptRepo.InsertAsync(attempt);
        await CurrentUnitOfWork.SaveChangesAsync();

        var orderedQuestions = version.QuestionOrders.OrderBy(qo => qo.DisplayOrder).ToList();

        var passages = orderedQuestions
            .Where(qo => qo.Question.PassageGroup != null)
            .Select(qo => qo.Question.PassageGroup)
            .GroupBy(pg => pg.Id)
            .Select(g => g.First())
            .OrderBy(pg => pg.GroupOrder)
            .Select(pg => new StudentPassageDto
            {
                PassageGroupId = pg.Id,
                PartNumber = orderedQuestions.First(qo => qo.Question.PassageGroupId == pg.Id).Question.ExamPart.PartNumber,
                GroupOrder = pg.GroupOrder,
                Title = pg.Title,
                ContentText = pg.ContentText,
                ImageUrls = string.IsNullOrEmpty(pg.ImageUrlsJson)
                    ? new List<string>()
                    : JsonSerializer.Deserialize<List<string>>(pg.ImageUrlsJson) ?? new List<string>()
            })
            .ToList();

        var questions = orderedQuestions.Select(qo =>
        {
            var opts = JsonSerializer.Deserialize<List<ShuffledOptionItem>>(qo.OptionOrderJson) ?? new();
            return new StudentQuestionDto
            {
                QuestionId = qo.QuestionId,
                DisplayOrder = qo.DisplayOrder,
                DisplayQuestionNumber = qo.DisplayQuestionNumber,
                PartNumber = qo.Question.ExamPart.PartNumber,
                PassageGroupId = qo.Question.PassageGroupId,
                Content = qo.Question.Content,
                Options = opts.Select(o => new StudentOptionDto
                {
                    OptionId = o.OriginalOptionId,
                    DisplayKey = o.DisplayKey,
                    Content = o.Content
                }).ToList()
            };
        }).ToList();

        return new StartExamOutput
        {
            AttemptId = attempt.Id,
            ExamId = exam.Id,
            ExamTitle = exam.Title,
            DurationMinutes = exam.DurationMinutes,
            TotalQuestions = exam.TotalQuestions,
            MaxScore = exam.MaxScore,
            StartedAtUtc = attempt.StartedAt,
            RemainingSeconds = exam.DurationMinutes * 60,
            Passages = passages,
            Questions = questions
        };
    }

    public async Task SaveAnswerAsync(SaveAnswerInput input)
    {
        var userId = AbpSession.GetUserId();
        var attempt = await _attemptRepo.FirstOrDefaultAsync(a => a.Id == input.AttemptId && a.UserId == userId);
        if (attempt == null) throw new UserFriendlyException("Không tìm thấy lượt làm bài.");
        if (attempt.Status != AttemptStatus.InProgress)
        {
            throw new UserFriendlyException("Bài thi đã được nộp, không thể thay đổi đáp án.");
        }

        var existing = await _answerRepo.FirstOrDefaultAsync(x => x.ExamAttemptId == attempt.Id && x.QuestionId == input.QuestionId);
        if (input.SelectedOptionId == null)
        {
            if (existing != null)
            {
                await _answerRepo.DeleteAsync(existing);
            }
            return;
        }

        var qOrder = await _versionRepo.GetAll()
            .Where(v => v.Id == attempt.PublishedExamVersionId)
            .SelectMany(v => v.QuestionOrders)
            .FirstOrDefaultAsync(qo => qo.QuestionId == input.QuestionId);

        if (qOrder == null) throw new UserFriendlyException("Câu hỏi không thuộc đề thi này.");

        var opts = JsonSerializer.Deserialize<List<ShuffledOptionItem>>(qOrder.OptionOrderJson) ?? new();
        var chosen = opts.FirstOrDefault(o => o.OriginalOptionId == input.SelectedOptionId.Value);
        if (chosen == null) throw new UserFriendlyException("Đáp án không hợp lệ.");

        if (existing == null)
        {
            await _answerRepo.InsertAsync(new AttemptAnswer
            {
                ExamAttemptId = attempt.Id,
                QuestionId = input.QuestionId,
                SelectedOptionId = chosen.OriginalOptionId,
                SelectedDisplayKey = chosen.DisplayKey,
                IsCorrect = chosen.IsCorrect
            });
        }
        else
        {
            existing.SelectedOptionId = chosen.OriginalOptionId;
            existing.SelectedDisplayKey = chosen.DisplayKey;
            existing.IsCorrect = chosen.IsCorrect;
        }
    }

    public async Task<ExamResultDto> SubmitExamAsync(SubmitExamInput input)
    {
        var userId = AbpSession.GetUserId();
        var attempt = await _attemptRepo.GetAll()
            .Include(a => a.Exam)
            .Include(a => a.Answers)
            .FirstOrDefaultAsync(a => a.Id == input.AttemptId && a.UserId == userId);

        if (attempt == null) throw new UserFriendlyException("Không tìm thấy lượt làm bài.");
        if (attempt.Status != AttemptStatus.InProgress)
        {
            return await GetAttemptResultAsync(attempt.Id);
        }

        var version = await _versionRepo.GetAll().AsSplitQuery()
            .Include(v => v.QuestionOrders)
                .ThenInclude(qo => qo.Question)
                    .ThenInclude(q => q.ExamPart)
            .FirstOrDefaultAsync(v => v.Id == attempt.PublishedExamVersionId);

        var orderMap = version.QuestionOrders.ToDictionary(qo => qo.QuestionId);

        // Sync any answers passed in SubmitExamInput
        if (input.Answers != null && input.Answers.Any())
        {
            foreach (var item in input.Answers)
            {
                if (!orderMap.TryGetValue(item.QuestionId, out var qOrder)) continue;
                var existing = attempt.Answers.FirstOrDefault(a => a.QuestionId == item.QuestionId);

                if (item.SelectedOptionId == null)
                {
                    if (existing != null)
                    {
                        attempt.Answers.Remove(existing);
                        await _answerRepo.DeleteAsync(existing);
                    }
                    continue;
                }

                var opts = JsonSerializer.Deserialize<List<ShuffledOptionItem>>(qOrder.OptionOrderJson) ?? new();
                var chosen = opts.FirstOrDefault(o => o.OriginalOptionId == item.SelectedOptionId.Value);
                if (chosen == null) continue;

                if (existing == null)
                {
                    var ans = new AttemptAnswer
                    {
                        ExamAttemptId = attempt.Id,
                        QuestionId = item.QuestionId,
                        SelectedOptionId = chosen.OriginalOptionId,
                        SelectedDisplayKey = chosen.DisplayKey,
                        IsCorrect = chosen.IsCorrect
                    };
                    attempt.Answers.Add(ans);
                    await _answerRepo.InsertAsync(ans);
                }
                else
                {
                    existing.SelectedOptionId = chosen.OriginalOptionId;
                    existing.SelectedDisplayKey = chosen.DisplayKey;
                    existing.IsCorrect = chosen.IsCorrect;
                }
            }
            await CurrentUnitOfWork.SaveChangesAsync();
        }

        int total = version.QuestionOrders.Count;
        int correct = 0;
        int wrong = 0;
        int skipped = 0;

        foreach (var qo in version.QuestionOrders)
        {
            var ans = attempt.Answers.FirstOrDefault(a => a.QuestionId == qo.QuestionId);
            if (ans == null || ans.SelectedOptionId == null)
            {
                skipped++;
            }
            else if (ans.IsCorrect)
            {
                correct++;
            }
            else
            {
                wrong++;
            }
        }

        int maxAllowedSeconds = attempt.Exam.DurationMinutes * 60;
        int spent = input.TimeSpentSeconds > 0
            ? Math.Min(input.TimeSpentSeconds, maxAllowedSeconds)
            : (int)Math.Min((DateTime.UtcNow - attempt.StartedAt).TotalSeconds, maxAllowedSeconds);

        attempt.SubmittedAt = DateTime.UtcNow;
        attempt.TimeSpentSeconds = spent;
        attempt.Status = input.IsAutoSubmitted ? AttemptStatus.AutoSubmitted : AttemptStatus.Submitted;
        attempt.CorrectCount = correct;
        attempt.WrongCount = wrong;
        attempt.SkippedCount = skipped;
        attempt.Score = total > 0 ? (int)Math.Round(correct * (double)attempt.Exam.MaxScore / total) : 0;

        await CurrentUnitOfWork.SaveChangesAsync();
        return await GetAttemptResultAsync(attempt.Id);
    }

    public async Task<ExamResultDto> GetAttemptResultAsync(long attemptId)
    {
        var userId = AbpSession.GetUserId();
        var attempt = await _attemptRepo.GetAll()
            .Include(a => a.Exam)
            .Include(a => a.Answers)
            .FirstOrDefaultAsync(a => a.Id == attemptId && a.UserId == userId);

        if (attempt == null) throw new UserFriendlyException("Không tìm thấy kết quả bài thi.");

        var version = await _versionRepo.GetAll().AsSplitQuery()
            .Include(v => v.QuestionOrders)
                .ThenInclude(qo => qo.Question)
                    .ThenInclude(q => q.ExamPart)
            .FirstOrDefaultAsync(v => v.Id == attempt.PublishedExamVersionId);

        var details = version.QuestionOrders
            .OrderBy(qo => qo.DisplayOrder)
            .Select(qo =>
            {
                var opts = JsonSerializer.Deserialize<List<ShuffledOptionItem>>(qo.OptionOrderJson) ?? new();
                var correctOpt = opts.FirstOrDefault(o => o.IsCorrect);
                var ans = attempt.Answers.FirstOrDefault(a => a.QuestionId == qo.QuestionId);

                return new QuestionResultDetailDto
                {
                    QuestionId = qo.QuestionId,
                    DisplayQuestionNumber = qo.DisplayQuestionNumber,
                    PartNumber = qo.Question.ExamPart.PartNumber,
                    QuestionContent = qo.Question.Content,
                    SelectedDisplayKey = ans?.SelectedDisplayKey,
                    CorrectDisplayKey = correctOpt?.DisplayKey,
                    CorrectOptionContent = correctOpt?.Content,
                    IsCorrect = ans?.IsCorrect ?? false,
                    IsSkipped = ans == null || ans.SelectedOptionId == null,
                    Hint = qo.Question.Hint
                };
            })
            .ToList();

        return new ExamResultDto
        {
            AttemptId = attempt.Id,
            ExamId = attempt.ExamId,
            ExamTitle = attempt.Exam.Title,
            Status = attempt.Status,
            StartedAtUtc = attempt.StartedAt,
            SubmittedAtUtc = attempt.SubmittedAt,
            TimeSpentSeconds = attempt.TimeSpentSeconds,
            TotalQuestions = attempt.Exam.TotalQuestions,
            CorrectCount = attempt.CorrectCount,
            WrongCount = attempt.WrongCount,
            SkippedCount = attempt.SkippedCount,
            Score = attempt.Score,
            MaxScore = attempt.Exam.MaxScore,
            Details = details
        };
    }

    public async Task<List<MyAttemptSummaryDto>> GetMyAttemptsAsync()
    {
        var userId = AbpSession.GetUserId();
        return await _attemptRepo.GetAll()
            .Include(a => a.Exam)
            .Where(a => a.UserId == userId && a.Status != AttemptStatus.InProgress)
            .OrderByDescending(a => a.SubmittedAt)
            .Select(a => new MyAttemptSummaryDto
            {
                AttemptId = a.Id,
                ExamId = a.ExamId,
                ExamTitle = a.Exam.Title,
                StartedAtUtc = a.StartedAt,
                SubmittedAtUtc = a.SubmittedAt,
                Status = a.Status,
                CorrectCount = a.CorrectCount,
                TotalQuestions = a.Exam.TotalQuestions,
                Score = a.Score,
                MaxScore = a.Exam.MaxScore
            })
            .ToListAsync();
    }
}
