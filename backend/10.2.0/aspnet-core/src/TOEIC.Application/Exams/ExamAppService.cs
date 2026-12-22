using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text.Json;
using System.Threading.Tasks;
using Abp.Application.Services;
using Abp.Authorization;
using Abp.Domain.Repositories;
using Abp.UI;
using Microsoft.EntityFrameworkCore;
using TOEIC.Authorization;
using TOEIC.Exams.Dto;

namespace TOEIC.Exams;

public class ShuffledOptionItem
{
    public string DisplayKey { get; set; }
    public long OriginalOptionId { get; set; }
    public string OriginalKey { get; set; }
    public string Content { get; set; }
    public bool IsCorrect { get; set; }
}

[AbpAuthorize(PermissionNames.Pages_Exams)]
public class ExamAppService : ApplicationService
{
    private readonly IRepository<Exam, long> _examRepo;
    private readonly IRepository<ExamPart, long> _partRepo;
    private readonly IRepository<PassageGroup, long> _passageRepo;
    private readonly IRepository<Question, long> _questionRepo;
    private readonly IRepository<QuestionOption, long> _optionRepo;
    private readonly IRepository<PublishedExamVersion, long> _publishedVersionRepo;
    private readonly IRepository<ExamAttempt, long> _attemptRepo;

    public ExamAppService(
        IRepository<Exam, long> examRepo,
        IRepository<ExamPart, long> partRepo,
        IRepository<PassageGroup, long> passageRepo,
        IRepository<Question, long> questionRepo,
        IRepository<QuestionOption, long> optionRepo,
        IRepository<PublishedExamVersion, long> publishedVersionRepo,
        IRepository<ExamAttempt, long> attemptRepo)
    {
        _examRepo = examRepo;
        _partRepo = partRepo;
        _passageRepo = passageRepo;
        _questionRepo = questionRepo;
        _optionRepo = optionRepo;
        _publishedVersionRepo = publishedVersionRepo;
        _attemptRepo = attemptRepo;
    }

    public async Task<List<ExamListDto>> GetAllAsync()
    {
        var exams = await _examRepo.GetAll()
            .OrderByDescending(e => e.CreationTime)
            .ToListAsync();

        var attemptCounts = await _attemptRepo.GetAll()
            .GroupBy(a => a.ExamId)
            .Select(g => new { ExamId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.ExamId, x => x.Count);

        return exams.Select(e => new ExamListDto
        {
            Id = e.Id,
            Title = e.Title,
            Description = e.Description,
            DurationMinutes = e.DurationMinutes,
            TotalQuestions = e.TotalQuestions,
            MaxScore = e.MaxScore,
            Status = e.Status,
            PublishedAt = e.PublishedAt,
            CreationTime = e.CreationTime,
            SourceFileName = e.SourceFileName,
            AttemptCount = attemptCounts.GetValueOrDefault(e.Id, 0)
        }).ToList();
    }

    public async Task<ExamDetailDto> GetDetailAsync(long id)
    {
        var exam = await _examRepo.GetAll().AsSplitQuery()
            .Include(e => e.Parts)
                .ThenInclude(p => p.PassageGroups)
                    .ThenInclude(pg => pg.Questions)
                        .ThenInclude(q => q.Options)
            .Include(e => e.Parts)
                .ThenInclude(p => p.Questions)
                    .ThenInclude(q => q.Options)
            .FirstOrDefaultAsync(e => e.Id == id);

        if (exam == null)
        {
            throw new UserFriendlyException("Không tìm thấy đề thi.");
        }

        return new ExamDetailDto
        {
            Id = exam.Id,
            Title = exam.Title,
            Description = exam.Description,
            DurationMinutes = exam.DurationMinutes,
            TotalQuestions = exam.TotalQuestions,
            MaxScore = exam.MaxScore,
            Status = exam.Status,
            PublishedAt = exam.PublishedAt,
            SourceFileName = exam.SourceFileName,
            Parts = exam.Parts.OrderBy(p => p.PartNumber).Select(p => new ExamPartDto
            {
                Id = p.Id,
                PartNumber = p.PartNumber,
                Title = p.Title,
                Directions = p.Directions,
                PassageGroups = p.PassageGroups.OrderBy(pg => pg.GroupOrder).Select(pg => new PassageGroupDto
                {
                    Id = pg.Id,
                    GroupOrder = pg.GroupOrder,
                    Title = pg.Title,
                    ContentText = pg.ContentText,
                    ImageUrls = string.IsNullOrEmpty(pg.ImageUrlsJson)
                        ? new List<string>()
                        : JsonSerializer.Deserialize<List<string>>(pg.ImageUrlsJson) ?? new List<string>(),
                    Questions = pg.Questions.OrderBy(q => q.QuestionNumber).Select(MapQuestion).ToList()
                }).ToList(),
                StandaloneQuestions = p.Questions
                    .Where(q => q.PassageGroupId == null)
                    .OrderBy(q => q.QuestionNumber)
                    .Select(MapQuestion)
                    .ToList()
            }).ToList()
        };
    }

    private static QuestionDto MapQuestion(Question q) => new()
    {
        Id = q.Id,
        QuestionNumber = q.QuestionNumber,
        PartNumber = q.ExamPart?.PartNumber ?? 0,
        Content = q.Content,
        CorrectOptionKey = q.CorrectOptionKey,
        Hint = q.Hint,
        AllowShuffleQuestion = q.AllowShuffleQuestion,
        AllowShuffleAnswer = q.AllowShuffleAnswer,
        Options = q.Options.OrderBy(o => o.OptionKey).Select(o => new QuestionOptionDto
        {
            Id = o.Id,
            OptionKey = o.OptionKey,
            Content = o.Content,
            IsCorrect = o.IsCorrect
        }).ToList()
    };

    [AbpAuthorize(PermissionNames.Pages_Exams_Import)]
    public async Task<ImportExamResultDto> ImportFromDocxBytesAsync(ImportDocxBytesInput input)
    {
        var fileBytes = input?.FileBytes;
        var fileName = input?.FileName;
        var title = input?.Title;
        var description = input?.Description;
        var durationMinutes = input?.DurationMinutes ?? 75;
        var maxScore = input?.MaxScore ?? 100;
        if (fileBytes == null || fileBytes.Length == 0)
        {
            return new ImportExamResultDto
            {
                Success = false,
                Message = "File tải lên trống.",
                Errors = new List<ImportValidationErrorDto>
                {
                    new() { Location = "File", ErrorType = "EmptyFile", Message = "Vui lòng chọn file .docx hợp lệ.", Suggestion = "Chọn file Word (.docx) chứa đề thi đã gắn tag." }
                }
            };
        }

        var imageFolderKey = Guid.NewGuid().ToString("N");
        ParsedExamData parsed;
        using (var ms = new MemoryStream(fileBytes))
        {
            parsed = WordExamParser.ParseAndValidate(ms, imageFolderKey);
        }

        if (parsed.Errors.Any())
        {
            // Abort completely - nothing saved to DB or disk
            return new ImportExamResultDto
            {
                Success = false,
                Message = $"Phát hiện {parsed.Errors.Count} lỗi định dạng. Toàn bộ dữ liệu đã được hủy bỏ, chưa lưu vào CSDL.",
                Errors = parsed.Errors
            };
        }

        // Save extracted images to shared disk folder
        if (parsed.ExtractedImages.Any())
        {
            var folderPath = Path.Combine(ExamStoragePaths.GetPassageImagesRoot(), imageFolderKey);
            Directory.CreateDirectory(folderPath);
            foreach (var (relFile, bytes) in parsed.ExtractedImages)
            {
                await File.WriteAllBytesAsync(Path.Combine(folderPath, relFile), bytes);
            }
        }

        var exam = new Exam
        {
            Title = string.IsNullOrWhiteSpace(title) ? Path.GetFileNameWithoutExtension(fileName) : title.Trim(),
            Description = description?.Trim(),
            DurationMinutes = durationMinutes > 0 ? durationMinutes : 75,
            TotalQuestions = 100,
            MaxScore = maxScore > 0 ? maxScore : 100,
            Status = ExamStatus.Draft,
            SourceFileName = fileName
        };

        await _examRepo.InsertAsync(exam);
        await CurrentUnitOfWork.SaveChangesAsync();

        foreach (var p in parsed.Parts.OrderBy(x => x.PartNumber))
        {
            var part = new ExamPart
            {
                ExamId = exam.Id,
                PartNumber = p.PartNumber,
                Title = p.Title,
                Directions = GetDefaultDirections(p.PartNumber)
            };
            await _partRepo.InsertAsync(part);
            await CurrentUnitOfWork.SaveChangesAsync();

            foreach (var q in p.StandaloneQuestions)
            {
                await InsertQuestionAsync(exam.Id, part.Id, null, q);
            }

            foreach (var pg in p.Passages)
            {
                var passage = new PassageGroup
                {
                    ExamPartId = part.Id,
                    GroupOrder = pg.GroupOrder,
                    Title = pg.Title,
                    ContentText = pg.ContentText,
                    ImageUrlsJson = JsonSerializer.Serialize(pg.ImageUrls)
                };
                await _passageRepo.InsertAsync(passage);
                await CurrentUnitOfWork.SaveChangesAsync();

                foreach (var q in pg.Questions)
                {
                    await InsertQuestionAsync(exam.Id, part.Id, passage.Id, q);
                }
            }
        }

        await CurrentUnitOfWork.SaveChangesAsync();

        return new ImportExamResultDto
        {
            Success = true,
            ExamId = exam.Id,
            Message = "Import đề thi thành công (100 câu hỏi hợp lệ)."
        };
    }

    private async Task InsertQuestionAsync(long examId, long partId, long? passageId, ParsedQuestion q)
    {
        var question = new Question
        {
            ExamId = examId,
            ExamPartId = partId,
            PassageGroupId = passageId,
            QuestionNumber = q.QuestionNumber,
            Content = q.Content,
            CorrectOptionKey = q.CorrectOptionKey,
            Hint = q.Hint,
            AllowShuffleQuestion = q.AllowShuffleQuestion,
            AllowShuffleAnswer = q.AllowShuffleAnswer
        };
        await _questionRepo.InsertAsync(question);
        await CurrentUnitOfWork.SaveChangesAsync();

        foreach (var letter in new[] { "A", "B", "C", "D" })
        {
            await _optionRepo.InsertAsync(new QuestionOption
            {
                QuestionId = question.Id,
                OptionKey = letter,
                Content = q.Options[letter],
                IsCorrect = letter == q.CorrectOptionKey
            });
        }
    }

    [AbpAuthorize(PermissionNames.Pages_Exams_Edit)]
    public async Task UpdateExamMetaAsync(UpdateExamMetaInput input)
    {
        var exam = await _examRepo.GetAsync(input.Id);
        EnsureDraft(exam);
        exam.Title = input.Title?.Trim();
        exam.Description = input.Description?.Trim();
        if (input.DurationMinutes > 0) exam.DurationMinutes = input.DurationMinutes;
        if (input.MaxScore > 0) exam.MaxScore = input.MaxScore;
    }

    [AbpAuthorize(PermissionNames.Pages_Exams_Edit)]
    public async Task UpdatePassageGroupAsync(UpdatePassageGroupInput input)
    {
        var pg = await _passageRepo.GetAll()
            .Include(x => x.ExamPart)
            .ThenInclude(p => p.Exam)
            .FirstOrDefaultAsync(x => x.Id == input.Id);
        if (pg == null) throw new UserFriendlyException("Không tìm thấy bài đọc.");
        EnsureDraft(pg.ExamPart.Exam);
        pg.Title = input.Title?.Trim();
        pg.ContentText = input.ContentText;
    }

    [AbpAuthorize(PermissionNames.Pages_Exams_Edit)]
    public async Task UpdateQuestionAsync(UpdateQuestionInput input)
    {
        var q = await _questionRepo.GetAll()
            .Include(x => x.Exam)
            .Include(x => x.Options)
            .FirstOrDefaultAsync(x => x.Id == input.Id);
        if (q == null) throw new UserFriendlyException("Không tìm thấy câu hỏi.");
        EnsureDraft(q.Exam);

        var validKey = input.CorrectOptionKey?.ToUpperInvariant();
        if (!new[] { "A", "B", "C", "D" }.Contains(validKey))
        {
            throw new UserFriendlyException("Đáp án đúng phải là A, B, C hoặc D.");
        }

        q.Content = input.Content;
        q.CorrectOptionKey = validKey;
        q.Hint = input.Hint;
        q.AllowShuffleQuestion = input.AllowShuffleQuestion;
        q.AllowShuffleAnswer = input.AllowShuffleAnswer;

        foreach (var optIn in input.Options)
        {
            var opt = q.Options.FirstOrDefault(o => o.Id == optIn.Id || o.OptionKey == optIn.OptionKey);
            if (opt != null)
            {
                opt.Content = optIn.Content?.Trim();
                opt.IsCorrect = opt.OptionKey == validKey;
            }
        }
    }

    [AbpAuthorize(PermissionNames.Pages_Exams_Edit)]
    public async Task DeleteAsync(long id)
    {
        var exam = await _examRepo.GetAsync(id);
        EnsureDraft(exam);
        await _examRepo.DeleteAsync(exam);
    }

    [AbpAuthorize(PermissionNames.Pages_Exams_Publish)]
    public async Task PublishAsync(long id)
    {
        var exam = await _examRepo.GetAll().AsSplitQuery()
            .Include(e => e.Parts)
                .ThenInclude(p => p.PassageGroups)
                    .ThenInclude(pg => pg.Questions)
                        .ThenInclude(q => q.Options)
            .Include(e => e.Parts)
                .ThenInclude(p => p.Questions)
                    .ThenInclude(q => q.Options)
            .FirstOrDefaultAsync(e => e.Id == id);

        if (exam == null) throw new UserFriendlyException("Không tìm thấy đề thi.");
        if (exam.Status == ExamStatus.Published)
        {
            throw new UserFriendlyException("Đề thi này đã được xuất bản trước đó.");
        }

        var allQuestions = exam.Parts.SelectMany(p => p.Questions).ToList();
        if (allQuestions.Count != 100)
        {
            throw new UserFriendlyException($"Đề thi phải có đủ 100 câu hỏi trước khi xuất bản (hiện có {allQuestions.Count}).");
        }

        // Deactivate any previous versions
        var prevVersions = await _publishedVersionRepo.GetAllListAsync(v => v.ExamId == exam.Id && v.IsActive);
        foreach (var pv in prevVersions) pv.IsActive = false;

        var versionNumber = (await _publishedVersionRepo.CountAsync(v => v.ExamId == exam.Id)) + 1;
        var version = new PublishedExamVersion
        {
            ExamId = exam.Id,
            VersionNumber = versionNumber,
            PublishedAt = DateTime.UtcNow,
            IsActive = true
        };

        // 1. Part 5: Shuffle questions where AllowShuffleQuestion == true
        var part5Questions = exam.Parts
            .First(p => p.PartNumber == 5)
            .Questions
            .OrderBy(q => q.QuestionNumber)
            .ToList();

        var orderedPart5 = ShuffleEligibleQuestions(part5Questions);

        // 2. Part 6 & Part 7: Keep exact order of PassageGroups and Questions
        var part6Questions = exam.Parts
            .First(p => p.PartNumber == 6)
            .PassageGroups
            .OrderBy(pg => pg.GroupOrder)
            .SelectMany(pg => pg.Questions.OrderBy(q => q.QuestionNumber))
            .ToList();

        var part7Questions = exam.Parts
            .First(p => p.PartNumber == 7)
            .PassageGroups
            .OrderBy(pg => pg.GroupOrder)
            .SelectMany(pg => pg.Questions.OrderBy(q => q.QuestionNumber))
            .ToList();

        var finalOrdered = new List<Question>();
        finalOrdered.AddRange(orderedPart5);
        finalOrdered.AddRange(part6Questions);
        finalOrdered.AddRange(part7Questions);

        int displayIdx = 1;
        int displayNum = 101;
        foreach (var q in finalOrdered)
        {
            var opts = q.Options.OrderBy(o => o.OptionKey).ToList();
            if (q.AllowShuffleAnswer)
            {
                FisherYatesShuffle(opts);
            }

            var letters = new[] { "A", "B", "C", "D" };
            var shuffledOpts = opts.Select((o, idx) => new ShuffledOptionItem
            {
                DisplayKey = letters[idx],
                OriginalOptionId = o.Id,
                OriginalKey = o.OptionKey,
                Content = o.Content,
                IsCorrect = o.IsCorrect
            }).ToList();

            version.QuestionOrders.Add(new PublishedQuestionOrder
            {
                QuestionId = q.Id,
                DisplayOrder = displayIdx++,
                DisplayQuestionNumber = displayNum++,
                OptionOrderJson = JsonSerializer.Serialize(shuffledOpts)
            });
        }

        await _publishedVersionRepo.InsertAsync(version);
        exam.Status = ExamStatus.Published;
        exam.PublishedAt = DateTime.UtcNow;
        await CurrentUnitOfWork.SaveChangesAsync();
    }

    private static List<Question> ShuffleEligibleQuestions(List<Question> questions)
    {
        var result = new List<Question>(questions);
        var swappableIndices = new List<int>();
        var swappableItems = new List<Question>();

        for (int i = 0; i < result.Count; i++)
        {
            if (result[i].AllowShuffleQuestion)
            {
                swappableIndices.Add(i);
                swappableItems.Add(result[i]);
            }
        }

        FisherYatesShuffle(swappableItems);
        for (int i = 0; i < swappableIndices.Count; i++)
        {
            result[swappableIndices[i]] = swappableItems[i];
        }

        return result;
    }

    private static void FisherYatesShuffle<T>(IList<T> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = RandomNumberGenerator.GetInt32(i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }

    private static void EnsureDraft(Exam exam)
    {
        if (exam.Status == ExamStatus.Published)
        {
            throw new UserFriendlyException("Đề thi đã xuất bản, không thể chỉnh sửa hoặc xóa.");
        }
    }

    private static string GetDefaultDirections(int partNumber) => partNumber switch
    {
        5 => "Directions: A word or phrase is missing in each of the sentences below. Four answer choices are given below each sentence. Select the best answer to complete the sentence.",
        6 => "Directions: Read the texts that follow. A word, phrase, or sentence is missing in parts of each text. Four answer choices for each question are given below the text. Select the best answer to complete the text.",
        7 => "Directions: In this part you will read a selection of texts, such as magazine and newspaper articles, e-mails, and instant messages. Each text or set of texts is followed by several questions. Select the best answer for each question.",
        _ => string.Empty
    };
}
