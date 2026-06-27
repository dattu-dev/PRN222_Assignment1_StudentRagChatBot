using BusinessObjects.Entities;
using DataAcessLayer.Repositories;

namespace BusinessLogic.Services;

public interface ILecturerCourseService
{
    /// <summary>Lấy tất cả phân công môn học của một giảng viên.</summary>
    Task<IReadOnlyList<LecturerCourse>> GetAssignmentsForLecturerAsync(int lecturerId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Lấy tất cả môn học kèm thông tin phân công của giảng viên đó.
    /// Dùng cho màn hình Admin phân công.
    /// </summary>
    Task<LecturerAssignmentSummaryDto> GetAllSubjectsWithAssignmentsAsync(int lecturerId, CancellationToken cancellationToken = default);

    /// <summary>Lưu phân công bằng thuật toán diff trong một transaction.</summary>
    Task SaveAssignmentsAsync(int lecturerId, IReadOnlyList<(int SubjectId, string AccessLevel)> newAssignments, CancellationToken cancellationToken = default);
}

public sealed record LecturerAssignmentSummaryDto(
    int LecturerId,
    string LecturerFullName,
    IReadOnlyList<SubjectAssignmentItemDto> Subjects);

public sealed record SubjectAssignmentItemDto(
    int SubjectId,
    string Code,
    string Name,
    string? AssignedAccessLevel); // null = chưa phân công
