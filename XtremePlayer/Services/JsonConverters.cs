using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace XtremePlayer.Services
{
    /// <summary>
    /// Converts numeric JSON tokens that IPTV panels may return as empty strings, null, or quoted numbers.
    /// </summary>
    public class TolerantIntConverter : JsonConverter<int>
    {
        public override int ReadJson(JsonReader reader, Type objectType, int existingValue, bool hasExistingValue, JsonSerializer serializer)
        {
            if (reader.TokenType == JsonToken.Null) return 0;
            if (reader.TokenType == JsonToken.Integer || reader.TokenType == JsonToken.Float)
                return Convert.ToInt32(reader.Value);
            if (reader.TokenType == JsonToken.Boolean)
                return Convert.ToBoolean(reader.Value) ? 1 : 0;
            if (reader.TokenType == JsonToken.String)
            {
                var str = reader.Value?.ToString()?.Trim();
                if (int.TryParse(str, out var i)) return i;
                if (double.TryParse(str, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out var d))
                    return (int)d;
                return 0;
            }
            return 0;
        }

        public override void WriteJson(JsonWriter writer, int value, JsonSerializer serializer)
        {
            writer.WriteValue(value);
        }
    }

    public class TolerantLongConverter : JsonConverter<long>
    {
        public override long ReadJson(JsonReader reader, Type objectType, long existingValue, bool hasExistingValue, JsonSerializer serializer)
        {
            if (reader.TokenType == JsonToken.Null) return 0L;
            if (reader.TokenType == JsonToken.Integer || reader.TokenType == JsonToken.Float)
                return Convert.ToInt64(reader.Value);
            if (reader.TokenType == JsonToken.String)
            {
                var str = reader.Value?.ToString()?.Trim();
                if (long.TryParse(str, out var l)) return l;
                if (double.TryParse(str, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out var d))
                    return (long)d;
                return 0L;
            }
            return 0L;
        }

        public override void WriteJson(JsonWriter writer, long value, JsonSerializer serializer)
        {
            writer.WriteValue(value);
        }
    }

    public class TolerantDoubleConverter : JsonConverter<double>
    {
        public override double ReadJson(JsonReader reader, Type objectType, double existingValue, bool hasExistingValue, JsonSerializer serializer)
        {
            if (reader.TokenType == JsonToken.Null) return 0d;
            if (reader.TokenType == JsonToken.Integer || reader.TokenType == JsonToken.Float)
                return Convert.ToDouble(reader.Value);
            if (reader.TokenType == JsonToken.String)
            {
                var str = reader.Value?.ToString()?.Trim();
                if (double.TryParse(str, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out var d))
                    return d;
                return 0d;
            }
            return 0d;
        }

        public override void WriteJson(JsonWriter writer, double value, JsonSerializer serializer)
        {
            writer.WriteValue(value);
        }
    }

    /// <summary>
    /// Handles string lists that some panels return as null or a single string instead of an array.
    /// </summary>
    public class FlexibleStringListConverter : JsonConverter<List<string>>
    {
        public override List<string> ReadJson(JsonReader reader, Type objectType, List<string>? existingValue, bool hasExistingValue, JsonSerializer serializer)
        {
            if (reader.TokenType == JsonToken.Null) return new List<string>();
            if (reader.TokenType == JsonToken.String)
            {
                var s = reader.Value?.ToString();
                return string.IsNullOrWhiteSpace(s) ? new List<string>() : new List<string> { s };
            }
            if (reader.TokenType == JsonToken.StartArray)
            {
                var arr = JArray.Load(reader);
                return arr.Values<string?>().Where(v => !string.IsNullOrWhiteSpace(v)).Cast<string>().ToList();
            }
            JToken.Load(reader);
            return new List<string>();
        }

        public override void WriteJson(JsonWriter writer, List<string>? value, JsonSerializer serializer)
        {
            serializer.Serialize(writer, value ?? new List<string>());
        }
    }

    /// <summary>
    /// Handles dictionaries that Xtream panels return as an empty array [] instead of {} when empty.
    /// </summary>
    public class FlexibleDictionaryConverter<TValue> : JsonConverter<Dictionary<string, TValue>>
    {
        public override Dictionary<string, TValue> ReadJson(JsonReader reader, Type objectType, Dictionary<string, TValue>? existingValue, bool hasExistingValue, JsonSerializer serializer)
        {
            if (reader.TokenType == JsonToken.Null)
                return new Dictionary<string, TValue>();

            if (reader.TokenType == JsonToken.StartArray)
            {
                JArray.Load(reader);
                return new Dictionary<string, TValue>();
            }

            if (reader.TokenType == JsonToken.StartObject)
            {
                var obj = JObject.Load(reader);
                return obj.ToObject<Dictionary<string, TValue>>(serializer) ?? new Dictionary<string, TValue>();
            }

            JToken.Load(reader);
            return new Dictionary<string, TValue>();
        }

        public override void WriteJson(JsonWriter writer, Dictionary<string, TValue>? value, JsonSerializer serializer)
        {
            serializer.Serialize(writer, value ?? new Dictionary<string, TValue>());
        }
    }
}
