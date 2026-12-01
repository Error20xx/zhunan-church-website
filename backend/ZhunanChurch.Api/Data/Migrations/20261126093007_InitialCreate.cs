using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace ZhunanChurch.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "public");

            migrationBuilder.CreateTable(
                name: "testimonies",
                schema: "public",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    title = table.Column<string>(type: "text", nullable: false),
                    excerpt = table.Column<string>(type: "text", nullable: false),
                    author = table.Column<string>(type: "text", nullable: false),
                    category = table.Column<string>(type: "text", nullable: false),
                    date = table.Column<DateOnly>(type: "date", nullable: false),
                    image = table.Column<string>(type: "text", nullable: true),
                    featured = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    content = table.Column<string[]>(type: "text[]", nullable: false),
                    is_published = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_testimonies", x => x.id);
                    table.CheckConstraint("ck_testimonies_category", "category IN ('得救', '醫治', '特會心得')");
                });

            migrationBuilder.Sql("""
                ALTER TABLE public.testimonies ENABLE ROW LEVEL SECURITY;
                REVOKE ALL ON TABLE public.testimonies FROM anon, authenticated;
                REVOKE ALL ON SEQUENCE public.testimonies_id_seq FROM anon, authenticated;
                """);

            migrationBuilder.CreateIndex(
                name: "ix_testimonies_category",
                schema: "public",
                table: "testimonies",
                column: "category");

            migrationBuilder.CreateIndex(
                name: "ix_testimonies_published_featured_date",
                schema: "public",
                table: "testimonies",
                columns: new[] { "is_published", "featured", "date" });

            migrationBuilder.CreateIndex(
                name: "ix_testimonies_updated_at",
                schema: "public",
                table: "testimonies",
                column: "updated_at");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("ALTER TABLE public.testimonies DISABLE ROW LEVEL SECURITY;");

            migrationBuilder.DropTable(
                name: "testimonies",
                schema: "public");
        }
    }
}
