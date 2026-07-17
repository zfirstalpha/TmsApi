using System.ComponentModel.DataAnnotations;

namespace TmsApi.DTOs;

public record UpdateStudentRequest
{
    [Required]
    [MaxLength(100)]
    public required string Name { get; init; }

    [Range(0.0, 4.0, ErrorMessage = "GPA must be between 0.0 and 4.0.")]
    public decimal GPA { get; init; }

    [Required]
    public required uint Version { get; init; }
}