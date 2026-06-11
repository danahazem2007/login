using login.Model;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace login.DBContextt
{
    public partial class AppDbContext
       : IdentityDbContext<ApplicationUser>
    {
        public AppDbContext(
            DbContextOptions<AppDbContext> options)
            : base(options)
        {
        }
        // Store refresh tokens for refresh token rotation and logout support
        public DbSet<login.Model.RefreshToken> RefreshTokens { get; set; }

        // Multi-system authorization entities
        public DbSet<SystemModule> SystemModules { get; set; }
        public DbSet<Permission> Permissions { get; set; }
        public DbSet<RolePermission> RolePermissions { get; set; }
        public DbSet<RoleSystemModule> RoleSystemModules { get; set; }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            // RolePermission composite key
            builder.Entity<RolePermission>()
                .HasKey(rp => new { rp.RoleId, rp.PermissionId });

            builder.Entity<RolePermission>()
                .HasOne(rp => rp.Permission)
                .WithMany(p => p.RolePermissions)
                .HasForeignKey(rp => rp.PermissionId);

            // RoleSystemModule composite key
            builder.Entity<RoleSystemModule>()
                .HasKey(rm => new { rm.RoleId, rm.SystemModuleId });

            builder.Entity<RoleSystemModule>()
                .HasOne(rm => rm.SystemModule)
                .WithMany(s => s.RoleSystemModules)
                .HasForeignKey(rm => rm.SystemModuleId);

            // Seed system modules
            builder.Entity<SystemModule>().HasData(
                new SystemModule { Id = 1, Name = "HR", Description = "Human Resources" },
                new SystemModule { Id = 2, Name = "Inventory", Description = "Inventory Management" },
                new SystemModule { Id = 3, Name = "Sales", Description = "Sales Module" },
                new SystemModule { Id = 4, Name = "Accounting", Description = "Accounting Module" }
            );
        }
    }
}
