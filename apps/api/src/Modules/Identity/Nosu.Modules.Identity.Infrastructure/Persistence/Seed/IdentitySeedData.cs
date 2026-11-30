using Nosu.Modules.Identity.Domain.Authorization;

namespace Nosu.Modules.Identity.Infrastructure.Persistence.Seed;

internal static class IdentitySeedData
{
    internal static readonly DateTimeOffset SeedTimestamp = new(2026, 11, 29, 0, 0, 0, TimeSpan.Zero);

    // Deterministic UUIDv7-formatted IDs for migration HasData stability.
    internal static readonly RoleId UserRoleId = new(Guid.Parse("019ad000-0000-7000-8000-000000000001"));
    internal static readonly RoleId SystemAdministratorRoleId = new(Guid.Parse("019ad000-0000-7000-8000-000000000002"));

    internal static readonly PermissionId PermDashboardAccess = new(Guid.Parse("019ad000-0001-7000-8000-000000000001"));
    internal static readonly PermissionId PermHouseholdsAccess = new(Guid.Parse("019ad000-0001-7000-8000-000000000002"));
    internal static readonly PermissionId PermChoresAccess = new(Guid.Parse("019ad000-0001-7000-8000-000000000003"));
    internal static readonly PermissionId PermFinanceAccess = new(Guid.Parse("019ad000-0001-7000-8000-000000000004"));
    internal static readonly PermissionId PermCalendarAccess = new(Guid.Parse("019ad000-0001-7000-8000-000000000005"));
    internal static readonly PermissionId PermShoppingAccess = new(Guid.Parse("019ad000-0001-7000-8000-000000000006"));
    internal static readonly PermissionId PermIssuesAccess = new(Guid.Parse("019ad000-0001-7000-8000-000000000007"));
    internal static readonly PermissionId PermGoalsAccess = new(Guid.Parse("019ad000-0001-7000-8000-000000000008"));
    internal static readonly PermissionId PermRemindersAccess = new(Guid.Parse("019ad000-0001-7000-8000-000000000009"));
    internal static readonly PermissionId PermIdentityProfileManage = new(Guid.Parse("019ad000-0001-7000-8000-000000000010"));
    internal static readonly PermissionId PermIdentityUsersRead = new(Guid.Parse("019ad000-0001-7000-8000-000000000011"));
    internal static readonly PermissionId PermIdentityUsersManage = new(Guid.Parse("019ad000-0001-7000-8000-000000000012"));
    internal static readonly PermissionId PermIdentityRolesManage = new(Guid.Parse("019ad000-0001-7000-8000-000000000013"));
    internal static readonly PermissionId PermIdentitySecurityEventsRead = new(Guid.Parse("019ad000-0001-7000-8000-000000000014"));

    internal static readonly MenuItemId MenuHomeId = new(Guid.Parse("019ad000-0002-7000-8000-000000000001"));
    internal static readonly MenuItemId MenuChoresId = new(Guid.Parse("019ad000-0002-7000-8000-000000000002"));
    internal static readonly MenuItemId MenuShoppingId = new(Guid.Parse("019ad000-0002-7000-8000-000000000003"));
    internal static readonly MenuItemId MenuCalendarId = new(Guid.Parse("019ad000-0002-7000-8000-000000000004"));
    internal static readonly MenuItemId MenuFinanceId = new(Guid.Parse("019ad000-0002-7000-8000-000000000005"));
    internal static readonly MenuItemId MenuGoalsId = new(Guid.Parse("019ad000-0002-7000-8000-000000000006"));
    internal static readonly MenuItemId MenuIssuesId = new(Guid.Parse("019ad000-0002-7000-8000-000000000007"));
    internal static readonly MenuItemId MenuRemindersId = new(Guid.Parse("019ad000-0002-7000-8000-000000000008"));
    internal static readonly MenuItemId MenuHouseholdsId = new(Guid.Parse("019ad000-0002-7000-8000-000000000009"));
    internal static readonly MenuItemId MenuProfileId = new(Guid.Parse("019ad000-0002-7000-8000-000000000010"));
    internal static readonly MenuItemId MenuAdminId = new(Guid.Parse("019ad000-0002-7000-8000-000000000011"));
    internal static readonly MenuItemId MenuAdminUsersId = new(Guid.Parse("019ad000-0002-7000-8000-000000000012"));
    internal static readonly MenuItemId MenuAdminSecurityEventsId = new(Guid.Parse("019ad000-0002-7000-8000-000000000013"));

    internal static Role[] Roles =>
    [
        new(UserRoleId, Role.DefaultUserCode, RoleScope.Platform, "Papel padrão de plataforma para usuários cadastrados.", true, SeedTimestamp),
        new(SystemAdministratorRoleId, Role.SystemAdministratorCode, RoleScope.Platform, "Administrador global da plataforma Nōsu.", true, SeedTimestamp),
    ];

    internal static Permission[] Permissions =>
    [
        new(PermDashboardAccess, "dashboard.access", "dashboard", "Acessar o painel inicial.", SeedTimestamp),
        new(PermHouseholdsAccess, "households.access", "households", "Acessar residências e membros.", SeedTimestamp),
        new(PermChoresAccess, "chores.access", "chores", "Acessar tarefas domésticas.", SeedTimestamp),
        new(PermFinanceAccess, "finance.access", "finance", "Acessar o módulo financeiro.", SeedTimestamp),
        new(PermCalendarAccess, "calendar.access", "calendar", "Acessar a agenda.", SeedTimestamp),
        new(PermShoppingAccess, "shopping.access", "shopping", "Acessar a lista de compras.", SeedTimestamp),
        new(PermIssuesAccess, "issues.access", "issues", "Acessar reclamações e melhorias.", SeedTimestamp),
        new(PermGoalsAccess, "goals.access", "goals", "Acessar metas.", SeedTimestamp),
        new(PermRemindersAccess, "reminders.access", "reminders", "Acessar pendências e lembretes.", SeedTimestamp),
        new(PermIdentityProfileManage, "identity.profile.manage", "identity", "Gerenciar o próprio perfil e senha.", SeedTimestamp),
        new(PermIdentityUsersRead, "identity.users.read", "identity", "Consultar usuários da plataforma.", SeedTimestamp),
        new(PermIdentityUsersManage, "identity.users.manage", "identity", "Gerenciar status e contas de usuários.", SeedTimestamp),
        new(PermIdentityRolesManage, "identity.roles.manage", "identity", "Gerenciar papéis e permissões.", SeedTimestamp),
        new(PermIdentitySecurityEventsRead, "identity.security-events.read", "identity", "Consultar eventos de auditoria e segurança.", SeedTimestamp),
    ];

    internal static RolePermission[] RolePermissions =>
    [
        // User role permissions
        new(new(Guid.Parse("019ad000-0003-7000-8000-000000000001")), UserRoleId, PermDashboardAccess, SeedTimestamp),
        new(new(Guid.Parse("019ad000-0003-7000-8000-000000000002")), UserRoleId, PermHouseholdsAccess, SeedTimestamp),
        new(new(Guid.Parse("019ad000-0003-7000-8000-000000000003")), UserRoleId, PermChoresAccess, SeedTimestamp),
        new(new(Guid.Parse("019ad000-0003-7000-8000-000000000004")), UserRoleId, PermFinanceAccess, SeedTimestamp),
        new(new(Guid.Parse("019ad000-0003-7000-8000-000000000005")), UserRoleId, PermCalendarAccess, SeedTimestamp),
        new(new(Guid.Parse("019ad000-0003-7000-8000-000000000006")), UserRoleId, PermShoppingAccess, SeedTimestamp),
        new(new(Guid.Parse("019ad000-0003-7000-8000-000000000007")), UserRoleId, PermIssuesAccess, SeedTimestamp),
        new(new(Guid.Parse("019ad000-0003-7000-8000-000000000008")), UserRoleId, PermGoalsAccess, SeedTimestamp),
        new(new(Guid.Parse("019ad000-0003-7000-8000-000000000009")), UserRoleId, PermRemindersAccess, SeedTimestamp),
        new(new(Guid.Parse("019ad000-0003-7000-8000-000000000010")), UserRoleId, PermIdentityProfileManage, SeedTimestamp),

        // SystemAdministrator role permissions (all User + admin)
        new(new(Guid.Parse("019ad000-0003-7000-8000-000000000011")), SystemAdministratorRoleId, PermDashboardAccess, SeedTimestamp),
        new(new(Guid.Parse("019ad000-0003-7000-8000-000000000012")), SystemAdministratorRoleId, PermHouseholdsAccess, SeedTimestamp),
        new(new(Guid.Parse("019ad000-0003-7000-8000-000000000013")), SystemAdministratorRoleId, PermChoresAccess, SeedTimestamp),
        new(new(Guid.Parse("019ad000-0003-7000-8000-000000000014")), SystemAdministratorRoleId, PermFinanceAccess, SeedTimestamp),
        new(new(Guid.Parse("019ad000-0003-7000-8000-000000000015")), SystemAdministratorRoleId, PermCalendarAccess, SeedTimestamp),
        new(new(Guid.Parse("019ad000-0003-7000-8000-000000000016")), SystemAdministratorRoleId, PermShoppingAccess, SeedTimestamp),
        new(new(Guid.Parse("019ad000-0003-7000-8000-000000000017")), SystemAdministratorRoleId, PermIssuesAccess, SeedTimestamp),
        new(new(Guid.Parse("019ad000-0003-7000-8000-000000000018")), SystemAdministratorRoleId, PermGoalsAccess, SeedTimestamp),
        new(new(Guid.Parse("019ad000-0003-7000-8000-000000000019")), SystemAdministratorRoleId, PermRemindersAccess, SeedTimestamp),
        new(new(Guid.Parse("019ad000-0003-7000-8000-000000000020")), SystemAdministratorRoleId, PermIdentityProfileManage, SeedTimestamp),
        new(new(Guid.Parse("019ad000-0003-7000-8000-000000000021")), SystemAdministratorRoleId, PermIdentityUsersRead, SeedTimestamp),
        new(new(Guid.Parse("019ad000-0003-7000-8000-000000000022")), SystemAdministratorRoleId, PermIdentityUsersManage, SeedTimestamp),
        new(new(Guid.Parse("019ad000-0003-7000-8000-000000000023")), SystemAdministratorRoleId, PermIdentityRolesManage, SeedTimestamp),
        new(new(Guid.Parse("019ad000-0003-7000-8000-000000000024")), SystemAdministratorRoleId, PermIdentitySecurityEventsRead, SeedTimestamp),
    ];

    internal static MenuItem[] MenuItems =>
    [
        new(MenuHomeId, null, "home", "menu.home", "/", "home", MenuPlacement.BottomNavigation, 10, PermDashboardAccess, true),
        new(MenuChoresId, null, "chores", "menu.chores", "/chores", "check-square", MenuPlacement.BottomNavigation, 20, PermChoresAccess, true),
        new(MenuShoppingId, null, "shopping", "menu.shopping", "/shopping", "shopping-cart", MenuPlacement.BottomNavigation, 30, PermShoppingAccess, true),
        new(MenuCalendarId, null, "calendar", "menu.calendar", "/calendar", "calendar", MenuPlacement.BottomNavigation, 40, PermCalendarAccess, true),
        new(MenuFinanceId, null, "finance", "menu.finance", "/finance", "wallet", MenuPlacement.Overflow, 50, PermFinanceAccess, true),
        new(MenuGoalsId, null, "goals", "menu.goals", "/goals", "target", MenuPlacement.Overflow, 60, PermGoalsAccess, true),
        new(MenuIssuesId, null, "issues", "menu.issues", "/issues", "message-square-warning", MenuPlacement.Overflow, 70, PermIssuesAccess, true),
        new(MenuRemindersId, null, "reminders", "menu.reminders", "/reminders", "bell", MenuPlacement.Overflow, 80, PermRemindersAccess, true),
        new(MenuHouseholdsId, null, "households", "menu.households", "/settings/households", "house", MenuPlacement.Settings, 90, PermHouseholdsAccess, true),
        new(MenuProfileId, null, "profile", "menu.profile", "/settings/profile", "user", MenuPlacement.Settings, 100, PermIdentityProfileManage, true),
        new(MenuAdminId, null, "admin", "menu.admin", null, "shield", MenuPlacement.Settings, 110, null, true),
        new(MenuAdminUsersId, MenuAdminId, "admin.users", "menu.admin.users", "/admin/users", "users", MenuPlacement.Settings, 111, PermIdentityUsersRead, true),
        new(MenuAdminSecurityEventsId, MenuAdminId, "admin.security-events", "menu.admin.security-events", "/admin/security-events", "file-search", MenuPlacement.Settings, 112, PermIdentitySecurityEventsRead, true),
    ];
}
