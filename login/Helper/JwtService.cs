using login.Model;
using login.DBContextt;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.EntityFrameworkCore;

namespace login.Helper
{
        public class JwtService
        {
            private readonly IConfiguration _configuration;
            private readonly UserManager<ApplicationUser> _userManager;
            private readonly RoleManager<IdentityRole> _roleManager;
            private readonly AppDbContext _db;

            public JwtService(IConfiguration configuration,
                UserManager<ApplicationUser> userManager,
                RoleManager<IdentityRole> roleManager,
                AppDbContext db)
            {
                _configuration = configuration;
                _userManager = userManager;
                _roleManager = roleManager;
                _db = db;
            }

            public async Task<string> GenerateToken(ApplicationUser user)
            {
                var claims = new List<Claim>
                {
                    new Claim(ClaimTypes.NameIdentifier, user.Id),
                    new Claim(ClaimTypes.Name, user.UserName ?? string.Empty),
                    new Claim(ClaimTypes.Email, user.Email ?? string.Empty)
                };

                // Add role claims
                var roles = await _userManager.GetRolesAsync(user);
                foreach (var role in roles)
                {
                    claims.Add(new Claim(ClaimTypes.Role, role));
                }

                // Add permission claims and system/module claims based on role assignments
                var roleIds = await _db.Roles
                    .Where(r => roles.Contains(r.Name))
                    .Select(r => r.Id)
                    .ToListAsync();

                if (roleIds.Any())
                {
                    var permissionNames = await _db.RolePermissions
                        .Where(rp => roleIds.Contains(rp.RoleId))
                        .Include(rp => rp.Permission)
                        .Select(rp => rp.Permission.Name)
                        .Distinct()
                        .ToListAsync();

                    foreach (var p in permissionNames)
                        claims.Add(new Claim("permission", p));

                    var systemNames = await _db.RoleSystemModules
                        .Where(rm => roleIds.Contains(rm.RoleId))
                        .Include(rm => rm.SystemModule)
                        .Select(rm => rm.SystemModule.Name)
                        .Distinct()
                        .ToListAsync();

                    foreach (var s in systemNames)
                        claims.Add(new Claim("system", s));
                }

                var key = new SymmetricSecurityKey(
                    Encoding.UTF8.GetBytes(_configuration["JWT:Key"]));

                var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

                var token = new JwtSecurityToken(
                    issuer: _configuration["JWT:Issuer"],
                    audience: _configuration["JWT:Audience"],
                    claims: claims,
                    expires: DateTime.UtcNow.AddMinutes(Convert.ToDouble(_configuration["JWT:DurationInMinutes"])),
                    signingCredentials: creds);

                return new JwtSecurityTokenHandler().WriteToken(token);
            }
        }
    }

