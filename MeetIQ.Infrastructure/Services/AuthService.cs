using MeetIQ.Application.Common.Constants;
using MeetIQ.Application.Common.Exceptions;
using MeetIQ.Application.Features.Auth.Commands.LoginCommand;
using MeetIQ.Application.Features.Auth.Commands.RegisterCommand;
using MeetIQ.Application.Features.Auth.DTOs;
using MeetIQ.Application.Interfaces.Services;
using MeetIQ.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using System.Data;
using System.Security.Claims;

namespace MeetIQ.Infrastructure.Services
{
    public class AuthService : IAuthService
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly RoleManager<IdentityRole> roleManager;

        public AuthService(UserManager<ApplicationUser> userManager,
                           SignInManager<ApplicationUser> signInManager,
                            RoleManager<IdentityRole> roleManager)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            this.roleManager = roleManager;
        }

        public async Task<AuthResponse> RegisterAsync(RegisterDto dto)
        {
            var existingUser = await _userManager.FindByEmailAsync(dto.Email);
            if (existingUser != null)
                throw new BadRequestException("Email already exists");

            var user = new ApplicationUser
            {
                FullName = dto.FullName,
                UserName = dto.Email,
                Email = dto.Email
            };

            var result = await _userManager.CreateAsync(user, dto.Password);

            if (!result.Succeeded)
                throw new BadRequestException(string.Join(", ", result.Errors.Select(e => e.Description)));

            if (await roleManager.RoleExistsAsync(Roles.User))
            {
                await _userManager.AddToRoleAsync(user, Roles.User);
            }

            await _signInManager.SignInAsync(user, isPersistent: false);

            return new AuthResponse
            {
                UserId = user.Id,
                Email = user.Email,
                FullName = user.FullName,
                Roles = (await _userManager.GetRolesAsync(user)).ToList()
            };
        }

        public async Task<AuthResponse> LoginAsync(LoginDto dto)
        {

            var user = await _userManager.FindByEmailAsync(dto.Email);
            if (user == null)
                throw new BadRequestException("Invalid email or password.");

            var isValid = await _userManager.CheckPasswordAsync(user, dto.Password);
            if (!isValid)
                throw new BadRequestException("Invalid email or password.");

            if (!user.IsActive)
                throw new BadRequestException("Your account has been disabled. Please contact support.");

            await _signInManager.SignInAsync(user, isPersistent: dto.RememberMe);

            return new AuthResponse
            {
                UserId = user.Id,
                FullName = user.FullName,
                Email = user.Email,
                Roles = (await _userManager.GetRolesAsync(user)).ToList()
            };
        }

        public async Task<AuthResponse> ExternalLoginAsync(ExternalLoginInfo info)
        {
            var signInResult = await _signInManager.ExternalLoginSignInAsync(
                info.LoginProvider,
                info.ProviderKey,
                isPersistent: false,
                bypassTwoFactor: true
            );

            if (signInResult.Succeeded)
            {
                var existingUser = await _userManager.FindByLoginAsync(info.LoginProvider, info.ProviderKey);

                if (existingUser == null)
                    throw new NotFoundException("User not found");

                if (!existingUser.IsActive)
                    throw new BadRequestException("Your account has been disabled. Please contact support.");

                return new AuthResponse
                {
                    UserId = existingUser.Id,
                    Email = existingUser.Email,
                    FullName = existingUser.FullName,
                    Roles = (await _userManager.GetRolesAsync(existingUser)).ToList()
                };
            }

            var email = info.Principal.FindFirstValue(ClaimTypes.Email);
            if (string.IsNullOrWhiteSpace(email))
                throw new BadRequestException("Email not provided by external provider");

            var name = info.Principal.FindFirstValue(ClaimTypes.Name) ?? email.Split('@')[0];

            var picture = info.Principal.FindFirst("picture")?.Value;

            var user = await _userManager.FindByEmailAsync(email);

            if (user == null)
            {
                user = new ApplicationUser
                {
                    FullName = name,
                    UserName = email,
                    Email = email,
                    EmailConfirmed = true
                };

                var createResult = await _userManager.CreateAsync(user);

                if (!createResult.Succeeded)
                    throw new BadRequestException(string.Join(", ", createResult.Errors.Select(e => e.Description)));

                if (await roleManager.RoleExistsAsync(Roles.User))
                {
                    await _userManager.AddToRoleAsync(user, Roles.User);
                }
            }

            var existingLogins = await _userManager.GetLoginsAsync(user);

            if (!existingLogins.Any(l => l.LoginProvider == info.LoginProvider))
            {
                var addLoginResult = await _userManager.AddLoginAsync(user, info);

                if (!addLoginResult.Succeeded)
                    throw new BadRequestException(string.Join(", ", addLoginResult.Errors.Select(e => e.Description)));
            }

            await _signInManager.SignInAsync(user, isPersistent: false);

            return new AuthResponse
            {
                UserId = user.Id,
                Email = user.Email,
                FullName = user.FullName,
                Roles = (await _userManager.GetRolesAsync(user)).ToList()
            };
        }



        public async Task<ApplicationUser?> GetByIdAsync(string userId)
        {
            return await _userManager.FindByIdAsync(userId);
        }

        public async Task<IList<string>> GetUserRolesAsync(ApplicationUser user)
        {
            return await _userManager.GetRolesAsync(user);
        }

        public async Task RemoveFromRolesAsync(ApplicationUser user, IEnumerable<string> roles)
        {
            await _userManager.RemoveFromRolesAsync(user, roles);
        }

        public async Task AddToRoleAsync(ApplicationUser user, string role)
        {
            await _userManager.AddToRoleAsync(user, role);
        }


        public async Task<(bool Succeeded, IEnumerable<string> Errors)> ChangePasswordAsync(
                                                                                            string userId,
                                                                                            string currentPassword,
                                                                                            string newPassword)
        {
            var user = await _userManager.FindByIdAsync(userId);

            if (user == null)
                return (false, new[] { "User not found" });

            var result = await _userManager.ChangePasswordAsync(user, currentPassword, newPassword);

            return (
                result.Succeeded,
                result.Errors.Select(e => e.Description)
            );
        }
    }
}
