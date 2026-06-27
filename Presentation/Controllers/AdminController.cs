using System.Security.Claims;
using BusinessLogic.DTOs;
using BusinessLogic.Services;
using BusinessLogic.Validation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Presentation.Models;

namespace Presentation.Controllers;

[Authorize(Roles = "Admin")]
public sealed class AdminController : Controller
{
    private readonly IAuthService _authService;
    private readonly ILecturerCourseService _lecturerCourseService;

    public AdminController(
        IAuthService authService,
        ILecturerCourseService lecturerCourseService)
    {
        _authService = authService;
        _lecturerCourseService = lecturerCourseService;
    }

    // ── Dashboard ────────────────────────────────────────────
    [HttpGet]
    public IActionResult Index()
    {
        return View();
    }

    // ── Cấp tài khoản Giảng viên ─────────────────────────────
    [HttpGet]
    public IActionResult CreateLecturer()
    {
        return View(new CreateLecturerViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateLecturer(
        CreateLecturerViewModel viewModel,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return View(viewModel);
        }

        try
        {
            await _authService.CreateLecturerAsync(
                new CreateLecturerDto(
                    viewModel.UserName,
                    viewModel.Email,
                    viewModel.FullName,
                    viewModel.Password,
                    viewModel.ConfirmPassword),
                cancellationToken);

            TempData["SuccessMessage"] = $"Đã tạo tài khoản giảng viên '{viewModel.UserName}' thành công.";
            return RedirectToAction(nameof(CreateLecturer));
        }
        catch (BusinessValidationException ex)
        {
            foreach (ValidationError error in ex.Errors)
            {
                ModelState.AddModelError(error.FieldName, error.ErrorMessage);
            }

            return View(viewModel);
        }
    }

    // ── Phân công môn học ─────────────────────────────────────
    [HttpGet]
    public async Task<IActionResult> AssignCourses(
        int lecturerId,
        CancellationToken cancellationToken)
    {
        LecturerAssignmentSummaryDto summary =
            await _lecturerCourseService.GetAllSubjectsWithAssignmentsAsync(lecturerId, cancellationToken);

        var viewModel = new AssignCoursesViewModel
        {
            LecturerId = summary.LecturerId,
            LecturerFullName = summary.LecturerFullName,
            Subjects = summary.Subjects.Select(s => new CourseAssignmentRow
            {
                SubjectId = s.SubjectId,
                Code = s.Code,
                Name = s.Name,
                IsAssigned = s.AssignedAccessLevel is not null,
                AccessLevel = s.AssignedAccessLevel ?? "Lecturer"
            }).ToList()
        };

        return View(viewModel);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AssignCourses(
        AssignCoursesViewModel viewModel,
        CancellationToken cancellationToken)
    {
        var newAssignments = viewModel.Subjects
            .Where(row => row.IsAssigned)
            .Select(row => (row.SubjectId, row.AccessLevel))
            .ToList();

        await _lecturerCourseService.SaveAssignmentsAsync(
            viewModel.LecturerId,
            newAssignments,
            cancellationToken);

        TempData["SuccessMessage"] = $"Đã lưu phân công môn học cho '{viewModel.LecturerFullName}'.";
        return RedirectToAction(nameof(AssignCourses), new { lecturerId = viewModel.LecturerId });
    }

    // ── Quản lý người dùng ────────────────────────────────────
    [HttpGet]
    public async Task<IActionResult> ManageUsers(CancellationToken cancellationToken)
    {
        var users = await _authService.GetAllUsersAsync(cancellationToken);
        return View(users);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangeUserRole(int targetUserId, string newRole, CancellationToken cancellationToken)
    {
        try
        {
            int adminId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            bool updated = await _authService.UpdateUserRoleAsync(new UpdateUserRoleDto(targetUserId, adminId, newRole), cancellationToken);

            if (updated)
            {
                TempData["SuccessMessage"] = "Đã cập nhật quyền thành công.";
            }
            else
            {
                TempData["ErrorMessage"] = "Không tìm thấy người dùng.";
            }
        }
        catch (BusinessValidationException ex)
        {
            TempData["ErrorMessage"] = ex.Errors.FirstOrDefault()?.ErrorMessage ?? "Lỗi khi cập nhật quyền.";
        }

        return RedirectToAction(nameof(ManageUsers));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ResetUserPassword(int targetUserId, string newPassword, CancellationToken cancellationToken)
    {
        try
        {
            int adminId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            bool updated = await _authService.ResetUserPasswordAsync(new ResetUserPasswordDto(targetUserId, adminId, newPassword), cancellationToken);

            if (updated)
            {
                TempData["SuccessMessage"] = "Đã đặt lại mật khẩu thành công.";
            }
            else
            {
                TempData["ErrorMessage"] = "Không tìm thấy người dùng.";
            }
        }
        catch (BusinessValidationException ex)
        {
            TempData["ErrorMessage"] = ex.Errors.FirstOrDefault()?.ErrorMessage ?? "Lỗi khi đặt lại mật khẩu.";
        }

        return RedirectToAction(nameof(ManageUsers));
    }
}
