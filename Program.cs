using System.Text.Json.Serialization;
using EmployeeManagement.Api.Data;
using EmployeeManagement.Api.Exceptions;
using EmployeeManagement.Api.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using EmployeeManagement.Api.Models;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using EmployeeManagement.Api.Services.Interface;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using Microsoft.OpenApi;
using System.Security.Claims;
using EmployeeManagement.Api.Authorization.Policies;
using EmployeeManagement.Api.Data.Seed;
using EmployeeManagement.Api.Services.Interfaces;
using System.ComponentModel;
using EmployeeManagement.Api.Converters;
using EmployeeManagement.Api.Interfaces.Leave;
using EmployeeManagement.Api.Services.Leave;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();
builder.Services.AddRouting(options => {
    options.LowercaseUrls = true;
    // options.LowercaseQueryStrings = true;
});
builder.Services.AddControllers().AddJsonOptions(options =>
{
    // options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    // options.JsonSerializerOptions.Converters.Add(new DateConverter());
});
builder.Services.AddSwaggerGen(options => {
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        In = ParameterLocation.Header,
        Description = "Enter the JWT token only. Do not include 'Bearer '.",
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        BearerFormat = "JWT",
        Scheme = "bearer"
    });
    options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
        {
            [new OpenApiSecuritySchemeReference("Bearer", document)] = []
        }
    );
});

var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];

builder.Services.AddCors(options => {
    options.AddPolicy("FrontendPolicy", policy =>
    {
        policy.WithOrigins(allowedOrigins).AllowAnyHeader().AllowAnyMethod().AllowCredentials();
    });
});
builder.Services.AddDbContext<AppDbContext>(options => options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));
builder.Services.AddHttpContextAccessor();
builder.Services.AddSingleton<IBusinessTimeService, BusinessTimeService>();
builder.Services.AddOptions<Microsoft.AspNetCore.Mvc.JsonOptions>().Configure<IBusinessTimeService>((options, businessTime) => {
    options.JsonSerializerOptions.Converters.Add(new DateConverter(businessTime));
});
builder.Services.AddScoped<IEmployeeService, EmployeeService>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IDepartmentService, DepartmentService>();
builder.Services.AddScoped<IEmployeeDepartmentService, EmployeeDepartmentService>();
builder.Services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();
builder.Services.AddScoped<IRoleService, RoleService>();
builder.Services.AddScoped<IPermissionService, PermissionService>();
builder.Services.AddScoped<IAuditLogService, AuditLogService>();
builder.Services.AddScoped<IWorkingDayCalculator, WorkingDayCalculator>();
builder.Services.AddScoped<ILeaveTypeService, LeaveTypeService>();
builder.Services.AddScoped<IHolidayService, HolidayService>();
builder.Services.AddScoped<ILeaveTypeService, LeaveTypeService>();
builder.Services.AddScoped<ILeavePolicyService, LeavePolicyService>();
builder.Services.AddScoped<ILeaveBalanceService, LeaveBalanceService>();
builder.Services.AddScoped<ILeaveApplicationService, LeaveApplicationService>();
builder.Services.AddScoped<ILeaveApprovalService, LeaveApprovalService>();
builder.Services.AddScoped<ILeaveCreditService, LeaveCreditService>();
builder.Services.AddScoped<IAttendanceService, AttendanceService>();
builder.Services.AddScoped<IAttendanceRequestService, AttendanceRequestService>();
builder.Services.AddScoped<IShiftService, ShiftService>();
builder.Services.AddScoped<IShiftAssignmentService, ShiftAssignmentService>();
builder.Services.AddScoped<IShiftChangeRequestService, ShiftChangeRequestService>();
builder.Services.Configure<JwtSettings>(builder.Configuration.GetSection("Jwt"));
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options => {
    var jwtKey = builder.Configuration["Jwt:Key"] ?? throw new InvalidOperationException("JWT key is not configured.");
    var jwtIssuer = builder.Configuration["Jwt:Issuer"] ?? throw new InvalidOperationException("JWT issuer is not configured.");
    var jwtAudience = builder.Configuration["Jwt:Audience"] ?? throw new InvalidOperationException("JWT audience is not configured.");

    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
        ValidateIssuer = true,
        ValidIssuer = jwtIssuer,
        ValidateAudience = true,
        ValidAudience = jwtAudience,
        ValidateLifetime = true,
        ClockSkew = TimeSpan.Zero,
        RoleClaimType = ClaimTypes.Role,
    };
    options.Events = new JwtBearerEvents
    {
        OnAuthenticationFailed = context => {
            Console.WriteLine($"JWT Authentication Failed: {context.Exception.Message}");
            return Task.CompletedTask;
        },

        OnTokenValidated = async context => {
            var userIdClaim = context.Principal?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (!int.TryParse(userIdClaim, out var userId))
            {
                context.Fail("Invalid user identity.");
                return;
            }
            var dbContext = context.HttpContext.RequestServices.GetRequiredService<AppDbContext>();
            var isActive = await dbContext.Users.AnyAsync(u => u.Id == userId && u.IsActive);
            if (!isActive)
            {
                context.Fail("User account is inactive or does not exist.");
                return;
            }

            var employee = await dbContext.Employees.AsNoTracking().Where(e => e.UserId == userId).Select(e => new {
                e.IsActive,
                e.IsDeleted
            }).FirstOrDefaultAsync();

            if (employee is not null && (!employee.IsActive || employee.IsDeleted))
            {
                context.Fail("Employee account is inactive or deleted.");
                return;
            }

            var sessionId = context.Principal?.FindFirst("sid")?.Value;
            var authService = context.HttpContext.RequestServices.GetRequiredService<IAuthService>();
            if (string.IsNullOrWhiteSpace(sessionId) || !await authService.IsSessionActiveAsync(sessionId))
            {
                context.Fail("The session is no longer active.");
                return;
            }
            Console.WriteLine("JWT Token Validated Successfully.");
            // return Task.CompletedTask;
        }
    };
});
builder.Services.AddAuthorization(options => {
    AuthorizationPolicies.Configure(options);
});
builder.Services.AddHostedService<RefreshTokenCleanupService>();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

var app = builder.Build();
using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await RbacSeeder.SeedAsync(dbContext);
}
app.UseExceptionHandler(_ => {});

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseRouting();
app.UseCors("FrontendPolicy");
app.UseAuthentication();
// Console.WriteLine($"JWT Audience: {builder.Configuration["Jwt:Audience"]}");
app.UseAuthorization();
app.MapControllers();

app.Run();
