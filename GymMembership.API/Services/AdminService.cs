using GymMembership.API.DTOs.Admins;
using GymMembership.API.DTOs.Auth;
using GymMembership.Data.Context;
using GymMembership.Data.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace GymMembership.API.Services
{
    public class AdminService : IAdminService
    {
        private readonly AppDbContext _context;
        private readonly IPasswordHasher<Admins> _passwordHasher;

        public AdminService(AppDbContext context, IPasswordHasher<Admins> passwordHasher)
        {
            _context = context;
            _passwordHasher = passwordHasher;
        }

        public async Task<LoginResponseDto?> LoginAsync(LoginRequestDto request)
        {
            string username = request.Username.Trim();
            var admin = await _context.Admins
                .FirstOrDefaultAsync(a => a.Username == username && a.IsActive);

            if (admin == null)
                return null;

            var result = _passwordHasher.VerifyHashedPassword(admin, admin.PasswordHash, request.Password);
            if (result == PasswordVerificationResult.Failed)
                return null;

            if (result == PasswordVerificationResult.SuccessRehashNeeded)
            {
                admin.PasswordHash = _passwordHasher.HashPassword(admin, request.Password);
                await _context.SaveChangesAsync();
            }

            return new LoginResponseDto
            {
                Id = admin.Id,
                FullName = admin.FullName,
                Username = admin.Username,
                Email = admin.Email,
                Phone = admin.Phone,
                Role = admin.Role
            };
        }

        public async Task<AdminProfileDto?> GetProfileAsync(int adminId)
        {
            var admin = await _context.Admins
                .AsNoTracking()
                .FirstOrDefaultAsync(a => a.Id == adminId);

            return admin == null ? null : ToProfileDto(admin);
        }

        public async Task<(bool Success, string? Error, AdminProfileDto? Profile)> UpdateProfileAsync(int adminId, UpdateAdminProfileDto request)
        {
            var admin = await _context.Admins.FirstOrDefaultAsync(a => a.Id == adminId);
            if (admin == null)
                return (false, "Admin not found.", null);

            string email = request.Email.Trim();
            bool emailExists = await _context.Admins
                .AnyAsync(a => a.Id != adminId && a.Email == email);

            if (emailExists)
                return (false, "Email is already in use by another account.", null);

            admin.FullName = request.FullName.Trim();
            admin.Email = email;
            admin.Phone = request.Phone.Trim();

            await _context.SaveChangesAsync();

            return (true, null, ToProfileDto(admin));
        }

        public async Task<(bool Success, string? Error)> ChangePasswordAsync(int adminId, ChangePasswordDto request)
        {
            var admin = await _context.Admins.FirstOrDefaultAsync(a => a.Id == adminId);
            if (admin == null)
                return (false, "Admin not found.");

            var verifyResult = _passwordHasher.VerifyHashedPassword(admin, admin.PasswordHash, request.CurrentPassword);
            if (verifyResult == PasswordVerificationResult.Failed)
                return (false, "The current password you entered is incorrect.");

            admin.PasswordHash = _passwordHasher.HashPassword(admin, request.NewPassword);

            await _context.SaveChangesAsync();

            return (true, null);
        }

        private static AdminProfileDto ToProfileDto(Admins admin) => new()
        {
            Id = admin.Id,
            FullName = admin.FullName,
            Username = admin.Username,
            Email = admin.Email,
            Phone = admin.Phone,
            Role = admin.Role
        };
    }
}
