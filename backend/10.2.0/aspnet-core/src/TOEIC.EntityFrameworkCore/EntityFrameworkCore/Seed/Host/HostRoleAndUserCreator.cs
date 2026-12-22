using System.Collections.Generic;
using System.Linq;
using Abp.Authorization;
using Abp.Authorization.Roles;
using Abp.Authorization.Users;
using Abp.MultiTenancy;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using TOEIC.Authorization;
using TOEIC.Authorization.Roles;
using TOEIC.Authorization.Users;

namespace TOEIC.EntityFrameworkCore.Seed.Host;

public class HostRoleAndUserCreator
{
    private readonly TOEICDbContext _context;

    public HostRoleAndUserCreator(TOEICDbContext context)
    {
        _context = context;
    }

    public void Create()
    {
        CreateHostRoleAndUsers();
    }

    private void CreateHostRoleAndUsers()
    {
        var allHostPermissions = PermissionFinder
            .GetAllPermissions(new TOEICAuthorizationProvider())
            .Where(p => p.MultiTenancySides.HasFlag(MultiTenancySides.Host))
            .Select(p => p.Name)
            .ToList();

        var adminRole = EnsureRole(StaticRoleNames.Host.Admin, isStatic: true, isDefault: true, allHostPermissions);
        EnsureUser(AbpUserBase.AdminUserName, "Admin", "System", "admin@aspnetboilerplate.com", "123qwe", adminRole);

        var lecturerPermissions = new[]
        {
            PermissionNames.Pages_Exams,
            PermissionNames.Pages_Exams_Import,
            PermissionNames.Pages_Exams_Edit,
            PermissionNames.Pages_Exams_Publish,
            PermissionNames.Pages_Exams_Statistics
        };
        var lecturerRole = EnsureRole(StaticRoleNames.Host.Lecturer, isStatic: true, isDefault: false, lecturerPermissions);
        EnsureUser("lecturer1", "Giảng", "Viên 1", "lecturer1@toeic.local", "123qwe", lecturerRole);

        var studentPermissions = new[]
        {
            PermissionNames.Pages_Student_Exam
        };
        var studentRole = EnsureRole(StaticRoleNames.Host.Student, isStatic: true, isDefault: false, studentPermissions);
        EnsureUser("student1", "Sinh", "Viên 1", "student1@toeic.local", "123qwe", studentRole);
        EnsureUser("student2", "Sinh", "Viên 2", "student2@toeic.local", "123qwe", studentRole);
    }

    private Role EnsureRole(string roleName, bool isStatic, bool isDefault, IEnumerable<string> permissionNames)
    {
        var role = _context.Roles.IgnoreQueryFilters()
            .FirstOrDefault(r => r.TenantId == null && r.Name == roleName);

        if (role == null)
        {
            role = _context.Roles.Add(new Role(null, roleName, roleName)
            {
                IsStatic = isStatic,
                IsDefault = isDefault
            }).Entity;
            _context.SaveChanges();
        }

        var existingPermissions = _context.Permissions.IgnoreQueryFilters()
            .OfType<RolePermissionSetting>()
            .Where(p => p.TenantId == null && p.RoleId == role.Id)
            .Select(p => p.Name)
            .ToHashSet();

        var missingPermissions = permissionNames
            .Where(name => !existingPermissions.Contains(name))
            .Select(name => new RolePermissionSetting
            {
                TenantId = null,
                Name = name,
                IsGranted = true,
                RoleId = role.Id
            })
            .ToList();

        if (missingPermissions.Any())
        {
            _context.Permissions.AddRange(missingPermissions);
            _context.SaveChanges();
        }

        return role;
    }

    private void EnsureUser(string userName, string name, string surname, string email, string password, Role role)
    {
        var existingUser = _context.Users.IgnoreQueryFilters()
            .FirstOrDefault(u => u.TenantId == null && u.UserName == userName);

        if (existingUser != null)
        {
            return;
        }

        var user = new User
        {
            TenantId = null,
            UserName = userName,
            Name = name,
            Surname = surname,
            EmailAddress = email,
            IsEmailConfirmed = true,
            IsActive = true
        };

        var hasher = new PasswordHasher<User>(new OptionsWrapper<PasswordHasherOptions>(new PasswordHasherOptions()));
        user.Password = hasher.HashPassword(user, password);
        user.SetNormalizedNames();

        existingUser = _context.Users.Add(user).Entity;
        _context.SaveChanges();

        _context.UserRoles.Add(new UserRole(null, existingUser.Id, role.Id));
        _context.SaveChanges();
    }
}
