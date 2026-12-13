using GymMembership.API.DTOs.Members;
using GymMembership.Data;
using GymMembership.Data.Context;
using GymMembership.Data.Entities;
using Microsoft.Data.SqlClient;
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
                // Phones are stored normalized, so match "0911 234" against "0911234567".
                string phoneTerm = PhoneNumber.Normalize(term);
                query = query.Where(m =>
                    m.FullName.Contains(term) ||
                    (phoneTerm.Length > 0 && m.Phone.Contains(phoneTerm)) ||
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
            string phone = await EnsurePhoneIsAvailableAsync(request.Phone, excludeMemberId: null);

            var member = new Members
            {
                FullName = request.FullName.Trim(),
                Phone = phone,
                Gender = string.IsNullOrWhiteSpace(request.Gender) ? "Male" : request.Gender.Trim(),
                Address = request.Address.Trim(),
                Category = category,
                MonthlyFee = GetFeeByCategory(category),
                RegistrationDate = registrationDate,
                ExpirationDate = registrationDate.AddMonths(1)
            };

            _context.Members.Add(member);
            // MemberCode is a computed column; EF reads it back as part of this insert.
            await SaveMemberChangesAsync(phone);

            return ToDto(member);
        }

        public async Task<MemberDto?> UpdateAsync(int id, UpdateMemberDto request)
        {
            var member = await _context.Members.FirstOrDefaultAsync(m => m.Id == id);
            if (member == null)
                return null;

            string category = NormalizeCategory(request.Category);
            string phone = await EnsurePhoneIsAvailableAsync(request.Phone, excludeMemberId: id);

            member.FullName = request.FullName.Trim();
            member.Phone = phone;
            member.Gender = string.IsNullOrWhiteSpace(request.Gender) ? member.Gender : request.Gender.Trim();
            member.Address = request.Address.Trim();
            member.Category = category;
            member.MonthlyFee = GetFeeByCategory(category);

            await SaveMemberChangesAsync(phone);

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

        /// <summary>
        /// Normalizes the phone number and throws <see cref="DuplicatePhoneException"/> if another
        /// member already has it. The unique index on Members.Phone is the final safeguard.
        /// </summary>
        private async Task<string> EnsurePhoneIsAvailableAsync(string phone, int? excludeMemberId)
        {
            string normalized = PhoneNumber.Normalize(phone);
            bool taken = await _context.Members
                .AnyAsync(m => m.Phone == normalized && (excludeMemberId == null || m.Id != excludeMemberId));

            if (taken)
                throw new DuplicatePhoneException(normalized);

            return normalized;
        }

        /// <summary>
        /// Saves changes, turning a unique-index violation on Members.Phone into
        /// <see cref="DuplicatePhoneException"/>. This covers two requests that pass
        /// <see cref="EnsurePhoneIsAvailableAsync"/> at the same time with the same phone.
        /// </summary>
        private async Task SaveMemberChangesAsync(string phone)
        {
            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException ex) when (IsDuplicatePhoneViolation(ex))
            {
                throw new DuplicatePhoneException(phone);
            }
        }

        // SQL Server: 2601 = duplicate key in a unique index, 2627 = unique constraint violation.
        private static bool IsDuplicatePhoneViolation(DbUpdateException ex) =>
            ex.InnerException is SqlException { Number: 2601 or 2627 } sqlEx
            && sqlEx.Message.Contains(PhoneIndexName, StringComparison.OrdinalIgnoreCase);

        private const string PhoneIndexName = "IX_Members_Phone";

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
