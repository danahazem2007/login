using login.DTOs;
using login.Model;
using login.Helper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using login.DBContextt;

namespace login.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AccountController : ControllerBase
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly JwtService _jwtService;
        private readonly DBContextt.AppDbContext _db;

        public AccountController(
            UserManager<ApplicationUser> userManager,
            RoleManager<IdentityRole> roleManager,
            JwtService jwtService,
            DBContextt.AppDbContext db)
        {
            _userManager = userManager;
            _roleManager = roleManager;
            _jwtService = jwtService;
            _db = db;
        }

        // New endpoints for systems & permissions
        [Authorize]
        [HttpGet("my-systems")]
        public async Task<IActionResult> MySystems()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId)) return Unauthorized();

            var user = await _userManager.FindByIdAsync(userId);
            if (user == null) return Unauthorized();

            var roles = await _userManager.GetRolesAsync(user);

            var roleIds = await _db.Roles
                .Where(r => roles.Contains(r.Name))
                .Select(r => r.Id)
                .ToListAsync();

            var systemNames = await _db.RoleSystemModules
                .Where(rm => roleIds.Contains(rm.RoleId))
                .Include(rm => rm.SystemModule)
                .Select(rm => rm.SystemModule.Name)
                .Distinct()
                .ToListAsync();

            return Ok(systemNames);
        }

        [Authorize]
        [HttpGet("my-permissions")]
        public async Task<IActionResult> MyPermissions()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId)) return Unauthorized();

            var user = await _userManager.FindByIdAsync(userId);
            if (user == null) return Unauthorized();

            var roles = await _userManager.GetRolesAsync(user);

            var roleIds = await _db.Roles
                .Where(r => roles.Contains(r.Name))
                .Select(r => r.Id)
                .ToListAsync();

            var permissions = await _db.RolePermissions
                .Where(rp => roleIds.Contains(rp.RoleId))
                .Include(rp => rp.Permission)
                .Select(rp => rp.Permission.Name)
                .Distinct()
                .ToListAsync();

            return Ok(permissions);
        }

        [HttpPost("assign-permission-to-role")]
        public async Task<IActionResult> AssignPermissionToRole([FromBody] DTOs.AssignPermissionDto dto)
        {
            if (dto == null) return BadRequest();

            var exists = await _db.RolePermissions.FindAsync(dto.RoleId, dto.PermissionId);
            if (exists != null) return BadRequest("Already assigned");

            var rp = new RolePermission { RoleId = dto.RoleId, PermissionId = dto.PermissionId };
            await _db.RolePermissions.AddAsync(rp);
            await _db.SaveChangesAsync();

            return Ok(new { message = "Permission assigned to role" });
        }

        [HttpPost("assign-system-to-role")]
        public async Task<IActionResult> AssignSystemToRole([FromBody] DTOs.AssignSystemDto dto)
        {
            if (dto == null) return BadRequest();

            var exists = await _db.RoleSystemModules.FindAsync(dto.RoleId, dto.SystemModuleId);
            if (exists != null) return BadRequest("Already assigned");

            var rm = new RoleSystemModule { RoleId = dto.RoleId, SystemModuleId = dto.SystemModuleId };
            await _db.RoleSystemModules.AddAsync(rm);
            await _db.SaveChangesAsync();

            return Ok(new { message = "System assigned to role" });
        }

        // 1. Forgot Password - returns token for testing (normally email)
        [HttpPost("forgot-password")]
        public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordDto dto)
        {
            if (string.IsNullOrWhiteSpace(dto.Email))
                return BadRequest("Email is required");

            var user = await _userManager.FindByEmailAsync(dto.Email);
            if (user == null)
            {
                // Do not reveal that the email does not exist in production
                return Ok(new { message = "If the email exists, a reset token has been sent." });
            }

            var token = await _userManager.GeneratePasswordResetTokenAsync(user);

            // In production send token via email. Here we return it for testing.
            return Ok(new { email = dto.Email, token });
        }

        // 2. Reset Password
        [HttpPost("reset-password")]
        public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordDto dto)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var user = await _userManager.FindByEmailAsync(dto.Email);
            if (user == null)
                return BadRequest("Invalid request");

            var result = await _userManager.ResetPasswordAsync(user, dto.Token, dto.NewPassword);
            if (!result.Succeeded)
            {
                return BadRequest(result.Errors);
            }

            return Ok(new { message = "Password has been reset" });
        }

        // 3. Change Password (Authorized)
        [Authorize]
        [HttpPost("change-password")]
        public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordDto dto)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userId == null)
                return Unauthorized();

            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
                return Unauthorized();

            var result = await _userManager.ChangePasswordAsync(user, dto.CurrentPassword, dto.NewPassword);
            if (!result.Succeeded)
                return BadRequest(result.Errors);

            return Ok(new { message = "Password changed successfully" });
        }

        // 4. Update Profile (Authorized)
        [Authorize]
        [HttpPut("update-profile")]
        public async Task<IActionResult> UpdateProfile([FromBody] UpdateProfileDto dto)
        {
            try
            {
                // Extract userId from JWT claims - NameIdentifier is standard claim for user ID
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                if (string.IsNullOrEmpty(userId))
                {
                    // Log for debugging: claim not found
                    var claims = User.Claims.Select(c => $"{c.Type}={c.Value}").ToList();
                    return Unauthorized(new { message = "User ID not found in token", claims });
                }

                var user = await _userManager.FindByIdAsync(userId);
                if (user == null)
                    return Unauthorized(new { message = "User not found" });

                // Update allowed fields (preserve existing values if not provided)
                if (!string.IsNullOrWhiteSpace(dto.FullName))
                    user.FullName = dto.FullName;

                if (!string.IsNullOrWhiteSpace(dto.UserName))
                    user.UserName = dto.UserName;

                if (!string.IsNullOrWhiteSpace(dto.Email))
                    user.Email = dto.Email;

                var result = await _userManager.UpdateAsync(user);
                if (!result.Succeeded)
                    return BadRequest(new { message = "Failed to update profile", errors = result.Errors.Select(e => e.Description) });

                return Ok(new { message = "Profile updated successfully", user = new { user.Id, user.FullName, user.UserName, user.Email } });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "An error occurred", error = ex.Message });
            }
        }

        // 5. Get Current User
        [Authorize]
        [HttpGet("me")]
        public async Task<IActionResult> GetCurrentUser()
        {
            try
            {
                // Extract userId from JWT claims
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                if (string.IsNullOrEmpty(userId))
                {
                    // Debug: show available claims
                    var claims = User.Claims.Select(c => $"{c.Type}={c.Value}").ToList();
                    return Unauthorized(new { message = "User ID not found in token", availableClaims = claims });
                }

                var user = await _userManager.FindByIdAsync(userId);
                if (user == null)
                    return Unauthorized(new { message = "User not found in database" });

                var roles = await _userManager.GetRolesAsync(user);

                return Ok(new
                {
                    id = user.Id,
                    fullName = user.FullName,
                    userName = user.UserName,
                    email = user.Email,
                    roles = roles
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "An error occurred", error = ex.Message });
            }
        }

        // 6. Add Role
        [HttpPost("roles")]
        public async Task<IActionResult> AddRole([FromBody] RoleDto dto)
        {
            if (string.IsNullOrWhiteSpace(dto.RoleName))
                return BadRequest("Role name is required");

            if (await _roleManager.RoleExistsAsync(dto.RoleName))
                return BadRequest("Role already exists");

            var result = await _roleManager.CreateAsync(new IdentityRole(dto.RoleName));
            if (!result.Succeeded)
                return BadRequest(result.Errors);

            return Ok(new { message = "Role created" });
        }

        // 7. Assign Role To User
        [HttpPost("assign-role")]
        public async Task<IActionResult> AssignRole([FromBody] AssignRoleDto dto)
        {
            var user = await _userManager.FindByIdAsync(dto.UserId);
            if (user == null)
                return BadRequest("User not found");

            if (!await _roleManager.RoleExistsAsync(dto.RoleName))
                return BadRequest("Role does not exist");

            var result = await _userManager.AddToRoleAsync(user, dto.RoleName);
            if (!result.Succeeded)
                return BadRequest(result.Errors);

            return Ok(new { message = "Role assigned" });
        }

        // 8. Get User Roles
        [HttpGet("user-roles/{userId}")]
        public async Task<IActionResult> GetUserRoles(string userId)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
                return NotFound();

            var roles = await _userManager.GetRolesAsync(user);
            return Ok(new { userId, Roles = roles });
        }

        // 9. Logout - for JWT this is handled client-side; server can revoke refresh tokens
        [Authorize]
        [HttpPost("logout")]
        public async Task<IActionResult> Logout()
        {
            try
            {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                if (string.IsNullOrEmpty(userId))
                    return Unauthorized(new { message = "User ID not found in token" });

                // Revoke all refresh tokens for the user to prevent further token refresh
                var tokens = await _db.RefreshTokens
                    .Where(t => t.ApplicationUserId == userId && t.IsActive)
                    .ToListAsync();

                foreach (var token in tokens)
                {
                    token.Revoked = DateTime.UtcNow;
                    token.RevokedByIp = HttpContext.Connection.RemoteIpAddress?.ToString();
                }

                if (tokens.Any())
                    await _db.SaveChangesAsync();

                return Ok(new { message = "Logged out successfully. All refresh tokens revoked." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "An error occurred during logout", error = ex.Message });
            }
        }

        // 10. Refresh Token Endpoint
        [HttpPost("refresh-token")]
        public async Task<IActionResult> RefreshToken([FromBody] RefreshTokenRequestDto dto)
        {
            try
            {
                // Validate refresh token input
                if (string.IsNullOrWhiteSpace(dto.RefreshToken))
                    return BadRequest(new { message = "Refresh token is required" });

                // Find refresh token in database and include associated user
                var refreshToken = await _db.RefreshTokens
                    .Include(r => r.ApplicationUser)
                    .FirstOrDefaultAsync(r => r.Token == dto.RefreshToken);

                if (refreshToken == null)
                    return Unauthorized(new { message = "Refresh token not found" });

                if (!refreshToken.IsActive)
                    return Unauthorized(new { message = "Refresh token is expired or revoked" });

                // Revoke the old refresh token
                refreshToken.Revoked = DateTime.UtcNow;
                refreshToken.RevokedByIp = HttpContext.Connection.RemoteIpAddress?.ToString();

                // Generate new refresh token with secure random bytes
                var newRefreshToken = new RefreshToken
                {
                    Token = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64)),
                    Expires = DateTime.UtcNow.AddDays(7),
                    CreatedByIp = HttpContext.Connection.RemoteIpAddress?.ToString(),
                    ApplicationUserId = refreshToken.ApplicationUserId
                };

                // Save both token changes
                _db.RefreshTokens.Update(refreshToken);
                await _db.RefreshTokens.AddAsync(newRefreshToken);
                await _db.SaveChangesAsync();

                // Generate new JWT access token
                var user = refreshToken.ApplicationUser;
                var newJwt = _jwtService.GenerateToken(user);

                return Ok(new 
                { 
                    message = "Token refreshed successfully",
                    token = newJwt, 
                    refreshToken = newRefreshToken.Token,
                    expiresIn = 3600  // 1 hour in seconds
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "An error occurred", error = ex.Message });
            }
        }

        // Helper to create and persist a refresh token
        private async Task<RefreshToken> CreateRefreshToken(ApplicationUser user)
        {
            var refresh = new RefreshToken
            {
                Token = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64)),
                Expires = DateTime.UtcNow.AddDays(7),
                CreatedByIp = HttpContext.Connection.RemoteIpAddress?.ToString(),
                ApplicationUserId = user.Id
            };

            await _db.RefreshTokens.AddAsync(refresh);
            await _db.SaveChangesAsync();

            return refresh;
        }
    }
}
