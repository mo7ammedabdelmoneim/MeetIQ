# MeetIQ — Architecture Report

> **Read-only analysis. No code was modified.**
> Generated: 2026-11-30 by static code inspection (re-verified with source file/line citations).
> All statements are cited by source file.

---

## Table of Contents

1. [Solution Overview](#1-solution-overview)
2. [Domain Layer](#2-domain-layer)
3. [Application Layer](#3-application-layer)
4. [Infrastructure Layer](#4-infrastructure-layer)
5. [Web Layer](#5-web-layer)
6. [End-to-End Flows](#6-end-to-end-flows)
7. [Database](#7-database)
8. [Configuration Keys](#8-configuration-keys)
9. [README vs Code Discrepancies](#9-readme-vs-code-discrepancies)
10. [Observed Issues](#10-observed-issues)

---

## 1. Solution Overview

### Projects in `MeetIQ.sln`

| Project | GUID | SDK |
|---|---|---|
| `MeetIQ.Web` | FA7BAFA5-08FE-42D1-B2A5-E428F9A80E05 | `Microsoft.NET.Sdk.Web` |
| `MeetIQ.Application` | 0337C8FD-8983-4327-85DB-344DFC588928 | `Microsoft.NET.Sdk` |
| `MeetIQ.Domain` | 629E1DBF-BF94-4A9E-912C-BCB6CD558525 | `Microsoft.NET.Sdk` |
| `MeetIQ.Infrastructure` | 71C88AEC-9B3C-4697-A8CC-42FF92AD06B4 | `Microsoft.NET.Sdk` |

Source: `MeetIQ.sln:L5-L12`

### Project References (dependency graph)

```
MeetIQ.Web
  └─► MeetIQ.Infrastructure
        └─► MeetIQ.Application
              └─► MeetIQ.Domain
```

- `MeetIQ.Domain` has no project references (`MeetIQ.Domain/MeetIQ.Domain.csproj`).
- `MeetIQ.Application` references `MeetIQ.Domain` (`MeetIQ.Application/MeetIQ.Application.csproj:L17-L19`).
- `MeetIQ.Infrastructure` references `MeetIQ.Application` and `MeetIQ.Domain` (`MeetIQ.Infrastructure/MeetIQ.Infrastructure.csproj:L22-L25`).
- `MeetIQ.Web` references `MeetIQ.Infrastructure` (`MeetIQ.Web/MeetIQ.Web.csproj:L25-L27`), and transitively all other projects.

### NuGet Packages per Project

#### `MeetIQ.Domain` (`MeetIQ.Domain/MeetIQ.Domain.csproj:L9-L17`)

| Package | Version |
|---|---|
| `Microsoft.AspNetCore.Identity.EntityFrameworkCore` | 8.0.0 |
| `Microsoft.EntityFrameworkCore.SqlServer` | 8.0.0 |
| `Microsoft.EntityFrameworkCore.Tools` | 8.0.0 |
| `Newtonsoft.Json` | 13.0.4 |

> **Issue**: Domain depends on `Microsoft.AspNetCore.Identity.EntityFrameworkCore` and `Microsoft.EntityFrameworkCore.SqlServer`. These are infrastructure concerns that have leaked into the innermost layer.

#### `MeetIQ.Application` (`MeetIQ.Application/MeetIQ.Application.csproj:L9-L14`)

| Package | Version |
|---|---|
| `FluentValidation` | 12.1.1 |
| `FluentValidation.AspNetCore` | 11.3.1 |
| `MediatR` | 14.1.0 |
| `Newtonsoft.Json` | 13.0.4 |

#### `MeetIQ.Infrastructure` (`MeetIQ.Infrastructure/MeetIQ.Infrastructure.csproj:L9-L20`)

| Package | Version |
|---|---|
| `Dapper` | 2.1.72 |
| `Hangfire.AspNetCore` | 1.8.23 |
| `Hangfire.SqlServer` | 1.8.23 |
| `Microsoft.AspNetCore.Authentication.Google` | 8.0.0 |
| `Microsoft.AspNetCore.Authentication.JwtBearer` | 8.0.0 |
| `Microsoft.AspNetCore.Identity.EntityFrameworkCore` | 8.0.0 |
| `Microsoft.EntityFrameworkCore.SqlServer` | 8.0.0 |
| `Microsoft.EntityFrameworkCore.Tools` | 8.0.0 |
| `Newtonsoft.Json` | 13.0.4 |
| `SqlKata` | 4.0.1 |
| `SqlKata.Execution` | 4.0.1 |

#### `MeetIQ.Web` (`MeetIQ.Web/MeetIQ.Web.csproj:L19-L22`)

| Package | Version |
|---|---|
| `Microsoft.VisualStudio.Azure.Containers.Tools.Targets` | 1.20.1 |
| `Newtonsoft.Json` | 13.0.4 |

> **Note**: The Web layer does not directly reference Hangfire, MediatR, SignalR, or Identity packages — it consumes them through the Infrastructure project reference.

---

## 2. Domain Layer

**Purpose**: Defines the core business entities, enums, and navigation properties. Has no dependencies on any other project.

### Folder Structure

```
MeetIQ.Domain/
├── Entities/
│   ├── ApplicationUser.cs
│   ├── CalendarEvent.cs
│   ├── FeedbackReport.cs
│   ├── Meeting.cs
│   ├── MeetingInvitation.cs
│   ├── MeetingParticipant.cs
│   ├── MeetingSummary.cs
│   ├── MeetingTranscript.cs
│   ├── Note.cs
│   ├── NoteTag.cs
│   ├── Notification.cs
│   ├── Tag.cs
│   └── TaskItem.cs
└── Enums/
    ├── FeedbackStatus.cs
    ├── FeedbackType.cs
    ├── InvitationStatus.cs
    ├── MeetingStatus.cs
    ├── NotificationReferenceType.cs
    ├── NotificationType.cs
    ├── TaskPriority.cs
    ├── TaskStatus.cs
    └── TranscriptStatus.cs
```

### Entities

#### `ApplicationUser` — `MeetIQ.Domain/Entities/ApplicationUser.cs`
Extends `IdentityUser` from ASP.NET Core Identity.

| Property | Type | Notes |
|---|---|---|
| `FullName` | `string` | Defaults to `string.Empty` |
| `AvatarUrl` | `string?` | Nullable |
| `CreatedAt` | `DateTime` | Defaults to `DateTime.UtcNow` |
| `IsActive` | `bool` | Defaults to `true` |
| `CalendarEvents` | `ICollection<CalendarEvent>` | Navigation |
| `Participations` | `ICollection<MeetingParticipant>` | Navigation |
| `Notes` | `ICollection<Note>` | Navigation |
| `FeedbackReports` | `ICollection<FeedbackReport>` | Navigation |
| `Tasks` | `ICollection<TaskItem>` | Tasks *owned* by this user |
| `AssignedTasks` | `ICollection<TaskItem>` | Tasks *assigned to* this user |

#### `Meeting` — `MeetIQ.Domain/Entities/Meeting.cs`

| Property | Type | Notes |
|---|---|---|
| `Id` | `Guid` | Defaults to `Guid.NewGuid()` |
| `Title` | `string` | |
| `JitsiRoomId` | `string` | The Jitsi room identifier |
| `ScheduledAt` | `DateTime` | |
| `StartedAt` | `DateTime?` | Set when meeting begins |
| `EndedAt` | `DateTime?` | Set when meeting ends |
| `Status` | `MeetingStatus` | Defaults to `Scheduled` |
| `CreatedAt` | `DateTime` | Defaults to `DateTime.UtcNow` |
| `HostId` | `string` | FK to `ApplicationUser` |
| `Host` | `ApplicationUser` | Navigation |
| `CalendarEvent` | `CalendarEvent?` | Back-link navigation |
| `Transcript` | `MeetingTranscript?` | Navigation |
| `Summary` | `MeetingSummary?` | Navigation |
| `Participants` | `ICollection<MeetingParticipant>` | Navigation |
| `Invitations` | `ICollection<MeetingInvitation>` | Navigation |
| `Notes` | `ICollection<Note>` | Navigation |
| `Tasks` | `ICollection<TaskItem>` | Navigation |

#### `MeetingParticipant` — `MeetIQ.Domain/Entities/MeetingParticipant.cs`

| Property | Type | Notes |
|---|---|---|
| `Id` | `Guid` | |
| `MeetingId` | `Guid` | FK |
| `Meeting` | `Meeting` | Navigation |
| `UserId` | `string` | FK |
| `User` | `ApplicationUser` | Navigation |
| `JoinedAt` | `DateTime` | |
| `LeftAt` | `DateTime?` | |

#### `MeetingInvitation` — `MeetIQ.Domain/Entities/MeetingInvitation.cs`

| Property | Type | Notes |
|---|---|---|
| `Id` | `Guid` | |
| `MeetingId` | `Guid` | FK |
| `Meeting` | `Meeting` | Navigation |
| `InvitedUserId` | `string` | FK (with `[ForeignKey]` attribute) |
| `InvitedUser` | `ApplicationUser` | Navigation |
| `InvitedByUserId` | `string` | FK (with `[ForeignKey]` attribute) |
| `InvitedBy` | `ApplicationUser` | Navigation |
| `Status` | `InvitationStatus` | Defaults to `Pending` |
| `InvitedAt` | `DateTime` | Defaults to `DateTime.UtcNow` |
| `RespondedAt` | `DateTime?` | |

#### `MeetingTranscript` — `MeetIQ.Domain/Entities/MeetingTranscript.cs`

| Property | Type | Notes |
|---|---|---|
| `Id` | `Guid` | |
| `MeetingId` | `Guid` | FK (1:1 with Meeting) |
| `Meeting` | `Meeting` | Navigation |
| `AudioFilePath` | `string?` | Relative path to saved audio |
| `Text` | `string?` | Transcript text after Whisper |
| `Language` | `string?` | Detected language from Whisper |
| `Status` | `TranscriptStatus` | Defaults to `PendingTranscription` |
| `CreatedAt` | `DateTime` | |
| `UpdatedAt` | `DateTime?` | |

#### `MeetingSummary` — `MeetIQ.Domain/Entities/MeetingSummary.cs`

| Property | Type | Notes |
|---|---|---|
| `Id` | `Guid` | |
| `MeetingId` | `Guid` | FK (1:1 with Meeting) |
| `SummaryText` | `string` | Groq summary output |
| `KeyInsights` | `string?` | Groq key-insight bullet points |
| `KeyDecisions` | `string?` | Stored as JSON string in DB |
| `GeneratedAt` | `DateTime` | |
| `UpdatedAt` | `DateTime?` | |
| `IsEdited` | `bool` | |

#### `CalendarEvent` — `MeetIQ.Domain/Entities/CalendarEvent.cs`

| Property | Type | Notes |
|---|---|---|
| `Id` | `Guid` | |
| `Title` | `string` | |
| `Description` | `string?` | |
| `StartTime` | `DateTime` | |
| `EndTime` | `DateTime` | |
| `Color` | `string` | Defaults to `"#3B82F6"` |
| `CreatedAt` | `DateTime` | |
| `IsDeleted` | `bool` | Soft-delete flag |
| `OwnerId` | `string` | FK |
| `Owner` | `ApplicationUser` | Navigation |
| `MeetingId` | `Guid?` | Optional FK |
| `Meeting` | `Meeting?` | Navigation |
| `Notes` | `ICollection<Note>` | Navigation |

#### `Note` — `MeetIQ.Domain/Entities/Note.cs`

| Property | Type | Notes |
|---|---|---|
| `Id` | `Guid` | |
| `Title` | `string` | |
| `Content` | `string` | |
| `CreatedAt` | `DateTime` | |
| `UpdatedAt` | `DateTime` | |
| `IsDeleted` | `bool` | Soft-delete flag |
| `IsAutoGenerated` | `bool` | True if created by AI |
| `IsEdited` | `bool` | True if user edited AI content |
| `AuthorId` | `string` | FK |
| `Author` | `ApplicationUser` | Navigation (`ModelSnapshot.cs:L842`) |
| `MeetingId` | `Guid?` | Optional FK |
| `Meeting` | `Meeting?` | Navigation |
| `CalendarEventId` | `Guid?` | Optional FK |
| `CalendarEvent` | `CalendarEvent?` | Navigation |
| `NoteTags` | `ICollection<NoteTag>` | Navigation |

#### `NoteTag` — `MeetIQ.Domain/Entities/NoteTag.cs`
Composite PK join table for the many-to-many `Note`↔`Tag` relationship.

| Property | Type |
|---|---|
| `NoteId` | `Guid` (FK, part of composite PK) |
| `Note` | `Note` |
| `TagId` | `int` (FK, part of composite PK) |
| `Tag` | `Tag` |

#### `Tag` — `MeetIQ.Domain/Entities/Tag.cs`

| Property | Type |
|---|---|
| `Id` | `int` (identity) |
| `Name` | `string` |
| `NoteTags` | `ICollection<NoteTag>` |

#### `TaskItem` — `MeetIQ.Domain/Entities/TaskItem.cs`

| Property | Type | Notes |
|---|---|---|
| `Id` | `Guid` | |
| `Title` | `string` | |
| `Description` | `string?` | |
| `Priority` | `TaskPriority` | |
| `Status` | `TaskStatus` | |
| `DueDate` | `DateTime?` | |
| `CreatedAt` | `DateTime` | |
| `IsDeleted` | `bool` | Soft-delete flag |
| `DeletedAt` | `DateTime?` | |
| `IsAutoGenerated` | `bool` | True if created by AI |
| `UserId` | `string` | FK — task *owner* |
| `User` | `ApplicationUser` | Navigation |
| `AssigneeId` | `string?` | FK — task *assignee* (nullable) |
| `Assignee` | `ApplicationUser?` | Navigation |
| `MeetingId` | `Guid?` | Optional FK |
| `Meeting` | `Meeting?` | Navigation |

#### `Notification` — `MeetIQ.Domain/Entities/Notification.cs`

| Property | Type | Notes |
|---|---|---|
| `Id` | `Guid` | |
| `UserId` | `string` | FK — recipient |
| `Title` | `string` | max 200 chars |
| `Message` | `string` | max 1000 chars |
| `Type` | `NotificationType` | |
| `ActionUrl` | `string?` | max 500 chars |
| `ReferenceId` | `Guid?` | Optional pointer to related entity |
| `ReferenceType` | `NotificationReferenceType?` | |
| `IsRead` | `bool` | |
| `ReadAt` | `DateTime?` | |
| `IsDeleted` | `bool` | Soft-delete flag |
| `CreatedAt` | `DateTime` | |

#### `FeedbackReport` — `MeetIQ.Domain/Entities/FeedbackReport.cs`

| Property | Type |
|---|---|
| `Id` | `Guid` |
| `Type` | `FeedbackType` |
| `Message` | `string` |
| `Status` | `FeedbackStatus` (defaults to `Open`) |
| `CreatedAt` | `DateTime` |
| `ReporterId` | `string` (FK) |
| `Reporter` | `ApplicationUser` |

### Enums

| Enum | Values |
|---|---|
| `MeetingStatus` | `Scheduled=0`, `InProgress=1`, `Ended=2`, `Cancelled=3` |
| `InvitationStatus` | `Pending=0`, `Accepted=1`, `Declined=2` |
| `TranscriptStatus` | `PendingTranscription`, `Transcribing`, `Completed`, `Failed` |
| `TaskStatus` | `ToDo`, `InProgress`, `Done` |
| `TaskPriority` | `Low`, `Medium`, `High` |
| `FeedbackType` | `Bug=0`, `FeatureRequest=1`, `GeneralFeedback=2`, `Other=3` |
| `FeedbackStatus` | `Open=0`, `InReview=1`, `Resolved=2`, `Closed=3` |
| `NotificationType` | `MeetingScheduled=1`, `MeetingStartingSoon=2`, `MeetingCancelled=3`, `MeetingUpdated=4`, `MeetingEnded=5`, `ParticipantJoined=10`, `YouWereAddedToMeeting=11`, `InvitationReceived=12`, `InvitationRevoked=13`, `InvitationAccepted=14`, `InvitationDeclined=15`, `TranscriptReady=20`, `SummaryReady=21`, `TasksAutoGenerated=22`, `TaskAssigned=30`, `TaskDueSoon=31`, `TaskOverdue=32`, `TaskStatusChanged=33`, `NoteShared=40`, `FeedbackReceived=50`, `SystemAlert=51` |
| `NotificationReferenceType` | `Meeting=1`, `Task=2`, `Note=3`, `Transcript=4`, `Summary=5`, `CalendarEvent=6`, `FeedbackReport=7` |

Source: `MeetIQ.Domain/Enums/*.cs`

---

## 3. Application Layer

**Purpose**: Orchestrates use cases via CQRS (MediatR). Contains commands, queries, validators, DTOs, pipeline behaviors, and interfaces that Infrastructure and Web must implement.

**Depends on**: Domain only (`MeetIQ.Application/MeetIQ.Application.csproj:L17-L19`), plus `FluentValidation.AspNetCore` (`L11`) which transitively brings in `Microsoft.AspNetCore.App` framework types (including `Microsoft.AspNetCore.SignalR`).

### Folder Structure

```
MeetIQ.Application/
├── Common/
│   ├── Behaviors/
│   │   ├── TransactionBehavior.cs
│   │   └── ValidationBehavior.cs
│   ├── Constants/
│   │   └── Roles.cs
│   ├── Exceptions/
│   │   ├── BadRequestException.cs
│   │   ├── NotFoundException.cs
│   │   └── UnauthorizedException.cs
│   ├── Options/
│   │   └── SelectOption.cs
│   └── Results/
│       ├── NotesIndexResult.cs
│       └── PagedResult.cs
├── DependencyInjection/
│   └── ApplicationServiceRegistration.cs
├── Features/
│   ├── Auth/
│   ├── Calendar/
│   ├── Dashboard/
│   ├── Feedback/
│   ├── Meetings/
│   ├── Notes/
│   ├── Notifications/
│   ├── Profile/
│   ├── Summaries/
│   ├── SystemHealth/
│   ├── Tasks/
│   ├── Transcripts/
│   └── Users/
└── Interfaces/
    ├── ICommand.cs
    ├── INotificationPusher.cs
    ├── IUnitOfWork.cs
    ├── NotificationPushDto.cs
    ├── Repositories/
    └── Services/
```

### MediatR Pipeline Behaviors (registered in order)

Registered in `MeetIQ.Application/DependencyInjection/ApplicationServiceRegistration.cs:L15-L21`:

1. **`ValidationBehavior<TRequest, TResponse>`** (`L18`) — registered as `Transient`. Runs all FluentValidation validators for the request; throws `ValidationException` if any fail (`ValidationBehavior.cs:L20-L35`). Applies to all requests.
2. **`TransactionBehavior<TRequest, TResponse>`** (`L21`) — registered as `Scoped`. Wraps handlers whose request implements `ICommand<TResponse>` (`TransactionBehavior.cs:L20`: `if (request is not ICommand<TResponse>) return await next();`) in a DB transaction (`IUnitOfWork.BeginTransactionAsync` / `CommitAsync` / `RollbackAsync`). Passes through (no-op) for queries and any command implementing `IRequest` / `IRequest<T>` directly instead of `ICommand<TResponse>`.

> **Issue**: `ValidationBehavior` is registered as `Transient` while `TransactionBehavior` is `Scoped`. Mixing lifetimes (Transient inside Scoped) can cause subtle DI lifetime issues.

### Interfaces

#### `Interfaces/ICommand.cs`
```csharp
public interface ICommand<TResponse> : IRequest<TResponse> {}
```
Marker interface that `TransactionBehavior` uses to identify write operations.

#### `Interfaces/IUnitOfWork.cs`
```csharp
public interface IUnitOfWork {
    Task BeginTransactionAsync();
    Task CommitAsync();
    Task RollbackAsync();
}
```

#### `Interfaces/INotificationPusher.cs`
```csharp
public interface INotificationPusher {
    Task PushAsync(string userId, NotificationPushDto notification);
    Task PushUnreadCountAsync(string userId, int count);
}
```

#### `Interfaces/NotificationPushDto.cs` (misplaced — not an interface)
```csharp
public class NotificationPushDto {
    public Guid Id { get; set; }
    public string Title { get; set; } = null!;
    public string Message { get; set; } = null!;
    public string? ActionUrl { get; set; }
    public NotificationType Type { get; set; }
    public string CreatedAt { get; set; } = null!;
}
```

#### `Interfaces/Services/`

| Interface | Key Methods |
|---|---|
| `IAuthService` | `RegisterAsync(RegisterDto)`, `LoginAsync(LoginDto)`, `ExternalLoginAsync(ExternalLoginInfo)`, `GetByIdAsync(string)`, `GetUserRolesAsync`, `RemoveFromRolesAsync`, `AddToRoleAsync`, `ChangePasswordAsync` |
| `IFileStorageService` | `UploadAsync(IFormFile, folder)`, `DeleteAsync(filePath)` |
| `IJitsiTokenService` | `GenerateToken(roomId, userId, userName, userEmail, isModerator)` |
| `INotificationService` | `NotifyAsync(...)`, `NotifyMeetingAsync(...)` |
| `IRecordingService` | `SaveAsync(meetingId, audio, ct)`, `GetPathAsync(meetingId, ct)` |
| `ITranscriptionService` | `TranscribeAsync(audioFilePath, ct)` → `TranscriptionResult` |
| `IAnalysisService` | `AnalyzeTranscriptAsync(transcript, meetingTitle, ct)` → `MeetingAnalysisResult` |

#### `Interfaces/Repositories/`

| Interface | Extends | Custom Methods |
|---|---|---|
| `IRepository<T>` | — | `GetAsync`, `AddAsync`, `AddRangeAsync`, `Update`, `Delete`, `SaveChangesAsync` (`Repository.cs:L20-L38`) |
| `IMeetingRepository` | `IRepository<Meeting>` | `GetByIdAsync`, `GetMeetingsAsync`, `GetUserMeetingSelectListAsync`, `GetParticipantAsync`, `AddParticipantAsync`, `UpdateParticipant`, `MarkAllParticipantsLeftAsync`, `GetMeetingsStartingBetweenAsync`, `WasNotifiedRecentlyAsync`, `GetInvitationAsync`, `GetInvitationByIdAsync`, `GetUserPendingInvitationsAsync`, `AddInvitationAsync`, `UpdateInvitation`, `DeleteInvitation`, `GetInvitedUserIdsAsync`, `SearchUsersToInviteAsync`, `GetMeetingWithTranscription` |
| `IMeetingParticipantRepository` | `IRepository<MeetingParticipant>` | Empty — no extra methods (`IMeetingParticipantRepository.cs:L5-L8`) |
| `ICalendarEventRepository` | `IRepository<CalendarEvent>` | `GetEventsAsync`, `GetByIdAsync(id, ownerId)`, `GetUserEventsForSelectAsync` |
| `IDashboardRepository` | — | `GetStatsAsync`, `GetUpcomingMeetingsAsync`, `GetRecentTasksAsync`, `GetRecentNotesAsync` |
| `IFeedbackRepository` | `IRepository<FeedbackReport>` | `GetByIdAsync`, `GetFeedbacksAsync`, `GetMyFeedbacksAsync`, `GetOpenFeedbacksCount` |
| `INoteRepository` | `IRepository<Note>` | `GetWithNoteTagsAsync`, `GetByIdAsync`, `GetNotesAsync` |
| `ITagRepository` | `IRepository<Tag>` | `GetOrCreateAsync`, `GetAllNamesAsync`, `GetAllAsync` |
| `INoteTagRepository` | `IRepository<NoteTag>` | Inherits base only |
| `INotificationRepository` | `IRepository<Notification>` | `GetUserNotificationsAsync`, `GetUnreadCountAsync`, `MarkAllAsReadAsync`, `GetByIdAsync` |
| `ITaskRepository` | `IRepository<TaskItem>` | `GetByIdAsync`, `GetTasksAsync`, `GetPendingTasksCount`, `GetTasksDueBetweenAsync`, `GetOverdueTasksAsync`, `WasNotifiedRecentlyAsync` |
| `ITranscriptRepository` | `IRepository<MeetingTranscript>` | `GetByIdAsync`, `GetUserTranscriptsAsync` |
| `ISummaryRepository` | `IRepository<MeetingSummary>` | `GetByIdAsync`, `GetUserSummariesAsync` |
| `IUserRepository` | `IRepository<ApplicationUser>` | `GetUsersAsync`, `GetUserByIdAsync`, `GetMyProfileAsync` |
| `ISystemHealthRepository` | — | `GetSystemHealthAsync` |

### Common Types (`MeetIQ.Application/Common/`)

| Class | Purpose | Source |
|---|---|---|
| `PagedResult<T>` | Generic paging wrapper (`Items`, `TotalCount`, `Page`, `PageSize`, computed `TotalPages`, `HasPreviousPage`, `HasNextPage`) | `Common/Results/PagedResult.cs` |
| `NotesIndexResult` | Composite result for Notes index (`Notes`, `Total`, `AllTags`) | `Common/Results/NotesIndexResult.cs` |
| `SelectOption` | Record `(string Value, string Text)` for dropdown binding | `Common/Options/SelectOption.cs` |
| `Roles` (static) | Constants `Admin = "Admin"`, `User = "User"` | `Common/Constants/Roles.cs` |
| `BadRequestException` | Custom exception — HTTP 400 | `Common/Exceptions/BadRequestException.cs` |
| `NotFoundException` | Custom exception — HTTP 404 | `Common/Exceptions/NotFoundException.cs` |
| `UnauthorizedException` | Custom exception — HTTP 401 | `Common/Exceptions/UnauthorizedException.cs` |

### Feature Folders — Commands & Queries (with exact declarations & `TransactionBehavior` status)

#### `Features/Auth`

| Class & Declaration | Handler | Validator | Tx? | What It Does |
|---|---|---|---|---|
| `RegisterCommand : ICommand<AuthResponse>` (`RegisterCommand.cs:L6`) | `RegisterHandler` | `RegisterCommandValidator` → `RegisterDtoValidator` | Yes | Calls `IAuthService.RegisterAsync(dto.RegisterDto)` |
| `LoginCommand : ICommand<AuthResponse>` (`LoginCommand.cs:L6`) | `LoginHandler` | `LoginCommandValidator` → `LoginDtoValidator` | Yes | Calls `IAuthService.LoginAsync(dto.LoginDto)` |
| `ExternalLoginCommand : ICommand<AuthResponse>` (`ExternalLoginCommand.cs:L7`) | `ExternalLoginHandler` | None | Yes | Calls `IAuthService.ExternalLoginAsync(request.Info)` |

**DTOs**: `RegisterDto` (`FullName`, `Email`, `Password`), `LoginDto` (`Email`, `Password`, `RememberMe`), `AuthResponse`.

#### `Features/Calendar`

| Class & Declaration | Handler | Validator | Tx? | What It Does |
|---|---|---|---|---|
| `CreateCalendarEventCommand : ICommand<Guid>` (`CreateCalendarEventCommand.cs:L5`) | `CreateCalendarEventCommandHandler` | `CreateCalendarEventCommandValidator` | Yes | Creates a `CalendarEvent` via `ICalendarEventRepository` |
| `UpdateCalendarEventCommand : ICommand<Unit>` (`UpdateCalendarEventCommand.cs:L6`) | `UpdateCalendarEventCommandHandler` | `UpdateCalendarEventCommandValidator` | Yes | Updates an event owned by `OwnerId` |
| `DeleteCalendarEventCommand : ICommand<Unit>` (`DeleteCalendarEventCommand.cs:L6`) | `DeleteCalendarEventCommandHandler` | None | Yes | Soft-deletes a calendar event |
| `GetCalendarEventsQuery : IRequest<IReadOnlyList<CalendarEventDto>>` (`GetCalendarEventsQuery.cs:L6`) | `GetCalendarEventsQueryHandler` | None | No | Returns events for a user |
| `GetCalendarEventByIdQuery : IRequest<CalendarEventDetailsDto?>` (`GetCalendarEventByIdQuery.cs:L6`) | `GetCalendarEventByIdQueryHandler` | None | No | Returns one event |
| `GetUserCalendarEventsQuery : IRequest<IEnumerable<CalendarEventSelectDto>>` (`GetUserCalendarEventsQuerغ/GetUserCalendarEventsQuery.cs:L6`) | `GetUserCalendarEventsQueryHandler` | None | No | Returns events for select dropdowns (folder name contains Arabic char `غ`) |

**DTOs**: `CalendarEventDto`, `CalendarEventDetailsDto`, `CalendarEventSelectDto`, `MeetingSelectDto` (Calendar-scoped).

#### `Features/Dashboard`

| Class & Declaration | Handler | Tx? | What It Does |
|---|---|---|---|
| `GetDashboardQuery : IRequest<DashboardDto>` (`GetDashboardQuery.cs:L6`) | `GetDashboardQueryHandler` | No | Aggregates stats, upcoming meetings, recent tasks, recent notes via `IDashboardRepository` |

**DTOs**: `DashboardDto`, `DashboardStatsDto`, `UpcomingMeetingDto`, `RecentTaskDto`, `RecentNoteDto`.

#### `Features/Feedback`

| Class & Declaration | Handler | Validator | Tx? | What It Does |
|---|---|---|---|---|
| `CreateFeedbackCommand : ICommand<Guid>` (`CreateFeedbackCommand.cs:L6`) | `CreateFeedbackCommandHandler` | `CreateFeedbackCommandValidator` | Yes | Creates a `FeedbackReport` |
| `UpdateFeedbackStatusCommand : ICommand<bool>` (`UpdateFeedbackStatusCommand.cs:L6`) | `UpdateFeedbackStatusCommandHandler` | `UpdateFeedbackStatusCommandValidator` | Yes | Updates `FeedbackReport.Status` |
| `GetFeedbacksQuery : IRequest<PagedResult<FeedbackListItemDto>>` (`GetFeedbacksQuery.cs:L8`) | `GetFeedbacksQueryHandler` | None | No | Paged list (admin) |
| `GetMyFeedbacksQuery : IRequest<PagedResult<FeedbackListItemDto>>` (`GetMyFeedbacksQuery.cs:L8`) | `GetMyFeedbacksQueryHandler` | None | No | Paged list (current user) |
| `GetFeedbackByIdQuery : IRequest<FeedbackDetailsDto?>` (`GetFeedbackByIdQuery.cs:L6`) | `GetFeedbackByIdQueryHandler` | None | No | Detail view |

**DTOs**: `FeedbackDetailsDto`, `FeedbackListItemDto`.

#### `Features/Meetings`

| Class & Declaration | Handler | Validator | Tx? | What It Does |
|---|---|---|---|---|
| `CreateMeetingCommand : ICommand<Guid>` (`CreateMeetingCommand.cs:L5`) | `CreateMeetingCommandHandler` | `CreateMeetingCommandValidator` | Yes | Creates `Meeting` + linked `CalendarEvent`; generates `JitsiRoomId` |
| `StartMeetingCommand : ICommand<bool>` (`StartMeetingCommand.cs:L5`) | `StartMeetingCommandHandler` | None | Yes | Sets `Status = InProgress`, `StartedAt = UtcNow`; notifies invited users via `INotificationService.NotifyMeetingAsync` with `NotificationType.YouWereAddedToMeeting` (`StartMeetingCommandHandler.cs:L45-L54`) |
| `EndMeetingCommand : ICommand<bool>` (`EndMeetingCommand.cs:L5`) | `EndMeetingCommandHandler` | None | Yes | Sets `Status = Ended`, `EndedAt = UtcNow`, marks participants left; pushes `"MeetingEnded"` via `IHubContext<MeetingHub>` (`L49-L51`); notifies invited users with `NotificationType.MeetingEnded` (`L55-L64`). **Does NOT enqueue any Hangfire job.** |
| `CancelMeetingCommand : ICommand<bool>` (`CancelMeetingCommand.cs:L5`) | `CancelMeetingCommandHandler` | None | Yes | Sets `Status = Cancelled`; notifies invited users with `NotificationType.MeetingCancelled` (`CancelMeetingCommandHandler.cs:L42-L51`) |
| `JoinMeetingCommand : ICommand<bool>` (`JoinMeetingCommand.cs:L5`) | `JoinMeetingCommandHandler` | None | Yes | Creates a `MeetingParticipant` record |
| `LeaveMeetingCommand : ICommand<bool>` (`LeaveMeetingCommand.cs:L5`) | `LeaveMeetingCommandHandler` | None | Yes | Sets `MeetingParticipant.LeftAt = UtcNow` |
| `InviteUserCommand : ICommand<Guid>` (`InviteUserCommand.cs:L5`) | `InviteUserCommandHandler` | `InviteUserCommandValidator` | Yes | Creates `MeetingInvitation`; sends `InvitationReceived` notification |
| `RespondToInvitationCommand : ICommand<bool>` (`RespondToInvitationCommand.cs:L6`) | `RespondToInvitationCommandHandler` | `RespondToInvitationCommandValidator` | Yes | Updates `InvitationStatus`; sends `InvitationAccepted`/`InvitationDeclined` notification |
| `RevokeInvitationCommand : ICommand<bool>` (`RevokeInvitationCommand.cs:L5`) | `RevokeInvitationCommandHandler` | None | Yes | Revokes invitation; sends `InvitationRevoked` |
| `TranscribeMeetingCommand : IRequest<TranscribeMeetingResult>` (`TranscribeMeetingCommand.cs:L5`) | `TranscribeMeetingCommandHandler` | None | **No** | Sent synchronously from `MeetingsController.Transcribe` (`L312`). Runs Whisper on `AudioFilePath`, saves `Text`, `Language`, `Status = Completed` (`TranscribeMeetingCommandHandler.cs:L58-L66`). Sends **no** notifications. |
| `AnalyzeMeetingCommand : IRequest<AnalyzeMeetingResult>` (`AnalyzeMeetingCommand.cs:L5`) | `AnalyzeMeetingCommandHandler` | None | **No** | Sent synchronously from `MeetingsController.Analyze` (`L330`). Calls Groq `AnalyzeTranscriptAsync`, then **directly saves** `MeetingSummary`, `TaskItem`s (`IsAutoGenerated = true`), and `Note`s (`IsAutoGenerated = true`) (`AnalyzeMeetingCommandHandler.cs:L69-L129`). Sends **no** notifications. |
| `PreviewAnalysisCommand : ICommand<PreviewAnalysisResult>` (`PreviewAnalysisCommand.cs:L7`) | `PreviewAnalysisCommandHandler` | None | Yes | Sent from `MeetingsController.PreviewAnalysis` (`L346`). Runs Groq `AnalyzeTranscriptAsync` and returns `AnalysisPreviewDto` without saving. |
| `ConfirmAnalysisCommand : ICommand<ConfirmAnalysisResult>` (`ConfirmAnalysisCommand.cs:L6`) | `ConfirmAnalysisCommandHandler` | None | Yes | Sent from `MeetingsController.ConfirmAnalysis` (`L361`). Saves `MeetingSummary`, approved `TaskItem`s (`IsAutoGenerated = true`), and approved `Note`s (`IsAutoGenerated = true`) (`ConfirmAnalysisCommandHandler.cs:L54-L115`). Sends **no** notifications. |
| `GetMeetingByIdQuery : IRequest<MeetingDetailsDto?>` (`GetMeetingByIdQuery.cs:L6`) | `GetMeetingByIdQueryHandler` | None | No | Full meeting detail |
| `GetMeetingsQuery : IRequest<PagedResult<MeetingListItemDto>>` (`GetMeetingsQuery.cs:L8`) | `GetMeetingsQueryHandler` | None | No | Paged list |
| `GetUserMeetingsQuery : IRequest<List<MeetingSelectDto>>` (`GetUserMeetingsQuery.cs:L6`) | `GetUserMeetingsQueryHandler` | None | No | Current user's meetings for dropdown |
| `GetUserPendingInvitationsQuery : IRequest<List<MeetingInvitationDto>>` (`GetUserPendingInvitationsQuery.cs:L6`) | `GetUserPendingInvitationsQueryHandler` | None | No | Pending invitations for current user |
| `SearchUsersToInviteQuery : IRequest<List<UserSearchResultDto>>` (`SearchUsersToInviteQuery.cs:L6`) | `SearchUsersToInviteQueryHandler` | None | No | AJAX search for invite panel |

**DTOs**: `MeetingDetailsDto`, `MeetingListItemDto`, `MeetingParticipantDto`, `MeetingInvitationDto`, `AnalysisPreviewDto`, `PreviewTaskDto`, `PreviewNoteDto`, `UserSearchResultDto`, `MeetingSelectDto`.

**Hub** (misplaced in Application):
`MeetIQ.Application/Features/Meetings/Hubs/MeetingHub.cs:L1-L12` — a SignalR `Hub` class inside `MeetIQ.Application` with `JoinMeeting(string meetingId)`. Compiles because `FluentValidation.AspNetCore` (`MeetIQ.Application.csproj:L11`) transitively references `Microsoft.AspNetCore.App`.

#### `Features/Notes`

| Class & Declaration | Handler | Validator | Tx? |
|---|---|---|---|
| `CreateNoteCommand : ICommand<Guid>` (`CreateNoteCommand.cs:L5`) | `CreateNoteCommandHandler` | `CreateNoteCommandValidator` | Yes |
| `UpdateNoteCommand : ICommand<bool>` (`UpdateNoteCommand.cs:L5`) | `UpdateNoteCommandHandler` | `UpdateNoteCommandValidator` | Yes |
| `DeleteNoteCommand : ICommand<bool>` (`DeleteNoteCommand.cs:L5`) | `DeleteNoteCommandHandler` | None | Yes |
| `GetNotesQuery : IRequest<NotesIndexResult>` (`GetNotesQuery.cs:L6`) | `GetNotesQueryHandler` | None | No |
| `GetNoteDetailsQuery : IRequest<NoteDetailsDto>` (`GetNoteDetailsQuery.cs:L6`) | `GetNoteDetailsQueryHandler` | None | No |
| `GetAllTagsQuery : IRequest<List<TagDto>>` (`GetAllTagsQuery.cs:L6`) | `GetAllTagsQueryHandler` | None | No |

**DTOs**: `NoteCardDto`, `NoteDetailsDto`, `NoteListItemDto`, `TagDto`.

#### `Features/Notifications`

| Class & Declaration | Handler | Validator | Tx? |
|---|---|---|---|
| `CreateNotificationCommand : ICommand<Guid>` (`CreateNotificationCommand.cs:L6`) | `CreateNotificationCommandHandler` | `CreateNotificationCommandValidator` | Yes |
| `DeleteNotificationCommand : IRequest` (`DeleteNotificationCommand.cs:L5`) | `DeleteNotificationCommandHandler` | None | **No** |
| `MarkAsReadCommand : IRequest` (`MarkAsReadCommand.cs:L5`) | `MarkAsReadCommandHandler` | None | **No** |
| `MarkAllAsReadCommand : IRequest` (`MarkAllAsReadCommand.cs:L5`) | `MarkAllAsReadCommandHandler` | None | **No** |
| `GetNotificationsQuery : IRequest<PagedResult<NotificationDto>>` (`GetNotificationsQuery.cs:L6`) | `GetNotificationsQueryHandler` | None | No |
| `GetUserNotificationsQuery : IRequest<List<NotificationDto>>` (`GetUserNotificationsQuery.cs:L6`) | `GetUserNotificationsQueryHandler` | None | No |
| `GetUnreadCountQuery : IRequest<int>` (`GetUnreadCountQuery.cs:L5`) | `GetUnreadCountQueryHandler` | None | No |

**DTOs**: `NotificationDto`, `MeetingStartingDto` (`Job/DTOs/`), `TaskDueDto` (`Job/DTOs/`).

#### `Features/Profile`

| Class & Declaration | Handler | Validator | Tx? |
|---|---|---|---|
| `UpdateProfileCommand : ICommand<bool>` (`UpdateProfileCommand.cs:L6`) | `UpdateProfileCommandHandler` | `UpdateProfileCommandValidator` | Yes |
| `ChangePasswordCommand : ICommand<bool>` (`ChangePasswordCommand.cs:L5`) | `ChangePasswordCommandHandler` | `ChangePasswordCommandValidator` | Yes |
| `GetMyProfileQuery : IRequest<MyProfileDto?>` (`GetMyProfileQuery.cs:L6`) | `GetMyProfileQueryHandler` | None | No |

**DTOs**: `MyProfileDto`.

#### `Features/Summaries`

| Class & Declaration | Handler | Tx? |
|---|---|---|
| `GetSummariesQuery : IRequest<List<SummaryListItemDto>>` (`GetSummariesQuery.cs:L5`) | `GetSummariesQueryHandler` | No |
| `GetSummaryByIdQuery : IRequest<SummaryDetailsDto?>` (`GetSummaryByIdQuery.cs:L5`) | `GetSummaryByIdQueryHandler` | No |

**DTOs**: `SummaryListItemDto`, `SummaryDetailsDto`.

#### `Features/SystemHealth`

| Class & Declaration | Handler | Tx? |
|---|---|---|
| `GetSystemHealthQuery : IRequest<SystemHealthDto>` (`GetSystemHealthQuery.cs:L6`) | `GetSystemHealthQueryHandler` | No |

**DTOs**: `SystemHealthDto`, `MeetingActivityPointDto`, `RecentActivityDto`, `UserGrowthPointDto`.

#### `Features/Tasks`

| Class & Declaration | Handler | Validator | Tx? |
|---|---|---|---|
| `CreateTaskCommand : ICommand<Guid>` (`CreateTaskCommand.cs:L6`) | `CreateTaskCommandHandler` | `CreateTaskCommandValidator` | Yes |
| `UpdateTaskCommand : ICommand<bool>` (`UpdateTaskCommand.cs:L6`) | `UpdateTaskCommandHandler` | `UpdateTaskCommandValidator` | Yes |
| `DeleteTaskCommand : ICommand<Unit>` (`DeleteTaskCommand.cs:L6`) | `DeleteTaskCommandHandler` | `DeleteTaskCommandValidator` | Yes |
| `ChangeTaskStatusCommand : ICommand<Unit>` (`ChangeTaskStatusCommand.cs:L7`) | `ChangeTaskStatusCommandHandler` | `ChangeTaskStatusCommandValidator` | Yes |
| `GetTasksQuery : IRequest<PagedResult<TaskListItemDto>>` (`GetTasksQuery.cs:L8`) | `GetTasksQueryHandler` | None | No |
| `GetTaskByIdQuery : IRequest<TaskDetailsDto?>` (`GetTaskByIdQuery.cs:L6`) | `GetTaskByIdQueryHandler` | None | No |
| `GetPendingTasksCountQuery : IRequest<int>` (`GetPendingTasksCountQuery.cs:L5`) | `GetPendingTasksCountHandler` | None | No |

**Service Interface (Tasks-local)**: `ITaskAssignmentValidator` (`Features/Tasks/Services/ITaskAssignmentValidator.cs`).
**DTOs**: `TaskListItemDto`, `TaskDetailsDto`, `MeetingSelectDto` (Tasks-scoped).

#### `Features/Transcripts`

| Class & Declaration | Handler | Tx? |
|---|---|---|
| `GetTranscriptsQuery : IRequest<List<TranscriptListItemDto>>` (`GetTranscriptsQuery.cs:L5`) | `GetTranscriptsQueryHandler` | No |
| `GetTranscriptByIdQuery : IRequest<TranscriptDetailsDto?>` (`GetTranscriptByIdQuery.cs:L5`) | `GetTranscriptByIdQueryHandler` | No |

**DTOs**: `TranscriptListItemDto`, `TranscriptDetailsDto`.

#### `Features/Users`

| Class & Declaration | Handler | Validator | Tx? |
|---|---|---|---|
| `ChangeUserRoleCommand : ICommand<bool>` (`ChangeUserRoleCommand.cs:L5`) | `ChangeUserRoleCommandHandler` | `ChangeUserRoleCommandValidator` | Yes |
| `ToggleUserStatusCommand : ICommand<bool>` (`ToggleUserStatusCommand.cs:L5`) | `ToggleUserStatusCommandHandler` | `ToggleUserStatusCommandValidator` | Yes |
| `GetUsersQuery : IRequest<PagedResult<UserListItemDto>>` (`GetUsersQuery.cs:L7`) | `GetUsersQueryHandler` | None | No |
| `GetUserByIdQuery : IRequest<UserDetailsDto?>` (`GetUserByIdQuery.cs:L6`) | `GetUserByIdQueryHandler` | None | No |

**DTOs**: `UserListItemDto`, `UserDetailsDto`, `UserSelectDto`.

---

## 4. Infrastructure Layer

**Purpose**: Implements all interfaces defined in Application. Owns EF Core, Dapper, SqlKata, Hangfire, SignalR, Identity, and external AI service calls.

**Depends on**: Application, Domain.

### Folder Structure

```
MeetIQ.Infrastructure/
├── DependencyInjection/
│   └── InfrastructureServiceRegistration.cs
├── Identity/
│   ├── AppClaimsPrincipalFactory.cs
│   ├── RoleSeeder.cs
│   ├── SeedExtensions.cs
│   └── UserSeeder.cs
├── Migrations/
│   ├── 20260426201834_Initial.cs
│   ├── 20260428185802_AddTaskSoftDeleteAttributes.cs
│   ├── 20260429121110_UpdateTaskItemTable.cs
│   ├── 20260501120743_AddIsDeletedAttToNoteTable.cs
│   ├── 20260501134103_AddIsDeletedAttToCalendarEventTable.cs
│   ├── 20260501210945_AddCalendarEventConfiguration.cs
│   ├── 20260504202602_AddNotificationEntity.cs
│   ├── 20260508091326_AddMeetingInvitationsTable.cs
│   ├── 20260509083956_UpdateMeetingInvitationTable.cs
│   ├── 20260510084450_UpdateTaskItemTableWithAssignedUserProperties.cs
│   ├── 20260511125810_AddTranscriptLanguageAttribute.cs
│   ├── 20260511230512_AddMeetingSummaryColumns.cs
│   └── ApplicationDbContextModelSnapshot.cs
├── Presistence/   ← note: folder name is a typo of "Persistence"
│   ├── ApplicationDbContext.cs
│   ├── UnitOfWork.cs
│   ├── Configurations/
│   │   ├── CalendarEventConfiguration.cs
│   │   ├── MeetingInvitationConfiguration.cs
│   │   ├── NotificationConfiguration.cs
│   │   └── TaskItemConfiguration.cs
│   └── Repositories/
│       ├── Repository.cs
│       ├── CalendarEventRepository.cs
│       ├── DashboardRepository.cs
│       ├── FeedbackRepository.cs
│       ├── MeetingParticipantRepository.cs
│       ├── MeetingRepository.cs
│       ├── NoteRepository.cs
│       ├── NoteTagRepository.cs
│       ├── NotificationRepository.cs
│       ├── SummaryRepository.cs
│       ├── SystemHealthRepository.cs
│       ├── TagRepository.cs
│       ├── TaskRepository.cs
│       ├── TranscriptRepository.cs
│       └── UserRepository .cs   ← note: filename has trailing space
├── Services/
│   ├── AuthService.cs
│   ├── GroqAnalysisService.cs
│   ├── GroqOptions.cs
│   ├── JitsiTokenService.cs
│   ├── LocalFileStorageService.cs
│   ├── NotificationService.cs
│   ├── RecordingService.cs
│   ├── TaskAssignmentValidator.cs
│   └── WhisperTranscriptionService.cs
└── SignalR/
    ├── NotificationHub.cs
    └── SignalRNotificationPusher.cs
```

### `ApplicationDbContext` — `MeetIQ.Infrastructure/Presistence/ApplicationDbContext.cs`

Extends `IdentityDbContext<ApplicationUser>` (`L9`).

**DbSets** (`L13-L25`): `ApplicationUsers`, `CalendarEvents`, `FeedbackReports`, `Meetings`, `MeetingParticipants`, `MeetingInvitations`, `MeetingSummaries`, `MeetingTranscripts`, `Notes`, `NoteTags`, `Tags`, `TaskItems`, `Notifications`.

`OnModelCreating` (`L28-L40`):
- `builder.Entity<NoteTag>().HasKey(x => new { x.NoteId, x.TagId });` (`L32-L33`)
- Applies: `CalendarEventConfiguration`, `NotificationConfiguration`, `MeetingInvitationConfiguration`, `TaskItemConfiguration` (`L36-L39`).

### `UnitOfWork` — `MeetIQ.Infrastructure/Presistence/UnitOfWork.cs`

Implements `IUnitOfWork`. Wraps `ApplicationDbContext` and delegates `BeginTransactionAsync()`, `CommitAsync()`, and `RollbackAsync()` to `Database.BeginTransactionAsync()` / transaction methods.

### Entity Configurations

#### `CalendarEventConfiguration` — `Presistence/Configurations/CalendarEventConfiguration.cs`
- `HasKey(e => e.Id)` (`L11`)
- `Title`: `IsRequired().HasMaxLength(200)` (`L13-L15`)
- `Description`: `HasMaxLength(2000)` (`L17-L18`)
- `Color`: `IsRequired().HasMaxLength(7).HasDefaultValue("#3B82F6")` (`L20-L23`)
- `OwnerId`: `IsRequired()` (`L25-L26`)
- `IsDeleted` shadow/property: `HasDefaultValue(false)` (`L29-L30`), global query filter `HasQueryFilter(e => !EF.Property<bool>(e, "IsDeleted"))` (`L32`)
- `Owner` FK: `HasOne(e => e.Owner).WithMany().HasForeignKey(e => e.OwnerId).OnDelete(DeleteBehavior.Restrict)` (`L35-L38`) — leaves `ApplicationUser.CalendarEvents` unmapped, causing EF Core to generate shadow FK `ApplicationUserId`.
- `Meeting` FK: `HasOne(e => e.Meeting).WithMany().HasForeignKey(e => e.MeetingId).IsRequired(false).OnDelete(DeleteBehavior.SetNull)` (`L40-L44`) — leaves `Meeting.CalendarEvent` unmapped, causing EF Core to generate shadow FK `MeetingId1` (unique).
- `Notes` FK: `HasMany(e => e.Notes).WithOne().HasForeignKey(n => n.CalendarEventId).IsRequired(false).OnDelete(DeleteBehavior.SetNull)` (`L46-L50`) — leaves `Note.CalendarEvent` unmapped, causing EF Core to generate shadow FK `CalendarEventId1` on `Notes`.
- `ToTable("CalendarEvents")` (`L52`).

#### `MeetingInvitationConfiguration` — `Presistence/Configurations/MeetingInvitationConfiguration.cs`
- `InvitedUser` FK → `DeleteBehavior.Restrict` (`L10-L13`)
- `InvitedBy` FK → `DeleteBehavior.Restrict` (`L15-L18`)
- `Meeting` FK (`WithMany(m => m.Invitations)`) → `DeleteBehavior.Cascade` (`L20-L23`)

#### `NotificationConfiguration` — `Presistence/Configurations/NotificationConfiguration.cs`
- `ToTable("Notifications")`, `HasKey(x => x.Id)` (`L11-L13`)
- `Title`: `IsRequired().HasMaxLength(200)` (`L15-L17`)
- `Message`: `IsRequired().HasMaxLength(1000)` (`L19-L21`)
- `ActionUrl`: `HasMaxLength(500)` (`L23-L24`)
- `Type` (`HasConversion<int>()`), `ReferenceType` (`HasConversion<int?>()`) (`L26-L30`)
- Indexes: `(UserId, IsRead, IsDeleted)` (`L33`), `(UserId, CreatedAt)` (`L36`)
- `User` FK → `DeleteBehavior.Cascade` (`L38-L41`)

#### `TaskItemConfiguration` — `Presistence/Configurations/TaskItemConfiguration.cs`
- `User` (`WithMany(u => u.Tasks)`) FK `UserId` → `DeleteBehavior.Restrict` (`L11-L14`)
- `Assignee` (`WithMany(u => u.AssignedTasks)`) FK `AssigneeId` (`IsRequired(false)`) → `DeleteBehavior.SetNull` (`L16-L20`)

### Migration History (in chronological order)

| # | Migration Name | Date |
|---|---|---|
| 1 | `Initial` | 2026-04-26 |
| 2 | `AddTaskSoftDeleteAttributes` | 2026-04-28 |
| 3 | `UpdateTaskItemTable` | 2026-04-29 |
| 4 | `AddIsDeletedAttToNoteTable` | 2026-05-01 |
| 5 | `AddIsDeletedAttToCalendarEventTable` | 2026-05-01 |
| 6 | `AddCalendarEventConfiguration` | 2026-05-01 |
| 7 | `AddNotificationEntity` | 2026-05-04 |
| 8 | `AddMeetingInvitationsTable` | 2026-05-08 |
| 9 | `UpdateMeetingInvitationTable` | 2026-05-09 |
| 10 | `UpdateTaskItemTableWithAssignedUserProperties` | 2026-05-10 |
| 11 | `AddTranscriptLanguageAttribute` | 2026-05-11 |
| 12 | `AddMeetingSummaryColumns` | 2026-05-11 |

Source: `MeetIQ.Infrastructure/Migrations/`

### Repositories (Per-Method Technology Breakdown)

| Repository | Method | Technology | Source |
|---|---|---|---|
| `Repository<T>` | `GetAsync`, `AddAsync`, `AddRangeAsync`, `Update`, `Delete`, `SaveChangesAsync` | **EF Core** | `Repository.cs:L20-L38` |
| `CalendarEventRepository` | `GetEventsAsync`, `GetByIdAsync`, `GetUserEventsForSelectAsync` | **SqlKata** (`db.Query(...)`) | `CalendarEventRepository.cs:L15-L65` |
| `DashboardRepository` | `GetStatsAsync`, `GetRecentTasksAsync`, `GetRecentNotesAsync` | **SqlKata** (`db.Query(...)`) | `DashboardRepository.cs:L17-L59, L97-L140` |
| `DashboardRepository` | `GetUpcomingMeetingsAsync` | **Dapper** (`connection.QueryAsync`) | `DashboardRepository.cs:L64-L94` |
| `FeedbackRepository` | `GetByIdAsync`, `GetFeedbacksAsync`, `GetMyFeedbacksAsync`, `GetOpenFeedbacksCount` | **SqlKata** (`db.Query(...)`) | `FeedbackRepository.cs:L20-L120` |
| `MeetingParticipantRepository` | *(no custom methods; inherits `Repository<MeetingParticipant>`)* | **EF Core** (inherited) | `MeetingParticipantRepository.cs:L7-L12` |
| `MeetingRepository` | `GetByIdAsync`, `GetMeetingsAsync`, `GetUserMeetingSelectListAsync`, `GetMeetingsStartingBetweenAsync`, `WasNotifiedRecentlyAsync`, `GetUserPendingInvitationsAsync`, `GetInvitedUserIdsAsync`, `SearchUsersToInviteAsync` | **SqlKata** (`db.Query(...)`) | `MeetingRepository.cs:L22-L157, L181-L222, L235-L254, L270-L307` |
| `MeetingRepository` | `GetParticipantAsync`, `AddParticipantAsync`, `UpdateParticipant`, `MarkAllParticipantsLeftAsync`, `GetInvitationAsync`, `GetInvitationByIdAsync`, `AddInvitationAsync`, `UpdateInvitation`, `DeleteInvitation`, `GetMeetingWithTranscription` | **EF Core** (`context.Set<...>()`, `context.Meetings`) | `MeetingRepository.cs:L158-L180, L223-L234, L255-L269, L308-L315` |
| `NoteRepository` | `GetWithNoteTagsAsync` | **EF Core** (`context.Notes`) | `NoteRepository.cs:L17-L23` |
| `NoteRepository` | `GetByIdAsync`, `GetNotesAsync` | **SqlKata** (`db.Query(...)`) | `NoteRepository.cs:L24-L141` |
| `NoteTagRepository` | *(no custom methods; inherits `Repository<NoteTag>`)* | **EF Core** (inherited) | `NoteTagRepository.cs:L9-L12` |
| `NotificationRepository` | `GetUserNotificationsAsync`, `GetUnreadCountAsync`, `MarkAllAsReadAsync`, `GetByIdAsync` | **SqlKata** (`db.Query(...)`) | `NotificationRepository.cs:L15-L68` |
| `SummaryRepository` | `GetByIdAsync`, `GetUserSummariesAsync` | **SqlKata** (`db.Query(...)`) | `SummaryRepository.cs:L17-L60` |
| `SystemHealthRepository` | `GetSystemHealthAsync` | **SqlKata** (`db.Query(...)`) | `SystemHealthRepository.cs:L17-L90` |
| `TagRepository` | `GetOrCreateAsync` | **EF Core** (`context.Tags`) | `TagRepository.cs:L16-L30` |
| `TagRepository` | `GetAllNamesAsync`, `GetAllAsync` | **SqlKata** (`db.Query(...)`) | `TagRepository.cs:L31-L45` |
| `TaskRepository` | `GetByIdAsync`, `GetTasksAsync`, `GetPendingTasksCount`, `GetTasksDueBetweenAsync`, `GetOverdueTasksAsync`, `WasNotifiedRecentlyAsync` | **SqlKata** (`db.Query(...)`) | `TaskRepository.cs:L18-L130` |
| `TranscriptRepository` | `GetByIdAsync`, `GetUserTranscriptsAsync` | **SqlKata** (`db.Query(...)`) | `TranscriptRepository.cs:L17-L60` |
| `UserRepository` (`UserRepository .cs`) | `GetUserByIdAsync`, `GetUsersAsync`, `GetMyProfileAsync` | **SqlKata** (`db.Query(...)`) | `UserRepository .cs:L20-L155` |

### Services

- **`AuthService`** (`Services/AuthService.cs`): Implements `IAuthService` using ASP.NET Core Identity's `UserManager<ApplicationUser>` and `SignInManager<ApplicationUser>` (`RegisterAsync`, `LoginAsync`, `ExternalLoginAsync`, role helpers, `ChangePasswordAsync`).
- **`JitsiTokenService`** (`Services/JitsiTokenService.cs:L19-L65`): Implements `IJitsiTokenService`. Reads `Jitsi:AppId`, `Jitsi:AppSecret`, `Jitsi:Domain` from `IConfiguration` (`L26-L28`) and signs an HMAC-SHA256 JWT (`sub`, `iss`, `aud`, `room`, `context`) expiring in 3 hours.
- **`WhisperTranscriptionService`** (`Services/WhisperTranscriptionService.cs:L39-L123`): Implements `ITranscriptionService`. Reads `WhisperOptions` (`PythonPath`, `ScriptPath`, `Model`, `TimeoutSeconds`). Spawns Python process (`Process.Start`) running `_opts.ScriptPath` (`Scripts/transcribe.py`) with `--model {_opts.Model}`, parses JSON stdout (`text`, `language`, `duration`), returns `TranscriptionResult`.
- **`GroqAnalysisService`** (`Services/GroqAnalysisService.cs:L32-L162`): Implements `IAnalysisService` via `HttpClient`. Reads `GroqOptions` (`ApiKey`, `Model`, `MaxTokens`). Posts to `https://api.groq.com/openai/v1/chat/completions` with `response_format = { type = "json_object" }`, parses JSON into `MeetingAnalysisResult`. **Logs API key at `LogWarning` (`L37`).**
- **`LocalFileStorageService`** (`Services/LocalFileStorageService.cs:L16-L37`): Implements `IFileStorageService`. Writes files to `wwwroot/uploads/<folder>/<guid><ext>` and deletes by relative path.
- **`RecordingService`** (`Services/RecordingService.cs:L32-L100`): Implements `IRecordingService`. `SaveAsync` streams audio to `wwwroot/recordings/<meetingId><ext>` (`L39-L55`) and upserts `MeetingTranscript` (`AudioFilePath`, `Status = PendingTranscription`, `L63-L85`). `GetPathAsync` resolves and checks `File.Exists` (`L90-L100`).
- **`NotificationService`** (`Services/NotificationService.cs:L25-L81`): Implements `INotificationService`. Directly inserts `Notification` via `INotificationRepository` (`L49-L50`), then calls `INotificationPusher.PushAsync` (`L53-L61`) and `INotificationPusher.PushUnreadCountAsync` (`L64-L65`). *(Injected `IMediator` on `L11` is unused.)*
- **`TaskAssignmentValidator`** (`Services/TaskAssignmentValidator.cs`): Implements `ITaskAssignmentValidator`. Validates assignee email/meeting participation.

### SignalR

- **`NotificationHub`** (`MeetIQ.Infrastructure/SignalR/NotificationHub.cs:L6-L28`): `[Authorize]`, adds connection to group `$"user-{userId}"` on `OnConnectedAsync`, removes on `OnDisconnectedAsync`. Mapped at `/hubs/notifications` (`Program.cs:L107`).
- **`SignalRNotificationPusher`** (`MeetIQ.Infrastructure/SignalR/SignalRNotificationPusher.cs:L6-L28`): Implements `INotificationPusher` using `IHubContext<NotificationHub>`. Calls `.SendAsync("ReceiveNotification", notification)` (`L19`) and `.SendAsync("UpdateUnreadCount", count)` (`L26`) on group `$"user-{userId}"`.

### Identity Seeding & Claims

- **`SeedExtensions.SeedIdentityAsync`** (`Identity/SeedExtensions.cs:L8-L15`): Invokes `RoleSeeder.SeedAsync` then `UserSeeder.SeedAdminAsync`.
- **`RoleSeeder.SeedAsync`** (`Identity/RoleSeeder.cs:L8-L19`): Creates `Roles.Admin` and `Roles.User` if missing.
- **`UserSeeder.SeedAdminAsync`** (`Identity/UserSeeder.cs:L8-L30`): Hardcodes `email = "admin@meetiq.com"`, `password = "Admin@123"`, `fullName = "Boss"`, creates user if absent and assigns `Roles.Admin`.
- **`AppClaimsPrincipalFactory`** (`Identity/AppClaimsPrincipalFactory.cs:L5-L24`): Extends `UserClaimsPrincipalFactory<ApplicationUser, IdentityRole>`, adds `"FullName"` and `"AvatarUrl"` claims (`L20-L21`).

### DI Registrations Summary (`InfrastructureServiceRegistration.cs:L28-L147`)

| Service / Repository | Lifetime | Interface → Implementation | Line(s) |
|---|---|---|---|
| `ApplicationDbContext` | Scoped | `UseSqlServer(DefaultConnection)` | `L33-L35` |
| `IDbConnection` | Scoped | `SqlConnection(DefaultConnection)` | `L38-L39` |
| `QueryFactory` (SqlKata) | Scoped | `QueryFactory(IDbConnection, SqlServerCompiler)` | `L42-L49` |
| Identity | Scoped | `AddIdentity<ApplicationUser, IdentityRole>` (8 chars, digit, upper, non-alnum) | `L52-L60` |
| `IUserClaimsPrincipalFactory<ApplicationUser>` | Scoped | `AppClaimsPrincipalFactory` | `L62` |
| Cookie Auth + Google OAuth | — | `ConfigureApplicationCookie` (`/Auth/Login`, 30d) + `AddGoogle` (`/signin-google`) | `L65-L82` |
| Hangfire | Server (2 workers) | `UseSqlServerStorage(DefaultConnection)` | `L86-L102` |
| SignalR | — | `services.AddSignalR()` | `L106` |
| `IRepository<>` | Scoped | `Repository<>` | `L111` |
| `IUnitOfWork` | Scoped | `UnitOfWork` | `L112` |
| `ITaskRepository` | Scoped | `TaskRepository` | `L113` |
| `IMeetingRepository` | Scoped | `MeetingRepository` | `L114` |
| `IMeetingParticipantRepository` | Scoped | `MeetingParticipantRepository` | `L115` |
| `IUserRepository` | Scoped | `UserRepository` | `L116` |
| `INoteRepository` | Scoped | `NoteRepository` | `L117` |
| `ITagRepository` | Scoped | `TagRepository` | `L118` |
| `INoteTagRepository` | Scoped | `NoteTagRepository` | `L119` |
| `ICalendarEventRepository` | Scoped | `CalendarEventRepository` | `L120` |
| `IDashboardRepository` | Scoped | `DashboardRepository` | `L121` |
| `IFeedbackRepository` | Scoped | `FeedbackRepository` | `L122` |
| `INotificationRepository` | Scoped | `NotificationRepository` | `L123` |
| `ISystemHealthRepository` | Scoped | `SystemHealthRepository` | `L124` |
| `ITranscriptRepository` | Scoped | `TranscriptRepository` | `L125` |
| `ISummaryRepository` | Scoped | `SummaryRepository` | `L126` |
| `IAuthService` | Scoped | `AuthService` | `L129` |
| `IJitsiTokenService` | Scoped | `JitsiTokenService` | `L130` |
| `INotificationService` | Scoped | `NotificationService` | `L131` |
| `IFileStorageService` | Scoped | `LocalFileStorageService` | `L132` |
| `IRecordingService` | Scoped | `RecordingService` | `L133` |
| `ITranscriptionService` | Scoped | `WhisperTranscriptionService` *(registered twice)* | `L134, L137` |
| `ITaskAssignmentValidator` | Scoped | `TaskAssignmentValidator` | `L135` |
| `IAnalysisService` | Transient (`HttpClient`) | `GroqAnalysisService` | `L136` |
| `INotificationPusher` | Scoped | `SignalRNotificationPusher` | `L138` |
| Options | Singleton (`IOptions<>`) | `WhisperOptions` (`"Whisper"`), `GroqOptions` (`"Groq"`) | `L142-L143` |

---

## 5. Web Layer

**Purpose**: ASP.NET Core MVC presentation layer. Controllers, Razor views, ViewModels, ViewComponents, Hangfire jobs, Filters, SignalR hub mapping, and client-side JavaScript.

**Depends on**: Infrastructure (and transitively all layers).

### `Program.cs` — Middleware Pipeline (`MeetIQ.Web/Program.cs:L45-L110`)

1. `builder.Services.AddApplicationServices()` (`L21`)
2. `builder.Services.AddInfrastructureServices(builder.Configuration)` (`L22`)
3. `builder.Services.AddControllersWithViews()` (`L23`) — `GlobalExceptionFilter` is commented out (`L26-L29`)
4. Kestrel `MaxRequestBodySize = 500 * 1024 * 1024` (500 MB) (`L33-L36`)
5. `AddAntiforgery(o => o.HeaderName = "RequestVerificationToken")` (`L38`)
6. `TaskDueSoonJob`, `TaskOverdueJob`, `MeetingStartingSoonJob` registered as Scoped (`L40-L42`)
7. `if (!IsDevelopment)`: `UseExceptionHandler("/Home/Error")` + `UseHsts()` (`L48-L52`)
8. `SeedIdentityAsync()` (`L61-L64`)
9. `UseHttpsRedirection()` (`L66`)
10. `UseStaticFiles()` (`L67`) — **runs before `UseAuthentication()` and `UseAuthorization()`**
11. `UseRouting()` (`L68`)
12. `UseAuthentication()` (`L69`)
13. `UseAuthorization()` (`L70`)
14. `UseHangfireDashboard("/hangfire", ...)` with `HangfireAdminAuthFilter` (`L73-L76`)
15. Recurring job registration (`L80-L102`)
16. `MapControllerRoute("default", "{controller=Home}/{action=Index}/{id?}")` (`L104-L106`)
17. `MapHub<NotificationHub>("/hubs/notifications")` (`L107`)
18. `MapHub<MeetingHub>("/meetingHub")` (`L108`)

### Hangfire Recurring Jobs (`Program.cs:L85-L101`)

| Job ID | Class | Cron | What It Does |
|---|---|---|---|
| `task-due-soon` | `TaskDueSoonJob` | `Cron.Hourly()` | Finds tasks due in 23–25h window; notifies owner if not notified within 20h |
| `task-overdue` | `TaskOverdueJob` | `"0 9 * * *"` | Finds overdue open tasks; notifies owner once per day |
| `meeting-starting-soon` | `MeetingStartingSoonJob` | `"*/15 * * * *"` | Finds meetings starting in 14–16 min window; notifies participants + host |

*(Note: No other Hangfire `BackgroundJob`, `IBackgroundJobClient`, `.Enqueue(`, or `.Schedule(` calls exist anywhere in the solution.)*

### Filters

- **`HangfireAdminAuthFilter`** (`MeetIQ.Web/Infrastructure/HangfireAdminAuthFilter.cs:L6-L15`): Implements `IDashboardAuthorizationFilter`. Returns `true` only if `User.Identity?.IsAuthenticated == true && User.IsInRole(Roles.Admin)`.
- **`GlobalExceptionFilter`** (`MeetIQ.Web/Filters/GlobalExceptionFilter.cs:L8-L48`): Implements `ExceptionFilterAttribute`. Maps `BadRequestException` → `"400"`, `NotFoundException` → `"404"`, `UnauthorizedException` → `"401"`, else `"500"`, sets `TempData["ErrorMessage"]` and `TempData["ErrorCode"]`, redirects to `Home/Error` (`L23-L46`). **Currently commented out in `Program.cs:L26-L29`.**

### Controllers (All Controllers & All Actions)

#### `AuthController` (`MeetIQ.Web/Controllers/AuthController.cs`)
| Action | HTTP | Route | Auth | Antiforgery | Line(s) |
|---|---|---|---|---|---|
| `Register()` | GET | `/Auth/Register` | None | No | `L25-L29` |
| `Register(RegisterDto)` | POST | `/Auth/Register` | None | **No** | `L31-L49` |
| `Login()` | GET | `/Auth/Login` | None | No | `L55-L59` |
| `Login(LoginDto)` | POST | `/Auth/Login` | None | **No** | `L61-L79` |
| `Logout()` | POST | `/Auth/Logout` | `[Authorize]` | **No** | `L84-L90` |
| `ExternalLogin(provider, returnUrl)` | POST | `/Auth/ExternalLogin` | None | **No** | `L94-L101` |
| `ExternalLoginCallback(returnUrl, remoteError)` | GET | `/Auth/ExternalLoginCallback` | None | No | `L103-L132` |

#### `HomeController` (`MeetIQ.Web/Controllers/HomeController.cs`)
| Action | HTTP | Route | Auth | Antiforgery | Line(s) |
|---|---|---|---|---|---|
| `Index()` | GET/Any | `/` | None | No | `L21` |
| `Dashboard()` | GET | `/Home/Dashboard` | `[Authorize]` | No | `L29-L31` |
| `NotFound()` | GET/Any | `/Home/NotFound` | None | No | `L46` |
| `Error()` | GET/Any | `/Home/Error` | None | No | `L52` |
| `Privacy()` | GET/Any | `/Home/Privacy` | None | No | `L60` |

#### `CalendarController` (`MeetIQ.Web/Controllers/CalendarController.cs`, `[Authorize]` `L16`)
| Action | HTTP | Route | Antiforgery | Line(s) |
|---|---|---|---|---|
| `Index()` | GET | `/Calendar` | No | `L39-L40` |
| `Events(start, end)` | GET | `/Calendar/Events` | No | `L47-L48` |
| `Details(id)` | GET | `/Calendar/Details/{id}` | No | `L72-L73` |
| `Create(start)` | GET | `/Calendar/Create` | No | `L88-L89` |
| `Create(CreateCalendarEventViewModel)` | POST | `/Calendar/Create` | Yes | `L104-L105` |
| `Edit(id)` | GET | `/Calendar/Edit/{id}` | No | `L129-L130` |
| `Edit(id, EditCalendarEventViewModel)` | POST | `/Calendar/Edit/{id}` | Yes | `L158-L159` |
| `Delete(id)` | POST | `/Calendar/Delete/{id}` | Yes | `L184-L185` |

#### `FeedbackController` (`MeetIQ.Web/Controllers/FeedbackController.cs`, `[Authorize]` `L11`)
| Action | HTTP | Route | Antiforgery | Line(s) |
|---|---|---|---|---|
| `Create()` | GET | `/Feedback/Create` | No | `L21-L22` |
| `Create(CreateFeedbackViewModel)` | POST | `/Feedback/Create` | Yes | `L28-L29` |
| `My(page)` | GET | `/Feedback/My` | No | `L50-L51` |

#### `MeetingsController` (`MeetIQ.Web/Controllers/MeetingsController.cs`, `[Authorize]` `L30`)
| Action | HTTP | Route | Antiforgery | Line(s) |
|---|---|---|---|---|
| `Index(status, search, from, to, page)` | GET | `/Meetings` | No | `L49-L75` |
| `Create()` | GET | `/Meetings/Create` | No | `L78-L83` |
| `Create(CreateMeetingViewModel)` | POST | `/Meetings/Create` | Yes | `L86-L104` |
| `Details(id)` | GET | `/Meetings/Details/{id}` | No | `L107-L119` |
| `Start(meetingId)` | POST | `/Meetings/Start` | Yes | `L122-L132` |
| `Cancel(meetingId)` | POST | `/Meetings/Cancel` | Yes | `L135-L146` |
| `UploadRecording(audio, meetingId, ct)` | POST | `/Meetings/UploadRecording` | **Yes** (`L149`) | `L148-L169` |
| `SearchUsers(term, meetingId)` | GET | `/Meetings/SearchUsers` | No | `L172-L187` |
| `Invite(meetingId, invitedUserId)` | POST | `/Meetings/Invite` | **Yes** (`L189`) | `L189-L201` |
| `RevokeInvitation(invitationId, meetingId)` | POST | `/Meetings/RevokeInvitation` | Yes | `L203-L214` |
| `Respond(invitationId, response, meetingId)` | POST | `/Meetings/Respond` | Yes | `L216-L231` |
| `MyInvitations()` | GET | `/Meetings/MyInvitations` | No | `L233-L245` |
| `Room(id)` | GET | `/Meetings/Room/{id}` | No | `L248-L272` |
| `Leave(meetingId)` | POST | `/Meetings/Leave` | Yes | `L276-L286` |
| `End(meetingId)` | POST | `/Meetings/End` | Yes | `L289-L300` |
| `Transcribe(meetingId)` | POST | `/Meetings/Transcribe` | Yes | `L302-L324` |
| `Analyze(meetingId)` | POST | `/Meetings/Analyze` | Yes | `L327-L341` |
| `PreviewAnalysis(meetingId)` | POST | `/Meetings/PreviewAnalysis` | **Yes** (`L343`) | `L343-L356` |
| `ConfirmAnalysis([FromBody] ConfirmAnalysisRequest)` | POST | `/Meetings/ConfirmAnalysis` | **Yes** (`L358`) | `L358-L373` |

#### `NotesController` (`MeetIQ.Web/Controllers/Notescontroller.cs`, `[Authorize]` `L22`)
| Action | HTTP | Route | Antiforgery | Line(s) |
|---|---|---|---|---|
| `Index(...)` | GET | `/Notes` | No | `L33-L34` |
| `Details(id)` | GET | `/Notes/Details/{id}` | No | `L83-L84` |
| `Create(meetingId, calendarEventId)` | GET | `/Notes/Create` | No | `L114-L115` |
| `Create(NoteCreateViewModel)` | POST | `/Notes/Create` | Yes | `L125-L126` |
| `Edit(id)` | GET | `/Notes/Edit/{id}` | No | `L152-L153` |
| `Edit(NoteEditViewModel)` | POST | `/Notes/Edit` | Yes | `L181-L182` |
| `Delete(id)` | POST | `/Notes/Delete/{id}` | Yes | `L208-L209` |

#### `NotificationsController` (`MeetIQ.Web/Controllers/NotificationsController.cs`, `[Authorize]` `L14`)
| Action | HTTP | Route | Antiforgery | Line(s) |
|---|---|---|---|---|
| `Index(page)` | GET | `/Notifications` | No | `L27-L28` |
| `Panel()` | GET | `/Notifications/Panel` | No | `L41-L42` |
| `MarkAsRead(id, returnUrl)` | POST | `/Notifications/MarkAsRead` | Yes | `L55-L56` |
| `MarkAllAsRead()` | POST | `/Notifications/MarkAllAsRead` | Yes | `L70-L71` |
| `Delete(id)` | POST | `/Notifications/Delete` | Yes | `L77-L78` |
| `UnreadCount()` | GET | `/Notifications/UnreadCount` | No | `L89-L90` |

#### `ProfileController` (`MeetIQ.Web/Controllers/ProfileController.cs`, `[Authorize]` `L15`)
| Action | HTTP | Route | Antiforgery | Line(s) |
|---|---|---|---|---|
| `Index()` | GET | `/Profile` | No | `L36-L37` |
| `UpdateProfile(UpdateProfileViewModel)` | POST | `/Profile/UpdateProfile` | Yes | `L58-L59` |
| `ChangePassword(ChangePasswordViewModel)` | POST | `/Profile/ChangePassword` | Yes | `L87-L88` |

#### `SummariesController` (`MeetIQ.Web/Controllers/SummariesController.cs`, `[Authorize]` `L10`)
| Action | HTTP | Route | Antiforgery | Line(s) |
|---|---|---|---|---|
| `Index()` | GET | `/Summaries` | No | `L17-L18` |
| `Details(id)` | GET | `/Summaries/Details/{id}` | No | `L25-L26` |

#### `TasksController` (`MeetIQ.Web/Controllers/TasksController.cs`, `[Authorize]` `L21`)
| Action | HTTP | Route | Antiforgery | Line(s) |
|---|---|---|---|---|
| `Index(...)` | GET | `/Tasks` | No | `L34-L35` |
| `Details(id)` | GET | `/Tasks/Details/{id}` | No | `L56-L57` |
| `Create()` | GET | `/Tasks/Create` | No | `L66-L67` |
| `Create(CreateTaskViewModel)` | POST | `/Tasks/Create` | Yes | `L82-L83` |
| `ValidateAssignee(email, meetingId)` | GET | `/Tasks/ValidateAssignee` | No | `L109-L110` |
| `Edit(id)` | GET | `/Tasks/Edit/{id}` | No | `L127-L129` |
| `Edit(UpdateTaskViewModel)` | POST | `/Tasks/Edit` | Yes | `L172-L173` |
| `ChangeStatus(taskId, status)` | POST | `/Tasks/ChangeStatus` | Yes | `L193-L195` |
| `Delete(id)` | POST | `/Tasks/Delete/{id}` | Yes | `L206-L208` |

#### `TranscriptsController` (`MeetIQ.Web/Controllers/TranscriptsController.cs`, `[Authorize]` `L10`)
| Action | HTTP | Route | Antiforgery | Line(s) |
|---|---|---|---|---|
| `Index()` | GET | `/Transcripts` | No | `L17-L18` |
| `Details(id)` | GET | `/Transcripts/Details/{id}` | No | `L25-L26` |

#### Admin Controllers (`MeetIQ.Web/Controllers/Admin/`, `[Authorize(Roles = Roles.Admin)]`)
| Controller | Action | HTTP | Route | Antiforgery | Line(s) |
|---|---|---|---|---|---|
| `AdminDashboardController` | `Index()` | GET | `/Admin/Dashboard` | No | `L21-L22` |
| `AdminFeedbackController` | `Index(status, type, search, page)` | GET | `/Admin/Feedback` | No | `L25-L26` |
| `AdminFeedbackController` | `Details(id)` | GET | `/Admin/Feedback/Details/{id}` | No | `L50-L51` |
| `AdminFeedbackController` | `UpdateStatus(UpdateFeedbackStatusViewModel)` | POST | `/Admin/Feedback/UpdateStatus` | Yes | `L64-L65` |
| `AdminUsersController` | `Index(search, isActive, role, page)` | GET | `/Admin/Users` | No | `L26-L27` |
| `AdminUsersController` | `Details(id)` | GET | `/Admin/Users/Details/{id}` | No | `L51-L52` |
| `AdminUsersController` | `ToggleStatus(userId)` | POST | `/Admin/Users/ToggleStatus` | Yes | `L65-L66` |
| `AdminUsersController` | `ChangeRole(ChangeUserRoleViewModel)` | POST | `/Admin/Users/ChangeRole` | Yes | `L81-L82` |

### ViewComponents (`MeetIQ.Web/ViewComponents/`)

| ViewComponent | Method | What It Does |
|---|---|---|
| `NotificationBellViewComponent` | `InvokeAsync()` | Sends `GetUnreadCountQuery` via `IMediator` → returns `int` |
| `InvitationsCountViewComponent` | `InvokeAsync()` | Calls `IMeetingRepository.GetUserPendingInvitationsAsync(userId)` directly → returns `int` |
| `TasksCountViewComponent` | `InvokeAsync()` | Sends `GetPendingTasksCountQuery` via `IMediator` → returns `int` |

### ViewModels (`MeetIQ.Web/ViewModels/`)

| ViewModel | Location |
|---|---|
| `CreateMeetingViewModel` | `ViewModels/Mettings/CreateMeetingViewModel.cs` *(typo "Mettings")* |
| `CreateCalendarEventViewModel`, `EditCalendarEventViewModel`, `JitsiRoomViewModel`, `FutureDateAttribute` | `ViewModels/Calendar/` |
| `CreateFeedbackViewModel`, `UpdateFeedbackStatusViewModel` | `ViewModels/Feedback/` |
| `NoteCardViewModel`, `NoteCreateViewModel`, `NoteDetailViewModel`, `NoteEditViewModel`, `NotesIndexViewModel`, `SelectOption` | `ViewModels/Notes/` |
| `ChangePasswordViewModel`, `UpdateProfileViewModel` | `ViewModels/Profile/` |
| `CreateTaskViewModel`, `UpdateTaskViewModel` | `ViewModels/Tasks/` |
| `ChangeUserRoleViewModel` | `ViewModels/Admin/Users/` |

### SignalR Client Scripts, Recording JS & AI Preview/Confirm JS

1. **SignalR Library `<script>` tags**:
   - `MeetIQ.Web/Views/Shared/_Layout.cshtml:L52`: `<script src="https://cdnjs.cloudflare.com/ajax/libs/microsoft-signalr/8.0.0/signalr.min.js"></script>`
   - `MeetIQ.Web/Views/Shared/_Layout.cshtml:L378`: `<script src="~/lib/signalr/signalr.min.js"></script>`
2. **Active Notification SignalR Client** (`_Layout.cshtml:L398-L548`):
   - Connects to `"/hubs/notifications"` (`L401`).
   - Listens to `"ReceiveNotification"` (`L531`) → `showToast`.
   - Listens to `"UpdateUnreadCount"` (`L532`) → `updateBadge`.
   - Matches `NotificationHub` (`/hubs/notifications`) and `SignalRNotificationPusher` (`SendAsync("ReceiveNotification", ...)` and `SendAsync("UpdateUnreadCount", ...)`). **Real-time notifications DO reach the browser.**
3. **Dead/Stale SignalR Script** (`wwwroot/js/realtime.js:L1-L63`, included at `_Layout.cshtml:L379` but excluded from `<Content>` in `MeetIQ.Web.csproj:L11-L19`):
   - Connects to `"/hubs/meetiq"` (`L2`) and listens for `"NewNotification"`, `"MeetingStarted"`, `"MeetingEnded"`, `"MeetingCancelled"` — none of which are served by `NotificationHub` or `SignalRNotificationPusher`.
4. **Meeting Room SignalR & Recording JS** (`MeetIQ.Web/Views/Meetings/Room.cshtml:L172-L414`):
   - Embeds Jitsi Meet IFrame API (`L172-L197`).
   - Connects SignalR to `"/meetingHub"` (`L212`), invokes `"JoinMeeting"` (`L225`), listens for `"MeetingEnded"` (`L216`). Matches `MeetingHub` and `EndMeetingCommandHandler.cs:L49-L51`.
   - Captures tab audio via `navigator.mediaDevices.getDisplayMedia({ video: true, audio: ... })` (`L243-L246`) and microphone via `navigator.mediaDevices.getUserMedia({ audio: ..., video: false })` (`L257-L260`), mixes both streams in `AudioContext` (`L262-L265`), and records via `MediaRecorder` (`L269-L272`).
   - Uploads via `XMLHttpRequest` POST to `/Meetings/UploadRecording` with `__RequestVerificationToken` in `FormData` (`L319-L350`).
   - On upload failure (`L328-L333`), sets status to `'Upload failed — saving locally…'` and calls `downloadLocally(blob, extension)` (`L353-L358`) to save the recording locally.
5. **AI Preview & Confirm JS** (`MeetIQ.Web/Views/Meetings/Details.cshtml:L599-L1105`, `_AnalysisReviewModal.cshtml`):
   - `inviteUser()` (`L599-L625`) POSTs `FormData` (with `__RequestVerificationToken` at `L610`) to `/Meetings/Invite`.
   - `startAnalysis()` (`L668-L696`) POSTs `FormData` (with `meetingId` and `__RequestVerificationToken` at `L675`) to `/Meetings/PreviewAnalysis`.
   - `confirmAnalysis()` (`L1052-L1105`) POSTs JSON payload with `'RequestVerificationToken': CSRF_TOKEN` header (`L1082`) to `/Meetings/ConfirmAnalysis`.

---

## 6. End-to-End Flows

### a. Register / Login / Google Login
1. **Register**: `AuthController.Register(POST)` (`L31`) → `RegisterCommand` → `ValidationBehavior` (`RegisterCommandValidator` → `RegisterDtoValidator`) → `TransactionBehavior` → `RegisterHandler` → `AuthService.RegisterAsync` (creates user, assigns `Roles.User`, signs in).
2. **Login**: `AuthController.Login(POST)` (`L61`) → `LoginCommand` → `ValidationBehavior` → `TransactionBehavior` → `LoginHandler` → `AuthService.LoginAsync` (`PasswordSignInAsync`).
3. **Google Login**: `AuthController.ExternalLogin(POST)` (`L94`) → `Challenge(properties, "Google")` → `/signin-google` → `AuthController.ExternalLoginCallback` (`L103`) → `ExternalLoginCommand` → `ExternalLoginHandler` → `AuthService.ExternalLoginAsync`.

### b. Create Meeting → Invite → Accept → Start → Join → End
1. **Create**: `MeetingsController.Create(POST)` → `CreateMeetingCommand` → creates `Meeting` (`JitsiRoomId`) + linked `CalendarEvent`.
2. **Invite**: `Details.cshtml` `inviteUser()` → `MeetingsController.Invite` → `InviteUserCommand` → creates `MeetingInvitation(Pending)` + `INotificationService.NotifyAsync(InvitationReceived)` → `SignalRNotificationPusher`.
3. **Accept**: `MeetingsController.Respond` → `RespondToInvitationCommand` → updates `InvitationStatus`, notifies host.
4. **Start**: `MeetingsController.Start` → `StartMeetingCommand` → sets `InProgress`, notifies invited users (`NotificationType.YouWereAddedToMeeting`, `StartMeetingCommandHandler.cs:L45-L54`).
5. **Join**: `MeetingsController.Room` → `JoinMeetingCommand` + Jitsi IFrame API + `MeetingHub.JoinMeeting` (`Room.cshtml:L225`).
6. **End**: `Room.cshtml` `handleEnd()` → stops recording & uploads if active → submits `#end-form` → `MeetingsController.End` → `EndMeetingCommandHandler` → sets `Ended`, marks participants left, sends `"MeetingEnded"` on `MeetingHub` (`L49-L51`), notifies invited users (`NotificationType.MeetingEnded`, `L55-L64`). *(Does NOT enqueue Whisper.)*

### c. Record Audio → Upload → Transcribe → AI Preview → User Edits → Confirm & Save
1. **Record & Upload**: Host in `Room.cshtml` captures tab + mic audio (`getDisplayMedia` + `getUserMedia` + `AudioContext` + `MediaRecorder`), XHR POSTs to `/Meetings/UploadRecording` → `RecordingService.SaveAsync` writes `wwwroot/recordings/<meetingId><ext>` and sets `MeetingTranscript.Status = PendingTranscription`.
2. **Transcribe (Synchronous HTTP)**: Host clicks Transcribe on `Details.cshtml` → POST `/Meetings/Transcribe` → `MeetingsController.Transcribe` (`L303-L324`) awaits `TranscribeMeetingCommand` → `WhisperTranscriptionService` runs `Scripts/transcribe.py` → saves `Text`, `Language`, `Status = Completed`. *(No background job; no notification sent.)*
3. **AI Preview (Synchronous HTTP)**: Host clicks Analyze → `Details.cshtml` `startAnalysis()` POSTs to `/Meetings/PreviewAnalysis` → `PreviewAnalysisCommand` awaits `GroqAnalysisService.AnalyzeTranscriptAsync` → returns `AnalysisPreviewDto` without saving. *(Alternatively, `MeetingsController.Analyze` at `L327-L341` awaits `AnalyzeMeetingCommand` which directly saves `MeetingSummary`, `TaskItem`s, and `Note`s without preview.)*
4. **User Edits & Confirm**: User edits tasks/notes in `_AnalysisReviewModal.cshtml`, clicks Save → `confirmAnalysis()` POSTs JSON to `/Meetings/ConfirmAnalysis` → `ConfirmAnalysisCommandHandler` (`L54-L115`) saves `MeetingSummary`, approved `TaskItem`s (`IsAutoGenerated = true`), and approved `Note`s (`IsAutoGenerated = true`). *(Sends no notifications.)*

### d. Notification: From Event to SignalR Push to UI Badge
1. Handler calls `INotificationService.NotifyAsync(...)`.
2. `NotificationService.cs:L49-L65` saves `Notification` to DB via `INotificationRepository`, then calls `SignalRNotificationPusher.PushAsync` (`SendAsync("ReceiveNotification", ...)`) and `PushUnreadCountAsync` (`SendAsync("UpdateUnreadCount", ...)`).
3. `_Layout.cshtml:L531-L532` receives `"ReceiveNotification"` → `showToast()` and `"UpdateUnreadCount"` → `updateBadge()`.

---

## 7. Database

### Tables (from `MeetIQ.Infrastructure/Migrations/ApplicationDbContextModelSnapshot.cs`)

#### `AspNetUsers` (PK: `Id nvarchar(450)`)
| Column | Type | Nullable | Notes |
|---|---|---|---|
| `Id` | `nvarchar(450)` | No | PK |
| `FullName` | `nvarchar(max)` | No | |
| `AvatarUrl` | `nvarchar(max)` | Yes | |
| `CreatedAt` | `datetime2` | No | |
| `IsActive` | `bit` | No | |
| `UserName` | `nvarchar(256)` | Yes | |
| `NormalizedUserName` | `nvarchar(256)` | Yes | |
| `Email` | `nvarchar(256)` | Yes | |
| `NormalizedEmail` | `nvarchar(256)` | Yes | |
| `EmailConfirmed` | `bit` | No | |
| `PasswordHash` | `nvarchar(max)` | Yes | |
| `SecurityStamp` | `nvarchar(max)` | Yes | |
| `ConcurrencyStamp` | `nvarchar(max)` | Yes | |
| `PhoneNumber` | `nvarchar(max)` | Yes | |
| `PhoneNumberConfirmed` | `bit` | No | |
| `TwoFactorEnabled` | `bit` | No | |
| `LockoutEnd` | `datetimeoffset` | Yes | |
| `LockoutEnabled` | `bit` | No | |
| `AccessFailedCount` | `int` | No | |

#### `CalendarEvents` (PK: `Id uniqueidentifier`)
| Column | Type | Nullable | Notes |
|---|---|---|---|
| `Id` | `uniqueidentifier` | No | PK |
| `Title` | `nvarchar(200)` | No | |
| `Description` | `nvarchar(2000)` | Yes | |
| `StartTime` | `datetime2` | No | |
| `EndTime` | `datetime2` | No | |
| `Color` | `nvarchar(7)` | No | Default `#3B82F6` |
| `CreatedAt` | `datetime2` | No | |
| `IsDeleted` | `bit` | No | Default `false` |
| `OwnerId` | `nvarchar(450)` | No | FK → `AspNetUsers` (Restrict) |
| `MeetingId` | `uniqueidentifier` | Yes | FK → `Meetings` (SetNull) |
| `MeetingId1` | `uniqueidentifier` | Yes | Shadow FK → `Meetings` (1:1, no explicit delete behavior) |
| `ApplicationUserId` | `nvarchar(450)` | Yes | Shadow FK → `AspNetUsers` |

#### `FeedbackReports` (PK: `Id uniqueidentifier`)
| Column | Type | Nullable | Notes |
|---|---|---|---|
| `Id` | `uniqueidentifier` | No | PK |
| `Type` | `int` | No | |
| `Message` | `nvarchar(max)` | No | |
| `Status` | `int` | No | |
| `CreatedAt` | `datetime2` | No | |
| `ReporterId` | `nvarchar(450)` | No | FK → `AspNetUsers` (Cascade) |

#### `Meetings` (PK: `Id uniqueidentifier`)
| Column | Type | Nullable | Notes |
|---|---|---|---|
| `Id` | `uniqueidentifier` | No | PK |
| `Title` | `nvarchar(max)` | No | |
| `JitsiRoomId` | `nvarchar(max)` | No | |
| `ScheduledAt` | `datetime2` | No | |
| `StartedAt` | `datetime2` | Yes | |
| `EndedAt` | `datetime2` | Yes | |
| `Status` | `int` | No | |
| `CreatedAt` | `datetime2` | No | |
| `HostId` | `nvarchar(450)` | No | FK → `AspNetUsers` (Cascade) |

#### `MeetingInvitations` (PK: `Id uniqueidentifier`)
| Column | Type | Nullable | Notes |
|---|---|---|---|
| `Id` | `uniqueidentifier` | No | PK |
| `MeetingId` | `uniqueidentifier` | No | FK → `Meetings` (Cascade) |
| `InvitedUserId` | `nvarchar(450)` | No | FK → `AspNetUsers` (Restrict) |
| `InvitedByUserId` | `nvarchar(450)` | No | FK → `AspNetUsers` (Restrict) |
| `Status` | `int` | No | |
| `InvitedAt` | `datetime2` | No | |
| `RespondedAt` | `datetime2` | Yes | |

#### `MeetingParticipants` (PK: `Id uniqueidentifier`)
| Column | Type | Nullable | Notes |
|---|---|---|---|
| `Id` | `uniqueidentifier` | No | PK |
| `MeetingId` | `uniqueidentifier` | No | FK → `Meetings` (Cascade) |
| `UserId` | `nvarchar(450)` | No | FK → `AspNetUsers` (Cascade) |
| `JoinedAt` | `datetime2` | No | |
| `LeftAt` | `datetime2` | Yes | |

#### `MeetingSummaries` (PK: `Id uniqueidentifier`)
| Column | Type | Nullable | Notes |
|---|---|---|---|
| `Id` | `uniqueidentifier` | No | PK |
| `MeetingId` | `uniqueidentifier` | No | FK → `Meetings` (Cascade) |
| `SummaryText` | `nvarchar(max)` | No | |
| `KeyInsights` | `nvarchar(max)` | Yes | |
| `KeyDecisions` | `nvarchar(max)` | Yes | |
| `GeneratedAt` | `datetime2` | No | |
| `UpdatedAt` | `datetime2` | Yes | |
| `IsEdited` | `bit` | No | |

#### `MeetingTranscripts` (PK: `Id uniqueidentifier`)
| Column | Type | Nullable | Notes |
|---|---|---|---|
| `Id` | `uniqueidentifier` | No | PK |
| `MeetingId` | `uniqueidentifier` | No | FK → `Meetings` (Cascade) |
| `AudioFilePath` | `nvarchar(max)` | Yes | |
| `Text` | `nvarchar(max)` | Yes | |
| `Language` | `nvarchar(max)` | Yes | |
| `Status` | `int` | No | |
| `CreatedAt` | `datetime2` | No | |
| `UpdatedAt` | `datetime2` | Yes | |

#### `Notes` (PK: `Id uniqueidentifier`)
| Column | Type | Nullable | Notes |
|---|---|---|---|
| `Id` | `uniqueidentifier` | No | PK |
| `Title` | `nvarchar(max)` | No | |
| `Content` | `nvarchar(max)` | No | |
| `CreatedAt` | `datetime2` | No | |
| `UpdatedAt` | `datetime2` | No | |
| `IsDeleted` | `bit` | No | |
| `IsAutoGenerated` | `bit` | No | |
| `IsEdited` | `bit` | No | |
| `AuthorId` | `nvarchar(450)` | No | FK → `AspNetUsers` (Cascade) |
| `MeetingId` | `uniqueidentifier` | Yes | FK → `Meetings` |
| `CalendarEventId` | `uniqueidentifier` | Yes | FK → `CalendarEvents` (SetNull) |
| `CalendarEventId1` | `uniqueidentifier` | Yes | Shadow FK → `CalendarEvents` |

#### `NoteTags` (Composite PK: `NoteId + TagId`)
| Column | Type | Nullable | Notes |
|---|---|---|---|
| `NoteId` | `uniqueidentifier` | No | PK, FK → `Notes` (Cascade) |
| `TagId` | `int` | No | PK, FK → `Tags` (Cascade) |

#### `Tags` (PK: `Id int` identity)
| Column | Type | Nullable | Notes |
|---|---|---|---|
| `Id` | `int` | No | PK (Identity) |
| `Name` | `nvarchar(max)` | No | |

#### `Notifications` (PK: `Id uniqueidentifier`)
| Column | Type | Nullable | Notes |
|---|---|---|---|
| `Id` | `uniqueidentifier` | No | PK |
| `UserId` | `nvarchar(450)` | No | FK → `AspNetUsers` (Cascade) |
| `Title` | `nvarchar(200)` | No | |
| `Message` | `nvarchar(1000)` | No | |
| `Type` | `int` | No | |
| `ActionUrl` | `nvarchar(500)` | Yes | |
| `ReferenceId` | `uniqueidentifier` | Yes | |
| `ReferenceType` | `int` | Yes | |
| `IsRead` | `bit` | No | |
| `ReadAt` | `datetime2` | Yes | |
| `IsDeleted` | `bit` | No | |
| `CreatedAt` | `datetime2` | No | |

#### `TaskItems` (PK: `Id uniqueidentifier`)
| Column | Type | Nullable | Notes |
|---|---|---|---|
| `Id` | `uniqueidentifier` | No | PK |
| `Title` | `nvarchar(max)` | No | |
| `Description` | `nvarchar(max)` | Yes | |
| `Priority` | `int` | No | |
| `Status` | `int` | No | |
| `DueDate` | `datetime2` | Yes | |
| `CreatedAt` | `datetime2` | No | |
| `IsDeleted` | `bit` | No | |
| `DeletedAt` | `datetime2` | Yes | |
| `IsAutoGenerated` | `bit` | No | |
| `UserId` | `nvarchar(450)` | No | FK → `AspNetUsers` (Restrict) |
| `AssigneeId` | `nvarchar(450)` | Yes | FK → `AspNetUsers` (SetNull) |
| `MeetingId` | `uniqueidentifier` | Yes | FK → `Meetings` |

#### ASP.NET Identity Tables (`ModelSnapshot.cs:L569-L700`)
| Table | PK |
|---|---|
| `AspNetRoles` | `Id nvarchar(450)` |
| `AspNetRoleClaims` | `Id int` (identity) |
| `AspNetUserClaims` | `Id int` (identity) |
| `AspNetUserLogins` | `(LoginProvider, ProviderKey)` |
| `AspNetUserRoles` | `(UserId, RoleId)` |
| `AspNetUserTokens` | `(UserId, LoginProvider, Name)` |

### Indexes from `ApplicationDbContextModelSnapshot.cs`

| Table | Index Definition (exact `ModelSnapshot` lines) |
|---|---|
| `AspNetUsers` | `b.HasIndex("NormalizedEmail").HasDatabaseName("EmailIndex");` (`L92-L93`), `b.HasIndex("NormalizedUserName").IsUnique().HasDatabaseName("UserNameIndex").HasFilter("[NormalizedUserName] IS NOT NULL");` (`L95-L98`) |
| `CalendarEvents` | `b.HasIndex("ApplicationUserId");` (`L154`), `b.HasIndex("MeetingId");` (`L156`), `b.HasIndex("MeetingId1").IsUnique().HasFilter("[MeetingId1] IS NOT NULL");` (`L158-L160`), `b.HasIndex("OwnerId");` (`L162`) |
| `FeedbackReports` | `b.HasIndex("ReporterId");` (`L192`) |
| `Meetings` | `b.HasIndex("HostId");` (`L232`) |
| `MeetingInvitations` | `b.HasIndex("InvitedByUserId");` (`L265`), `b.HasIndex("InvitedUserId");` (`L267`), `b.HasIndex("MeetingId");` (`L269`) |
| `MeetingParticipants` | `b.HasIndex("MeetingId");` (`L295`), `b.HasIndex("UserId");` (`L297`) |
| `MeetingSummaries` | `b.HasIndex("MeetingId").IsUnique();` (`L332-L333`) |
| `MeetingTranscripts` | `b.HasIndex("MeetingId").IsUnique();` (`L367-L368`) |
| `Notes` | `b.HasIndex("AuthorId");` (`L417`), `b.HasIndex("CalendarEventId");` (`L419`), `b.HasIndex("CalendarEventId1");` (`L421`), `b.HasIndex("MeetingId");` (`L423`) |
| `NoteTags` | `b.HasIndex("TagId");` (`L438`) |
| `Notifications` | `b.HasIndex("UserId", "CreatedAt");` (`L490`), `b.HasIndex("UserId", "IsRead", "IsDeleted");` (`L492`) |
| `TaskItems` | `b.HasIndex("AssigneeId");` (`L560`), `b.HasIndex("MeetingId");` (`L562`), `b.HasIndex("UserId");` (`L564`) |
| `AspNetRoles` | `b.HasIndex("NormalizedName").IsUnique().HasDatabaseName("RoleNameIndex").HasFilter("[NormalizedName] IS NOT NULL");` (`L588-L591`) |
| `AspNetRoleClaims` | `b.HasIndex("RoleId");` (`L616`) |
| `AspNetUserClaims` | `b.HasIndex("UserId");` (`L641`) |
| `AspNetUserLogins` | `b.HasIndex("UserId");` (`L663`) |
| `AspNetUserRoles` | `b.HasIndex("RoleId");` (`L678`) |

### Entity-Relationship Diagram

```mermaid
erDiagram
    AspNetUsers {
        string Id PK
        string FullName
        string AvatarUrl
        datetime CreatedAt
        bit IsActive
    }
    Meetings {
        uniqueidentifier Id PK
        string Title
        string JitsiRoomId
        datetime ScheduledAt
        datetime StartedAt
        datetime EndedAt
        int Status
        string HostId FK
    }
    MeetingParticipants {
        uniqueidentifier Id PK
        uniqueidentifier MeetingId FK
        string UserId FK
        datetime JoinedAt
        datetime LeftAt
    }
    MeetingInvitations {
        uniqueidentifier Id PK
        uniqueidentifier MeetingId FK
        string InvitedUserId FK
        string InvitedByUserId FK
        int Status
        datetime InvitedAt
        datetime RespondedAt
    }
    MeetingTranscripts {
        uniqueidentifier Id PK
        uniqueidentifier MeetingId FK
        string AudioFilePath
        string Text
        string Language
        int Status
    }
    MeetingSummaries {
        uniqueidentifier Id PK
        uniqueidentifier MeetingId FK
        string SummaryText
        string KeyInsights
        string KeyDecisions
        bit IsEdited
    }
    CalendarEvents {
        uniqueidentifier Id PK
        string Title
        string OwnerId FK
        uniqueidentifier MeetingId FK
        bit IsDeleted
    }
    Notes {
        uniqueidentifier Id PK
        string Title
        string Content
        string AuthorId FK
        uniqueidentifier MeetingId FK
        uniqueidentifier CalendarEventId FK
        bit IsDeleted
        bit IsAutoGenerated
    }
    Tags {
        int Id PK
        string Name
    }
    NoteTags {
        uniqueidentifier NoteId FK
        int TagId FK
    }
    TaskItems {
        uniqueidentifier Id PK
        string Title
        string UserId FK
        string AssigneeId FK
        uniqueidentifier MeetingId FK
        int Priority
        int Status
        bit IsDeleted
        bit IsAutoGenerated
    }
    FeedbackReports {
        uniqueidentifier Id PK
        string ReporterId FK
        int Type
        int Status
    }
    Notifications {
        uniqueidentifier Id PK
        string UserId FK
        string Title
        string Message
        int Type
        bit IsRead
        bit IsDeleted
    }

    AspNetUsers ||--o{ Meetings : "hosts"
    AspNetUsers ||--o{ MeetingParticipants : "participates"
    Meetings ||--o{ MeetingParticipants : "has"
    Meetings ||--o{ MeetingInvitations : "has"
    AspNetUsers ||--o{ MeetingInvitations : "invited"
    AspNetUsers ||--o{ MeetingInvitations : "invites"
    Meetings ||--o| MeetingTranscripts : "has"
    Meetings ||--o| MeetingSummaries : "has"
    Meetings ||--o| CalendarEvents : "linked to"
    AspNetUsers ||--o{ CalendarEvents : "owns"
    AspNetUsers ||--o{ Notes : "authors"
    Meetings ||--o{ Notes : "has"
    CalendarEvents ||--o{ Notes : "has"
    Notes ||--o{ NoteTags : "tagged"
    Tags ||--o{ NoteTags : "used in"
    AspNetUsers ||--o{ TaskItems : "owns"
    AspNetUsers ||--o{ TaskItems : "assigned"
    Meetings ||--o{ TaskItems : "has"
    AspNetUsers ||--o{ FeedbackReports : "reports"
    AspNetUsers ||--o{ Notifications : "receives"
```

---

## 8. Configuration Keys

| Key (Section:Key) | Where Read | Default Value |
|---|---|---|
| `ConnectionStrings:DefaultConnection` | `InfrastructureServiceRegistration.cs:L35, L39, L90` | None |
| `Authentication:Google:ClientId` | `InfrastructureServiceRegistration.cs:L77-L78` (`google["ClientId"]`) | None |
| `Authentication:Google:ClientSecret` | `InfrastructureServiceRegistration.cs:L77, L79` (`google["ClientSecret"]`) | None |
| `Jitsi:AppId` | `JitsiTokenService.cs:L26` (`config["Jitsi:AppId"]!`) | None |
| `Jitsi:AppSecret` | `JitsiTokenService.cs:L27` (`config["Jitsi:AppSecret"]!`) | None |
| `Jitsi:Domain` | `JitsiTokenService.cs:L28` (`config["Jitsi:Domain"]!`) | None |
| `Groq:ApiKey` | `InfrastructureServiceRegistration.cs:L143` → `GroqOptions.cs:L5` | `string.Empty` |
| `Groq:Model` | `InfrastructureServiceRegistration.cs:L143` → `GroqOptions.cs:L6` | `"llama-3.3-70b-versatile"` |
| `Groq:MaxTokens` | `InfrastructureServiceRegistration.cs:L143` → `GroqOptions.cs:L7` | `8192` |
| `Whisper:PythonPath` | `InfrastructureServiceRegistration.cs:L142` → `WhisperTranscriptionService.cs:L13` | `"python"` |
| `Whisper:ScriptPath` | `InfrastructureServiceRegistration.cs:L142` → `WhisperTranscriptionService.cs:L16` | `"Scripts/transcribe.py"` |
| `Whisper:Model` | `InfrastructureServiceRegistration.cs:L142` → `WhisperTranscriptionService.cs:L20` | `"base"` |
| `Whisper:TimeoutSeconds` | `InfrastructureServiceRegistration.cs:L142` → `WhisperTranscriptionService.cs:L23` | `300` |

---

## 9. README vs Code Discrepancies

| README Claim | Code Reality |
|---|---|
| `MeetIQ.Interface/` listed as a fifth project | Does not exist in `MeetIQ.sln` (4 projects only). |
| AI Pipeline diagram shows `[Hangfire Background Job Triggered]` after meeting ends for Whisper + Groq | **False in code**: `EndMeetingCommandHandler` does not enqueue any Hangfire job. `TranscribeMeetingCommand`, `AnalyzeMeetingCommand`, and `PreviewAnalysisCommand` all run synchronously inside HTTP POST requests in `MeetingsController`. |
| "All AI output goes through a human approval workflow — nothing is auto-published." | **Partially false**: `MeetingsController.Analyze` (`L327-L341`) calls `AnalyzeMeetingCommand`, which directly saves `MeetingSummary`, `TaskItem`s, and `Note`s without user review, alongside the `PreviewAnalysis` + `ConfirmAnalysis` workflow. |
| "AI processing completion" live SignalR notification | **Not implemented**: `NotificationType.TranscriptReady`, `SummaryReady`, `TasksAutoGenerated` exist in the enum and `Views/Notifications/Index.cshtml`, but are never sent anywhere in C# code. |
| "Email notifications" in future enhancements | Confirmed absent — no email service exists. |

---

## 10. Observed Issues

### Security

1. **Groq API key logged at Warning level**: `MeetIQ.Infrastructure/Services/GroqAnalysisService.cs:L37` logs `_opts.ApiKey`.
2. **Hardcoded admin credentials**: `MeetIQ.Infrastructure/Identity/UserSeeder.cs:L10-L12` hardcodes `admin@meetiq.com` / `Admin@123`.
3. **Missing `[ValidateAntiForgeryToken]` on Auth POST actions**: `MeetIQ.Web/Controllers/AuthController.cs:L31-L32` (`Register`), `L61-L62` (`Login`), `L84-L86` (`Logout`), `L94-L95` (`ExternalLogin`) lack `[ValidateAntiForgeryToken]`.
4. **Recordings served without authentication**: `RecordingService.cs:L40-L44` saves audio files to `wwwroot/recordings/<meetingId>.<ext>`, and `Program.cs:L67` calls `app.UseStaticFiles()` before `UseAuthentication()`/`UseAuthorization()`. Anyone knowing/guessing a meeting GUID can download its recording unauthenticated.
5. **EF Core / Identity packages in Domain**: `MeetIQ.Domain/MeetIQ.Domain.csproj:L10-L12` references EF Core and Identity.

### Bugs / Architectural Issues

6. **Dead/broken `realtime.js` alongside inline `_Layout.cshtml` SignalR**: `MeetIQ.Web/wwwroot/js/realtime.js:L1-L2` connects to `/hubs/meetiq` and listens for `"NewNotification"`, `"MeetingStarted"`, `"MeetingEnded"`, `"MeetingCancelled"`, which do not match `NotificationHub` (`/hubs/notifications`) or `SignalRNotificationPusher` (`"ReceiveNotification"`, `"UpdateUnreadCount"`). Meanwhile `_Layout.cshtml:L398-L548` has a working inline SignalR client for `/hubs/notifications`. `realtime.js` is also excluded from `<Content>` in `MeetIQ.Web.csproj:L11-L19`.
7. **Unused AI notification enum values**: `TranscriptReady`, `SummaryReady`, `TasksAutoGenerated` (`NotificationType.cs:L23-L25`) are never triggered in any handler.
8. **Commands bypassing `TransactionBehavior`**: `AnalyzeMeetingCommand`, `TranscribeMeetingCommand`, `DeleteNotificationCommand`, `MarkAllAsReadCommand`, and `MarkAsReadCommand` implement `IRequest`/`IRequest<T>` directly instead of `ICommand<T>`, so `TransactionBehavior` skips them.
9. **`ITranscriptionService` registered twice**: `InfrastructureServiceRegistration.cs:L134, L137`.
10. **Shadow FK columns**: `CalendarEvents.MeetingId1` (`ModelSnapshot.cs:L158-L160`), `CalendarEvents.ApplicationUserId` (`L154`), and `Notes.CalendarEventId1` (`L421`) caused by incomplete navigation pairing in `CalendarEventConfiguration.cs:L35-L50`.
11. **`GlobalExceptionFilter` commented out**: `Program.cs:L26-L29`.
12. **`MeetingHub` in Application layer**: `MeetIQ.Application/Features/Meetings/Hubs/MeetingHub.cs` and `EndMeetingCommandHandler.cs:L7` depend on `Microsoft.AspNetCore.SignalR`.
13. **`NotificationService` unused `IMediator` injection**: `MeetIQ.Infrastructure/Services/NotificationService.cs:L11` injects `IMediator` but never uses it.

### Code Quality / Naming Issues

14. **Folder/file typos**: `MeetIQ.Infrastructure/Presistence/`, `MeetIQ.Web/ViewModels/Mettings/`, `MeetIQ.Web/Controllers/Notescontroller.cs`, `MeetIQ.Infrastructure/Presistence/Repositories/UserRepository .cs` (trailing space), `MeetIQ.Application/Features/Calendar/Queries/GetUserCalendarEventsQuerغ/` (Arabic letter `غ`).
15. **Empty repository interface**: `IMeetingParticipantRepository.cs:L5-L8` adds no methods.
16. **Misplaced DTO**: `MeetIQ.Application/Interfaces/NotificationPushDto.cs` is a DTO in `Interfaces/`.
17. **Inconsistent ViewComponent pattern**: `InvitationsCountViewComponent` calls `IMeetingRepository` directly instead of MediatR.
18. **Jobs namespace mismatch**: `TaskDueSoonJob`, `TaskOverdueJob`, `MeetingStartingSoonJob` are in `MeetIQ.Web/Infrastructure/Jobs/` with namespace `MeetIQ.Infrastructure.Jobs`.
19. **Unused `JwtBearer` package**: `MeetIQ.Infrastructure.csproj:L14` references `Microsoft.AspNetCore.Authentication.JwtBearer`, but `AddJwtBearer` is never called anywhere.
