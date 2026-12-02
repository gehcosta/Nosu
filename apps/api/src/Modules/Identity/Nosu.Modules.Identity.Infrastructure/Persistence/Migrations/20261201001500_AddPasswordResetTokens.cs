using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Nosu.Modules.Identity.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPasswordResetTokens : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_user_sessions_revoked_reason",
                schema: "identity",
                table: "user_sessions");

            migrationBuilder.DropCheckConstraint(
                name: "ck_security_events_event_type",
                schema: "identity",
                table: "security_events");

            migrationBuilder.CreateTable(
                name: "password_reset_tokens",
                schema: "identity",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    token_hash = table.Column<byte[]>(type: "bytea", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    expires_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    used_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    revoked_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_password_reset_tokens", x => x.id);
                    table.ForeignKey(
                        name: "fk_password_reset_tokens_users_user_id",
                        column: x => x.user_id,
                        principalSchema: "identity",
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.AddCheckConstraint(
                name: "ck_user_sessions_revoked_reason",
                schema: "identity",
                table: "user_sessions",
                sql: "revoked_reason IS NULL OR revoked_reason IN ('Logout', 'PasswordChanged', 'RefreshTokenReuse', 'UserDisabled', 'PasswordReset')");

            migrationBuilder.AddCheckConstraint(
                name: "ck_security_events_event_type",
                schema: "identity",
                table: "security_events",
                sql: "event_type IN ('UserRegistered', 'LoginSucceeded', 'LoginFailed', 'AccountLockedOut', 'SessionRefreshed', 'RefreshTokenReuseDetected', 'LoggedOut', 'PasswordChanged', 'SessionsRevoked', 'RoleAssigned', 'PasswordResetRequested', 'PasswordResetCompleted')");

            migrationBuilder.CreateIndex(
                name: "ix_password_reset_tokens_user_id_expires_at",
                schema: "identity",
                table: "password_reset_tokens",
                columns: new[] { "user_id", "expires_at" });

            migrationBuilder.CreateIndex(
                name: "uq_password_reset_tokens_token_hash",
                schema: "identity",
                table: "password_reset_tokens",
                column: "token_hash",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "password_reset_tokens",
                schema: "identity");

            migrationBuilder.DropCheckConstraint(
                name: "ck_user_sessions_revoked_reason",
                schema: "identity",
                table: "user_sessions");

            migrationBuilder.DropCheckConstraint(
                name: "ck_security_events_event_type",
                schema: "identity",
                table: "security_events");

            migrationBuilder.AddCheckConstraint(
                name: "ck_user_sessions_revoked_reason",
                schema: "identity",
                table: "user_sessions",
                sql: "revoked_reason IS NULL OR revoked_reason IN ('Logout', 'PasswordChanged', 'RefreshTokenReuse', 'UserDisabled')");

            migrationBuilder.AddCheckConstraint(
                name: "ck_security_events_event_type",
                schema: "identity",
                table: "security_events",
                sql: "event_type IN ('UserRegistered', 'LoginSucceeded', 'LoginFailed', 'AccountLockedOut', 'SessionRefreshed', 'RefreshTokenReuseDetected', 'LoggedOut', 'PasswordChanged', 'SessionsRevoked', 'RoleAssigned')");
        }
    }
}
