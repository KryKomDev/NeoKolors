//
// NeoKolors
// Copyright (c) 2025 KryKom
//

using System.Globalization;
using JetBrains.Annotations;

namespace NeoKolors.Extensions;

public static partial class NameConvertor {

    /// <param name="name">The Pascal-cased enum name to be converted.</param>
    extension(string name) {

        /// <summary>
        ///     converts a string from snake to pascal case, e.g. "hello_world" -> "HelloWorld"
        /// </summary>
        [Pure]
        public string SnakeToPascal() {
            if (string.IsNullOrWhiteSpace(name))
                return string.Empty;

            return name.Replace('_', ' ')
                .Split(' ')
                .Select(x => x.CapitalizeFirst())
                .Aggregate((a, b) => a + b);
        }

        /// <summary>
        ///     converts a string to snake case, e.g. "HelloWorld" -> "hello_world"
        /// </summary>
        [Pure]
        public string PascalToSnake() {
            return string.IsNullOrWhiteSpace(name)
                ? string.Empty
                : name.Aggregate(
                    "",
                    (current, c) => current + (char.IsUpper(c)
                        ? "_" + char.ToLower(c, CultureInfo.InvariantCulture)
                        : c)
                )[1..];
        }

        /// <summary>
        ///     converts a string from snake case to camel case, e.g. "hello_world" -> "helloWorld"
        /// </summary>
        [Pure]
        public string SnakeToCamel() {
            if (string.IsNullOrWhiteSpace(name))
                return string.Empty;

            return name.Split('_')
                .Select(x => x.CapitalizeFirst())
                .Join("")
                .DecapitalizeFirst();
        }

        /// <summary>
        ///     converts a string from space case to camel case, e.g. "hello world" -> "helloWorld"
        /// </summary>
        [Pure]
        public string SpaceToCamel() {
            if (string.IsNullOrWhiteSpace(name))
                return string.Empty;

            return name.Split(' ')
                .Select(x => x.CapitalizeFirst())
                .Aggregate((a, b) => a + b)
                .DecapitalizeFirst();
        }

        /// <summary>
        ///     converts a string from snake case to kebab case, e.g. "hello_world" -> "hello-world"
        /// </summary>
        [Pure]
        public string SnakeToKebab() {
            if (string.IsNullOrWhiteSpace(name))
                return string.Empty;

            return name.Split('_')
                .Aggregate((a, b) => a + '-' + b);
        }

        /// <summary>
        ///     Converts a string from snake case to dot case, e.g. "hello_world" -> "hello.world".
        /// </summary>
        [Pure]
        public string ToDotCase() {
            if (string.IsNullOrWhiteSpace(name))
                return string.Empty;

            return name.Split('_')
                .Aggregate((a, b) => a + '.' + b);
        }

        /// <summary>
        ///     converts a string from snake case to space case, e.g. "hello_world" -> "Hello World"
        /// </summary>
        [Pure]
        public string SnakeToSpace() {
            if (string.IsNullOrWhiteSpace(name))
                return string.Empty;

            return name.Split('_')
                .Select(x => x.CapitalizeFirst())
                .Aggregate((a, b) => a + ' ' + b);
        }

        /// <summary>
        ///     Separates a Pascal-cased enum name into individual words separated by spaces, e.g.
        ///     "EnumValueName" -> "Enum Value Name".
        /// </summary>
        /// <returns>A string where spaces separate individual words.</returns>
        [Pure]
        public string EnumToSpace() {
            if (string.IsNullOrWhiteSpace(name))
                return string.Empty;

            return name.Split('_')
                .Select(x => x.ToLower(CultureInfo.InvariantCulture).CapitalizeFirst())
                .Join(" ");
        }

        /// <summary>
        ///     converts a string from camel case to snake case, e.g. "helloWorld" -> "hello-world"
        /// </summary>
        [Pure]
        public string CamelToKebab() {
            if (string.IsNullOrWhiteSpace(name))
                return string.Empty;

            return name.Aggregate(
                "",
                (current, c) => current + (
                    current.Length != 0
                        ? char.IsUpper(c)
                            ? "-" + char.ToLower(c, CultureInfo.InvariantCulture)
                            : c
                        : char.ToLower(c, CultureInfo.InvariantCulture)
                )
            );
        }

        /// <summary>
        ///     converts a string from camel case to kebab case, e.g. "HelloWorld" -> "hello-world"
        /// </summary>
        [Pure]
        public string PascalToKebab() {
            return string.IsNullOrWhiteSpace(name)
                ? string.Empty
                : name.Aggregate(
                    "",
                    (current, c) => current + (char.IsUpper(c)
                        ? "-" + char.ToLower(c, CultureInfo.InvariantCulture)
                        : c)
                )[1..];
        }

        /// <summary>
        ///     converts a string from enum case to kebab case, e.g. "HELLO_WORLD" -> "hello-world"
        /// </summary>
        [Pure]
        public string EnumToKebab() =>
            string.IsNullOrWhiteSpace(name)
                ? string.Empty
                : name.Replace('_', '-').ToLower(CultureInfo.InvariantCulture);
    }

}