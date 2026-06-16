using Microsoft.AspNetCore.Authentication;
using Scalar.AspNetCore;
using Microsoft.EntityFrameworkCore;
using TmsApi.Data;
var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi(); // Required before MapOpenApi will work
builder.Services.AddControllers();
builder.Services.AddAuthentication("Training").AddScheme<AuthenticationSchemeOptions, TrainingAuthHandler>("Training", null);

// Register TmsDbContext scoped for incoming HTTP requests
builder.Services.AddDbContext<TmsDbContext>(options =>
options.UseNpgsql(builder.Configuration.GetConnectionString("TmsDatabase")));

builder.Services.AddAuthorization();

builder.Services.AddSingleton<EnrollmentWorker>();
builder.Services.AddScoped<IEnrollmentService, EnrollmentService>();
builder.Services.AddScoped<IStudentService, StudentService>();
builder.Services.AddScoped<ICourseService, CourseService>();

builder.Host.UseDefaultServiceProvider(options =>
{
    options.ValidateScopes = true;
    options.ValidateOnBuild = true;
});

// Bind the "Payments" section of appsettings.json to my new class
builder.Services.AddOptions<PaymentOptions>()
    .BindConfiguration("Payments")     
    .ValidateDataAnnotations()       
    .ValidateOnStart();                  

var app = builder.Build();
// The Environment Toggle
if (app.Environment.IsDevelopment())
{
    // Dev only: Show the API Explorer
    app.MapOpenApi();
    app.MapScalarApiReference();
}
else
{
    // Production only: Trap crashes and return secure ProblemDetails JSON
    app.UseExceptionHandler();
}
app.UseMiddleware<RequestLoggingMiddleware>();
app.UseExceptionHandler(opt => { });












// builder.Services.AddOptions<PaymentOptions>()
//     .BindConfiguration("Payments")
//     .ValidateDataAnnotations()
//     .ValidateOnStart();

// var app = builder.Build();
// app.UseExceptionHandler("/error");
// app.UseHttpsRedirection();

app.UseRouting();
app.UseAuthentication();

app.UseAuthorization();


app.MapGet("/api/error", () => 
{
    throw new TmsDatabaseException("Simulated database failure for ProblemDetails testing");
});


app.MapGet("/api/enrollments/test-delete", (IEnrollmentService service) => 
{
    service.DeleteAsync("BAD-ID-123");
    return Results.Ok();
});
app.MapGet("/api/assessments/results", () => Results.Ok(new
{
    courseCode = "CS-101",
    studentId = "S-001",
    letterGrade = "A"

})).RequireAuthorization();
// Smoke Test Routing Endpoint
app.MapGet("/api/enrollments/worker-smoke", (EnrollmentWorker worker) =>
{
    worker.ProcessBatch();
    return Results.Ok("processed");
});
app.MapControllers();
app.Run();
