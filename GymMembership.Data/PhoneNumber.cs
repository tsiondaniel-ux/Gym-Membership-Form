using System.Text;

namespace GymMembership.Data
{
    /// <summary>
    /// Canonical storage format for phone numbers: whitespace and common separators
    /// (- . ( )) are removed, so "0911 234 567", "0911-234-567" and "0911234567" are equal.
    /// </summary>
    public static class PhoneNumber
    {
        public static string Normalize(string? phone)
        {
            if (string.IsNullOrEmpty(phone))
                return string.Empty;

            var builder = new StringBuilder(phone.Length);
            foreach (char c in phone)
            {
                if (char.IsWhiteSpace(c) || c is '-' or '.' or '(' or ')')
                    continue;

                builder.Append(c);
            }

            return builder.ToString();
        }
    }
}
