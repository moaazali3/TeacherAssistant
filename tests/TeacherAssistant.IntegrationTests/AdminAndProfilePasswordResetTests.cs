using System.Net;
using Microsoft.Extensions.DependencyInjection;
using TeacherAssistant.Application.Common.Interfaces;
using TeacherAssistant.Application.Common.Models;
using TeacherAssistant.Application.DTOs.Admin;
using TeacherAssistant.Application.DTOs.Auth;
using TeacherAssistant.Application.DTOs.Students;
using TeacherAssistant.Domain.Entities;
using TeacherAssistant.Domain.Enums;
using TeacherAssistant.Infrastructure.Persistence;

namespace TeacherAssistant.IntegrationTests;

public class AdminAndProfilePasswordResetTests : IAsyncLifetime
{
    private const string Tenant = "academy";
    private readonly ApiFactory _factory = new();
    private HttpClient _client = null!;
    private AuthResponseDto _admin = null!;
    private AuthResponseDto _teacher = null!;
    private AuthResponseDto _student = null!;

    public async Task InitializeAsync()
    {
        await _factory.InitializeDatabaseAsync();
        _client = _factory.CreateClient();

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();
            var adminUser = new User
            {
                Name = "Platform Admin",
                Email = "admin@platform.local",
                Role = UserRole.Admin,
                TenantId = null
            };
            adminUser.PasswordHash = hasher.HashPassword(adminUser, ApiTestHelpers.DefaultPassword);
            db.Users.Add(adminUser);
            await db.SaveChangesAsync();
        }

        var adminLogin = await ApiTestHelpers.LoginAsync(_client, null, "admin@platform.local");
        Assert.Equal(HttpStatusCode.OK, adminLogin.StatusCode);
        _admin = (await ApiTestHelpers.ReadApiResponseAsync<AuthResponseDto>(adminLogin)).Data!;

        _teacher = await ApiTestHelpers.RegisterTeacherAsync(
            _client, Tenant, "teacher@example.com", "Academy");

        var (_, _, joinCode) = await ApiTestHelpers.CreateSubjectWithGroupAsync(
            _client, Tenant, _teacher.Token, "Chemistry", "Sat Group");

        var studentRes = await ApiTestHelpers.RegisterStudentAsync(
            _client, Tenant, "student@example.com", joinCode);
        Assert.Equal(HttpStatusCode.OK, studentRes.StatusCode);
        _student = (await ApiTestHelpers.ReadApiResponseAsync<AuthResponseDto>(studentRes)).Data!;
    }

    public async Task DisposeAsync()
    {
        _client.Dispose();
        await _factory.DisposeAsync();
    }

    [Fact]
    public async Task Admin_can_view_overview_and_suspend_or_reactivate_tenant_while_non_admins_get_403()
    {
        // Teacher and Student are forbidden from Admin endpoints
        var teacherRes = await _client.SendAsync(ApiTestHelpers.CreateRequest(
            HttpMethod.Get, "/api/v1/admin/overview", Tenant, _teacher.Token));
        Assert.Equal(HttpStatusCode.Forbidden, teacherRes.StatusCode);

        var studentRes = await _client.SendAsync(ApiTestHelpers.CreateRequest(
            HttpMethod.Get, "/api/v1/admin/overview", Tenant, _student.Token));
        Assert.Equal(HttpStatusCode.Forbidden, studentRes.StatusCode);

        // Admin views overview
        var overviewRes = await _client.SendAsync(ApiTestHelpers.CreateRequest(
            HttpMethod.Get, "/api/v1/admin/overview", null, _admin.Token));
        Assert.Equal(HttpStatusCode.OK, overviewRes.StatusCode);
        var overview = (await ApiTestHelpers.ReadApiResponseAsync<AdminOverviewDto>(overviewRes)).Data!;
        Assert.True(overview.TotalTenants >= 1);
        var academyTenant = Assert.Single(overview.Tenants, t => t.Subdomain == Tenant);
        Assert.True(academyTenant.IsActive);

        // Suspend tenant -> public tenant requests return 404
        var suspendRes = await _client.SendAsync(ApiTestHelpers.CreateRequest(
            HttpMethod.Put,
            $"/api/v1/admin/tenants/{academyTenant.Id}/status",
            null,
            _admin.Token,
            new ToggleTenantStatusDto { IsActive = false }));
        Assert.Equal(HttpStatusCode.OK, suspendRes.StatusCode);

        var suspendedCheck = await _client.SendAsync(ApiTestHelpers.CreateRequest(
            HttpMethod.Get, "/api/v1/subjects", Tenant));
        Assert.Equal(HttpStatusCode.NotFound, suspendedCheck.StatusCode);

        // Reactivate tenant -> 200 OK again
        var reactivateRes = await _client.SendAsync(ApiTestHelpers.CreateRequest(
            HttpMethod.Put,
            $"/api/v1/admin/tenants/{academyTenant.Id}/status",
            null,
            _admin.Token,
            new ToggleTenantStatusDto { IsActive = true }));
        Assert.Equal(HttpStatusCode.OK, reactivateRes.StatusCode);

        var activeCheck = await _client.SendAsync(ApiTestHelpers.CreateRequest(
            HttpMethod.Get, "/api/v1/subjects", Tenant));
        Assert.Equal(HttpStatusCode.OK, activeCheck.StatusCode);
    }

    [Fact]
    public async Task Student_password_reset_request_notifies_teacher_and_clears_when_teacher_resets()
    {
        var reqReset = await _client.SendAsync(ApiTestHelpers.CreateRequest(
            HttpMethod.Post,
            "/api/v1/auth/request-password-reset",
            Tenant,
            null,
            new RequestPasswordResetDto { Email = "student@example.com" }));
        Assert.Equal(HttpStatusCode.OK, reqReset.StatusCode);

        var list1Res = await _client.SendAsync(ApiTestHelpers.CreateRequest(
            HttpMethod.Get, "/api/v1/students", Tenant, _teacher.Token));
        Assert.Equal(HttpStatusCode.OK, list1Res.StatusCode);
        var list1 = (await ApiTestHelpers.ReadApiResponseAsync<PagedResult<StudentSummaryDto>>(list1Res)).Data!.Items;
        var studentRow1 = Assert.Single(list1, s => s.StudentId == _student.UserId);
        Assert.NotNull(studentRow1.PasswordResetRequestedAt);

        // Teacher resets the student's password
        var resetRes = await _client.SendAsync(ApiTestHelpers.CreateRequest(
            HttpMethod.Post,
            $"/api/v1/students/{_student.UserId}/reset-password",
            Tenant,
            _teacher.Token,
            new ResetStudentPasswordDto { NewPassword = "NewStrong@123" }));
        Assert.Equal(HttpStatusCode.OK, resetRes.StatusCode);

        // Flag clears automatically
        var list2Res = await _client.SendAsync(ApiTestHelpers.CreateRequest(
            HttpMethod.Get, "/api/v1/students", Tenant, _teacher.Token));
        var list2 = (await ApiTestHelpers.ReadApiResponseAsync<PagedResult<StudentSummaryDto>>(list2Res)).Data!.Items;
        var studentRow2 = Assert.Single(list2, s => s.StudentId == _student.UserId);
        Assert.Null(studentRow2.PasswordResetRequestedAt);

        // Student logs in with the new password
        var newLogin = await ApiTestHelpers.LoginAsync(_client, Tenant, "student@example.com", "NewStrong@123");
        Assert.Equal(HttpStatusCode.OK, newLogin.StatusCode);
    }

    [Fact]
    public async Task Authenticated_user_can_read_update_profile_and_change_password()
    {
        var meRes = await _client.SendAsync(ApiTestHelpers.CreateRequest(
            HttpMethod.Get, "/api/v1/auth/me", Tenant, _student.Token));
        Assert.Equal(HttpStatusCode.OK, meRes.StatusCode);
        var me = (await ApiTestHelpers.ReadApiResponseAsync<UserProfileDto>(meRes)).Data!;
        Assert.Equal("student@example.com", me.Email);

        var updateRes = await _client.SendAsync(ApiTestHelpers.CreateRequest(
            HttpMethod.Put,
            "/api/v1/auth/me",
            Tenant,
            _student.Token,
            new UpdateProfileDto
            {
                Name = "Updated Student Name",
                PhoneNumber = "01099887766",
                ParentPhoneNumber = "01199887766",
                DateOfBirth = new DateOnly(2007, 4, 10),
                Gender = Gender.Male
            }));
        Assert.Equal(HttpStatusCode.OK, updateRes.StatusCode);
        var updated = (await ApiTestHelpers.ReadApiResponseAsync<UserProfileDto>(updateRes)).Data!;
        Assert.Equal("Updated Student Name", updated.Name);
        Assert.Equal("01099887766", updated.PhoneNumber);

        var changePwRes = await _client.SendAsync(ApiTestHelpers.CreateRequest(
            HttpMethod.Post,
            "/api/v1/auth/change-password",
            Tenant,
            _student.Token,
            new ChangePasswordDto
            {
                CurrentPassword = ApiTestHelpers.DefaultPassword,
                NewPassword = "Changed@Pass99"
            }));
        Assert.Equal(HttpStatusCode.OK, changePwRes.StatusCode);

        var oldLogin = await ApiTestHelpers.LoginAsync(_client, Tenant, "student@example.com", ApiTestHelpers.DefaultPassword);
        Assert.Equal(HttpStatusCode.Unauthorized, oldLogin.StatusCode);

        var newLogin = await ApiTestHelpers.LoginAsync(_client, Tenant, "student@example.com", "Changed@Pass99");
        Assert.Equal(HttpStatusCode.OK, newLogin.StatusCode);
    }
}
