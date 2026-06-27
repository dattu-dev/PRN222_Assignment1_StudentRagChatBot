using System.ComponentModel.DataAnnotations;

namespace Presentation.Models;

// ── Create Lecturer ──────────────────────────────────────────
public sealed class CreateLecturerViewModel
{
    [Required(ErrorMessage = "Mã giảng viên là bắt buộc.")]
    [StringLength(100, MinimumLength = 3, ErrorMessage = "Tên đăng nhập phải từ 3 đến 100 ký tự.")]
    [Display(Name = "Mã giảng viên (tên đăng nhập)")]
    public string UserName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Họ và tên là bắt buộc.")]
    [StringLength(150, MinimumLength = 2, ErrorMessage = "Họ và tên phải từ 2 đến 150 ký tự.")]
    [Display(Name = "Họ và tên")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Email bộ môn là bắt buộc.")]
    [EmailAddress(ErrorMessage = "Email không hợp lệ.")]
    [StringLength(256)]
    [Display(Name = "Email bộ môn")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Mật khẩu khởi tạo là bắt buộc.")]
    [StringLength(100, MinimumLength = 6, ErrorMessage = "Mật khẩu phải từ 6 đến 100 ký tự.")]
    [DataType(DataType.Password)]
    [Display(Name = "Mật khẩu khởi tạo")]
    public string Password { get; set; } = string.Empty;

    [Required(ErrorMessage = "Xác nhận mật khẩu là bắt buộc.")]
    [DataType(DataType.Password)]
    [Compare(nameof(Password), ErrorMessage = "Mật khẩu xác nhận không khớp.")]
    [Display(Name = "Xác nhận mật khẩu")]
    public string ConfirmPassword { get; set; } = string.Empty;
}

// ── Assign Courses ───────────────────────────────────────────
public sealed class AssignCoursesViewModel
{
    public int LecturerId { get; set; }
    public string LecturerFullName { get; set; } = string.Empty;
    public List<CourseAssignmentRow> Subjects { get; set; } = new();
}

public sealed class CourseAssignmentRow
{
    public int SubjectId { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public bool IsAssigned { get; set; }
    public string AccessLevel { get; set; } = "Lecturer"; // Lecturer | CourseHead
}
