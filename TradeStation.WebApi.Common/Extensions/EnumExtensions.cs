using System;

namespace TradeStation.WebApi.Common.Extensions
{
    public static class EnumEx
    {
        public static TEnum Parse<TEnum>(string enumValue)
        {
            return (TEnum)Enum.Parse(typeof(TEnum), enumValue);
        }

        public static TEnum Parse<TEnum>(string enumValue, bool ignoreCase)
        {
            return (TEnum)Enum.Parse(typeof(TEnum), enumValue, ignoreCase);
        }

        public static string GetName<TEnum>(TEnum enumValue)
        {
            return Enum.GetName(typeof(TEnum), enumValue);
        }
    }
}
