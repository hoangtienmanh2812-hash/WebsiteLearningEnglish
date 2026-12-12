using EnglishLearning.Infrastructure.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EnglishLearning.Infrastructure.Migrations;

[DbContext(typeof(ApplicationDbContext))]
[Migration("20261212165000_AddWordleAnswerFlagAndCommonWords")]
public partial class AddWordleAnswerFlagAndCommonWords : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql(
            """
            IF OBJECT_ID(N'[dbo].[WordleWords]', N'U') IS NULL
            BEGIN
                THROW 51000, 'The WordleWords table must exist before applying this migration.', 1;
            END;

            IF COL_LENGTH(N'dbo.WordleWords', N'IsAnswer') IS NULL
            BEGIN
                ALTER TABLE [dbo].[WordleWords]
                    ADD [IsAnswer] bit NOT NULL
                        CONSTRAINT [DF_WordleWords_IsAnswer] DEFAULT ((1));
            END;
            """);

        migrationBuilder.Sql(
            """
            INSERT INTO [dbo].[WordleWords] ([Word], [Meaning], [IsActive], [IsAnswer])
            SELECT words.[Word], words.[Meaning], 1, words.[IsAnswer]
            FROM (VALUES
                ('ABOUT', N'về; khoảng', CAST(1 AS bit)),
                ('ABOVE', N'phía trên', CAST(1 AS bit)),
                ('AFTER', N'sau; sau khi', CAST(1 AS bit)),
                ('AGAIN', N'lại; một lần nữa', CAST(1 AS bit)),
                ('ALARM', N'báo động', CAST(1 AS bit)),
                ('ALIVE', N'còn sống', CAST(1 AS bit)),
                ('ALONE', N'một mình', CAST(1 AS bit)),
                ('ANGLE', N'góc', CAST(1 AS bit)),
                ('ANGRY', N'tức giận', CAST(1 AS bit)),
                ('BEACH', N'bãi biển', CAST(1 AS bit)),
                ('BLACK', N'màu đen', CAST(1 AS bit)),
                ('BREAD', N'bánh mì', CAST(1 AS bit)),
                ('CHAIR', N'ghế', CAST(1 AS bit)),
                ('CLEAN', N'sạch sẽ', CAST(1 AS bit)),
                ('CLEAR', N'rõ ràng', CAST(1 AS bit)),
                ('DREAM', N'giấc mơ; mơ', CAST(1 AS bit)),
                ('EARTH', N'trái đất', CAST(1 AS bit)),
                ('HAPPY', N'hạnh phúc; vui vẻ', CAST(1 AS bit)),
                ('HEART', N'trái tim', CAST(1 AS bit)),
                ('HOUSE', N'ngôi nhà', CAST(1 AS bit)),
                ('LIGHT', N'ánh sáng; nhẹ', CAST(1 AS bit)),
                ('MUSIC', N'âm nhạc', CAST(1 AS bit)),
                ('PLANT', N'thực vật; trồng', CAST(1 AS bit)),
                ('WATER', N'nước', CAST(1 AS bit)),
                ('WORLD', N'thế giới', CAST(1 AS bit)),
                ('AGENT', N'đại lý; đặc vụ', CAST(0 AS bit)),
                ('AGREE', N'đồng ý', CAST(0 AS bit)),
                ('ALBUM', N'album', CAST(0 AS bit)),
                ('ALLOW', N'cho phép', CAST(0 AS bit)),
                ('ALONG', N'dọc theo', CAST(0 AS bit)),
                ('ALTER', N'thay đổi', CAST(0 AS bit)),
                ('AMONG', N'ở giữa', CAST(0 AS bit)),
                ('APART', N'tách rời; cách xa', CAST(0 AS bit)),
                ('APPLY', N'áp dụng; nộp đơn', CAST(0 AS bit)),
                ('ARISE', N'phát sinh; xuất hiện', CAST(0 AS bit)),
                ('AUDIO', N'âm thanh', CAST(0 AS bit)),
                ('AVOID', N'tránh', CAST(0 AS bit)),
                ('AWARE', N'nhận thức; biết', CAST(0 AS bit)),
                ('BADLY', N'tệ; nghiêm trọng', CAST(0 AS bit)),
                ('BASIC', N'cơ bản', CAST(0 AS bit)),
                ('BEGIN', N'bắt đầu', CAST(0 AS bit)),
                ('BELOW', N'bên dưới', CAST(0 AS bit)),
                ('BIRTH', N'sự ra đời', CAST(0 AS bit)),
                ('BLAME', N'đổ lỗi', CAST(0 AS bit)),
                ('BLANK', N'trống; để trống', CAST(0 AS bit)),
                ('BLIND', N'mù; làm mù', CAST(0 AS bit)),
                ('BLOCK', N'khối; chặn', CAST(0 AS bit)),
                ('BLOOD', N'máu', CAST(0 AS bit)),
                ('BOARD', N'tấm bảng; lên tàu', CAST(0 AS bit)),
                ('BONUS', N'tiền thưởng', CAST(0 AS bit)),
                ('BRAIN', N'não bộ', CAST(0 AS bit)),
                ('BRAND', N'nhãn hiệu', CAST(0 AS bit)),
                ('BREAK', N'làm vỡ; giờ nghỉ', CAST(0 AS bit)),
                ('BRIEF', N'ngắn gọn', CAST(0 AS bit)),
                ('BRING', N'mang đến', CAST(0 AS bit)),
                ('BROAD', N'rộng; bao quát', CAST(0 AS bit)),
                ('BROKE', N'đã làm vỡ; phá sản', CAST(0 AS bit)),
                ('BROWN', N'màu nâu', CAST(0 AS bit)),
                ('BUILD', N'xây dựng', CAST(0 AS bit)),
                ('BUILT', N'đã xây dựng', CAST(0 AS bit)),
                ('BUYER', N'người mua', CAST(0 AS bit)),
                ('CARRY', N'mang; chuyên chở', CAST(0 AS bit)),
                ('CATCH', N'bắt; đón', CAST(0 AS bit)),
                ('CAUSE', N'nguyên nhân; gây ra', CAST(0 AS bit)),
                ('CHAIN', N'dây chuyền; chuỗi', CAST(0 AS bit)),
                ('CHART', N'biểu đồ', CAST(0 AS bit)),
                ('CHASE', N'đuổi theo', CAST(0 AS bit)),
                ('CHEAP', N'rẻ', CAST(0 AS bit)),
                ('CHECK', N'kiểm tra; dấu kiểm', CAST(0 AS bit)),
                ('CHEST', N'ngực; rương', CAST(0 AS bit)),
                ('CHIEF', N'đứng đầu; thủ lĩnh', CAST(0 AS bit)),
                ('CHILD', N'trẻ em', CAST(0 AS bit)),
                ('CHINA', N'Trung Quốc', CAST(0 AS bit)),
                ('CIVIL', N'dân sự; lịch sự', CAST(0 AS bit)),
                ('CLAIM', N'tuyên bố; yêu cầu', CAST(0 AS bit)),
                ('CLASS', N'lớp học; tầng lớp', CAST(0 AS bit)),
                ('CLICK', N'nhấp chuột', CAST(0 AS bit)),
                ('CLOCK', N'đồng hồ', CAST(0 AS bit)),
                ('CLOSE', N'đóng; gần', CAST(0 AS bit)),
                ('COACH', N'huấn luyện viên', CAST(0 AS bit)),
                ('COAST', N'bờ biển', CAST(0 AS bit)),
                ('COULD', N'có thể', CAST(0 AS bit)),
                ('COUNT', N'đếm; số lượng', CAST(0 AS bit)),
                ('COURT', N'tòa án; sân', CAST(0 AS bit)),
                ('COVER', N'che phủ; bìa', CAST(0 AS bit)),
                ('CRAFT', N'nghề thủ công', CAST(0 AS bit)),
                ('CRASH', N'va chạm; sụp đổ', CAST(0 AS bit)),
                ('CREAM', N'kem; chất kem', CAST(0 AS bit)),
                ('CRIME', N'tội phạm', CAST(0 AS bit)),
                ('CROSS', N'băng qua; dấu chữ thập', CAST(0 AS bit)),
                ('CROWD', N'đám đông', CAST(0 AS bit)),
                ('CROWN', N'vương miện', CAST(0 AS bit)),
                ('CURVE', N'đường cong', CAST(0 AS bit)),
                ('CYCLE', N'chu kỳ; xe đạp', CAST(0 AS bit)),
                ('DAILY', N'hằng ngày', CAST(0 AS bit)),
                ('DANCE', N'nhảy; điệu nhảy', CAST(0 AS bit)),
                ('DEATH', N'cái chết', CAST(0 AS bit)),
                ('DELAY', N'trì hoãn; sự chậm trễ', CAST(0 AS bit)),
                ('DEPTH', N'độ sâu', CAST(0 AS bit)),
                ('DOUBT', N'nghi ngờ', CAST(0 AS bit)),
                ('DOZEN', N'một tá; mười hai', CAST(0 AS bit)),
                ('SMALL', N'nhỏ; bé', CAST(0 AS bit))
            ) AS words([Word], [Meaning], [IsAnswer])
            WHERE NOT EXISTS
            (
                SELECT 1
                FROM [dbo].[WordleWords] existing
                WHERE existing.[Word] = words.[Word]
            );
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
    }
}
