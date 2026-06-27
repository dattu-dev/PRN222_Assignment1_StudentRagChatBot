namespace BusinessObjects.Entities;

/// <summary>
/// Bảng trung gian Nhiều-Nhiều giữa Giảng viên và Môn học.
/// AccessLevel: "Lecturer" hoặc "CourseHead" (chỉ CourseHead mới được upload tài liệu).
/// </summary>
public sealed class LecturerCourse
{
    public int LecturerCourseId { get; set; }

    public int UserId { get; set; }

    public int SubjectId { get; set; }

    /// <summary>Lecturer | CourseHead</summary>
    public string AccessLevel { get; set; } = null!;

    public AppUser User { get; set; } = null!;

    public Subject Subject { get; set; } = null!;
}
