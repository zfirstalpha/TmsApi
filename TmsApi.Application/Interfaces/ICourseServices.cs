using System.Threading;
using System.Threading.Tasks;
using TmsApi.Application.DTOs;
using System.Collections.Generic;
using TmsApi.Domain.Entities;
namespace TmsApi.Application.Interfaces;
public interface ICourseService
{
      Task<CourseResponseDto> CreateAsync(CreateCourseRequest course, CancellationToken ct);
   Task<PagedResponse<CourseResponseDto>> GetCoursesAsync(
        PagedRequest request,
        CancellationToken ct
    );
    Task<bool> DeleteAsync(string code);
   
     Task<CourseResponseDto?> GetByIdAsync(int id, CancellationToken ct);
     Task<Course?> GetByCodeAsync(string code, CancellationToken ct);
         Task<bool> CodeExistsAsync(string code, CancellationToken ct);
         Task<List<Course>> GetAllAsync(CancellationToken ct);
          // Fetches the raw domain entity for resource-based authorization checks
    Task<Course?> GetEntityByIdAsync(int id, CancellationToken ct);

    // Updates the course entity in PostgreSQL and returns the updated DTO
    Task<CourseResponseDto?> UpdateAsync(int id, UpdateCourseRequest request, CancellationToken ct);
    Task<IReadOnlyList<TopCourseSummaryRecord>> GetTopCoursesByEnrollmentAsync(int topCount);

    Task<bool> DeletebyidAsync(int id, CancellationToken ct);
}