using BusinessObjects.Entities;
using Microsoft.EntityFrameworkCore;

namespace DataAcessLayer.Repositories;

public sealed class LecturerCourseRepository : ILecturerCourseRepository
{
    private readonly AppDbContext _context;

    public LecturerCourseRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<LecturerCourse>> GetByLecturerIdAsync(
        int userId,
        CancellationToken cancellationToken = default)
    {
        return await _context.LecturerCourses
            .Include(lc => lc.Subject)
            .Where(lc => lc.UserId == userId)
            .OrderBy(lc => lc.Subject.Name)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<LecturerCourse>> GetBySubjectIdAsync(
        int subjectId,
        CancellationToken cancellationToken = default)
    {
        return await _context.LecturerCourses
            .Include(lc => lc.User)
            .Where(lc => lc.SubjectId == subjectId)
            .ToListAsync(cancellationToken);
    }

    public Task<LecturerCourse?> GetAssignmentAsync(
        int userId,
        int subjectId,
        CancellationToken cancellationToken = default)
    {
        return _context.LecturerCourses
            .FirstOrDefaultAsync(lc => lc.UserId == userId && lc.SubjectId == subjectId, cancellationToken);
    }

    /// <summary>
    /// Thuật toán diff: so sánh danh sách phân công mới với cũ rồi thực hiện
    /// Add / Update / Remove trong một Transaction.
    /// </summary>
    public async Task SaveAssignmentsAsync(
        int userId,
        IReadOnlyList<(int SubjectId, string AccessLevel)> newAssignments,
        CancellationToken cancellationToken = default)
    {
        await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

        try
        {
            // Lấy danh sách hiện tại
            List<LecturerCourse> existing = await _context.LecturerCourses
                .Where(lc => lc.UserId == userId)
                .ToListAsync(cancellationToken);

            var existingDict = existing.ToDictionary(lc => lc.SubjectId);
            var newDict = newAssignments.ToDictionary(a => a.SubjectId, a => a.AccessLevel);

            // Xóa các phân công bị bỏ tích
            var toRemove = existing.Where(lc => !newDict.ContainsKey(lc.SubjectId)).ToList();
            _context.LecturerCourses.RemoveRange(toRemove);

            foreach (var (subjectId, accessLevel) in newAssignments)
            {
                if (existingDict.TryGetValue(subjectId, out LecturerCourse? record))
                {
                    // Cập nhật nếu thay đổi AccessLevel
                    if (record.AccessLevel != accessLevel)
                    {
                        record.AccessLevel = accessLevel;
                    }
                }
                else
                {
                    // Thêm mới
                    await _context.LecturerCourses.AddAsync(new LecturerCourse
                    {
                        UserId = userId,
                        SubjectId = subjectId,
                        AccessLevel = accessLevel
                    }, cancellationToken);
                }
            }

            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }
}
