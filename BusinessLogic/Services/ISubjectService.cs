using BusinessLogic.DTOs;

namespace BusinessLogic.Services;

public interface ISubjectService
{
    Task<IReadOnlyList<SubjectListItemDto>> GetSubjectsAsync(
        int userId,
        string userRole,
        CancellationToken cancellationToken = default);

    Task<SubjectDetailsDto?> GetSubjectDetailsAsync(
        int subjectId,
        int userId,
        string userRole,
        CancellationToken cancellationToken = default);

    Task<int> CreateSubjectAsync(
        SubjectUpsertDto dto,
        CancellationToken cancellationToken = default);

    Task<bool> UpdateSubjectAsync(
        SubjectUpsertDto dto,
        CancellationToken cancellationToken = default);

    Task<bool> DeleteSubjectAsync(
        int subjectId,
        int userId,
        string userRole,
        CancellationToken cancellationToken = default);

    Task<int> CreateChapterAsync(
        ChapterUpsertDto dto,
        CancellationToken cancellationToken = default);

    Task<bool> DeleteChapterAsync(
        int subjectId,
        int chapterId,
        int userId,
        string userRole,
        CancellationToken cancellationToken = default);
}
