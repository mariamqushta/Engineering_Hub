using Engineering_Hub.AutoMapper;
using Engineering_Hub.Hubs;
using Engineering_Hub.models;
using Engineering_Hub.models.context;
using Engineering_Hub.Repository;
using Engineering_Hub.Services;
using Engineering_Hub.UnitOfWork;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Extensions.FileProviders;
var builder = WebApplication.CreateBuilder(args);

// MonsterASP: use the website root as the static files root.
if (!builder.Environment.IsDevelopment())
{
    builder.WebHost.UseWebRoot(builder.Environment.ContentRootPath);
}
// Add services to the container.
builder.Services.Configure<FormOptions>(options =>
{
    options.MultipartBodyLengthLimit = 300 * 1024 * 1024;
});

builder.WebHost.ConfigureKestrel(options =>
{
    options.Limits.MaxRequestBodySize = 300 * 1024 * 1024;
});
builder.Services.AddScoped<GenericRepository<RefreshToken>>();
builder.Services.AddScoped<UnitWork>();
builder.Services.AddScoped<ITrackBookingService, TrackBookingService>();
builder.Services.AddScoped<ILessonService, LessonService>();
builder.Services.AddScoped<ILessonAccessService, LessonAccessService>();
builder.Services.AddScoped<ILessonCompletionService, LessonCompletionService>();
builder.Services.AddScoped<IWorkshopBookingService, WorkshopBookingService>();
builder.Services.AddScoped<IInteractiveBookingService, InteractiveBookingService>();
builder.Services.AddScoped<IWorkshopService, WorkshopService>();
builder.Services.AddScoped<ITrackService, TrackService>();
builder.Services.AddScoped<IFileStorageService, FileStorageService>();
builder.Services.AddScoped<IFileValidationService, FileValidationService>();
builder.Services.AddScoped<ILessonContentService, LessonContentService>();
builder.Services.AddScoped<IAssignmentService, AssignmentService>();
builder.Services.AddScoped<IQuizService, QuizService>();
builder.Services.AddScoped<InstructorAuthorizationService>();
builder.Services.AddScoped<
    IInstructorAuthorizationService,
    InstructorAuthorizationService>();
builder.Services.AddScoped<
    IInteractiveActivityService,
    InteractiveActivityService>();
builder.Services.AddScoped<IPrivateSessionService, PrivateSessionService>();
builder.Services.AddScoped<ICoachingService, CoachingService>();
builder.Services.AddScoped<ITrackCompletionService, TrackCompletionService>();
builder.Services.AddScoped<ICertificateService, CertificateService>();
builder.Services.AddScoped<ICertificatePdfService, CertificatePdfService>();
builder.Services.AddScoped<ISupportChatService, SupportChatService>();
builder.Services.AddScoped<CalendarService>();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddDbContext<EngineeringHubContext>(options =>
               options.UseSqlServer(
                   builder.Configuration.GetConnectionString("DefaultConnection")
               ));
builder.Services.AddAutoMapper(cfg =>
{
    cfg.AddProfile<MapingProfile>();
});



builder.Services.AddCors(options =>
{
    options.AddPolicy("AngularPolicy", policy =>
    {
        policy
            .WithOrigins(
                "http://localhost:4200",
                "https://engineeringhubui.runasp.net",
                "https://islamic-ui.runasp.net"

            )
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials();
    });
});



builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.ReferenceHandler =
            System.Text.Json.Serialization.ReferenceHandler.IgnoreCycles;
    });
builder.Services.AddOpenApi();
builder.Services.AddSwaggerGen(options =>
{
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Enter your JWT token"
    });

    options.AddSecurityRequirement(document =>
        new OpenApiSecurityRequirement
        {
            [new OpenApiSecuritySchemeReference("Bearer", document)] =
                new List<string>()
        });
});
builder.Services.AddIdentity<ApplicationUser, IdentityRole>()
         .AddEntityFrameworkStores<EngineeringHubContext>()
         .AddDefaultTokenProviders();

builder.Services.AddAuthentication(op => op.DefaultAuthenticateScheme = "myscheme")
          .AddJwtBearer("myscheme", op =>
          {
              string secertkey = builder.Configuration["Jwt:Key"];
              var key = new SymmetricSecurityKey(Encoding.ASCII.GetBytes(secertkey));
              op.TokenValidationParameters = new Microsoft.IdentityModel.Tokens.TokenValidationParameters()
              {
                  IssuerSigningKey = key,

                  ValidateIssuerSigningKey = true,

                  ValidateLifetime = true,

                  ValidateIssuer = false,

                  ValidateAudience = false,

                  ClockSkew = TimeSpan.Zero
              };

              op.Events = new JwtBearerEvents
              {
                  OnMessageReceived = context =>
                  {
                      context.Token = context.Request.Cookies["jwt"];

                      return Task.CompletedTask;
                  },

                  OnTokenValidated = async context =>
                  {
                      var userManager =
                          context.HttpContext.RequestServices
                              .GetRequiredService<UserManager<ApplicationUser>>();

                      var userId = context.Principal?
                          .FindFirst(ClaimTypes.NameIdentifier)?.Value;

                      if (string.IsNullOrEmpty(userId))
                      {
                          context.Fail("User ID not found.");
                          return;
                      }

                      var user = await userManager.FindByIdAsync(userId);

                      if (user == null || !user.IsActive)
                      {
                          context.Fail("User account is inactive.");
                      }
                  }
              };
          });

builder.Services.AddSignalR();
var app = builder.Build();


app.Logger.LogWarning(
    "ContentRootPath: {Path}",
    app.Environment.ContentRootPath
);

app.Logger.LogWarning(
    "WebRootPath: {Path}",
    app.Environment.WebRootPath
);
var videoPath = Path.Combine(
    app.Environment.WebRootPath ?? "",
    "uploads",
    "videos",
    "367a8b53-f94e-4860-a90e-0c19e3a74a98.mp4"
);

var pdfPath = Path.Combine(
    app.Environment.WebRootPath ?? "",
    "uploads",
    "pdfs",
    "a11b82f3-0a3b-4b9a-bd2b-323b2fbb4bf4.pdf"
);

app.Logger.LogWarning("===== STORAGE DIAGNOSTICS =====");

app.Logger.LogWarning(
    "ContentRootPath: {Path}",
    app.Environment.ContentRootPath
);

app.Logger.LogWarning(
    "WebRootPath: {Path}",
    app.Environment.WebRootPath
);

app.Logger.LogWarning(
    "Video physical path: {Path}",
    videoPath
);

app.Logger.LogWarning(
    "Video exists: {Exists}",
    File.Exists(videoPath)
);

app.Logger.LogWarning(
    "PDF physical path: {Path}",
    pdfPath
);

app.Logger.LogWarning(
    "PDF exists: {Exists}",
    File.Exists(pdfPath)
);

app.Logger.LogWarning("===== END STORAGE DIAGNOSTICS =====");








// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}


using (var scope = app.Services.CreateScope())
{
    var roleManager =
        scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();

    string[] roles = {
        "User",
        "Student",
        "Instructor",
        "Expert",
        "Admin",
        "SuperAdmin" };

    foreach (var role in roles)
    {
        if (!roleManager.RoleExistsAsync(role).GetAwaiter().GetResult())
        {
            roleManager.CreateAsync(new IdentityRole(role))
                       .GetAwaiter()
                       .GetResult();
        }
    }
}
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;

    var userManager =
        services.GetRequiredService<UserManager<ApplicationUser>>();

    var configuration =
        services.GetRequiredService<IConfiguration>();

    var adminUserName = configuration["InitialAdmin:UserName"];
    var adminPassword = configuration["InitialAdmin:Password"];

    if (!string.IsNullOrWhiteSpace(adminUserName) &&
        !string.IsNullOrWhiteSpace(adminPassword))
    {
        var admin = await userManager.FindByNameAsync(adminUserName);

        if (admin == null)
        {
            admin = new ApplicationUser
            {
                UserName = adminUserName,
                FullName = "System Administrator",
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            var result = await userManager.CreateAsync(admin, adminPassword);

            if (!result.Succeeded)
            {
                throw new Exception(
                    "Initial admin creation failed: " +
                    string.Join("; ", result.Errors.Select(e => e.Description))
                );
            }
        }

        foreach (var role in new[] { "Admin", "SuperAdmin" })
        {
            if (!await userManager.IsInRoleAsync(admin, role))
            {
                var result = await userManager.AddToRoleAsync(admin, role);

                if (!result.Succeeded)
                {
                    throw new Exception(
                        $"Failed to assign {role}: " +
                        string.Join("; ", result.Errors.Select(e => e.Description))
                    );
                }
            }
        }
    }
}

app.UseHttpsRedirection();
var uploadsPath = Path.Combine(
    app.Environment.ContentRootPath,
    "uploads"
);

app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new PhysicalFileProvider(uploadsPath),
    RequestPath = "/uploads"
});
app.UseCors("AngularPolicy");
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHub<CoachingHub>("/coachingHub");
app.MapHub<SupportChatHub>("/supportChatHub");
app.Run();
