using System.Collections.Generic;
using System.Linq;
using Microsoft.Extensions.Logging;
using Microsoft.EntityFrameworkCore; // For ToListAsync, FirstOrDefaultAsync, Include, AnyAsync, etc.
using TmsApi.Domain.Entities;
using TmsApi.Application.DTOs;
using TmsApi.Application.Interfaces;
using TmsApi.Infrastructure.Persistence;
using Microsoft.AspNetCore.Http;
namespace TmsApi.Infrastructure.Services;

public class CourseService(ILogger<CourseService> logger, TmsDbContext context, ICurrentUserService currentUser) : ICourseService
{
    private readonly ILogger<CourseService> _logger = logger;
    private readonly TmsDbContext _context = context;
    private readonly ICurrentUserService _currentUser=currentUser;

    public async Task<CourseResponseDto> CreateAsync(
        CreateCourseRequest request,
        CancellationToken ct
    )
    {
         var course = new Course
        {
            Code = request.Code,
            Title = request.Title,
            Capacity = request.Capacity,
            InstructorId= _currentUser.UserId
        };
        _context.Courses.Add(course);
        await _context.SaveChangesAsync(ct);

     _logger.LogInformation("Course {Code} created by User {UserId}", course.Code, _currentUser.UserId);

        // Re-query to get the full DTO shape
        return (await GetByIdAsync(course.Id, ct))!;
    }

public async Task<CourseResponseDto?> GetByIdAsync(int id, CancellationToken ct)
    {
         return await _context
            .Courses.AsNoTracking()
            .Where(c => c.Id == id)
            .Select(c => new CourseResponseDto(
                c.Id,
                c.Code,
                c.Title,
                c.Capacity,
                c.Enrollments.Count
            ))
            .FirstOrDefaultAsync(ct);
    }
   

    public async Task<bool> DeleteAsync(string code)
    {
        // Find the course entity first
        var courseToDelete = await _context.Courses.FirstOrDefaultAsync(c => c.Code == code);

        if (courseToDelete == null)
        {
            _logger.LogWarning("Delete failed: course {CourseCode} not found.", code);
            return false;
        }

        if (!_currentUser.IsAdmin && courseToDelete.InstructorId != _currentUser.UserId)
        {
            _logger.LogWarning(
                "Delete forbidden: User {UserId} attempted to delete Course {Code} owned by {OwnerId}",
                _currentUser.UserId, courseToDelete.Code, courseToDelete.InstructorId);
            
            throw new System.UnauthorizedAccessException("You are not authorized to delete this course.");
        }

        // Check for existing enrollments for this course using the DbContext
        var hasEnrollment = await _context.Enrollments.AnyAsync(e =>
            e.CourseId == courseToDelete.Id
        );

        if (hasEnrollment)
        {
            _logger.LogWarning(
                "Cannot delete course {CourseCode}: active enrollments exist.",
                code
            );
            return false;
        }

        // Check for existing assessments for this course using the DbContext
        var hasAssessments = await _context.Assessments.AnyAsync(a =>
            a.CourseId == courseToDelete.Id
        );

        if (hasAssessments)
        {
            _logger.LogWarning(
                "Cannot delete course {CourseCode}: existing assessments are tied to it.",
                code
            );
            return false;
        }

        // Check for existing certificates for this course using the DbContext
        var hasCertificates = await _context.Certificates.AnyAsync(cert =>
            cert.CourseId == courseToDelete.Id
        );

        if (hasCertificates)
        {
            _logger.LogWarning(
                "Cannot delete course {CourseCode}: existing certificates are tied to it.",
                code
            );
            return false;
        }

        _context.Courses.Remove(courseToDelete); // Stage for deletion
        await _context.SaveChangesAsync(); // Commit deletion to the database

        _logger.LogInformation("Deleted course {CourseCode}", code);
        return true;
    }

    public async Task<IReadOnlyList<TopCourseSummaryRecord>> GetTopCoursesByEnrollmentAsync(
        int topCount
    )
    {
        if (topCount < 1)
            topCount = 5;
        var topCourses = await _context
            .Courses.Include(c => c.Enrollments)
            .OrderByDescending(x => x.Enrollments.Count)
            .Select(c => new TopCourseSummaryRecord(
                CourseCode: c.Code,
                CourseTitle: c.Title,
                EnrollmentCount: c.Enrollments.Count
            ))
            //.OrderByDescending(x => x.EnrollmentCount)
            .Take(topCount)
            .ToListAsync();

        return topCourses.AsReadOnly();
    } 
    public async Task<PagedResponse<CourseResponseDto>> GetCoursesAsync(
        PagedRequest request,
        CancellationToken ct
    )
    {
        // TODO 1: Start with NoTracking
        var query = _context.Courses.AsNoTracking();

        // TODO 2: Search (Case-insensitive)
        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            string search = $"%{request.Search}%";
            query = query.Where(c =>
                EF.Functions.ILike(c.Title, search) || EF.Functions.ILike(c.Code, search)
            );
        }

        // TODO 3: Count BEFORE paging
        var totalCount = await query.CountAsync(ct);
        var sortBy = string.IsNullOrWhiteSpace(request.OrderBy) ? "Title" : request.OrderBy;
        // TODO 4: Sorting (Whitelisted to prevent SQL injection)
        query = sortBy switch
        {
            "Code" => request.Descending
                ? query.OrderByDescending(c => c.Code)
                : query.OrderBy(c => c.Code),
            "Capacity" => request.Descending
                ? query.OrderByDescending(c => c.Capacity)
                : query.OrderBy(c => c.Capacity),
             "Title" or _ => request.Descending
                ? query.OrderByDescending(c => c.Title)
                : query.OrderBy(c => c.Title),
        };

        // TODO 5: Paging & Projection
        var items = await query
            .Skip((request.Page - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(c => new CourseResponseDto(
                c.Id,
                c.Code,
                c.Title,
                c.Capacity,
                c.Enrollments.Count
            ))
            .ToListAsync(ct);

        // TODO 6: Return the paged envelope
        return new PagedResponse<CourseResponseDto>
        {
            Items = items,
            TotalCount = totalCount,
            Page = request.Page,
            PageSize = request.PageSize,
        };
    }
    public async Task<bool> CodeExistsAsync(string code, CancellationToken ct) =>
        await _context.Courses.AsNoTracking().AnyAsync(c => c.Code == code, ct);

        
//get course by code 
        public async Task<Course?> GetByCodeAsync(string code, CancellationToken ct)
{
    return await _context.Courses
        .Include(c => c.Enrollments)
        .FirstOrDefaultAsync(c => c.Code == code, ct);
}
public async Task<List<Course>> GetAllAsync(CancellationToken ct)
{
    return await _context.Courses
        .Include(c => c.Enrollments)
        .AsNoTracking()
        .ToListAsync(ct);
}

public async Task<Course?> GetEntityByIdAsync(int id, CancellationToken ct)
    {
        return await _context.Courses.FirstOrDefaultAsync(c => c.Id == id, ct);
    }

 public async Task<CourseResponseDto?> UpdateAsync(int id, UpdateCourseRequest request, CancellationToken ct)
    {
        var course = await _context.Courses
            .Include(c => c.Enrollments)
            .FirstOrDefaultAsync(c => c.Id == id, ct);

        if (course == null)
            return null;

             if (!_currentUser.IsAdmin && course.InstructorId != _currentUser.UserId)
        {
            throw new System.UnauthorizedAccessException("You are not authorized to edit this course.");
        }

        // Update properties
        course.Title = request.Title;
        course.Capacity = request.Capacity;
        if (request.InstructorId != null)
        {
            course.InstructorId = request.InstructorId;
        }

        // Save changes to PostgreSQL
        await _context.SaveChangesAsync(ct);

        _logger.LogInformation("Updated Course ID {CourseId} title to '{Title}'", id, course.Title);

        return new CourseResponseDto(
            course.Id,
            course.Code,
            course.Title,
            course.Capacity,
            course.Enrollments.Count
        );
    }


 //deletre course by id    

    public async Task<bool> DeletebyidAsync(int id, CancellationToken ct)
    {
        var courseToDelete = await _context.Courses
            .Include(c => c.Enrollments)
            .FirstOrDefaultAsync(c => c.Id == id, ct);

        if (courseToDelete == null)
        {
            _logger.LogWarning("Delete failed: Course ID {Id} not found.", id);
            return false;
        }

        // Ownership Check: Admins can delete anything; Instructors can only delete their own courses
        if (!_currentUser.IsAdmin && courseToDelete.InstructorId != _currentUser.UserId)
        {
            _logger.LogWarning(
                "Delete forbidden: User {UserId} attempted to delete Course {Code} owned by {OwnerId}",
                _currentUser.UserId, courseToDelete.Code, courseToDelete.InstructorId);
            
            throw new System.UnauthorizedAccessException("You are not authorized to delete this course.");
        }

        // Active Enrollments Check
        if (courseToDelete.Enrollments.Any())
        {
            _logger.LogWarning("Cannot delete course {Code}: active enrollments exist.", courseToDelete.Code);
            return false; // Triggers 409 Conflict in controller
        }

        _context.Courses.Remove(courseToDelete);
        await _context.SaveChangesAsync(ct);

        _logger.LogInformation("Deleted course {Code} by User {UserId}", courseToDelete.Code, _currentUser.UserId);
        return true;
    }

   

}