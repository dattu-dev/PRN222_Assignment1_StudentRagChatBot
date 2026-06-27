using System.Security.Claims;
using BusinessLogic.DTOs;
using BusinessLogic.Services;
using BusinessLogic.Validation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Presentation.Models;

namespace Presentation.Controllers;

[Authorize]
public sealed class SubjectController : Controller
{
    private readonly ISubjectService _subjectService;

    public SubjectController(ISubjectService subjectService)
    {
        _subjectService = subjectService;
    }

    [Authorize(Roles = "Admin,Lecturer,Student")]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var viewModel = new SubjectIndexViewModel
        {
            Subjects = await _subjectService.GetSubjectsAsync(GetCurrentUserId(), GetCurrentUserRole(), cancellationToken)
        };

        return View(viewModel);
    }

    [Authorize(Roles = "Admin,Lecturer,Student")]
    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken)
    {
        SubjectDetailsDto? subject = await _subjectService.GetSubjectDetailsAsync(
            id,
            GetCurrentUserId(),
            GetCurrentUserRole(),
            cancellationToken);

        return subject is null
            ? NotFound()
            : View(new SubjectDetailsViewModel { Subject = subject });
    }

    [Authorize(Roles = "Admin")]
    public IActionResult Create()
    {
        return View(new SubjectFormViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Create(
        SubjectFormViewModel viewModel,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return View(viewModel);
        }

        try
        {
            int subjectId = await _subjectService.CreateSubjectAsync(
                new SubjectUpsertDto(null, GetCurrentUserId(), viewModel.Name, viewModel.Description),
                cancellationToken);

            TempData["SuccessMessage"] = "Đã tạo môn học.";

            return RedirectToAction(nameof(Details), new { id = subjectId });
        }
        catch (BusinessValidationException ex)
        {
            AddValidationErrors(ex);
            return View(viewModel);
        }
    }

    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken)
    {
        SubjectDetailsDto? subject = await _subjectService.GetSubjectDetailsAsync(
            id,
            GetCurrentUserId(),
            GetCurrentUserRole(),
            cancellationToken);

        if (subject is null)
        {
            return NotFound();
        }

        return View(new SubjectFormViewModel
        {
            SubjectId = subject.SubjectId,
            Name = subject.Name,
            Description = subject.Description
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Edit(
        SubjectFormViewModel viewModel,
        CancellationToken cancellationToken)
    {
        if (!viewModel.SubjectId.HasValue)
        {
            return BadRequest();
        }

        if (!ModelState.IsValid)
        {
            return View(viewModel);
        }

        try
        {
            bool updated = await _subjectService.UpdateSubjectAsync(
                new SubjectUpsertDto(
                    viewModel.SubjectId,
                    GetCurrentUserId(),
                    viewModel.Name,
                    viewModel.Description),
                cancellationToken);

            if (!updated)
            {
                return NotFound();
            }

            TempData["SuccessMessage"] = "Đã cập nhật môn học.";

            return RedirectToAction(nameof(Details), new { id = viewModel.SubjectId.Value });
        }
        catch (BusinessValidationException ex)
        {
            AddValidationErrors(ex);
            return View(viewModel);
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        try
        {
            bool deleted = await _subjectService.DeleteSubjectAsync(
                id,
                GetCurrentUserId(),
                GetCurrentUserRole(),
                cancellationToken);

            TempData[deleted ? "SuccessMessage" : "ErrorMessage"] = deleted
                ? "Đã xóa môn học."
                : "Không tìm thấy môn học cần xóa.";
        }
        catch (BusinessValidationException ex)
        {
            TempData["ErrorMessage"] = ex.Errors.FirstOrDefault()?.ErrorMessage
                ?? "Không thể xóa môn học.";
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Lecturer")]
    public async Task<IActionResult> CreateChapter(
        SubjectChapterFormViewModel viewModel,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            TempData["ErrorMessage"] = "Dữ liệu không hợp lệ.";
            return RedirectToAction(nameof(Details), new { id = viewModel.SubjectId });
        }

        try
        {
            int chapterId = await _subjectService.CreateChapterAsync(
                new ChapterUpsertDto(null, viewModel.SubjectId, GetCurrentUserId(), viewModel.Title, viewModel.Description),
                cancellationToken);

            TempData["SuccessMessage"] = "Đã tạo chương mới.";
        }
        catch (BusinessValidationException ex)
        {
            TempData["ErrorMessage"] = ex.Errors.FirstOrDefault()?.ErrorMessage ?? "Không thể tạo chương.";
        }

        return RedirectToAction(nameof(Details), new { id = viewModel.SubjectId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Lecturer")]
    public async Task<IActionResult> DeleteChapter(int subjectId, int chapterId, CancellationToken cancellationToken)
    {
        try
        {
            bool deleted = await _subjectService.DeleteChapterAsync(
                subjectId,
                chapterId,
                GetCurrentUserId(),
                GetCurrentUserRole(),
                cancellationToken);

            TempData[deleted ? "SuccessMessage" : "ErrorMessage"] = deleted
                ? "Đã xóa chương."
                : "Không tìm thấy chương cần xóa.";
        }
        catch (BusinessValidationException ex)
        {
            TempData["ErrorMessage"] = ex.Errors.FirstOrDefault()?.ErrorMessage
                ?? "Không thể xóa chương.";
        }

        return RedirectToAction(nameof(Details), new { id = subjectId });
    }

    private int GetCurrentUserId()
    {
        string? userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (!int.TryParse(userId, out int parsedUserId))
        {
            throw new InvalidOperationException("Không xác định được người dùng hiện tại.");
        }

        return parsedUserId;
    }

    private string GetCurrentUserRole()
    {
        return User.FindFirstValue(ClaimTypes.Role) ?? "Student";
    }

    private void AddValidationErrors(BusinessValidationException exception)
    {
        foreach (ValidationError error in exception.Errors)
        {
            ModelState.AddModelError(error.FieldName, error.ErrorMessage);
        }
    }
}
