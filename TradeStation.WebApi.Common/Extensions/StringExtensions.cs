using System;
using System.Collections.Generic;
using System.Linq;

namespace TradeStation.WebApi.Common.Extensions
{
    public static class StringExtensions
    {
        public static string CommaSeparated(this string[] values)
        {
            if (values is null)
            {
                throw new ArgumentNullException(nameof(values));
            }

            var commaSeparated = string.Empty;
            if (values?.Length > 0)
            {
                if (values.Length > 1)
                {
                    for (var i = 0; i < values.Length - 1; i++)
                    {
                        commaSeparated += $"{values[i]},";
                    }
                    commaSeparated += values[values.Length - 1];
                }
                else
                {
                    commaSeparated = values[0];
                }
            }
            return commaSeparated;
        }

        public static string CommaSeparated(this IEnumerable<string> values)
        {
            if (values is null)
            {
                throw new ArgumentNullException(nameof(values));
            }
            return values.ToArray().CommaSeparated();
        }

        public static string RemoveSpaces(this string value)
        {
            if (value is null)
            {
                throw new ArgumentNullException(nameof(value));
            }
            return value.Replace(" ", string.Empty);
        }

        public static string ExtractBetween(this string source, string leftText, string rightText)
        {
            if (source is null)
            {
                throw new ArgumentNullException(nameof(source));
            }
            if (string.IsNullOrEmpty(leftText))
            {
                throw new ArgumentNullException(nameof(leftText));
            }
            if (string.IsNullOrEmpty(rightText))
            {
                throw new ArgumentNullException(nameof(rightText));
            }

            var startIndex = source.IndexOf(leftText);
            if (startIndex >= 0)
            {
                int length;
                startIndex += leftText.Length;
                var endIndex = source.IndexOf(rightText, startIndex + 1);

                if (endIndex >= 0)
                {
                    length = endIndex - startIndex;
                    if (length > 0)
                    {
                        return source.Substring(startIndex, length);
                    }
                }
            }

            return string.Empty;
        }

        public static string RedactAccessToken(this string requestUri)
        {
            // redact access token from uri - ASSUMES TOKEN IS AT THE END OF THE URI
            if (!string.IsNullOrEmpty(requestUri))
            {               
                const string accessToken = "access_token=";
                var accessTokenStartIndex = requestUri.ToLower().IndexOf(accessToken);
                if (accessTokenStartIndex >= 0)
                {
                    return requestUri.Substring(0, accessTokenStartIndex + accessToken.Length) + "**********";
                }
            }

            return requestUri;
        }
    }
}
