using System.Text.Json;
using System.Text.Json.Serialization;

namespace Library.Api.Common;

/// <summary>
/// Cột thời điểm lưu UTC nhưng EF đọc ra <see cref="DateTimeKind.Unspecified"/>, JSON mặc định sẽ thiếu hậu tố "Z"
/// và trình duyệt hiểu nhầm là giờ địa phương (lệch 7 tiếng). Luôn ghi kèm "Z".
/// </summary>
public class UtcDateTimeJsonConverter : JsonConverter<DateTime>
{
    public override DateTime Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        => reader.GetDateTime().ToUniversalTime();

    public override void Write(Utf8JsonWriter writer, DateTime value, JsonSerializerOptions options)
        => writer.WriteStringValue(DateTime.SpecifyKind(value, DateTimeKind.Utc));
}
