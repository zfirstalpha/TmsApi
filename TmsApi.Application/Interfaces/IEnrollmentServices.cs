using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using TmsApi.Application.DTOs;
using System.Collections.Generic;
using TmsApi.Domain.Entities;

namespace TmsApi.Application.Interfaces;
public interface IEnrollmentService
{
    Task<EnrollmentResponseDto> CreateAsync(
        int courseId,
        EnrollStudentRequest request,
        CancellationToken ct
    );
    Task<EnrollmentResponseDto?> GetByIdAsync(int courseId, int id, CancellationToken ct);
        Task<PagedResponse<EnrollmentResponseDto>> GetByCourseAsync(
        int courseId,
        PagedRequest request,
        CancellationToken ct
    );
    Task<bool> DeleteAsync(int id);
    Task<bool> ExistsAsync(int studentId, string courseCode, CancellationToken ct);
    Task<bool> EnrollmentExistsAsync(int studentId, int courseId, CancellationToken ct);
Task AddAsync(Enrollment enrollment, CancellationToken ct);

Task<IEnumerable<Enrollment>> GetByStudentIdAsync(int studentId, CancellationToken ct);

Task<IEnumerable<EnrollmentQueueResponseDto>> GetEnrollmentQueueAsync(CancellationToken ct);
    Task<bool> ApproveEnrollmentAsync(int id, CancellationToken ct);
    Task<bool> RejectEnrollmentAsync(int id, CancellationToken ct);
}