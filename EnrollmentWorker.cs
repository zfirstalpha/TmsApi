public class EnrollmentWorker
{
    // 1. Declare the field
    private readonly IEnrollmentService _enrollmentService;

    // 2. Inject it directly into the constructor (This is the bug!)
    public EnrollmentWorker(IEnrollmentService enrollmentService)
    {
        _enrollmentService = enrollmentService;
    }

    public void ProcessBatch()
    {
        // 3. Try to use it
        var enrollments = _enrollmentService.GetAllAsync().Result;
    }
}