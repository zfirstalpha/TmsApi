using Microsoft.Extensions.DependencyInjection;

public class EnrollmentWorker
{
    private readonly IServiceScopeFactory _scopeFactory;

    //i inject the factory (which is safely a Singleton) instead of the service directly
    public EnrollmentWorker(IServiceScopeFactory scopeFactory)
    {
        _scopeFactory = scopeFactory;
    }

    public void ProcessBatch()
    {
        // 1. Open the "airlock" (a temporary scope for this specific run)
        using var scope = _scopeFactory.CreateScope();
        
        // 2. Safely pull the Scoped service from this temporary scope
        var enrollmentService = scope.ServiceProvider.GetRequiredService<IEnrollmentService>();
        
        // 3. Do the work!
        var enrollments = enrollmentService.GetAllAsync().Result;
        
      
    }
}