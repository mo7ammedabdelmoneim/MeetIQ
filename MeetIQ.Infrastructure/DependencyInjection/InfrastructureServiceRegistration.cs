using Hangfire;
using Hangfire.SqlServer;
using MeetIQ.Application.Common.Options;
using MeetIQ.Application.Features.Tasks.Services;
using MeetIQ.Application.Interfaces;
using MeetIQ.Application.Interfaces.Repositories;
using MeetIQ.Application.Interfaces.Services;
using MeetIQ.Domain.Entities;
using MeetIQ.Infrastructure.Identity;
using MeetIQ.Infrastructure.Persistence;
using MeetIQ.Infrastructure.Persistence.Repositories;
using MeetIQ.Infrastructure.Services;
using MeetIQ.Infrastructure.SignalR;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SqlKata.Compilers;
using SqlKata.Execution;
using System.Data;

namespace MeetIQ.Infrastructure.DependencyInjection
{
    public static class InfrastructureServiceRegistration
    {
        public static IServiceCollection AddInfrastructureServices(
           this IServiceCollection services,
           IConfiguration configuration)
        {
            // DbContext
            services.AddDbContext<ApplicationDbContext>(options =>
                options.UseSqlServer(
                    configuration.GetConnectionString("DefaultConnection")));

            // IDbConnection - Dapper
            services.AddScoped<IDbConnection>(sp =>
                            new SqlConnection(configuration.GetConnectionString("DefaultConnection")));

            // SqlKata
            services.AddScoped<QueryFactory>(sp =>
            {
                var connection = sp.GetRequiredService<IDbConnection>();

                var compiler = new SqlServerCompiler();

                return new QueryFactory(connection, compiler);
            });

            // Identity
            services.AddIdentity<ApplicationUser, IdentityRole>(options =>
            {
                options.Password.RequireDigit = true;
                options.Password.RequireUppercase = true;
                options.Password.RequireNonAlphanumeric = true;
                options.Password.RequiredLength = 8;
            })
            .AddEntityFrameworkStores<ApplicationDbContext>()
            .AddDefaultTokenProviders();

            services.AddScoped<IUserClaimsPrincipalFactory<ApplicationUser>,AppClaimsPrincipalFactory>();


            services.ConfigureApplicationCookie(options =>
            {
                options.LoginPath = "/Auth/Login";
                options.LogoutPath = "/Auth/Logout";
                options.AccessDeniedPath = "/Auth/AccessDenied";
                options.ExpireTimeSpan = TimeSpan.FromDays(30);
                options.SlidingExpiration = true;
            });

            services.AddAuthentication()
                .AddGoogle(options =>
                {
                    var google = configuration.GetSection("Authentication:Google");
                    options.ClientId = google["ClientId"]!;
                    options.ClientSecret = google["ClientSecret"]!;
                    options.CallbackPath = "/signin-google";
                    options.Scope.Add("profile");
                });


            // Hangfire Registration 
            services.AddHangfire(config => config
                .SetDataCompatibilityLevel(CompatibilityLevel.Version_180)
                .UseSimpleAssemblyNameTypeSerializer()
                .UseRecommendedSerializerSettings()
                .UseSqlServerStorage(configuration.GetConnectionString("DefaultConnection"), new SqlServerStorageOptions
                {
                    CommandBatchMaxTimeout = TimeSpan.FromMinutes(5),
                    SlidingInvisibilityTimeout = TimeSpan.FromMinutes(5),
                    QueuePollInterval = TimeSpan.Zero,
                    UseRecommendedIsolationLevel = true,
                    DisableGlobalLocks = true
                }));

            services.AddHangfireServer(options =>
            {
                options.WorkerCount = 2; 
            });


            // AddSignalR
            services.AddSignalR();



            // Repositories
            services.AddScoped(typeof(IRepository<>), typeof(Repository<>));
            services.AddScoped<IUnitOfWork, UnitOfWork>();
            services.AddScoped<ITaskRepository, TaskRepository>();
            services.AddScoped<IMeetingRepository, MeetingRepository>();
            services.AddScoped<IMeetingParticipantRepository, MeetingParticipantRepository>();
            services.AddScoped<IUserRepository, UserRepository>();
            services.AddScoped<INoteRepository, NoteRepository>();
            services.AddScoped<ITagRepository, TagRepository>();
            services.AddScoped<INoteTagRepository, NoteTagRepository>();
            services.AddScoped<ICalendarEventRepository, CalendarEventRepository>();
            services.AddScoped<IDashboardRepository, DashboardRepository>();
            services.AddScoped<IFeedbackRepository, FeedbackRepository>();
            services.AddScoped<INotificationRepository, NotificationRepository>();
            services.AddScoped<ISystemHealthRepository, SystemHealthRepository>();
            services.AddScoped<ITranscriptRepository, TranscriptRepository>();
            services.AddScoped<ISummaryRepository, SummaryRepository>();
            services.AddScoped<ISeriesRepository, SeriesRepository>();

            // Services
            services.AddScoped<IAuthService, AuthService>();
            services.AddScoped<IJitsiTokenService, JitsiTokenService>();
            services.AddScoped<INotificationService, NotificationService>();
            services.AddScoped<IFileStorageService, LocalFileStorageService>();
            services.AddScoped<IRecordingService, RecordingService>();
            services.AddScoped<WhisperTranscriptionService>();
            services.AddHttpClient<ITranscriptionService, GroqTranscriptionService>();
            services.AddScoped<ITaskPermissionService, TaskPermissionService>();
            services.AddScoped<ITaskReassignmentService, TaskReassignmentService>();
            services.AddHttpClient<IAnalysisService, GroqAnalysisService>();
            services.AddScoped<INotificationPusher, SignalRNotificationPusher>();
            services.AddScoped<ILiveUpdateService, LiveUpdateService>();
                       
            
            // Options
            services.Configure<WhisperOptions>(configuration.GetSection("Whisper"));
            services.Configure<GroqOptions>(configuration.GetSection("Groq"));
            services.Configure<MeetingsOptions>(configuration.GetSection(MeetingsOptions.SectionName));

            return services;
        }
    }
}
