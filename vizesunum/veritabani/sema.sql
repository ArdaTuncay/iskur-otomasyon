CREATE TABLE [Departments] (
    [Id] int NOT NULL IDENTITY,
    [Name] nvarchar(100) NOT NULL,
    CONSTRAINT [PK_Departments] PRIMARY KEY ([Id])
);
GO


CREATE TABLE [Settings] (
    [Key] nvarchar(50) NOT NULL,
    [Value] nvarchar(200) NOT NULL,
    CONSTRAINT [PK_Settings] PRIMARY KEY ([Key])
);
GO


CREATE TABLE [Terms] (
    [Id] int NOT NULL IDENTITY,
    [Name] nvarchar(50) NOT NULL,
    [StartDate] date NOT NULL,
    [EndDate] date NOT NULL,
    [IsActive] bit NOT NULL,
    [MidtermStart] date NULL,
    [MidtermEnd] date NULL,
    [FinalStart] date NULL,
    [FinalEnd] date NULL,
    CONSTRAINT [PK_Terms] PRIMARY KEY ([Id])
);
GO


CREATE TABLE [Units] (
    [Id] int NOT NULL IDENTITY,
    [Name] nvarchar(100) NOT NULL,
    [DailyQuota] int NOT NULL,
    CONSTRAINT [PK_Units] PRIMARY KEY ([Id])
);
GO


CREATE TABLE [Users] (
    [Id] int NOT NULL IDENTITY,
    [Role] int NOT NULL,
    [LoginNo] nvarchar(20) NOT NULL,
    [PasswordHash] nvarchar(max) NOT NULL,
    [FullName] nvarchar(100) NOT NULL,
    [Email] nvarchar(100) NULL,
    [Phone] nvarchar(20) NULL,
    [DepartmentId] int NULL,
    CONSTRAINT [PK_Users] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_Users_Departments_DepartmentId] FOREIGN KEY ([DepartmentId]) REFERENCES [Departments] ([Id]) ON DELETE NO ACTION
);
GO


CREATE TABLE [Holidays] (
    [Id] int NOT NULL IDENTITY,
    [TermId] int NOT NULL,
    [Name] nvarchar(100) NOT NULL,
    [StartDate] date NOT NULL,
    [EndDate] date NOT NULL,
    [Kind] int NOT NULL,
    CONSTRAINT [PK_Holidays] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_Holidays_Terms_TermId] FOREIGN KEY ([TermId]) REFERENCES [Terms] ([Id]) ON DELETE NO ACTION
);
GO


CREATE TABLE [Students] (
    [Id] int NOT NULL IDENTITY,
    [UserId] int NOT NULL,
    [DepartmentId] int NOT NULL,
    [EducationType] int NOT NULL,
    [NationalId] nvarchar(11) NULL,
    [Iban] nvarchar(26) NULL,
    [EnrollmentYear] int NULL,
    [RegisteredAt] datetime2 NULL,
    [NotifyReminder] bit NOT NULL,
    [NotifyDecision] bit NOT NULL,
    CONSTRAINT [PK_Students] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_Students_Departments_DepartmentId] FOREIGN KEY ([DepartmentId]) REFERENCES [Departments] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_Students_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION
);
GO


CREATE TABLE [AbsenceReports] (
    [Id] int NOT NULL IDENTITY,
    [StudentId] int NOT NULL,
    [ReportedByUserId] int NOT NULL,
    [StartDate] date NOT NULL,
    [EndDate] date NOT NULL,
    [Description] nvarchar(1000) NOT NULL,
    [Status] int NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    [ForwardedByUserId] int NULL,
    [ForwardedAt] datetime2 NULL,
    [ForwardNote] nvarchar(500) NULL,
    [ClosedByUserId] int NULL,
    [ClosedAt] datetime2 NULL,
    [CloseNote] nvarchar(500) NULL,
    CONSTRAINT [PK_AbsenceReports] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_AbsenceReports_Students_StudentId] FOREIGN KEY ([StudentId]) REFERENCES [Students] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_AbsenceReports_Users_ClosedByUserId] FOREIGN KEY ([ClosedByUserId]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_AbsenceReports_Users_ForwardedByUserId] FOREIGN KEY ([ForwardedByUserId]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_AbsenceReports_Users_ReportedByUserId] FOREIGN KEY ([ReportedByUserId]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION
);
GO


CREATE TABLE [AbsenceRequests] (
    [Id] int NOT NULL IDENTITY,
    [StudentId] int NOT NULL,
    [Type] int NOT NULL,
    [StartDate] date NOT NULL,
    [EndDate] date NOT NULL,
    [Reason] nvarchar(200) NOT NULL,
    [Description] nvarchar(500) NULL,
    [DurationDays] decimal(4,1) NOT NULL,
    [AttachmentPath] nvarchar(260) NULL,
    [Status] int NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    [DecidedByUserId] int NULL,
    [DecidedAt] datetime2 NULL,
    CONSTRAINT [PK_AbsenceRequests] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_AbsenceRequests_Students_StudentId] FOREIGN KEY ([StudentId]) REFERENCES [Students] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_AbsenceRequests_Users_DecidedByUserId] FOREIGN KEY ([DecidedByUserId]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION
);
GO


CREATE TABLE [AdvisorAssignments] (
    [Id] int NOT NULL IDENTITY,
    [StudentId] int NOT NULL,
    [AdvisorUserId] int NOT NULL,
    [StartDate] date NOT NULL,
    [EndDate] date NULL,
    [AssignedByUserId] int NULL,
    [CreatedAt] datetime2 NOT NULL,
    CONSTRAINT [PK_AdvisorAssignments] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_AdvisorAssignments_Students_StudentId] FOREIGN KEY ([StudentId]) REFERENCES [Students] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_AdvisorAssignments_Users_AdvisorUserId] FOREIGN KEY ([AdvisorUserId]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_AdvisorAssignments_Users_AssignedByUserId] FOREIGN KEY ([AssignedByUserId]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION
);
GO


CREATE TABLE [AuditLogs] (
    [Id] int NOT NULL IDENTITY,
    [UserId] int NULL,
    [StudentId] int NULL,
    [Action] nvarchar(100) NOT NULL,
    [Detail] nvarchar(500) NULL,
    [CreatedAt] datetime2 NOT NULL,
    CONSTRAINT [PK_AuditLogs] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_AuditLogs_Students_StudentId] FOREIGN KEY ([StudentId]) REFERENCES [Students] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_AuditLogs_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION
);
GO


CREATE TABLE [Lessons] (
    [Id] int NOT NULL IDENTITY,
    [StudentId] int NOT NULL,
    [TermId] int NOT NULL,
    [DayOfWeek] int NOT NULL,
    [StartTime] time NOT NULL,
    [EndTime] time NOT NULL,
    [Title] nvarchar(100) NOT NULL,
    CONSTRAINT [PK_Lessons] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_Lessons_Students_StudentId] FOREIGN KEY ([StudentId]) REFERENCES [Students] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_Lessons_Terms_TermId] FOREIGN KEY ([TermId]) REFERENCES [Terms] ([Id]) ON DELETE NO ACTION
);
GO


CREATE TABLE [MonthlyPlans] (
    [Id] int NOT NULL IDENTITY,
    [StudentId] int NOT NULL,
    [Year] int NOT NULL,
    [Month] int NOT NULL,
    [Status] int NOT NULL,
    [StudentNote] nvarchar(500) NULL,
    [CreatedAt] datetime2 NOT NULL,
    [UpdatedAt] datetime2 NOT NULL,
    [DecidedByUserId] int NULL,
    [DecidedAt] datetime2 NULL,
    [RejectReason] nvarchar(500) NULL,
    CONSTRAINT [PK_MonthlyPlans] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_MonthlyPlans_Students_StudentId] FOREIGN KEY ([StudentId]) REFERENCES [Students] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_MonthlyPlans_Users_DecidedByUserId] FOREIGN KEY ([DecidedByUserId]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION
);
GO


CREATE TABLE [ProgramPeriods] (
    [Id] int NOT NULL IDENTITY,
    [StudentId] int NOT NULL,
    [StartDate] date NOT NULL,
    [EndDate] date NULL,
    [EndKind] int NULL,
    [EndReason] nvarchar(500) NULL,
    [EndedByUserId] int NULL,
    [EndedAt] datetime2 NULL,
    [CreatedAt] datetime2 NOT NULL,
    CONSTRAINT [PK_ProgramPeriods] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_ProgramPeriods_Students_StudentId] FOREIGN KEY ([StudentId]) REFERENCES [Students] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_ProgramPeriods_Users_EndedByUserId] FOREIGN KEY ([EndedByUserId]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION
);
GO


CREATE TABLE [StudentNotes] (
    [Id] int NOT NULL IDENTITY,
    [StudentId] int NOT NULL,
    [AuthorUserId] int NOT NULL,
    [Text] nvarchar(1000) NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    CONSTRAINT [PK_StudentNotes] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_StudentNotes_Students_StudentId] FOREIGN KEY ([StudentId]) REFERENCES [Students] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_StudentNotes_Users_AuthorUserId] FOREIGN KEY ([AuthorUserId]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION
);
GO


CREATE TABLE [StudentTasks] (
    [Id] int NOT NULL IDENTITY,
    [StudentId] int NOT NULL,
    [AdvisorUserId] int NOT NULL,
    [Title] nvarchar(100) NOT NULL,
    [Description] nvarchar(1000) NULL,
    [AssignedAt] date NOT NULL,
    [DueDate] date NULL,
    [CompletedAt] date NULL,
    [CreatedAt] datetime2 NOT NULL,
    CONSTRAINT [PK_StudentTasks] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_StudentTasks_Students_StudentId] FOREIGN KEY ([StudentId]) REFERENCES [Students] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_StudentTasks_Users_AdvisorUserId] FOREIGN KEY ([AdvisorUserId]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION
);
GO


CREATE TABLE [UnitAssignments] (
    [Id] int NOT NULL IDENTITY,
    [StudentId] int NOT NULL,
    [UnitId] int NOT NULL,
    [StartDate] date NOT NULL,
    [EndDate] date NULL,
    [AssignedByUserId] int NULL,
    [CreatedAt] datetime2 NOT NULL,
    CONSTRAINT [PK_UnitAssignments] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_UnitAssignments_Students_StudentId] FOREIGN KEY ([StudentId]) REFERENCES [Students] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_UnitAssignments_Units_UnitId] FOREIGN KEY ([UnitId]) REFERENCES [Units] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_UnitAssignments_Users_AssignedByUserId] FOREIGN KEY ([AssignedByUserId]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION
);
GO


CREATE TABLE [PlanDays] (
    [Id] int NOT NULL IDENTITY,
    [MonthlyPlanId] int NOT NULL,
    [WorkDate] date NOT NULL,
    [Shift] int NOT NULL,
    [UnitId] int NOT NULL,
    [HasLessonConflict] bit NOT NULL,
    CONSTRAINT [PK_PlanDays] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_PlanDays_MonthlyPlans_MonthlyPlanId] FOREIGN KEY ([MonthlyPlanId]) REFERENCES [MonthlyPlans] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_PlanDays_Units_UnitId] FOREIGN KEY ([UnitId]) REFERENCES [Units] ([Id]) ON DELETE NO ACTION
);
GO


CREATE TABLE [TaskUpdates] (
    [Id] int NOT NULL IDENTITY,
    [StudentTaskId] int NOT NULL,
    [UserId] int NOT NULL,
    [Note] nvarchar(1000) NULL,
    [IsCompleted] bit NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    CONSTRAINT [PK_TaskUpdates] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_TaskUpdates_StudentTasks_StudentTaskId] FOREIGN KEY ([StudentTaskId]) REFERENCES [StudentTasks] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_TaskUpdates_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION
);
GO


CREATE TABLE [Attendances] (
    [Id] int NOT NULL IDENTITY,
    [PlanDayId] int NOT NULL,
    [CheckInAt] datetime2 NOT NULL,
    [CheckOutAt] datetime2 NULL,
    [Hours] decimal(3,1) NULL,
    [IsLate] bit NOT NULL,
    [HasLessonConflict] bit NOT NULL,
    CONSTRAINT [PK_Attendances] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_Attendances_PlanDays_PlanDayId] FOREIGN KEY ([PlanDayId]) REFERENCES [PlanDays] ([Id]) ON DELETE NO ACTION
);
GO


CREATE TABLE [AttendanceCorrections] (
    [Id] int NOT NULL IDENTITY,
    [AttendanceId] int NOT NULL,
    [OldCheckInAt] datetime2 NULL,
    [OldCheckOutAt] datetime2 NULL,
    [NewCheckInAt] datetime2 NOT NULL,
    [NewCheckOutAt] datetime2 NULL,
    [Reason] nvarchar(500) NOT NULL,
    [CorrectedByUserId] int NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    CONSTRAINT [PK_AttendanceCorrections] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_AttendanceCorrections_Attendances_AttendanceId] FOREIGN KEY ([AttendanceId]) REFERENCES [Attendances] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_AttendanceCorrections_Users_CorrectedByUserId] FOREIGN KEY ([CorrectedByUserId]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION
);
GO


CREATE INDEX [IX_AbsenceReports_ClosedByUserId] ON [AbsenceReports] ([ClosedByUserId]);
GO


CREATE INDEX [IX_AbsenceReports_ForwardedByUserId] ON [AbsenceReports] ([ForwardedByUserId]);
GO


CREATE INDEX [IX_AbsenceReports_ReportedByUserId] ON [AbsenceReports] ([ReportedByUserId]);
GO


CREATE INDEX [IX_AbsenceReports_StudentId] ON [AbsenceReports] ([StudentId]);
GO


CREATE INDEX [IX_AbsenceRequests_DecidedByUserId] ON [AbsenceRequests] ([DecidedByUserId]);
GO


CREATE INDEX [IX_AbsenceRequests_StudentId] ON [AbsenceRequests] ([StudentId]);
GO


CREATE INDEX [IX_AdvisorAssignments_AdvisorUserId] ON [AdvisorAssignments] ([AdvisorUserId]);
GO


CREATE INDEX [IX_AdvisorAssignments_AssignedByUserId] ON [AdvisorAssignments] ([AssignedByUserId]);
GO


CREATE UNIQUE INDEX [IX_AdvisorAssignments_Current] ON [AdvisorAssignments] ([StudentId]) WHERE [EndDate] IS NULL;
GO


CREATE INDEX [IX_AttendanceCorrections_AttendanceId] ON [AttendanceCorrections] ([AttendanceId]);
GO


CREATE INDEX [IX_AttendanceCorrections_CorrectedByUserId] ON [AttendanceCorrections] ([CorrectedByUserId]);
GO


CREATE UNIQUE INDEX [IX_Attendances_PlanDayId] ON [Attendances] ([PlanDayId]);
GO


CREATE INDEX [IX_AuditLogs_StudentId_CreatedAt] ON [AuditLogs] ([StudentId], [CreatedAt]);
GO


CREATE INDEX [IX_AuditLogs_UserId] ON [AuditLogs] ([UserId]);
GO


CREATE UNIQUE INDEX [IX_Departments_Name] ON [Departments] ([Name]);
GO


CREATE INDEX [IX_Holidays_TermId] ON [Holidays] ([TermId]);
GO


CREATE INDEX [IX_Lessons_StudentId] ON [Lessons] ([StudentId]);
GO


CREATE INDEX [IX_Lessons_TermId] ON [Lessons] ([TermId]);
GO


CREATE INDEX [IX_MonthlyPlans_DecidedByUserId] ON [MonthlyPlans] ([DecidedByUserId]);
GO


CREATE UNIQUE INDEX [IX_MonthlyPlans_StudentId_Year_Month] ON [MonthlyPlans] ([StudentId], [Year], [Month]);
GO


CREATE UNIQUE INDEX [IX_PlanDays_MonthlyPlanId_WorkDate] ON [PlanDays] ([MonthlyPlanId], [WorkDate]);
GO


CREATE INDEX [IX_PlanDays_UnitId_WorkDate] ON [PlanDays] ([UnitId], [WorkDate]);
GO


CREATE INDEX [IX_ProgramPeriods_EndedByUserId] ON [ProgramPeriods] ([EndedByUserId]);
GO


CREATE UNIQUE INDEX [IX_ProgramPeriods_Open] ON [ProgramPeriods] ([StudentId]) WHERE [EndDate] IS NULL;
GO


CREATE INDEX [IX_StudentNotes_AuthorUserId] ON [StudentNotes] ([AuthorUserId]);
GO


CREATE INDEX [IX_StudentNotes_StudentId] ON [StudentNotes] ([StudentId]);
GO


CREATE INDEX [IX_Students_DepartmentId] ON [Students] ([DepartmentId]);
GO


CREATE UNIQUE INDEX [IX_Students_NationalId] ON [Students] ([NationalId]) WHERE [NationalId] IS NOT NULL;
GO


CREATE UNIQUE INDEX [IX_Students_UserId] ON [Students] ([UserId]);
GO


CREATE INDEX [IX_StudentTasks_AdvisorUserId] ON [StudentTasks] ([AdvisorUserId]);
GO


CREATE INDEX [IX_StudentTasks_StudentId] ON [StudentTasks] ([StudentId]);
GO


CREATE INDEX [IX_TaskUpdates_StudentTaskId] ON [TaskUpdates] ([StudentTaskId]);
GO


CREATE INDEX [IX_TaskUpdates_UserId] ON [TaskUpdates] ([UserId]);
GO


CREATE UNIQUE INDEX [IX_Terms_IsActive] ON [Terms] ([IsActive]) WHERE [IsActive] = 1;
GO


CREATE INDEX [IX_UnitAssignments_AssignedByUserId] ON [UnitAssignments] ([AssignedByUserId]);
GO


CREATE UNIQUE INDEX [IX_UnitAssignments_Current] ON [UnitAssignments] ([StudentId]) WHERE [EndDate] IS NULL;
GO


CREATE INDEX [IX_UnitAssignments_UnitId] ON [UnitAssignments] ([UnitId]);
GO


CREATE UNIQUE INDEX [IX_Units_Name] ON [Units] ([Name]);
GO


CREATE UNIQUE INDEX [IX_Users_DepartmentHead] ON [Users] ([DepartmentId]) WHERE [Role] = 2 AND [DepartmentId] IS NOT NULL;
GO


CREATE UNIQUE INDEX [IX_Users_LoginNo_Personnel] ON [Users] ([LoginNo]) WHERE [Role] <> 0;
GO


CREATE UNIQUE INDEX [IX_Users_LoginNo_Student] ON [Users] ([LoginNo]) WHERE [Role] = 0;
GO


