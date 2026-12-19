using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using DevFlow.Application.Common;
using DevFlow.Application.DTOs.Projects;
using DevFlow.Application.DTOs.Tasks;
using DevFlow.Domain.Enums;
using DevFlow.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;

namespace DevFlow.Tests.Integration;

public class DevFlowApiFactory : WebApplicationFactory<Program>
{
    private readonly string _dbName = $"DevFlowIntegration_{Guid.NewGuid()}";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureServices(services =>
        {
            var descriptors = services
                .Where(d => d.ServiceType == typeof(DbContextOptions<DevFlowDbContext>) ||
                            d.ServiceType == typeof(IDbContextOptionsConfiguration<DevFlowDbContext>))
                .ToList();

            foreach (var descriptor in descriptors)
            {
                services.Remove(descriptor);
            }

            services.AddDbContext<DevFlowDbContext>(options =>
                options.UseInMemoryDatabase(_dbName));
        });
    }
}

public class ApiEndpointsTests : IClassFixture<DevFlowApiFactory>
{
    private readonly HttpClient _client;
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    public ApiEndpointsTests(DevFlowApiFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task GetRoot_ReturnsFrontendIndexHtml()
    {
        var response = await _client.GetAsync("/");
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("DevFlow", html);
    }

    [Fact]
    public async Task TasksCrudLifecycle_WorksEndToEnd()
    {
        // Create
        var createRes = await _client.PostAsJsonAsync("/api/tasks", new CreateWorkTaskRequest
        {
            Title = "Integration Test Task",
            Description = "Verify full CRUD",
            Status = WorkTaskStatus.Todo,
            Priority = TaskPriority.High,
            Category = "QA",
            Assignee = "Alex Morgan"
        });
        Assert.Equal(HttpStatusCode.Created, createRes.StatusCode);

        var created = await createRes.Content.ReadFromJsonAsync<WorkTaskDto>(JsonOptions);
        Assert.NotNull(created);
        Assert.Equal("Integration Test Task", created!.Title);

        // Get All with search
        var listRes = await _client.GetAsync("/api/tasks?search=Integration");
        Assert.Equal(HttpStatusCode.OK, listRes.StatusCode);
        var paged = await listRes.Content.ReadFromJsonAsync<PagedResult<WorkTaskDto>>(JsonOptions);
        Assert.NotNull(paged);
        Assert.Contains(paged!.Items, t => t.Id == created.Id);

        // Update
        var updateRes = await _client.PutAsJsonAsync($"/api/tasks/{created.Id}", new UpdateWorkTaskRequest
        {
            Title = "Integration Test Task Updated",
            Status = WorkTaskStatus.InProgress,
            Priority = TaskPriority.Critical,
            Category = "QA"
        });
        Assert.Equal(HttpStatusCode.OK, updateRes.StatusCode);

        // Patch Status
        var patchRes = await _client.PatchAsJsonAsync(
            $"/api/tasks/{created.Id}/status",
            new UpdateTaskStatusRequest { Status = WorkTaskStatus.Completed });
        Assert.Equal(HttpStatusCode.OK, patchRes.StatusCode);
        var patched = await patchRes.Content.ReadFromJsonAsync<WorkTaskDto>(JsonOptions);
        Assert.Equal(WorkTaskStatus.Completed, patched!.Status);
        Assert.NotNull(patched.CompletedAt);

        // Summary
        var summaryRes = await _client.GetAsync("/api/tasks/summary");
        Assert.Equal(HttpStatusCode.OK, summaryRes.StatusCode);
        var summary = await summaryRes.Content.ReadFromJsonAsync<TaskSummaryDto>(JsonOptions);
        Assert.True(summary!.CompletedCount >= 1);

        // Delete
        var deleteRes = await _client.DeleteAsync($"/api/tasks/{created.Id}");
        Assert.Equal(HttpStatusCode.NoContent, deleteRes.StatusCode);
    }

    [Fact]
    public async Task ProjectsCrud_DuplicateNameReturns409Conflict()
    {
        var name = $"Project-{Guid.NewGuid():N}"[..18];
        var first = await _client.PostAsJsonAsync("/api/projects", new CreateProjectRequest
        {
            Name = name,
            ColorHex = "#4F46E5"
        });
        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        var created = await first.Content.ReadFromJsonAsync<ProjectDto>(JsonOptions);

        var duplicate = await _client.PostAsJsonAsync("/api/projects", new CreateProjectRequest
        {
            Name = name,
            ColorHex = "#4F46E5"
        });
        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);

        var del = await _client.DeleteAsync($"/api/projects/{created!.Id}");
        Assert.Equal(HttpStatusCode.NoContent, del.StatusCode);
    }

    [Fact]
    public async Task GetTaskById_MissingId_Returns404ProblemDetailsWithTraceId()
    {
        var response = await _client.GetAsync($"/api/tasks/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>(JsonOptions);
        Assert.NotNull(problem);
        Assert.Equal(404, problem!.Status);
        Assert.True(problem.Extensions.ContainsKey("traceId"));
    }

    [Fact]
    public async Task CreateTask_InvalidPayload_Returns400BadRequest()
    {
        var response = await _client.PostAsJsonAsync("/api/tasks", new CreateWorkTaskRequest
        {
            Title = "A", // too short (min length 2)
            Category = "QA"
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
