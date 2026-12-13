using GymMembership.API.DTOs.Members;
using GymMembership.Data.Context;
using GymMembership.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace GymMembership.API.Services
{
    public class MemberService : IMemberService
    {
        private readonly AppDbContext _context;

        public MemberService(AppDbContext context)
        {
            _context = context;
        }

        public async Task<List<MemberDto>> GetAllAsync(string? search = null, string? status = null, string? category = null)
        {
            IQueryable<Members> query = _context.Members.AsNoTracking();

            if (!string.IsNullOrWhiteSpace(search))
            {
                string term = search.Trim();
                query = query.Where(m =>
                    m.FullName.Contains(term) ||
                    m.Phone.Contains(term) ||
                    m.MemberCode.Contains(term));
            }

            DateTime today = DateTime.Today;
            if (!string.IsNullOrWhiteSpace(status))
            {
                if (status.Contains("Active", StringComparison.OrdinalIgnoreCase))
                    query = query.Where(m => m.ExpirationDate.Date >= today);
                else if (status.Contains("Expired", StringComparison.OrdinalIgnoreCase))
                    query = query.Where(m => m.ExpirationDate.Date < today);
            }

            if (!string.IsNullOrWhiteSpace(category) && !category.StartsWith("All", StringComparison.OrdinalIgnoreCase))
            {
                string cat = NormalizeCategory(category);
                query = query.Where(m => m.Category == cat);
            }

            var members = await query
                .OrderByDescending(m => m.RegistrationDate)
                .ThenByDescending(m => m.Id)
                .ToListAsync();

            return members.Select(ToDto).ToList();
        }

        public async Task<MemberDto?> GetByIdAsync(int id)
        {
            var member = await _context.Members
                .AsNoTracking()
                .FirstOrDefaultAsync(m => m.Id == id);

            return member == null ? null : ToDto(member);
        }

        public async Task<MemberDto> CreateAsync(CreateMemberDto request)
        {
            string category = NormalizeCategory(request.Category);
            DateTime registrationDate = (request.RegistrationDate ?? DateTime.Today).Date;

            var member = new Members
            {
                FullName = request.FullName.Trim(),
                Phone = request.Phone.Trim(),
                Gender = string.IsNullOrWhiteSpace(request.Gender) ? "Male" : request.Gender.Trim(),
                Address = request.Address.Trim(),
                Category = category,
                MonthlyFee = GetFeeByCategory(category),
                RegistrationDate = registrationDate,
                ExpirationDate = registrationDate.AddMonths(1),
                CreatedAt = DateTime.UtcNow
            };

            _context.Members.Add(member);
            // MemberCode is a computed column; EF reads it back as part of this insert.
            await _context.SaveChangesAsync();

            return ToDto(member);
        }

        public async Task<MemberDto?> UpdateAsync(int id, UpdateMemberDto request)
        {
            var member = await _context.Members.FirstOrDefaultAsync(m => m.Id == id);
            if (member == null)
                return null;

            string category = NormalizeCategory(request.Category);

            member.FullName = request.FullName.Trim();
            member.Phone = request.Phone.Trim();
            member.Gender = string.IsNullOrWhiteSpace(request.Gender) ? member.Gender : request.Gender.Trim();
            member.Address = request.Address.Trim();
            member.Category = category;
            member.MonthlyFee = GetFeeByCategory(category);
            member.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            return ToDto(member);
        }

        public async Task<MemberDto?> RenewAsync(int id, int months = 1)
        {
            var member = await _context.Members.FirstOrDefaultAsync(m => m.Id == id);
            if (member == null)
                return null;

            DateTime today = DateTime.Today;
            DateTime baseDate = member.ExpirationDate.Date > today ? member.ExpirationDate.Date : today;

            member.RegistrationDate = today;
            member.ExpirationDate = baseDate.AddMonths(months);
            member.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            return ToDto(member);
        }

        public async Task<bool> DeleteAsync(int id)
        {
            var member = await _context.Members.FirstOrDefaultAsync(m => m.Id == id);
            if (member == null)
                return false;

            _context.Members.Remove(member);
            await _context.SaveChangesAsync();
            return true;
        }

        internal static MemberDto ToDto(Members member) => new()
        {
            Id = member.Id,
            MemberCode = member.MemberCode,
            FullName = member.FullName,
            Phone = member.Phone,
            Gender = member.Gender,
            Address = member.Address,
            Category = member.Category,
            MonthlyFee = member.MonthlyFee,
            RegistrationDate = member.RegistrationDate,
            ExpirationDate = member.ExpirationDate,
            IsActive = member.IsActive,
            Status = member.Status
        };

        private static string NormalizeCategory(string category)
        {
            if (category.Contains("Machine", StringComparison.OrdinalIgnoreCase))
                return "Machine";

            if (category.Contains("Dumbbell", StringComparison.OrdinalIgnoreCase))
                return "Dumbbell";

            return "Aerobics";
        }

        private static decimal GetFeeByCategory(string category) =>
            category == "Dumbbell" ? 400m : 500m;
    }
}
