using BusinessObjects.Entities;

namespace DataAcessLayer.Repositories;

public interface ILecturerCourseRepository
{
    /// <summary>Lấy toàn bộ phân công của một giảng viên.</summary>
    Task<IReadOnlyList<LecturerCourse>> GetByLecturerIdAsync(int userId, CancellationToken cancellationToken = default);

    /// <summary>Lấy toàn bộ phân công của một môn học.</summary>
    Task<IReadOnlyList<LecturerCourse>> GetBySubjectIdAsync(int subjectId, CancellationToken cancellationToken = default);

    /// <summary>Lấy một bản ghi phân công cụ thể.</summary>
    Task<LecturerCourse?> GetAssignmentAsync(int userId, int subjectId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Thuật toán diff: so sánh danh sách mới với cũ, thêm/xóa/cập nhật trong một Transaction.
    /// </summary>
    Task SaveAssignmentsAsync(int userId, IReadOnlyList<(int SubjectId, string AccessLevel)> newAssignments, CancellationToken cancellationToken = default);
}
