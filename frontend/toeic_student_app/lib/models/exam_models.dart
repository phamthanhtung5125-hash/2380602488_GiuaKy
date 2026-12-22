class PublishedExam {
  final int id;
  final String title;
  final String? description;
  final int durationMinutes;
  final int totalQuestions;
  final int maxScore;
  final int myAttemptCount;
  final int? bestScore;

  PublishedExam({
    required this.id,
    required this.title,
    this.description,
    required this.durationMinutes,
    required this.totalQuestions,
    required this.maxScore,
    required this.myAttemptCount,
    this.bestScore,
  });

  factory PublishedExam.fromJson(Map<String, dynamic> json) => PublishedExam(
        id: json['id'] as int,
        title: json['title'] ?? '',
        description: json['description'],
        durationMinutes: json['durationMinutes'] ?? 75,
        totalQuestions: json['totalQuestions'] ?? 100,
        maxScore: json['maxScore'] ?? 100,
        myAttemptCount: json['myAttemptCount'] ?? 0,
        bestScore: json['bestScore'],
      );
}

class StudentPassage {
  final int passageGroupId;
  final int partNumber;
  final int groupOrder;
  final String title;
  final String contentText;
  final List<String> imageUrls;

  StudentPassage({
    required this.passageGroupId,
    required this.partNumber,
    required this.groupOrder,
    required this.title,
    required this.contentText,
    required this.imageUrls,
  });

  factory StudentPassage.fromJson(Map<String, dynamic> json) => StudentPassage(
        passageGroupId: json['passageGroupId'] as int,
        partNumber: json['partNumber'] ?? 6,
        groupOrder: json['groupOrder'] ?? 1,
        title: json['title'] ?? '',
        contentText: json['contentText'] ?? '',
        imageUrls: (json['imageUrls'] as List<dynamic>? ?? [])
            .map((e) => e.toString())
            .toList(),
      );
}

class StudentOption {
  final int optionId;
  final String displayKey;
  final String content;

  StudentOption({
    required this.optionId,
    required this.displayKey,
    required this.content,
  });

  factory StudentOption.fromJson(Map<String, dynamic> json) => StudentOption(
        optionId: json['optionId'] as int,
        displayKey: json['displayKey'] ?? '',
        content: json['content'] ?? '',
      );
}

class StudentQuestion {
  final int questionId;
  final int displayOrder;
  final int displayQuestionNumber;
  final int partNumber;
  final int? passageGroupId;
  final String content;
  final List<StudentOption> options;
  int? selectedOptionId;
  String? selectedDisplayKey;

  StudentQuestion({
    required this.questionId,
    required this.displayOrder,
    required this.displayQuestionNumber,
    required this.partNumber,
    this.passageGroupId,
    required this.content,
    required this.options,
    this.selectedOptionId,
    this.selectedDisplayKey,
  });

  factory StudentQuestion.fromJson(Map<String, dynamic> json) =>
      StudentQuestion(
        questionId: json['questionId'] as int,
        displayOrder: json['displayOrder'] as int,
        displayQuestionNumber: json['displayQuestionNumber'] as int,
        partNumber: json['partNumber'] as int,
        passageGroupId: json['passageGroupId'] as int?,
        content: json['content'] ?? '',
        selectedOptionId: json['selectedOptionId'] as int?,
        selectedDisplayKey: json['selectedDisplayKey'],
        options: (json['options'] as List<dynamic>? ?? [])
            .map((e) => StudentOption.fromJson(e as Map<String, dynamic>))
            .toList(),
      );
}

class StartExamData {
  final int attemptId;
  final int examId;
  final String examTitle;
  final int durationMinutes;
  final int totalQuestions;
  final int maxScore;
  final int remainingSeconds;
  final Map<int, StudentPassage> passageMap;
  final List<StudentQuestion> questions;

  StartExamData({
    required this.attemptId,
    required this.examId,
    required this.examTitle,
    required this.durationMinutes,
    required this.totalQuestions,
    required this.maxScore,
    required this.remainingSeconds,
    required this.passageMap,
    required this.questions,
  });

  factory StartExamData.fromJson(Map<String, dynamic> json) {
    final passages = (json['passages'] as List<dynamic>? ?? [])
        .map((e) => StudentPassage.fromJson(e as Map<String, dynamic>))
        .toList();
    final map = <int, StudentPassage>{
      for (final p in passages) p.passageGroupId: p,
    };
    return StartExamData(
      attemptId: json['attemptId'] as int,
      examId: json['examId'] as int,
      examTitle: json['examTitle'] ?? '',
      durationMinutes: json['durationMinutes'] ?? 75,
      totalQuestions: json['totalQuestions'] ?? 100,
      maxScore: json['maxScore'] ?? 100,
      remainingSeconds: json['remainingSeconds'] ?? 4500,
      passageMap: map,
      questions: (json['questions'] as List<dynamic>? ?? [])
          .map((e) => StudentQuestion.fromJson(e as Map<String, dynamic>))
          .toList(),
    );
  }
}

class QuestionResultDetail {
  final int questionId;
  final int displayQuestionNumber;
  final int partNumber;
  final String questionContent;
  final String? selectedDisplayKey;
  final String? correctDisplayKey;
  final String? correctOptionContent;
  final bool isCorrect;
  final bool isSkipped;
  final String? hint;

  QuestionResultDetail({
    required this.questionId,
    required this.displayQuestionNumber,
    required this.partNumber,
    required this.questionContent,
    this.selectedDisplayKey,
    this.correctDisplayKey,
    this.correctOptionContent,
    required this.isCorrect,
    required this.isSkipped,
    this.hint,
  });

  factory QuestionResultDetail.fromJson(Map<String, dynamic> json) =>
      QuestionResultDetail(
        questionId: json['questionId'] as int,
        displayQuestionNumber: json['displayQuestionNumber'] ?? 0,
        partNumber: json['partNumber'] ?? 5,
        questionContent: json['questionContent'] ?? '',
        selectedDisplayKey: json['selectedDisplayKey'],
        correctDisplayKey: json['correctDisplayKey'],
        correctOptionContent: json['correctOptionContent'],
        isCorrect: json['isCorrect'] ?? false,
        isSkipped: json['isSkipped'] ?? false,
        hint: json['hint'],
      );
}

class ExamResult {
  final int attemptId;
  final int examId;
  final String examTitle;
  final int timeSpentSeconds;
  final int totalQuestions;
  final int correctCount;
  final int wrongCount;
  final int skippedCount;
  final int score;
  final int maxScore;
  final List<QuestionResultDetail> details;

  ExamResult({
    required this.attemptId,
    required this.examId,
    required this.examTitle,
    required this.timeSpentSeconds,
    required this.totalQuestions,
    required this.correctCount,
    required this.wrongCount,
    required this.skippedCount,
    required this.score,
    required this.maxScore,
    required this.details,
  });

  factory ExamResult.fromJson(Map<String, dynamic> json) => ExamResult(
        attemptId: json['attemptId'] as int,
        examId: json['examId'] as int,
        examTitle: json['examTitle'] ?? '',
        timeSpentSeconds: json['timeSpentSeconds'] ?? 0,
        totalQuestions: json['totalQuestions'] ?? 100,
        correctCount: json['correctCount'] ?? 0,
        wrongCount: json['wrongCount'] ?? 0,
        skippedCount: json['skippedCount'] ?? 0,
        score: json['score'] ?? 0,
        maxScore: json['maxScore'] ?? 100,
        details: (json['details'] as List<dynamic>? ?? [])
            .map((e) => QuestionResultDetail.fromJson(e as Map<String, dynamic>))
            .toList(),
      );
}

class MyAttemptSummary {
  final int attemptId;
  final int examId;
  final String examTitle;
  final int correctCount;
  final int totalQuestions;
  final int score;
  final int maxScore;

  MyAttemptSummary({
    required this.attemptId,
    required this.examId,
    required this.examTitle,
    required this.correctCount,
    required this.totalQuestions,
    required this.score,
    required this.maxScore,
  });

  factory MyAttemptSummary.fromJson(Map<String, dynamic> json) =>
      MyAttemptSummary(
        attemptId: json['attemptId'] as int,
        examId: json['examId'] as int,
        examTitle: json['examTitle'] ?? '',
        correctCount: json['correctCount'] ?? 0,
        totalQuestions: json['totalQuestions'] ?? 100,
        score: json['score'] ?? 0,
        maxScore: json['maxScore'] ?? 100,
      );
}
