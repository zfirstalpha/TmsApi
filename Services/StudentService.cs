using Microsoft.EntityFrameworkCore;
using TmsApi.Data;
using TmsApi.Entities;

public record StudentRecord(
    int Id,
    string RegistrationNumber,
    string Name,
    decimal GPA,
    bool IsActive);

public interface IStudentService
{
    Task<StudentRecord> RegisterAsync(string name, int age, decimal GPA);
    Task<StudentRecord?> GetByIdAsync(int id);
    Task<IReadOnlyList<StudentRecord>> GetAllAsync();
    Task<bool> DeleteAsync(int id);
}

public class StudentService : IStudentService
{
    public static readonly Dictionary<string, StudentRecord> _store = new();
    private readonly TmsDbContext _context;
    private readonly ILogger<StudentService> _logger;

    public StudentService(
        TmsDbContext context,
        ILogger<StudentService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<StudentRecord> RegisterAsync(string name, int age, decimal GPA)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Student name is required.");

        var student = new Student
        {
            RegistrationNumber = Guid.NewGuid().ToString("N")[..8],
            Name = name,
            GPA = GPA,
            IsActive = true
        };

        _context.Students.Add(student);

        await _context.SaveChangesAsync();

        _logger.LogInformation(
            "Registered {Name} with Registration Number {RegistrationNumber}",
            student.Name,
            student.RegistrationNumber);

        return new StudentRecord(
            student.Id,
            student.RegistrationNumber,
            student.Name,
            student.GPA,
            student.IsActive);
    }

    public async Task<StudentRecord?> GetByIdAsync(int id)
    {
        var student = await _context.Students
            .FirstOrDefaultAsync(s => s.Id == id);

        if (student == null)
        {
            _logger.LogWarning("Student with ID {Id} not found", id);
            return null;
        }

        return new StudentRecord(
            student.Id,
            student.RegistrationNumber,
            student.Name,
            student.GPA,
            student.IsActive);
    }

    public async Task<IReadOnlyList<StudentRecord>> GetAllAsync()
    {
        return await _context.Students
            .Select(s => new StudentRecord(
                s.Id,
                s.RegistrationNumber,
                s.Name,
                s.GPA,
                s.IsActive))
            .ToListAsync();
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var student = await _context.Students
            .FirstOrDefaultAsync(s => s.Id == id);

        if (student == null)
        {
            _logger.LogWarning(
                "Delete failed. Student with ID {Id} not found.",
                id);

            return false;
        }

        _context.Students.Remove(student);

        await _context.SaveChangesAsync();

        _logger.LogInformation(
            "Deleted student {Id}",
            id);

        return true;
    }
}