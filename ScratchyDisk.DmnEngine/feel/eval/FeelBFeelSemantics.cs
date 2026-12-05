using System;
using System.Collections.Generic;
using ScratchyDisk.DmnEngine.Feel.Functions;
using ScratchyDisk.DmnEngine.Feel.Types;

namespace ScratchyDisk.DmnEngine.Feel.Eval
{
    /// <summary>
    /// The result type a B-FEEL failure defaults to.
    /// </summary>
    internal enum FeelDefaultKind
    {
        Boolean,
        Number,
        String,
        DateTime,
        Date,
        Time,
        YearsMonthsDuration,
        DaysTimeDuration,
        Collection,
        Range
    }

    /// <summary>
    /// Type-specific defaults and conversions used by the DMN 1.6 B-FEEL dialect.
    /// In B-FEEL, null represents missing data only; an operation that fails
    /// returns a non-null default for its result type (DMN 1.6 section 11).
    /// </summary>
    internal static class FeelBFeelSemantics
    {
        public static object Default(FeelDefaultKind kind)
        {
            return kind switch
            {
                FeelDefaultKind.Boolean => false,
                FeelDefaultKind.Number => 0m,
                FeelDefaultKind.String => "",
                FeelDefaultKind.DateTime => new DateTimeOffset(1970, 1, 1, 0, 0, 0, TimeSpan.Zero),
                FeelDefaultKind.Date => new DateOnly(1970, 1, 1),
                FeelDefaultKind.Time => new FeelTime(0, 0, 0, TimeSpan.Zero),
                FeelDefaultKind.YearsMonthsDuration => new FeelYmDuration(0),
                FeelDefaultKind.DaysTimeDuration => TimeSpan.Zero,
                FeelDefaultKind.Collection => new List<object>(),
                FeelDefaultKind.Range => new FeelRange(0m, false, 0m, false),
                _ => null
            };
        }

        /// <summary>
        /// The B-FEEL number() function: a failed conversion becomes 0.
        /// </summary>
        public static decimal Number(object value)
        {
            if (value == null) return 0m;
            if (FeelValueComparer.IsNumeric(value)) return FeelValueComparer.ToDecimal(value);

            var converted = FeelBuiltInFunctions.Resolve("number", new[] { value });
            return converted is decimal number ? number : 0m;
        }

        /// <summary>
        /// The B-FEEL string() function: a failed conversion becomes the empty string.
        /// </summary>
        public static string String(object value)
        {
            if (value == null) return "";
            var converted = FeelBuiltInFunctions.Resolve("string", new[] { value });
            return converted as string ?? "";
        }

        /// <summary>
        /// The B-FEEL duration() function used by arithmetic coercion. A value
        /// that is not a duration and cannot be parsed becomes a zero duration
        /// of the requested kind.
        /// </summary>
        public static object Duration(object value, bool preferYearsMonths)
        {
            if (value is FeelYmDuration || value is TimeSpan) return value;

            if (value is string text)
            {
                var parsed = FeelBuiltInFunctions.Resolve("duration", new[] { text });
                if (parsed is FeelYmDuration || parsed is TimeSpan) return parsed;
            }

            return preferYearsMonths ? new FeelYmDuration(0) : TimeSpan.Zero;
        }
    }
}
