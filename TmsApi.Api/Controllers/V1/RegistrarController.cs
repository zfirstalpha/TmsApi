using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TmsApi.Domain.Entities;
using TmsApi.Application.DTOs;
using TmsApi.Application.Interfaces;
using TmsApi.Infrastructure.Persistence;
using Asp.Versioning;
namespace TmsApi.Api.Controllers;
[ApiController]
[Route("api/v{version:apiVersion}registrar")]
[ApiVersion("1.0")]
public class RegistrarController(TmsDbContext context) : ControllerBase
{
    // Query 1: How many active students have GPA >= 3.0?
    [HttpGet("active-count")]
    public async Task<IActionResult> ActiveHighGpaCount()
    {
        var count = await context.Students
            .Where(s => s.IsActive && s.GPA >= 3.0m)
            .CountAsync();
        return Ok(new { ActiveHighGpaCount = count });
    }

    // Query 2: Courses ranked by enrollment count
    [HttpGet("course-enrollments")]
    public async Task<IActionResult> CourseEnrollments()
    {
        var list = await context.Courses
            .Select(c => new
            {
                c.Title,
                EnrollmentCount = c.Enrollments.Count
            })
            .OrderByDescending(x => x.EnrollmentCount)
            .ToListAsync();
        return Ok(list);
    }

    // Query 3: Average GPA per course
    [HttpGet("avg-gpa")]
    public async Task<IActionResult> AverageGpaPerCourse()
    {
        var list = await context.Enrollments
            .GroupBy(e => e.Course.Title)
            .Select(g => new
            {
                Course = g.Key,
                AverageGPA = g.Average(e => e.Student.GPA)
            })
            .ToListAsync();
        return Ok(list);
    }

    // Query 4A: Students with zero enrollments — NOT EXISTS pattern
    [HttpGet("unenrolled-a")]
    public async Task<IActionResult> UnenrolledStudentsA()
    {
        var list = await context.Students
            .Where(s => !s.Enrollments.Any())
            .Select(s => s.Name)
            .ToListAsync();
        return Ok(list);
    }

    // Query 4B: Same thing — LEFT JOIN pattern (EF Core 10)
    [HttpGet("unenrolled-b")]
    public async Task<IActionResult> UnenrolledStudentsB()
    {
        var list = await context.Students
            .LeftJoin(context.Enrollments,
                s => s.Id,
                e => e.StudentId,
                (s, e) => new { s, e })
            .Where(x => x.e == null)
            .Select(x => x.s.Name)
            .ToListAsync();
        return Ok(list);
    }
}