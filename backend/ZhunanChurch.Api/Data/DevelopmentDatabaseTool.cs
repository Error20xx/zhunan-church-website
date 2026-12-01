using Microsoft.EntityFrameworkCore;
using Npgsql;
using ZhunanChurch.Api.Models;

namespace ZhunanChurch.Api.Data;

public static class DevelopmentDatabaseTool
{
    private static readonly Testimony[] SeedRows =
    [
        new()
        {
            Title = "測試見證 A：在愛裡重新開始",
            Excerpt = "一段虛構的生命故事，描述一個人在信仰中重新找到盼望。",
            Author = "測試作者 A",
            Category = "得救",
            Date = new DateOnly(2026, 1, 10),
            Featured = true,
            Content = ["這是測試見證 A 的第一段虛構內容。", "這是測試見證 A 的第二段虛構內容。"],
            IsPublished = true
        },
        new()
        {
            Title = "測試見證 B：走過低谷的光",
            Excerpt = "一段虛構的醫治故事，描述在陪伴中慢慢恢復的過程。",
            Author = "測試作者 B",
            Category = "醫治",
            Date = new DateOnly(2026, 1, 11),
            Featured = false,
            Content = ["這是測試見證 B 的第一段虛構內容。", "這是測試見證 B 的第二段虛構內容。"],
            IsPublished = true
        },
        new()
        {
            Title = "測試見證 C：特會中的新眼光",
            Excerpt = "一段虛構的特會心得，描述一次學習與更新的經驗。",
            Author = "測試作者 C",
            Category = "特會心得",
            Date = new DateOnly(2026, 1, 12),
            Featured = true,
            Content = ["這是測試見證 C 的第一段虛構內容。", "這是測試見證 C 的第二段虛構內容。"],
            IsPublished = true
        },
        new()
        {
            Title = "測試見證 D：學習相信",
            Excerpt = "一段尚未發布的虛構得救故事。",
            Author = "測試作者 D",
            Category = "得救",
            Date = new DateOnly(2026, 1, 13),
            Featured = false,
            Content = ["這是測試見證 D 的第一段虛構內容。", "這是測試見證 D 的第二段虛構內容。"],
            IsPublished = false
        },
        new()
        {
            Title = "測試見證 E：一步一步恢復",
            Excerpt = "一段尚未發布的虛構醫治故事。",
            Author = "測試作者 E",
            Category = "醫治",
            Date = new DateOnly(2026, 1, 14),
            Featured = false,
            Content = ["這是測試見證 E 的第一段虛構內容。", "這是測試見證 E 的第二段虛構內容。"],
            IsPublished = false
        }
    ];

    public static async Task<int> RunAsync(IServiceProvider services, string command)
    {
        if (command == "--database-preflight")
        {
            await PreflightAsync(services);
            return 0;
        }

        if (command == "--seed-dev-data")
        {
            await SeedAsync(services);
            return 0;
        }

        if (command == "--verify-dev-data")
        {
            await VerifyAsync(services);
            return 0;
        }

        return 1;
    }

    private static async Task PreflightAsync(IServiceProvider services)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await using var connection = (NpgsqlConnection)db.Database.GetDbConnection();
        await connection.OpenAsync();

        await using (var command = new NpgsqlCommand("SELECT current_database(), current_user", connection))
        await using (var reader = await command.ExecuteReaderAsync())
        {
            await reader.ReadAsync();
            Console.WriteLine("DATABASE_CONNECTION=OK");
            Console.WriteLine($"DATABASE_NAME={reader.GetString(0)}");
            Console.WriteLine($"DATABASE_ROLE={reader.GetString(1)}");
        }

        await using var check = new NpgsqlCommand("""
            WITH objects AS (
                SELECT
                    to_regclass('public.testimonies') AS testimony_oid,
                    to_regclass('public.testimonies_id_seq') AS sequence_oid
            )
            SELECT
                testimony_oid IS NOT NULL,
                to_regclass('public."__EFMigrationsHistory"') IS NOT NULL,
                CASE WHEN testimony_oid IS NULL THEN false ELSE (SELECT relrowsecurity FROM pg_class WHERE oid = testimony_oid) END,
                CASE WHEN testimony_oid IS NULL THEN false ELSE has_table_privilege('anon', testimony_oid, 'SELECT') END,
                CASE WHEN testimony_oid IS NULL THEN false ELSE has_table_privilege('authenticated', testimony_oid, 'SELECT') END,
                CASE WHEN testimony_oid IS NULL THEN false ELSE has_table_privilege('anon', testimony_oid, 'INSERT') END,
                CASE WHEN testimony_oid IS NULL THEN false ELSE has_table_privilege('authenticated', testimony_oid, 'INSERT') END,
                CASE WHEN sequence_oid IS NULL THEN false ELSE has_sequence_privilege('anon', sequence_oid, 'USAGE') END,
                CASE WHEN sequence_oid IS NULL THEN false ELSE has_sequence_privilege('authenticated', sequence_oid, 'USAGE') END
            FROM objects
            """, connection);
        await using var result = await check.ExecuteReaderAsync();
        await result.ReadAsync();
        Console.WriteLine($"TESTIMONIES_EXISTS={result.GetBoolean(0)}");
        Console.WriteLine($"MIGRATION_HISTORY_EXISTS={result.GetBoolean(1)}");
        Console.WriteLine($"RLS_ENABLED={result.GetBoolean(2)}");
        Console.WriteLine($"ANON_SELECT={result.GetBoolean(3)}");
        Console.WriteLine($"AUTHENTICATED_SELECT={result.GetBoolean(4)}");
        Console.WriteLine($"ANON_INSERT={result.GetBoolean(5)}");
        Console.WriteLine($"AUTHENTICATED_INSERT={result.GetBoolean(6)}");
        Console.WriteLine($"ANON_SEQUENCE_USAGE={result.GetBoolean(7)}");
        Console.WriteLine($"AUTHENTICATED_SEQUENCE_USAGE={result.GetBoolean(8)}");
        var testimoniesExists = result.GetBoolean(0);
        var migrationHistoryExists = result.GetBoolean(1);
        await result.DisposeAsync();

        if (testimoniesExists || migrationHistoryExists)
        {
            await using var history = new NpgsqlCommand("SELECT \"MigrationId\" FROM public.\"__EFMigrationsHistory\" ORDER BY \"MigrationId\"", connection);
            await using var historyReader = await history.ExecuteReaderAsync();
            while (await historyReader.ReadAsync())
            {
                Console.WriteLine($"MIGRATION_ID={historyReader.GetString(0)}");
            }
        }
        await using var roles = new NpgsqlCommand("""
            SELECT
                has_table_privilege('service_role', 'public.testimonies', 'SELECT'),
                has_table_privilege('service_role', 'public.testimonies', 'INSERT'),
                has_sequence_privilege('service_role', 'public.testimonies_id_seq', 'USAGE'),
                has_table_privilege(current_user, 'public.testimonies', 'SELECT'),
                has_table_privilege(current_user, 'public.testimonies', 'INSERT'),
                EXISTS (
                    SELECT 1
                    FROM aclexplode((SELECT relacl FROM pg_class WHERE oid = 'public.testimonies'::regclass))
                    WHERE grantee = 0
                      AND privilege_type IN ('SELECT', 'INSERT', 'UPDATE', 'DELETE')
                )
            """, connection);
        await using var roleResult = await roles.ExecuteReaderAsync();
        await roleResult.ReadAsync();
        Console.WriteLine($"SERVICE_ROLE_SELECT={roleResult.GetBoolean(0)}");
        Console.WriteLine($"SERVICE_ROLE_INSERT={roleResult.GetBoolean(1)}");
        Console.WriteLine($"SERVICE_ROLE_SEQUENCE_USAGE={roleResult.GetBoolean(2)}");
        Console.WriteLine($"BACKEND_ROLE_SELECT={roleResult.GetBoolean(3)}");
        Console.WriteLine($"BACKEND_ROLE_INSERT={roleResult.GetBoolean(4)}");
        Console.WriteLine($"PUBLIC_DIRECT_PRIVILEGE={roleResult.GetBoolean(5)}");
    }

    private static async Task SeedAsync(IServiceProvider services)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        foreach (var row in SeedRows)
        {
            if (!await db.Testimonies.AnyAsync(item => item.Title == row.Title))
            {
                db.Testimonies.Add(row);
            }
        }

        await db.SaveChangesAsync();
        Console.WriteLine($"SEED_COMPLETED={SeedRows.Length}");
    }

    private static async Task VerifyAsync(IServiceProvider services)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var all = await db.Testimonies.AsNoTracking().ToListAsync();
        var published = all.Count(item => item.IsPublished);
        var featuredPublished = all.Count(item => item.IsPublished && item.Featured);
        var unpublished = all.Count(item => !item.IsPublished);
        var categories = all.Select(item => item.Category).Distinct().Order().ToArray();
        var hasStringArray = all.All(item => item.Content.Length >= 2);
        var hasDateOnly = all.All(item => item.Date != default);
        var hasUtcDateTime = all.All(item => item.CreatedAt.Kind == DateTimeKind.Utc && item.UpdatedAt.Kind == DateTimeKind.Utc);

        Console.WriteLine($"ALL_COUNT={all.Count}");
        Console.WriteLine($"PUBLISHED_COUNT={published}");
        Console.WriteLine($"PUBLISHED_FEATURED_COUNT={featuredPublished}");
        Console.WriteLine($"UNPUBLISHED_COUNT={unpublished}");
        Console.WriteLine($"CATEGORIES={string.Join(',', categories)}");
        Console.WriteLine($"CONTENT_STRING_ARRAY={hasStringArray}");
        Console.WriteLine($"DATEONLY_READABLE={hasDateOnly}");
        Console.WriteLine($"UTC_DATETIME_READABLE={hasUtcDateTime}");
        Console.WriteLine($"AUTO_IDS={all.All(item => item.Id > 0)}");

        await using var transaction = await db.Database.BeginTransactionAsync();
        db.Testimonies.Add(new Models.Testimony
        {
            Title = "測試無效分類",
            Excerpt = "此筆資料只用於驗證 CHECK constraint，會回滾。",
            Author = "測試工具",
            Category = "不合法分類",
            Date = new DateOnly(2026, 1, 15),
            Content = ["無效資料測試段落一", "無效資料測試段落二"]
        });
        try
        {
            await db.SaveChangesAsync();
            Console.WriteLine("INVALID_CATEGORY_REJECTED=False");
        }
        catch (DbUpdateException)
        {
            Console.WriteLine("INVALID_CATEGORY_REJECTED=True");
        }

        await transaction.RollbackAsync();
    }
}
