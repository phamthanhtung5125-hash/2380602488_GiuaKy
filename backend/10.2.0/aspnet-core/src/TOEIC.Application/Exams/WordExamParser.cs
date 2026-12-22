using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using DocumentFormat.OpenXml.Drawing;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using TOEIC.Exams.Dto;

namespace TOEIC.Exams;

public class ParsedExamData
{
    public List<ParsedPart> Parts { get; set; } = new();
    public List<ImportValidationErrorDto> Errors { get; set; } = new();
    public List<(string RelativePath, byte[] Bytes)> ExtractedImages { get; set; } = new();
}

public class ParsedPart
{
    public int PartNumber { get; set; }
    public string Title { get; set; }
    public List<ParsedPassage> Passages { get; set; } = new();
    public List<ParsedQuestion> StandaloneQuestions { get; set; } = new();
}

public class ParsedPassage
{
    public int GroupOrder { get; set; }
    public string Title { get; set; }
    public string ContentText { get; set; }
    public List<string> ImageUrls { get; set; } = new();
    public List<ParsedQuestion> Questions { get; set; } = new();
}

public class ParsedQuestion
{
    public int QuestionNumber { get; set; }
    public int PartNumber { get; set; }
    public string Content { get; set; }
    public Dictionary<string, string> Options { get; set; } = new();
    public string CorrectOptionKey { get; set; }
    public string Hint { get; set; }
    public bool AllowShuffleQuestion { get; set; }
    public bool AllowShuffleAnswer { get; set; }
    public int ParagraphIndex { get; set; }
}

public static class WordExamParser
{
    private const string StudentPrefix = "2380602488_";

    private static readonly Regex PartRegex = new(@"^\[2380602488_PART(5|6|7)\]\s*(.*)$", RegexOptions.Compiled);
    private static readonly Regex ShuffleQRegex = new(@"^\[2380602488_SHUFFLE_Q:(true|false)\]$", RegexOptions.Compiled | RegexOptions.IgnoreCase);
    private static readonly Regex ShuffleARegex = new(@"^\[2380602488_SHUFFLE_A:(true|false)\]$", RegexOptions.Compiled | RegexOptions.IgnoreCase);
    private static readonly Regex PassageStartRegex = new(@"^\[2380602488_PASSAGE\]\s*(.*)$", RegexOptions.Compiled);
    private static readonly Regex PassageEndRegex = new(@"^\[2380602488_END_PASSAGE\]$", RegexOptions.Compiled);
    private static readonly Regex QuestionRegex = new(@"^\[2380602488_Q(\d+)\]\s*(.*)$", RegexOptions.Compiled);
    private static readonly Regex OptionRegex = new(@"^\[2380602488_A(\d+)_([A-D])\]\s*(.*)$", RegexOptions.Compiled);
    private static readonly Regex KeyRegex = new(@"^\[2380602488_KEY(\d+):([A-Da-d])\]$", RegexOptions.Compiled);
    private static readonly Regex HintRegex = new(@"^\[2380602488_HINT(\d+)\]\s*(.*)$", RegexOptions.Compiled);
    private static readonly Regex AnyTagPrefixRegex = new(@"^\[([^\]]+)\]", RegexOptions.Compiled);

    public static ParsedExamData ParseAndValidate(Stream docxStream, string imageFolderKey)
    {
        var result = new ParsedExamData();

        WordprocessingDocument wordDoc;
        try
        {
            wordDoc = WordprocessingDocument.Open(docxStream, false);
        }
        catch (Exception ex)
        {
            result.Errors.Add(new ImportValidationErrorDto
            {
                Location = "File .docx",
                ErrorType = "InvalidFile",
                Message = $"Không thể mở file Word (.docx): {ex.Message}",
                Suggestion = "Đảm bảo file đúng định dạng .docx (Microsoft Word 2007+)."
            });
            return result;
        }

        using (wordDoc)
        {
            var mainPart = wordDoc.MainDocumentPart;
            var body = mainPart?.Document?.Body;
            if (body == null)
            {
                result.Errors.Add(new ImportValidationErrorDto
                {
                    Location = "Document Body",
                    ErrorType = "EmptyDocument",
                    Message = "File Word không có nội dung.",
                    Suggestion = "Kiểm tra lại file đề thi."
                });
                return result;
            }

            var paragraphs = body.Elements<DocumentFormat.OpenXml.Wordprocessing.Paragraph>().ToList();
            ParsedPart currentPart = null;
            ParsedPassage currentPassage = null;
            bool insidePassage = false;
            var passageLines = new StringBuilder();
            ParsedQuestion currentQuestion = null;

            bool partShuffleQ = false;
            bool partShuffleA = true;
            var allQuestions = new List<ParsedQuestion>();
            int imgCounter = 0;

            for (int i = 0; i < paragraphs.Count; i++)
            {
                var para = paragraphs[i];
                var text = (para.InnerText ?? string.Empty).Trim();
                int lineNo = i + 1;

                // Extract embedded images inside this paragraph
                var blips = para.Descendants<Blip>().ToList();
                foreach (var blip in blips)
                {
                    var embedId = blip.Embed?.Value;
                    if (string.IsNullOrEmpty(embedId)) continue;
                    var imgPart = mainPart.GetPartById(embedId) as ImagePart;
                    if (imgPart == null) continue;

                    imgCounter++;
                    var ext = GetExtensionFromContentType(imgPart.ContentType);
                    var fileName = $"passage_{imgCounter}{ext}";
                    using var imgStream = imgPart.GetStream();
                    using var ms = new MemoryStream();
                    imgStream.CopyTo(ms);
                    var relUrl = $"/api/PassageImages/{imageFolderKey}/{fileName}";
                    result.ExtractedImages.Add((fileName, ms.ToArray()));

                    if (insidePassage && currentPassage != null)
                    {
                        currentPassage.ImageUrls.Add(relUrl);
                    }
                    else
                    {
                        result.Errors.Add(new ImportValidationErrorDto
                        {
                            Location = $"Đoạn #{lineNo}",
                            ErrorType = "ImageOutsidePassage",
                            Message = "Phát hiện hình ảnh nằm ngoài khối [2380602488_PASSAGE]...[2380602488_END_PASSAGE].",
                            Suggestion = "Đưa hình ảnh vào bên trong khối PASSAGE của Part 6 hoặc Part 7."
                        });
                    }
                }

                if (string.IsNullOrWhiteSpace(text))
                {
                    if (insidePassage && passageLines.Length > 0)
                    {
                        passageLines.AppendLine();
                    }
                    continue;
                }

                // Check unknown/malformed tag prefix
                var anyTag = AnyTagPrefixRegex.Match(text);
                if (anyTag.Success && !anyTag.Groups[1].Value.StartsWith(StudentPrefix, StringComparison.Ordinal))
                {
                    // Ignore standard passage placeholders like [1], [2], [131] inside passage text
                    if (!insidePassage)
                    {
                        result.Errors.Add(new ImportValidationErrorDto
                        {
                            Location = $"Đoạn #{lineNo}",
                            ErrorType = "InvalidTagPrefix",
                            Message = $"Tag '[{anyTag.Groups[1].Value}]' không bắt đầu bằng mã sinh viên '{StudentPrefix}'.",
                            Suggestion = $"Đổi sang định dạng [{StudentPrefix}TÊNTAG]."
                        });
                        continue;
                    }
                }

                // 1. PART tag
                var mPart = PartRegex.Match(text);
                if (mPart.Success)
                {
                    if (insidePassage)
                    {
                        result.Errors.Add(new ImportValidationErrorDto
                        {
                            Location = $"Đoạn #{lineNo}",
                            ErrorType = "UnclosedPassage",
                            Message = "Chưa đóng thẻ [2380602488_END_PASSAGE] trước khi sang Part mới.",
                            Suggestion = "Thêm [2380602488_END_PASSAGE] trước thẻ PART."
                        });
                        insidePassage = false;
                    }

                    int partNum = int.Parse(mPart.Groups[1].Value);
                    if (result.Parts.Any(p => p.PartNumber == partNum))
                    {
                        result.Errors.Add(new ImportValidationErrorDto
                        {
                            Location = $"Đoạn #{lineNo}",
                            ErrorType = "DuplicatePart",
                            Message = $"Thẻ [2380602488_PART{partNum}] bị lặp lại.",
                            Suggestion = $"Chỉ khai báo mỗi Part một lần."
                        });
                    }

                    currentPart = new ParsedPart
                    {
                        PartNumber = partNum,
                        Title = $"Part {partNum}"
                    };
                    result.Parts.Add(currentPart);
                    currentPassage = null;
                    currentQuestion = null;
                    partShuffleQ = partNum == 5;
                    partShuffleA = true;
                    continue;
                }

                // 2. SHUFFLE_Q
                var mShufQ = ShuffleQRegex.Match(text);
                if (mShufQ.Success)
                {
                    bool val = bool.Parse(mShufQ.Groups[1].Value);
                    if (currentQuestion != null)
                        currentQuestion.AllowShuffleQuestion = val;
                    else
                        partShuffleQ = val;
                    continue;
                }

                // 3. SHUFFLE_A
                var mShufA = ShuffleARegex.Match(text);
                if (mShufA.Success)
                {
                    bool val = bool.Parse(mShufA.Groups[1].Value);
                    if (currentQuestion != null)
                        currentQuestion.AllowShuffleAnswer = val;
                    else
                        partShuffleA = val;
                    continue;
                }

                // 4. PASSAGE start
                var mPassStart = PassageStartRegex.Match(text);
                if (mPassStart.Success)
                {
                    if (currentPart == null || currentPart.PartNumber == 5)
                    {
                        result.Errors.Add(new ImportValidationErrorDto
                        {
                            Location = $"Đoạn #{lineNo}",
                            ErrorType = "PassageInWrongPart",
                            Message = "Thẻ [2380602488_PASSAGE] chỉ được phép dùng trong Part 6 hoặc Part 7.",
                            Suggestion = "Đặt PASSAGE sau [2380602488_PART6] hoặc [2380602488_PART7]."
                        });
                        continue;
                    }

                    if (insidePassage)
                    {
                        result.Errors.Add(new ImportValidationErrorDto
                        {
                            Location = $"Đoạn #{lineNo}",
                            ErrorType = "UnclosedPassage",
                            Message = "Phát hiện [2380602488_PASSAGE] mới khi chưa có [2380602488_END_PASSAGE].",
                            Suggestion = "Thêm [2380602488_END_PASSAGE] để kết thúc đoạn đọc trước đó."
                        });
                    }

                    insidePassage = true;
                    passageLines.Clear();
                    currentPassage = new ParsedPassage
                    {
                        GroupOrder = currentPart.Passages.Count + 1,
                        Title = mPassStart.Groups[1].Value.Trim()
                    };
                    currentPart.Passages.Add(currentPassage);
                    currentQuestion = null;
                    continue;
                }

                // 5. PASSAGE end
                if (PassageEndRegex.IsMatch(text))
                {
                    if (!insidePassage || currentPassage == null)
                    {
                        result.Errors.Add(new ImportValidationErrorDto
                        {
                            Location = $"Đoạn #{lineNo}",
                            ErrorType = "UnexpectedEndPassage",
                            Message = "Gặp [2380602488_END_PASSAGE] nhưng không có [2380602488_PASSAGE] mở trước đó.",
                            Suggestion = "Kiểm tra lại cặp thẻ PASSAGE / END_PASSAGE."
                        });
                    }
                    else
                    {
                        currentPassage.ContentText = passageLines.ToString().Trim();
                        if (string.IsNullOrWhiteSpace(currentPassage.ContentText) && !currentPassage.ImageUrls.Any())
                        {
                            result.Errors.Add(new ImportValidationErrorDto
                            {
                                Location = $"Đoạn #{lineNo}",
                                ErrorType = "EmptyPassage",
                                Message = $"Bài đọc '{currentPassage.Title}' không có nội dung văn bản hoặc hình ảnh.",
                                Suggestion = "Bổ sung nội dung bài đọc hoặc hình ảnh vào trong khối PASSAGE."
                            });
                        }
                    }
                    insidePassage = false;
                    continue;
                }

                if (insidePassage)
                {
                    passageLines.AppendLine(text);
                    continue;
                }

                // 6. QUESTION
                var mQ = QuestionRegex.Match(text);
                if (mQ.Success)
                {
                    if (currentPart == null)
                    {
                        result.Errors.Add(new ImportValidationErrorDto
                        {
                            Location = $"Đoạn #{lineNo}",
                            ErrorType = "QuestionOutsidePart",
                            Message = $"Câu hỏi {mQ.Groups[1].Value} nằm ngoài thẻ PART.",
                            Suggestion = "Đặt [2380602488_PART5/6/7] trước danh sách câu hỏi."
                        });
                        continue;
                    }

                    int qNum = int.Parse(mQ.Groups[1].Value);
                    string qContent = mQ.Groups[2].Value.Trim();

                    if ((currentPart.PartNumber == 6 || currentPart.PartNumber == 7) && currentPassage == null)
                    {
                        result.Errors.Add(new ImportValidationErrorDto
                        {
                            Location = $"Câu {qNum} (Đoạn #{lineNo})",
                            ErrorType = "MissingPassage",
                            Message = $"Câu {qNum} thuộc Part {currentPart.PartNumber} nhưng không có bài đọc [2380602488_PASSAGE] phía trước.",
                            Suggestion = "Thêm khối [2380602488_PASSAGE]...[2380602488_END_PASSAGE] trước câu hỏi."
                        });
                    }

                    currentQuestion = new ParsedQuestion
                    {
                        QuestionNumber = qNum,
                        PartNumber = currentPart.PartNumber,
                        Content = qContent,
                        AllowShuffleQuestion = currentPart.PartNumber == 5 && partShuffleQ,
                        AllowShuffleAnswer = partShuffleA,
                        ParagraphIndex = lineNo
                    };

                    allQuestions.Add(currentQuestion);
                    if (currentPart.PartNumber == 5)
                        currentPart.StandaloneQuestions.Add(currentQuestion);
                    else if (currentPassage != null)
                        currentPassage.Questions.Add(currentQuestion);

                    continue;
                }

                // 7. OPTION
                var mOpt = OptionRegex.Match(text);
                if (mOpt.Success)
                {
                    int qNum = int.Parse(mOpt.Groups[1].Value);
                    string letter = mOpt.Groups[2].Value.ToUpperInvariant();
                    string optContent = mOpt.Groups[3].Value.Trim();

                    if (currentQuestion == null || currentQuestion.QuestionNumber != qNum)
                    {
                        result.Errors.Add(new ImportValidationErrorDto
                        {
                            Location = $"Đoạn #{lineNo}",
                            ErrorType = "OrphanOption",
                            Message = $"Đáp án {letter} của câu {qNum} không khớp với câu hỏi hiện tại.",
                            Suggestion = $"Đảm bảo đặt [2380602488_Q{qNum}] trước đáp án."
                        });
                        continue;
                    }

                    if (string.IsNullOrWhiteSpace(optContent))
                    {
                        result.Errors.Add(new ImportValidationErrorDto
                        {
                            Location = $"Câu {qNum} - Đáp án {letter}",
                            ErrorType = "EmptyOption",
                            Message = $"Nội dung đáp án {letter} của câu {qNum} đang bị trống.",
                            Suggestion = "Điền đầy đủ nội dung cho đáp án."
                        });
                    }
                    else if (currentQuestion.Options.ContainsKey(letter))
                    {
                        result.Errors.Add(new ImportValidationErrorDto
                        {
                            Location = $"Câu {qNum} - Đáp án {letter}",
                            ErrorType = "DuplicateOption",
                            Message = $"Đáp án {letter} của câu {qNum} bị khai báo trùng.",
                            Suggestion = "Mỗi câu chỉ có 1 đáp án A, B, C, D."
                        });
                    }
                    else
                    {
                        currentQuestion.Options[letter] = optContent;
                    }
                    continue;
                }

                // 8. KEY
                var mKey = KeyRegex.Match(text);
                if (mKey.Success)
                {
                    int qNum = int.Parse(mKey.Groups[1].Value);
                    string key = mKey.Groups[2].Value.ToUpperInvariant();
                    if (currentQuestion == null || currentQuestion.QuestionNumber != qNum)
                    {
                        result.Errors.Add(new ImportValidationErrorDto
                        {
                            Location = $"Đoạn #{lineNo}",
                            ErrorType = "OrphanKey",
                            Message = $"Đáp án đúng KEY{qNum} không khớp với câu hỏi hiện tại.",
                            Suggestion = $"Đặt [2380602488_KEY{qNum}:X] ngay sau 4 đáp án của câu {qNum}."
                        });
                    }
                    else
                    {
                        currentQuestion.CorrectOptionKey = key;
                    }
                    continue;
                }

                // 9. HINT
                var mHint = HintRegex.Match(text);
                if (mHint.Success)
                {
                    int qNum = int.Parse(mHint.Groups[1].Value);
                    string hint = mHint.Groups[2].Value.Trim();
                    if (currentQuestion == null || currentQuestion.QuestionNumber != qNum)
                    {
                        result.Errors.Add(new ImportValidationErrorDto
                        {
                            Location = $"Đoạn #{lineNo}",
                            ErrorType = "OrphanHint",
                            Message = $"Gợi ý HINT{qNum} không khớp với câu hỏi hiện tại.",
                            Suggestion = $"Đặt [2380602488_HINT{qNum}] ngay sau KEY{qNum}."
                        });
                    }
                    else
                    {
                        currentQuestion.Hint = hint;
                    }
                    continue;
                }
            }

            if (insidePassage)
            {
                result.Errors.Add(new ImportValidationErrorDto
                {
                    Location = "Cuối tài liệu",
                    ErrorType = "UnclosedPassage",
                    Message = "Thiếu thẻ đóng [2380602488_END_PASSAGE] ở cuối bài đọc cuối cùng.",
                    Suggestion = "Thêm [2380602488_END_PASSAGE] sau nội dung bài đọc."
                });
            }

            ValidateExamCompleteness(result, allQuestions);
        }

        return result;
    }

    private static void ValidateExamCompleteness(ParsedExamData result, List<ParsedQuestion> allQuestions)
    {
        foreach (int p in new[] { 5, 6, 7 })
        {
            if (!result.Parts.Any(x => x.PartNumber == p))
            {
                result.Errors.Add(new ImportValidationErrorDto
                {
                    Location = "Cấu trúc đề",
                    ErrorType = "MissingPart",
                    Message = $"Thiếu phần [2380602488_PART{p}].",
                    Suggestion = $"Bổ sung thẻ [2380602488_PART{p}] vào đề thi."
                });
            }
        }

        if (allQuestions.Count != 100)
        {
            result.Errors.Add(new ImportValidationErrorDto
            {
                Location = "Tổng số câu",
                ErrorType = "InvalidQuestionCount",
                Message = $"Tổng số câu hỏi hiện có là {allQuestions.Count}, yêu cầu bắt buộc đúng 100 câu (101–200).",
                Suggestion = "Kiểm tra lại các câu bị thiếu hoặc thừa trong file Word."
            });
        }

        // Duplicate question numbers & sequence check
        var seenNumbers = new HashSet<int>();
        int expectedNumber = 101;
        var seenContents = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        foreach (var q in allQuestions)
        {
            if (!seenNumbers.Add(q.QuestionNumber))
            {
                result.Errors.Add(new ImportValidationErrorDto
                {
                    Location = $"Câu {q.QuestionNumber} (Đoạn #{q.ParagraphIndex})",
                    ErrorType = "DuplicateQuestionNumber",
                    Message = $"Số thứ tự câu {q.QuestionNumber} bị trùng lặp.",
                    Suggestion = "Đánh lại số thứ tự câu liên tục từ 101 đến 200."
                });
            }
            else if (q.QuestionNumber != expectedNumber)
            {
                result.Errors.Add(new ImportValidationErrorDto
                {
                    Location = $"Câu {q.QuestionNumber} (Đoạn #{q.ParagraphIndex})",
                    ErrorType = "WrongQuestionSequence",
                    Message = $"Sai thứ tự câu: hệ thống đang chờ câu {expectedNumber} nhưng gặp câu {q.QuestionNumber}.",
                    Suggestion = $"Kiểm tra lại số thứ tự từ câu {expectedNumber}."
                });
                expectedNumber = q.QuestionNumber + 1;
            }
            else
            {
                expectedNumber++;
            }

            // Part range check
            bool validRange = q.PartNumber switch
            {
                5 => q.QuestionNumber >= 101 && q.QuestionNumber <= 130,
                6 => q.QuestionNumber >= 131 && q.QuestionNumber <= 146,
                7 => q.QuestionNumber >= 147 && q.QuestionNumber <= 200,
                _ => false
            };

            if (!validRange)
            {
                result.Errors.Add(new ImportValidationErrorDto
                {
                    Location = $"Câu {q.QuestionNumber}",
                    ErrorType = "WrongPartRange",
                    Message = $"Câu {q.QuestionNumber} không thuộc phạm vi của Part {q.PartNumber} (Part 5: 101-130, Part 6: 131-146, Part 7: 147-200).",
                    Suggestion = $"Chuyển câu {q.QuestionNumber} về đúng Part tương ứng."
                });
            }

            // Duplicate content check: globally for Part 5; per-passage for Part 7 (different emails can both ask "What is the purpose of the e-mail?")
            if (q.PartNumber == 5 && !string.IsNullOrWhiteSpace(q.Content))
            {
                var normalized = Regex.Replace(q.Content.Trim(), @"\s+", " ");
                if (seenContents.TryGetValue(normalized, out int firstQ))
                {
                    result.Errors.Add(new ImportValidationErrorDto
                    {
                        Location = $"Câu {q.QuestionNumber}",
                        ErrorType = "DuplicateQuestionContent",
                        Message = $"Nội dung câu {q.QuestionNumber} bị trùng lặp với câu {firstQ}.",
                        Suggestion = "Kiểm tra và sửa lại nội dung câu hỏi bị trùng."
                    });
                }
                else
                {
                    seenContents[normalized] = q.QuestionNumber;
                }
            }

            // 4 options check
            foreach (var letter in new[] { "A", "B", "C", "D" })
            {
                if (!q.Options.ContainsKey(letter))
                {
                    result.Errors.Add(new ImportValidationErrorDto
                    {
                        Location = $"Câu {q.QuestionNumber}",
                        ErrorType = "MissingOption",
                        Message = $"Câu {q.QuestionNumber} thiếu đáp án {letter} ([2380602488_A{q.QuestionNumber}_{letter}]).",
                        Suggestion = $"Bổ sung đủ 4 đáp án A, B, C, D cho câu {q.QuestionNumber}."
                    });
                }
            }

            // Answer key check
            if (string.IsNullOrEmpty(q.CorrectOptionKey) || !new[] { "A", "B", "C", "D" }.Contains(q.CorrectOptionKey))
            {
                result.Errors.Add(new ImportValidationErrorDto
                {
                    Location = $"Câu {q.QuestionNumber}",
                    ErrorType = "MissingAnswerKey",
                    Message = $"Câu {q.QuestionNumber} thiếu thẻ đáp án đúng [2380602488_KEY{q.QuestionNumber}:A/B/C/D].",
                    Suggestion = $"Thêm [2380602488_KEY{q.QuestionNumber}:A] (hoặc B/C/D) cho câu {q.QuestionNumber}."
                });
            }
        }
    }

    private static string GetExtensionFromContentType(string contentType)
    {
        return contentType?.ToLowerInvariant() switch
        {
            "image/png" => ".png",
            "image/jpeg" or "image/jpg" => ".jpg",
            "image/gif" => ".gif",
            "image/webp" => ".webp",
            _ => ".png"
        };
    }
}
