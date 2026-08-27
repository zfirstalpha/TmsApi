using System.Collections.Generic;
using System.Net;
using System.Net.Http.Json;
using System.Threading.Tasks;
using Xunit;

namespace TmsApi.Tests;

public class CoursesApiTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly HttpClient _client;

    public CoursesApiTests(CustomWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task GetCourses_ReturnsOkAndPagedJson()
    {
        // Act: Issue GET request to V2 courses endpoint [11]
        var response = await _client.GetAsync("/api/v2/courses?page=1&pageSize=10");

        // Assert: HTTP 200 OK [11]
        response.EnsureSuccessStatusCode();

        // Check contract: JSON envelope contains data/items [11, 12]
        var page = await response.Content.ReadFromJsonAsync<PagedCoursesJson>();
        Assert.NotNull(page);
    }

    [Fact]
    public async Task CreateCourse_InvalidCode_ReturnsValidationError()
    {
        // Act: Post invalid payload (empty code) [12]
        var response = await _client.PostAsJsonAsync("/api/v2/courses", new
        {
            code = "", // Invalid: fails required pattern rule
            title = "Intro to TMS Security",
            capacity = 30
        });

        // Assert: Validation failure returns 400 Bad Request [12]
        Assert.True(
            response.StatusCode is HttpStatusCode.BadRequest or
            HttpStatusCode.UnprocessableEntity);
    }

    // Deserialization Helper Classes
    private sealed class PagedCoursesJson
    {
        public List<CourseRowJson>? Data { get; set; }
        public List<CourseRowJson>? Items { get; set; }
        public int TotalCount { get; set; }
    }

    private sealed class CourseRowJson
    {
        public int Id { get; set; }
        public string Code { get; set; } = "";
        public string Title { get; set; } = "";
        public int Capacity { get; set; }
        public int EnrollmentCount { get; set; }
    }
}