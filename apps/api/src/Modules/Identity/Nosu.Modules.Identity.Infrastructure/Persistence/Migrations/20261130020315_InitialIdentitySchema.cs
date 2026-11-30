using System;
using System.Net;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Nosu.Modules.Identity.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialIdentitySchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "identity");

            migrationBuilder.CreateTable(
                name: "outbox_messages",
                schema: "identity",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    occurred_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    type = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    content = table.Column<string>(type: "text", nullable: false),
                    processed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    error = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_outbox_messages", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "permissions",
                schema: "identity",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    code = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    module = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_permissions", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "roles",
                schema: "identity",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    code = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    scope = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    is_system = table.Column<bool>(type: "boolean", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_roles", x => x.id);
                    table.CheckConstraint("ck_roles_scope", "scope IN ('Platform', 'Household')");
                });

            migrationBuilder.CreateTable(
                name: "security_events",
                schema: "identity",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    event_type = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    session_id = table.Column<Guid>(type: "uuid", nullable: true),
                    ip_address = table.Column<IPAddress>(type: "inet", nullable: true),
                    user_agent = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: true),
                    correlation_id = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    metadata = table.Column<string>(type: "jsonb", nullable: true),
                    occurred_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_security_events", x => x.id);
                    table.CheckConstraint("ck_security_events_event_type", "event_type IN ('UserRegistered', 'LoginSucceeded', 'LoginFailed', 'AccountLockedOut', 'SessionRefreshed', 'RefreshTokenReuseDetected', 'LoggedOut', 'PasswordChanged', 'SessionsRevoked', 'RoleAssigned')");
                });

            migrationBuilder.CreateTable(
                name: "users",
                schema: "identity",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    email = table.Column<string>(type: "character varying(254)", maxLength: 254, nullable: false),
                    normalized_email = table.Column<string>(type: "character varying(254)", maxLength: 254, nullable: false),
                    display_name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    password_hash = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    security_stamp = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    password_changed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    email_confirmed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    access_failed_count = table.Column<int>(type: "integer", nullable: false),
                    last_access_failed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    lockout_end_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    last_login_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_users", x => x.id);
                    table.CheckConstraint("ck_users_access_failed_count_non_negative", "access_failed_count >= 0");
                    table.CheckConstraint("ck_users_status", "status IN ('Active', 'Disabled')");
                });

            migrationBuilder.CreateTable(
                name: "menu_items",
                schema: "identity",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    parent_id = table.Column<Guid>(type: "uuid", nullable: true),
                    code = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    label_key = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    route = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    icon = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    placement = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    sort_order = table.Column<int>(type: "integer", nullable: false),
                    required_permission_id = table.Column<Guid>(type: "uuid", nullable: true),
                    is_active = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_menu_items", x => x.id);
                    table.CheckConstraint("ck_menu_items_placement", "placement IN ('BottomNavigation', 'Overflow', 'Settings')");
                    table.ForeignKey(
                        name: "fk_menu_items_menu_items_parent_id",
                        column: x => x.parent_id,
                        principalSchema: "identity",
                        principalTable: "menu_items",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_menu_items_permissions_required_permission_id",
                        column: x => x.required_permission_id,
                        principalSchema: "identity",
                        principalTable: "permissions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "role_permissions",
                schema: "identity",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    role_id = table.Column<Guid>(type: "uuid", nullable: false),
                    permission_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_role_permissions", x => x.id);
                    table.ForeignKey(
                        name: "fk_role_permissions_permissions_permission_id",
                        column: x => x.permission_id,
                        principalSchema: "identity",
                        principalTable: "permissions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_role_permissions_roles_role_id",
                        column: x => x.role_id,
                        principalSchema: "identity",
                        principalTable: "roles",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "user_roles",
                schema: "identity",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    role_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_user_roles", x => x.id);
                    table.ForeignKey(
                        name: "fk_user_roles_roles_role_id",
                        column: x => x.role_id,
                        principalSchema: "identity",
                        principalTable: "roles",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_user_roles_users_user_id",
                        column: x => x.user_id,
                        principalSchema: "identity",
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "user_sessions",
                schema: "identity",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    ip_address = table.Column<IPAddress>(type: "inet", nullable: true),
                    user_agent = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    last_refreshed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    expires_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    revoked_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    revoked_reason = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_user_sessions", x => x.id);
                    table.CheckConstraint("ck_user_sessions_revoked_reason", "revoked_reason IS NULL OR revoked_reason IN ('Logout', 'PasswordChanged', 'RefreshTokenReuse', 'UserDisabled')");
                    table.ForeignKey(
                        name: "fk_user_sessions_users_user_id",
                        column: x => x.user_id,
                        principalSchema: "identity",
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "refresh_tokens",
                schema: "identity",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    session_id = table.Column<Guid>(type: "uuid", nullable: false),
                    token_hash = table.Column<byte[]>(type: "bytea", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    expires_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    used_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    replaced_by_token_id = table.Column<Guid>(type: "uuid", nullable: true),
                    revoked_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_refresh_tokens", x => x.id);
                    table.ForeignKey(
                        name: "fk_refresh_tokens_user_sessions_session_id",
                        column: x => x.session_id,
                        principalSchema: "identity",
                        principalTable: "user_sessions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                schema: "identity",
                table: "menu_items",
                columns: new[] { "id", "code", "icon", "is_active", "label_key", "parent_id", "placement", "required_permission_id", "route", "sort_order" },
                values: new object[] { new Guid("019ad000-0002-7000-8000-000000000011"), "admin", "shield", true, "menu.admin", null, "Settings", null, null, 110 });

            migrationBuilder.InsertData(
                schema: "identity",
                table: "permissions",
                columns: new[] { "id", "code", "created_at", "description", "module" },
                values: new object[,]
                {
                    { new Guid("019ad000-0001-7000-8000-000000000001"), "dashboard.access", new DateTimeOffset(new DateTime(2026, 11, 29, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "Acessar o painel inicial.", "dashboard" },
                    { new Guid("019ad000-0001-7000-8000-000000000002"), "households.access", new DateTimeOffset(new DateTime(2026, 11, 29, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "Acessar residências e membros.", "households" },
                    { new Guid("019ad000-0001-7000-8000-000000000003"), "chores.access", new DateTimeOffset(new DateTime(2026, 11, 29, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "Acessar tarefas domésticas.", "chores" },
                    { new Guid("019ad000-0001-7000-8000-000000000004"), "finance.access", new DateTimeOffset(new DateTime(2026, 11, 29, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "Acessar o módulo financeiro.", "finance" },
                    { new Guid("019ad000-0001-7000-8000-000000000005"), "calendar.access", new DateTimeOffset(new DateTime(2026, 11, 29, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "Acessar a agenda.", "calendar" },
                    { new Guid("019ad000-0001-7000-8000-000000000006"), "shopping.access", new DateTimeOffset(new DateTime(2026, 11, 29, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "Acessar a lista de compras.", "shopping" },
                    { new Guid("019ad000-0001-7000-8000-000000000007"), "issues.access", new DateTimeOffset(new DateTime(2026, 11, 29, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "Acessar reclamações e melhorias.", "issues" },
                    { new Guid("019ad000-0001-7000-8000-000000000008"), "goals.access", new DateTimeOffset(new DateTime(2026, 11, 29, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "Acessar metas.", "goals" },
                    { new Guid("019ad000-0001-7000-8000-000000000009"), "reminders.access", new DateTimeOffset(new DateTime(2026, 11, 29, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "Acessar pendências e lembretes.", "reminders" },
                    { new Guid("019ad000-0001-7000-8000-000000000010"), "identity.profile.manage", new DateTimeOffset(new DateTime(2026, 11, 29, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "Gerenciar o próprio perfil e senha.", "identity" },
                    { new Guid("019ad000-0001-7000-8000-000000000011"), "identity.users.read", new DateTimeOffset(new DateTime(2026, 11, 29, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "Consultar usuários da plataforma.", "identity" },
                    { new Guid("019ad000-0001-7000-8000-000000000012"), "identity.users.manage", new DateTimeOffset(new DateTime(2026, 11, 29, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "Gerenciar status e contas de usuários.", "identity" },
                    { new Guid("019ad000-0001-7000-8000-000000000013"), "identity.roles.manage", new DateTimeOffset(new DateTime(2026, 11, 29, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "Gerenciar papéis e permissões.", "identity" },
                    { new Guid("019ad000-0001-7000-8000-000000000014"), "identity.security-events.read", new DateTimeOffset(new DateTime(2026, 11, 29, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "Consultar eventos de auditoria e segurança.", "identity" }
                });

            migrationBuilder.InsertData(
                schema: "identity",
                table: "roles",
                columns: new[] { "id", "code", "created_at", "description", "is_system", "scope" },
                values: new object[,]
                {
                    { new Guid("019ad000-0000-7000-8000-000000000001"), "User", new DateTimeOffset(new DateTime(2026, 11, 29, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "Papel padrão de plataforma para usuários cadastrados.", true, "Platform" },
                    { new Guid("019ad000-0000-7000-8000-000000000002"), "SystemAdministrator", new DateTimeOffset(new DateTime(2026, 11, 29, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "Administrador global da plataforma Nōsu.", true, "Platform" }
                });

            migrationBuilder.InsertData(
                schema: "identity",
                table: "menu_items",
                columns: new[] { "id", "code", "icon", "is_active", "label_key", "parent_id", "placement", "required_permission_id", "route", "sort_order" },
                values: new object[,]
                {
                    { new Guid("019ad000-0002-7000-8000-000000000001"), "home", "home", true, "menu.home", null, "BottomNavigation", new Guid("019ad000-0001-7000-8000-000000000001"), "/", 10 },
                    { new Guid("019ad000-0002-7000-8000-000000000002"), "chores", "check-square", true, "menu.chores", null, "BottomNavigation", new Guid("019ad000-0001-7000-8000-000000000003"), "/chores", 20 },
                    { new Guid("019ad000-0002-7000-8000-000000000003"), "shopping", "shopping-cart", true, "menu.shopping", null, "BottomNavigation", new Guid("019ad000-0001-7000-8000-000000000006"), "/shopping", 30 },
                    { new Guid("019ad000-0002-7000-8000-000000000004"), "calendar", "calendar", true, "menu.calendar", null, "BottomNavigation", new Guid("019ad000-0001-7000-8000-000000000005"), "/calendar", 40 },
                    { new Guid("019ad000-0002-7000-8000-000000000005"), "finance", "wallet", true, "menu.finance", null, "Overflow", new Guid("019ad000-0001-7000-8000-000000000004"), "/finance", 50 },
                    { new Guid("019ad000-0002-7000-8000-000000000006"), "goals", "target", true, "menu.goals", null, "Overflow", new Guid("019ad000-0001-7000-8000-000000000008"), "/goals", 60 },
                    { new Guid("019ad000-0002-7000-8000-000000000007"), "issues", "message-square-warning", true, "menu.issues", null, "Overflow", new Guid("019ad000-0001-7000-8000-000000000007"), "/issues", 70 },
                    { new Guid("019ad000-0002-7000-8000-000000000008"), "reminders", "bell", true, "menu.reminders", null, "Overflow", new Guid("019ad000-0001-7000-8000-000000000009"), "/reminders", 80 },
                    { new Guid("019ad000-0002-7000-8000-000000000009"), "households", "house", true, "menu.households", null, "Settings", new Guid("019ad000-0001-7000-8000-000000000002"), "/settings/households", 90 },
                    { new Guid("019ad000-0002-7000-8000-000000000010"), "profile", "user", true, "menu.profile", null, "Settings", new Guid("019ad000-0001-7000-8000-000000000010"), "/settings/profile", 100 },
                    { new Guid("019ad000-0002-7000-8000-000000000012"), "admin.users", "users", true, "menu.admin.users", new Guid("019ad000-0002-7000-8000-000000000011"), "Settings", new Guid("019ad000-0001-7000-8000-000000000011"), "/admin/users", 111 },
                    { new Guid("019ad000-0002-7000-8000-000000000013"), "admin.security-events", "file-search", true, "menu.admin.security-events", new Guid("019ad000-0002-7000-8000-000000000011"), "Settings", new Guid("019ad000-0001-7000-8000-000000000014"), "/admin/security-events", 112 }
                });

            migrationBuilder.InsertData(
                schema: "identity",
                table: "role_permissions",
                columns: new[] { "id", "created_at", "permission_id", "role_id" },
                values: new object[,]
                {
                    { new Guid("019ad000-0003-7000-8000-000000000001"), new DateTimeOffset(new DateTime(2026, 11, 29, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), new Guid("019ad000-0001-7000-8000-000000000001"), new Guid("019ad000-0000-7000-8000-000000000001") },
                    { new Guid("019ad000-0003-7000-8000-000000000002"), new DateTimeOffset(new DateTime(2026, 11, 29, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), new Guid("019ad000-0001-7000-8000-000000000002"), new Guid("019ad000-0000-7000-8000-000000000001") },
                    { new Guid("019ad000-0003-7000-8000-000000000003"), new DateTimeOffset(new DateTime(2026, 11, 29, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), new Guid("019ad000-0001-7000-8000-000000000003"), new Guid("019ad000-0000-7000-8000-000000000001") },
                    { new Guid("019ad000-0003-7000-8000-000000000004"), new DateTimeOffset(new DateTime(2026, 11, 29, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), new Guid("019ad000-0001-7000-8000-000000000004"), new Guid("019ad000-0000-7000-8000-000000000001") },
                    { new Guid("019ad000-0003-7000-8000-000000000005"), new DateTimeOffset(new DateTime(2026, 11, 29, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), new Guid("019ad000-0001-7000-8000-000000000005"), new Guid("019ad000-0000-7000-8000-000000000001") },
                    { new Guid("019ad000-0003-7000-8000-000000000006"), new DateTimeOffset(new DateTime(2026, 11, 29, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), new Guid("019ad000-0001-7000-8000-000000000006"), new Guid("019ad000-0000-7000-8000-000000000001") },
                    { new Guid("019ad000-0003-7000-8000-000000000007"), new DateTimeOffset(new DateTime(2026, 11, 29, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), new Guid("019ad000-0001-7000-8000-000000000007"), new Guid("019ad000-0000-7000-8000-000000000001") },
                    { new Guid("019ad000-0003-7000-8000-000000000008"), new DateTimeOffset(new DateTime(2026, 11, 29, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), new Guid("019ad000-0001-7000-8000-000000000008"), new Guid("019ad000-0000-7000-8000-000000000001") },
                    { new Guid("019ad000-0003-7000-8000-000000000009"), new DateTimeOffset(new DateTime(2026, 11, 29, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), new Guid("019ad000-0001-7000-8000-000000000009"), new Guid("019ad000-0000-7000-8000-000000000001") },
                    { new Guid("019ad000-0003-7000-8000-000000000010"), new DateTimeOffset(new DateTime(2026, 11, 29, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), new Guid("019ad000-0001-7000-8000-000000000010"), new Guid("019ad000-0000-7000-8000-000000000001") },
                    { new Guid("019ad000-0003-7000-8000-000000000011"), new DateTimeOffset(new DateTime(2026, 11, 29, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), new Guid("019ad000-0001-7000-8000-000000000001"), new Guid("019ad000-0000-7000-8000-000000000002") },
                    { new Guid("019ad000-0003-7000-8000-000000000012"), new DateTimeOffset(new DateTime(2026, 11, 29, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), new Guid("019ad000-0001-7000-8000-000000000002"), new Guid("019ad000-0000-7000-8000-000000000002") },
                    { new Guid("019ad000-0003-7000-8000-000000000013"), new DateTimeOffset(new DateTime(2026, 11, 29, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), new Guid("019ad000-0001-7000-8000-000000000003"), new Guid("019ad000-0000-7000-8000-000000000002") },
                    { new Guid("019ad000-0003-7000-8000-000000000014"), new DateTimeOffset(new DateTime(2026, 11, 29, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), new Guid("019ad000-0001-7000-8000-000000000004"), new Guid("019ad000-0000-7000-8000-000000000002") },
                    { new Guid("019ad000-0003-7000-8000-000000000015"), new DateTimeOffset(new DateTime(2026, 11, 29, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), new Guid("019ad000-0001-7000-8000-000000000005"), new Guid("019ad000-0000-7000-8000-000000000002") },
                    { new Guid("019ad000-0003-7000-8000-000000000016"), new DateTimeOffset(new DateTime(2026, 11, 29, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), new Guid("019ad000-0001-7000-8000-000000000006"), new Guid("019ad000-0000-7000-8000-000000000002") },
                    { new Guid("019ad000-0003-7000-8000-000000000017"), new DateTimeOffset(new DateTime(2026, 11, 29, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), new Guid("019ad000-0001-7000-8000-000000000007"), new Guid("019ad000-0000-7000-8000-000000000002") },
                    { new Guid("019ad000-0003-7000-8000-000000000018"), new DateTimeOffset(new DateTime(2026, 11, 29, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), new Guid("019ad000-0001-7000-8000-000000000008"), new Guid("019ad000-0000-7000-8000-000000000002") },
                    { new Guid("019ad000-0003-7000-8000-000000000019"), new DateTimeOffset(new DateTime(2026, 11, 29, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), new Guid("019ad000-0001-7000-8000-000000000009"), new Guid("019ad000-0000-7000-8000-000000000002") },
                    { new Guid("019ad000-0003-7000-8000-000000000020"), new DateTimeOffset(new DateTime(2026, 11, 29, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), new Guid("019ad000-0001-7000-8000-000000000010"), new Guid("019ad000-0000-7000-8000-000000000002") },
                    { new Guid("019ad000-0003-7000-8000-000000000021"), new DateTimeOffset(new DateTime(2026, 11, 29, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), new Guid("019ad000-0001-7000-8000-000000000011"), new Guid("019ad000-0000-7000-8000-000000000002") },
                    { new Guid("019ad000-0003-7000-8000-000000000022"), new DateTimeOffset(new DateTime(2026, 11, 29, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), new Guid("019ad000-0001-7000-8000-000000000012"), new Guid("019ad000-0000-7000-8000-000000000002") },
                    { new Guid("019ad000-0003-7000-8000-000000000023"), new DateTimeOffset(new DateTime(2026, 11, 29, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), new Guid("019ad000-0001-7000-8000-000000000013"), new Guid("019ad000-0000-7000-8000-000000000002") },
                    { new Guid("019ad000-0003-7000-8000-000000000024"), new DateTimeOffset(new DateTime(2026, 11, 29, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), new Guid("019ad000-0001-7000-8000-000000000014"), new Guid("019ad000-0000-7000-8000-000000000002") }
                });

            migrationBuilder.CreateIndex(
                name: "ix_menu_items_parent_id",
                schema: "identity",
                table: "menu_items",
                column: "parent_id");

            migrationBuilder.CreateIndex(
                name: "ix_menu_items_required_permission_id",
                schema: "identity",
                table: "menu_items",
                column: "required_permission_id");

            migrationBuilder.CreateIndex(
                name: "uq_menu_items_code",
                schema: "identity",
                table: "menu_items",
                column: "code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_outbox_messages_processed_at",
                schema: "identity",
                table: "outbox_messages",
                column: "processed_at");

            migrationBuilder.CreateIndex(
                name: "uq_permissions_code",
                schema: "identity",
                table: "permissions",
                column: "code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_refresh_tokens_session_id",
                schema: "identity",
                table: "refresh_tokens",
                column: "session_id");

            migrationBuilder.CreateIndex(
                name: "uq_refresh_tokens_token_hash",
                schema: "identity",
                table: "refresh_tokens",
                column: "token_hash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_role_permissions_permission_id",
                schema: "identity",
                table: "role_permissions",
                column: "permission_id");

            migrationBuilder.CreateIndex(
                name: "uq_role_permissions_role_id_permission_id",
                schema: "identity",
                table: "role_permissions",
                columns: new[] { "role_id", "permission_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "uq_roles_code",
                schema: "identity",
                table: "roles",
                column: "code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_security_events_event_type_occurred_at",
                schema: "identity",
                table: "security_events",
                columns: new[] { "event_type", "occurred_at" });

            migrationBuilder.CreateIndex(
                name: "ix_security_events_user_id_occurred_at",
                schema: "identity",
                table: "security_events",
                columns: new[] { "user_id", "occurred_at" });

            migrationBuilder.CreateIndex(
                name: "ix_user_roles_role_id",
                schema: "identity",
                table: "user_roles",
                column: "role_id");

            migrationBuilder.CreateIndex(
                name: "uq_user_roles_user_id_role_id",
                schema: "identity",
                table: "user_roles",
                columns: new[] { "user_id", "role_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_user_sessions_user_id",
                schema: "identity",
                table: "user_sessions",
                column: "user_id",
                filter: "revoked_at IS NULL");

            migrationBuilder.CreateIndex(
                name: "uq_users_normalized_email",
                schema: "identity",
                table: "users",
                column: "normalized_email",
                unique: true,
                filter: "deleted_at IS NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "menu_items",
                schema: "identity");

            migrationBuilder.DropTable(
                name: "outbox_messages",
                schema: "identity");

            migrationBuilder.DropTable(
                name: "refresh_tokens",
                schema: "identity");

            migrationBuilder.DropTable(
                name: "role_permissions",
                schema: "identity");

            migrationBuilder.DropTable(
                name: "security_events",
                schema: "identity");

            migrationBuilder.DropTable(
                name: "user_roles",
                schema: "identity");

            migrationBuilder.DropTable(
                name: "user_sessions",
                schema: "identity");

            migrationBuilder.DropTable(
                name: "permissions",
                schema: "identity");

            migrationBuilder.DropTable(
                name: "roles",
                schema: "identity");

            migrationBuilder.DropTable(
                name: "users",
                schema: "identity");
        }
    }
}
