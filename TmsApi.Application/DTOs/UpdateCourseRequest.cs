namespace TmsApi.Application.DTOs;

public record UpdateCourseRequest(
    string Title, 
    int Capacity, 
    string? InstructorId = null
);