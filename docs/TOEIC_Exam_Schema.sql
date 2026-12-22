BEGIN TRANSACTION;
CREATE TABLE [TOEICExams] (
    [Id] bigint NOT NULL IDENTITY,
    [Title] nvarchar(256) NOT NULL,
    [Description] nvarchar(1000) NULL,
    [DurationMinutes] int NOT NULL,
    [TotalQuestions] int NOT NULL,
    [MaxScore] int NOT NULL,
    [Status] int NOT NULL,
    [PublishedAt] datetime2 NULL,
    [SourceFileName] nvarchar(256) NULL,
    [CreationTime] datetime2 NOT NULL,
    [CreatorUserId] bigint NULL,
    [LastModificationTime] datetime2 NULL,
    [LastModifierUserId] bigint NULL,
    [IsDeleted] bit NOT NULL,
    [DeleterUserId] bigint NULL,
    [DeletionTime] datetime2 NULL,
    CONSTRAINT [PK_TOEICExams] PRIMARY KEY ([Id])
);

CREATE TABLE [TOEICExamParts] (
    [Id] bigint NOT NULL IDENTITY,
    [ExamId] bigint NOT NULL,
    [PartNumber] int NOT NULL,
    [Title] nvarchar(128) NOT NULL,
    [Directions] nvarchar(2000) NULL,
    CONSTRAINT [PK_TOEICExamParts] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_TOEICExamParts_TOEICExams_ExamId] FOREIGN KEY ([ExamId]) REFERENCES [TOEICExams] ([Id]) ON DELETE CASCADE
);

CREATE TABLE [TOEICPublishedExamVersions] (
    [Id] bigint NOT NULL IDENTITY,
    [ExamId] bigint NOT NULL,
    [VersionNumber] int NOT NULL,
    [PublishedAt] datetime2 NOT NULL,
    [IsActive] bit NOT NULL,
    CONSTRAINT [PK_TOEICPublishedExamVersions] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_TOEICPublishedExamVersions_TOEICExams_ExamId] FOREIGN KEY ([ExamId]) REFERENCES [TOEICExams] ([Id]) ON DELETE CASCADE
);

CREATE TABLE [TOEICPassageGroups] (
    [Id] bigint NOT NULL IDENTITY,
    [ExamPartId] bigint NOT NULL,
    [GroupOrder] int NOT NULL,
    [Title] nvarchar(256) NULL,
    [ContentText] nvarchar(max) NULL,
    [ImageUrlsJson] nvarchar(max) NULL,
    CONSTRAINT [PK_TOEICPassageGroups] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_TOEICPassageGroups_TOEICExamParts_ExamPartId] FOREIGN KEY ([ExamPartId]) REFERENCES [TOEICExamParts] ([Id]) ON DELETE CASCADE
);

CREATE TABLE [TOEICExamAttempts] (
    [Id] bigint NOT NULL IDENTITY,
    [ExamId] bigint NOT NULL,
    [PublishedExamVersionId] bigint NOT NULL,
    [UserId] bigint NOT NULL,
    [StartedAt] datetime2 NOT NULL,
    [SubmittedAt] datetime2 NULL,
    [TimeSpentSeconds] int NOT NULL,
    [Status] int NOT NULL,
    [CorrectCount] int NOT NULL,
    [WrongCount] int NOT NULL,
    [SkippedCount] int NOT NULL,
    [Score] int NOT NULL,
    CONSTRAINT [PK_TOEICExamAttempts] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_TOEICExamAttempts_AbpUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AbpUsers] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_TOEICExamAttempts_TOEICExams_ExamId] FOREIGN KEY ([ExamId]) REFERENCES [TOEICExams] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_TOEICExamAttempts_TOEICPublishedExamVersions_PublishedExamVersionId] FOREIGN KEY ([PublishedExamVersionId]) REFERENCES [TOEICPublishedExamVersions] ([Id]) ON DELETE NO ACTION
);

CREATE TABLE [TOEICQuestions] (
    [Id] bigint NOT NULL IDENTITY,
    [ExamId] bigint NOT NULL,
    [ExamPartId] bigint NOT NULL,
    [PassageGroupId] bigint NULL,
    [QuestionNumber] int NOT NULL,
    [Content] nvarchar(max) NULL,
    [CorrectOptionKey] nvarchar(1) NOT NULL,
    [Hint] nvarchar(max) NULL,
    [AllowShuffleQuestion] bit NOT NULL,
    [AllowShuffleAnswer] bit NOT NULL,
    CONSTRAINT [PK_TOEICQuestions] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_TOEICQuestions_TOEICExamParts_ExamPartId] FOREIGN KEY ([ExamPartId]) REFERENCES [TOEICExamParts] ([Id]) ON DELETE CASCADE,
    CONSTRAINT [FK_TOEICQuestions_TOEICExams_ExamId] FOREIGN KEY ([ExamId]) REFERENCES [TOEICExams] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_TOEICQuestions_TOEICPassageGroups_PassageGroupId] FOREIGN KEY ([PassageGroupId]) REFERENCES [TOEICPassageGroups] ([Id]) ON DELETE NO ACTION
);

CREATE TABLE [TOEICPublishedQuestionOrders] (
    [Id] bigint NOT NULL IDENTITY,
    [PublishedExamVersionId] bigint NOT NULL,
    [QuestionId] bigint NOT NULL,
    [DisplayOrder] int NOT NULL,
    [DisplayQuestionNumber] int NOT NULL,
    [OptionOrderJson] nvarchar(max) NOT NULL,
    CONSTRAINT [PK_TOEICPublishedQuestionOrders] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_TOEICPublishedQuestionOrders_TOEICPublishedExamVersions_PublishedExamVersionId] FOREIGN KEY ([PublishedExamVersionId]) REFERENCES [TOEICPublishedExamVersions] ([Id]) ON DELETE CASCADE,
    CONSTRAINT [FK_TOEICPublishedQuestionOrders_TOEICQuestions_QuestionId] FOREIGN KEY ([QuestionId]) REFERENCES [TOEICQuestions] ([Id]) ON DELETE NO ACTION
);

CREATE TABLE [TOEICQuestionOptions] (
    [Id] bigint NOT NULL IDENTITY,
    [QuestionId] bigint NOT NULL,
    [OptionKey] nvarchar(1) NOT NULL,
    [Content] nvarchar(1000) NOT NULL,
    [IsCorrect] bit NOT NULL,
    CONSTRAINT [PK_TOEICQuestionOptions] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_TOEICQuestionOptions_TOEICQuestions_QuestionId] FOREIGN KEY ([QuestionId]) REFERENCES [TOEICQuestions] ([Id]) ON DELETE CASCADE
);

CREATE TABLE [TOEICAttemptAnswers] (
    [Id] bigint NOT NULL IDENTITY,
    [ExamAttemptId] bigint NOT NULL,
    [QuestionId] bigint NOT NULL,
    [SelectedOptionId] bigint NULL,
    [SelectedDisplayKey] nvarchar(1) NULL,
    [IsCorrect] bit NOT NULL,
    CONSTRAINT [PK_TOEICAttemptAnswers] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_TOEICAttemptAnswers_TOEICExamAttempts_ExamAttemptId] FOREIGN KEY ([ExamAttemptId]) REFERENCES [TOEICExamAttempts] ([Id]) ON DELETE CASCADE,
    CONSTRAINT [FK_TOEICAttemptAnswers_TOEICQuestionOptions_SelectedOptionId] FOREIGN KEY ([SelectedOptionId]) REFERENCES [TOEICQuestionOptions] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_TOEICAttemptAnswers_TOEICQuestions_QuestionId] FOREIGN KEY ([QuestionId]) REFERENCES [TOEICQuestions] ([Id]) ON DELETE NO ACTION
);

CREATE UNIQUE INDEX [IX_TOEICAttemptAnswers_ExamAttemptId_QuestionId] ON [TOEICAttemptAnswers] ([ExamAttemptId], [QuestionId]);

CREATE INDEX [IX_TOEICAttemptAnswers_QuestionId_IsCorrect] ON [TOEICAttemptAnswers] ([QuestionId], [IsCorrect]);

CREATE INDEX [IX_TOEICAttemptAnswers_SelectedOptionId] ON [TOEICAttemptAnswers] ([SelectedOptionId]);

CREATE INDEX [IX_TOEICExamAttempts_ExamId_Status] ON [TOEICExamAttempts] ([ExamId], [Status]);

CREATE INDEX [IX_TOEICExamAttempts_PublishedExamVersionId] ON [TOEICExamAttempts] ([PublishedExamVersionId]);

CREATE INDEX [IX_TOEICExamAttempts_UserId_ExamId] ON [TOEICExamAttempts] ([UserId], [ExamId]);

CREATE UNIQUE INDEX [IX_TOEICExamParts_ExamId_PartNumber] ON [TOEICExamParts] ([ExamId], [PartNumber]);

CREATE INDEX [IX_TOEICExams_Status] ON [TOEICExams] ([Status]);

CREATE INDEX [IX_TOEICPassageGroups_ExamPartId_GroupOrder] ON [TOEICPassageGroups] ([ExamPartId], [GroupOrder]);

CREATE INDEX [IX_TOEICPublishedExamVersions_ExamId_IsActive] ON [TOEICPublishedExamVersions] ([ExamId], [IsActive]);

CREATE UNIQUE INDEX [IX_TOEICPublishedQuestionOrders_PublishedExamVersionId_DisplayOrder] ON [TOEICPublishedQuestionOrders] ([PublishedExamVersionId], [DisplayOrder]);

CREATE INDEX [IX_TOEICPublishedQuestionOrders_QuestionId] ON [TOEICPublishedQuestionOrders] ([QuestionId]);

CREATE UNIQUE INDEX [IX_TOEICQuestionOptions_QuestionId_OptionKey] ON [TOEICQuestionOptions] ([QuestionId], [OptionKey]);

CREATE UNIQUE INDEX [IX_TOEICQuestions_ExamId_QuestionNumber] ON [TOEICQuestions] ([ExamId], [QuestionNumber]);

CREATE INDEX [IX_TOEICQuestions_ExamPartId] ON [TOEICQuestions] ([ExamPartId]);

CREATE INDEX [IX_TOEICQuestions_PassageGroupId] ON [TOEICQuestions] ([PassageGroupId]);

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20261222092616_Add_TOEIC_Exam_Schema', N'9.0.5');

COMMIT;
GO

