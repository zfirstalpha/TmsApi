using Microsoft.AspNetCore.Mvc;
using TmsApi.Domain.Entities;
using TmsApi.Application.DTOs;
using TmsApi.Application.Interfaces;
using TmsApi.Infrastructure.Persistence;
using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using TmsApi.Api.Authorization;
namespace TmsApi.Api.Controllers.V1;

[ApiController]
[Route("api/v{version:apiVersion}/courses")]
[ApiVersion("1.0")]
[Tags("Courses")]
[Produces("application/json")]
[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
public class CoursesController(ICourseService _courseService, LinkGenerator linkGenerator,IAuthorizationService authorizationService,ICachedCourseService cachedCourseService)
    : ControllerBase
{
   [HttpPost]
   [Authorize(Roles = "Instructor,Admin")] // Only Instructors and Admins can access
    [ProducesResponseType(typeof(CourseResponseDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [EndpointSummary("Create a new course")]
    [EndpointDescription(
        "Creates a course with a unique code. Returns409 if the course code already exists."
    )]
    public async Task<IActionResult> CreateCourse(CreateCourseRequest request, CancellationToken ct)
    {
        // Check business rule BEFORE trying to save
        if (await _courseService.CodeExistsAsync(request.Code, ct))
        {
            return Conflict(
                new ProblemDetails
                {
                    Title = "Course code already exists",
                    Detail = $"A course with code '{request.Code}' is already registered.",
                    Status = StatusCodes.Status409Conflict,
                }
            );
        }
        // TODO 4: Call CreateAsync and return CreatedAtAction
        var result = await _courseService.CreateAsync(request, ct);

        if (result == null)
        {
            return BadRequest("Course creation failed. something went wrong.");
        }
        // This pattern is required for the 'Location' header in the response
        return CreatedAtAction(nameof(GetCourseById), new { id = result.Id }, result);
    }

    // GET /api/courses
    [HttpGet]
    // [Authorize(Roles = "Instructor,Admin")]
     [ProducesResponseType(typeof(PagedResponse<CourseResponseDto>), StatusCodes.Status200OK)]
    [EndpointSummary("List courses with pagination")]
    [EndpointDescription(
        "Returns a paginated, optionally filtered list of TMS courses. PageSize is capped at 50."
    )]
    public async Task<IActionResult> GetCourses(
        [FromQuery] PagedRequest request,
        CancellationToken ct
    )
    {
         var result = await _courseService.GetCoursesAsync(request, ct);
        return Ok(result);
    }

  //GET /api/courses/id
[HttpGet("{id:int}", Name = nameof(GetCourseById))]
[AllowAnonymous]
[ProducesResponseType(typeof(CourseDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [EndpointSummary("Get course by ID")]
    [EndpointDescription(
        "Returns course details with HATEOAS links. Return 404 if the course does not exist."
    )]
    public async Task<IActionResult> GetCourseById(int id, CancellationToken ct)
    {
        // TODO 3: Call service and return Ok or NotFound
        var course = await _courseService.GetByIdAsync(id, ct);
        if (course == null)
            return NotFound();

        var links = new List<LinkDto>
        {
            //'self' link that points back to this exact method
            new(
                linkGenerator.GetPathByName(
                    HttpContext,
                     nameof(GetCourseById),
                      new { id }),
                      "self",
                      "GET"
            ),
            //link for actions (updat/delete)
            new(
                linkGenerator.GetPathByName(HttpContext, nameof(GetCourseById), new { id }),
                "delete",
                "DELETE"
            ),
            new(
                linkGenerator.GetPathByName(HttpContext, nameof(GetCourseById), new { id }),
                "update",
                "PATCH"
            ),
            //link to the list of enrollments using the name of the method in enrollment controller
            new(
                linkGenerator.GetPathByName(
                    HttpContext,
                    "ListCourseEnrollments",
                    new { courseId = id }
                ),
                "enrollments",
                "GET"
            ),
        };
        //only show enrollment link if the capacity is not full
        if (course.EnrollmentCount < course.Capacity)
        {
            links.Add(
                new(
                    linkGenerator.GetPathByName(
                        HttpContext,
                        "ListCourseEnrollments",
                        new { courseId = id }
                    ),
                    "enroll",
                    "POST"
                )
            );
        }

        var detailDto = new CourseDetailDto
        {
            Id = course.Id,
            Code = course.Code,
            Title = course.Title,
            Capacity = course.Capacity,
            EnrollmentCount = course.EnrollmentCount,
            Links = links,
        };

        return Ok(detailDto);

    }
    

     // // POST /api/courses
    // [HttpPost]
    // public async Task<IActionResult> Create([FromBody] CreateCourseRequest request)
    // {
    //     try
    //     {
    //         var record = await _courseService.CreateAsync(
    //             request.Code,
    //             request.Title,
    //             request.Capacity
    //         );
    //         // Returns 201 Created with Location header and the created CourseRecord DTO
    //         return CreatedAtAction(nameof(GetByCode), new { code = record.Code }, record);
    //     }
    //     catch (ArgumentException ex)
    //     {
    //         // Catch specific validation exceptions for better error messages
    //         return BadRequest(new { Message = ex.Message });
    //     }
    // }


// DELETE /api/courses/{code}
    [HttpDelete("{code}")]
    [Authorize(Roles = "Instructor,Admin")] // Only Instructors and Admins can access
    [ProducesResponseType(typeof(EnrollmentResponseDto), StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [EndpointSummary("Delete course by course code")]
    public async Task<IActionResult> Delete(string code)
    {
        var deleted = await _courseService.DeleteAsync(code);
        return deleted ? NoContent() : NotFound(); // Returns 204 No Content or 404 Not Found
    }

    // GET /api/courses/top-by-enrollment
    [HttpGet("top-by-enrollment")]
    [AllowAnonymous]
     [ProducesResponseType(typeof(EnrollmentResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [EndpointSummary("Get top courses by enrollment.")]
    public async Task<IActionResult> GetTopCoursesByEnrollment([FromQuery] int topCount = 5)
    {
        var topCourses = await _courseService.GetTopCoursesByEnrollmentAsync(topCount);
        return Ok(topCourses);
    }
 // PUT /api/courses/{id}
    [HttpPut("{id:int}")]
    [Authorize(Roles = "Instructor,Admin")]
    [ProducesResponseType(typeof(CourseResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [EndpointSummary("Update a course by ID")]
    public async Task<IActionResult> UpdateCourse(
        int id, 
        [FromBody] UpdateCourseRequest request, 
        CancellationToken ct)
    {
        // 1. Fetch domain entity for resource-based authorization check
        var courseEntity = await _courseService.GetEntityByIdAsync(id, ct);
        if (courseEntity == null)
        {
            return NotFound(new ProblemDetails { Detail = $"Course with ID {id} was not found." });
        }

        // 2. Enforce resource ownership policy (CourseInstructorHandler)
        var authResult = await authorizationService.AuthorizeAsync(User, courseEntity, "CanEditCourse");
        if (!authResult.Succeeded)
        {
            return Forbid(); // Returns 403 Forbidden if instructor does not own the course
        }

        // 3. Execute the database update
        var updatedCourse = await _courseService.UpdateAsync(id, request, ct);
        if (updatedCourse == null)
        {
            return NotFound();
        }

        // 4. Invalidate HybridCache so frontend Angular clients fetch fresh data immediately
        await cachedCourseService.InvalidateCourseCacheAsync(ct);

        return Ok(updatedCourse);
    }

// DELETE 
    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Instructor,Admin")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> DeleteCourseById(int id, CancellationToken ct)
    {
        try
        {
            var deleted = await _courseService.DeletebyidAsync(id, ct);
            if (!deleted)
            {
                return Conflict(new ProblemDetails 
                { 
                    Title = "Cannot delete course", 
                    Detail = "Cannot delete course: active student enrollments exist." 
                });
            }

            await cachedCourseService.InvalidateCourseCacheAsync(ct);
            return NoContent();
        }
        catch (System.UnauthorizedAccessException ex)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new ProblemDetails { Detail = ex.Message });
        }
    }

}



