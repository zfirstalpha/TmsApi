// using Microsoft.AspNetCore.Mvc;
// using TmsApi.DTOs; // adjust to TmsApi.Application.DTOs if needed
// using TmsApi.Services; // adjust to TmsApi.Application.Interfaces if needed
// using TmsApi.Application.Interfaces;

// namespace TmsApi.Api.Controllers.V1;

// [ApiController]
// [Route("api/courses")] // or versioned path depending on your routing setup
// public class CoursesController(
//     ICourseService courseService, 
//     ICachedCourseService cachedCourseService,
//     LinkGenerator linkGenerator) : ControllerBase
// {
//     [HttpPost]
//     public async Task<IActionResult> CreateCourse(CreateCourseRequest request, CancellationToken ct)
//     {
//         if (await courseService.CodeExistsAsync(request.Code, ct))
//         {
//             return Conflict(new ProblemDetails { Title = "Course code already exists" });
//         }

//         var result = await courseService.CreateAsync(request, ct);

//         // Clear the cache so that the new course is visible instantly on next read
//         await cachedCourseService.InvalidateCourseCacheAsync(ct);

//         return CreatedAtAction(nameof(GetCourseById), new { id = result.Id }, result);
//     }

//     [HttpDelete("{code}")]
//     public async Task<IActionResult> Delete(string code, CancellationToken ct)
//     {
//         var deleted = await courseService.DeleteAsync(code);
//         if (!deleted) return NotFound();

//         // Clear the cache so that the deleted course disappears instantly on next read
//         await cachedCourseService.InvalidateCourseCacheAsync(ct);

//         return NoContent();
//     }

//     // Keep your legacy GetCourseById helper method below unchanged...
//     [HttpGet("{id:int}", Name = nameof(GetCourseById))]
//     public async Task<IActionResult> GetCourseById(int id, CancellationToken ct)
//     {
//         var course = await courseService.GetByIdAsync(id, ct);
//         return course != null ? Ok(course) : NotFound();
//     }
// }