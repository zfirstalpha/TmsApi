using System;
using System.Linq;
using TmsApi.Domain.Entities;
using TmsApi.Application.DTOs;
using TmsApi.Application.Interfaces;
using TmsApi.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Asp.Versioning;
namespace TmsApi.Api.Controllers;
[ApiController]
[Route("api/test")]
public class TestController(TmsDbContext context) : ControllerBase
{
[HttpGet("deferred")]
public IActionResult TestDeferred()
{
Console.WriteLine("\n>>> STEP 1: Building the query object (nodb contact)...");
var query = context.Students.Where(s => s.GPA >= 3.0m);
Console.WriteLine(">>> STEP 2: Appending a sorting clause...");
var orderedQuery = query.OrderBy(s => s.Name);
Console.WriteLine(">>> STEP 3: Materializing query into a C# List...");
var results = orderedQuery.ToList(); //Execution is triggeredhere
Console.WriteLine(">>> STEP 4: Materialization finished. List populated.\n");
return Ok(results);
}


// Non-translatable helper method
private static bool IsHonorRoll(decimal gpa)
{
return gpa >= 3.5m;
}
[HttpGet("translation-fail")]
public IActionResult TestTranslationFail()
{
    try
    {
        var students = context.Students
            .Where(s => IsHonorRoll(s.GPA))
            .ToList();
        return Ok(students);
    }
    catch (Exception ex)
    {
        Console.WriteLine($">>> EXCEPTION CAUGHT: {ex.Message}\n");
        return BadRequest(new { Message = ex.Message });
    }
}

// Part A - The BAD way (N+1)
[HttpGet("n-plus-one")]
public async Task<IActionResult> TestNPlusOne(CancellationToken cancellationToken)
{
    var students = await context.Students
        .AsNoTracking()
        .ToListAsync(cancellationToken);

    var results = new List<object>();

    foreach (var s in students)
    {
        // This fires a NEW SQL query for EVERY student in the loop
        var count = await context.Enrollments
            .AsNoTracking()
            .CountAsync(e => e.StudentId == s.Id, cancellationToken);

        Console.WriteLine($"{s.Name}: {count} enrollments");
        results.Add(new { s.Name, EnrollmentCount = count });
    }

    return Ok(results);
}

// Part B - The GOOD way (single query)
[HttpGet("n-plus-one-fixed")]
public async Task<IActionResult> TestNPlusOneFixed(CancellationToken cancellationToken)
{
    var report = await context.Students
        .AsNoTracking()
        .Select(s => new
        {
            s.Name,
            EnrollmentCount = s.Enrollments.Count
        })
        .ToListAsync(cancellationToken);

    foreach (var r in report)
        Console.WriteLine($"{r.Name}: {r.EnrollmentCount} enrollments");

    return Ok(report);
}

// Soft delete a student
[HttpDelete("soft-delete-student/{id}")]
public async Task<IActionResult> SoftDeleteStudent(int id)
{
    var student = await context.Students.FirstOrDefaultAsync(s => s.Id == id);
    if (student == null) return NotFound();

    student.IsDeleted = true;
    await context.SaveChangesAsync();

    return NoContent();
}

// Normal query - soft deleted students won't appear
[HttpGet("students-normal")]
public async Task<IActionResult> GetStudentsNormal()
{
    var students = await context.Students
        .AsNoTracking()
        .ToListAsync();

    return Ok(students);
}

// Admin query - bypasses the filter, shows everyone including soft deleted
[HttpGet("students-admin")]
public async Task<IActionResult> GetStudentsAdmin()
{
    var students = await context.Students
        .IgnoreQueryFilters()
        .AsNoTracking()
        .ToListAsync();

    return Ok(students);
}

// Bulk archive old enrollments
[HttpPost("archive-old-enrollments")]
public async Task<IActionResult> ArchiveOldEnrollments(CancellationToken cancellationToken)
{
    var cutoff = DateTime.UtcNow.AddMonths(-6);

    var updatedCount = await context.Enrollments
        .Where(e => e.EnrolledAt < cutoff && !e.IsArchived)
        .ExecuteUpdateAsync(
            s => s.SetProperty(e => e.IsArchived, true),
            cancellationToken
        );

    return Ok(new { ArchivedCount = updatedCount });
}
}