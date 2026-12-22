using Abp.Application.Navigation;
using Abp.Authorization;
using Abp.Localization;
using TOEIC.Authorization;

namespace TOEIC.Web.Startup;

/// <summary>
/// Menu web giảng viên (bám theo thiết kế Figma): Quản lý đề thi, Thống kê & Phân tích.
/// Các menu quản trị (Tenants/Users/Roles) chỉ hiện với tài khoản có quyền (admin).
/// </summary>
public class TOEICNavigationProvider : NavigationProvider
{
    public override void SetNavigation(INavigationProviderContext context)
    {
        context.Manager.MainMenu
            .AddItem(
                new MenuItemDefinition(
                    PageNames.Exams,
                    new FixedLocalizableString("Quản lý đề thi"),
                    url: "Exams",
                    icon: "fas fa-file-word",
                    permissionDependency: new SimplePermissionDependency(PermissionNames.Pages_Exams)
                )
            ).AddItem(
                new MenuItemDefinition(
                    PageNames.Statistics,
                    new FixedLocalizableString("Thống kê & Phân tích"),
                    url: "Exams/Statistics",
                    icon: "fas fa-chart-bar",
                    permissionDependency: new SimplePermissionDependency(PermissionNames.Pages_Exams_Statistics)
                )
            ).AddItem(
                new MenuItemDefinition(
                    PageNames.Tenants,
                    L("Tenants"),
                    url: "Tenants",
                    icon: "fas fa-building",
                    permissionDependency: new SimplePermissionDependency(PermissionNames.Pages_Tenants)
                )
            ).AddItem(
                new MenuItemDefinition(
                    PageNames.Users,
                    L("Users"),
                    url: "Users",
                    icon: "fas fa-users",
                    permissionDependency: new SimplePermissionDependency(PermissionNames.Pages_Users)
                )
            ).AddItem(
                new MenuItemDefinition(
                    PageNames.Roles,
                    L("Roles"),
                    url: "Roles",
                    icon: "fas fa-theater-masks",
                    permissionDependency: new SimplePermissionDependency(PermissionNames.Pages_Roles)
                )
            );
    }

    private static ILocalizableString L(string name)
    {
        return new LocalizableString(name, TOEICConsts.LocalizationSourceName);
    }
}