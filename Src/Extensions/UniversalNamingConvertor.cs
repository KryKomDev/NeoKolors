// NeoKolors
// Copyright (c) 2025 KryKom

using System.Globalization;

namespace NeoKolors.Extensions;

public static class UniversalNamingConvertor {

    public static string Convert(this string s, NamingCase source, NamingCase target) => FromTokens(Tokenize(s, source), target);

    private static string[] Tokenize(string s, NamingCase source) {
        return source switch {
            NamingCase.CAMEL           => TokenizeCamel(s),
            NamingCase.PASCAL          => TokenizePascal(s),
            NamingCase.SNAKE           => TokenizeSnake(s),
            NamingCase.SCREAMING_SNAKE => TokenizeScreamingSnake(s),
            NamingCase.KEBAB           => TokenizeKebab(s),
            NamingCase.SPACED_CAMEL    => TokenizeSpacedCamel(s),
            NamingCase.TRAIN           => TokenizeTrain(s),
            _                          => throw new ArgumentOutOfRangeException(nameof(source), source, null)
        };
    }

    private static string FromTokens(string[] tokens, NamingCase target) {
        return target switch {
            NamingCase.CAMEL           => FromTokensCamel(tokens),
            NamingCase.PASCAL          => FromTokensPascal(tokens),
            NamingCase.SNAKE           => FromTokensSnake(tokens),
            NamingCase.SCREAMING_SNAKE => FromTokensScreamingSnake(tokens),
            NamingCase.KEBAB           => FromTokensKebab(tokens),
            NamingCase.SPACED_CAMEL    => FromTokensSpacedCamel(tokens),
            NamingCase.TRAIN           => FromTokensTrain(tokens),
            _                          => throw new ArgumentOutOfRangeException(nameof(target), target, null)
        };
    }

    private static string[] TokenizeCamel(string str) {
        List<string> tokens = [];

        var currentToken = "";

        foreach (var c in str) {
            if (char.IsUpper(c)) {
                tokens.Add(currentToken);
                currentToken = "";
            }

            currentToken += char.ToLower(c, CultureInfo.InvariantCulture);
        }

        tokens.Add(currentToken);

        return [.. tokens];
    }

    private static string[] TokenizePascal(string str) {
        List<string> tokens       = [];
        var          currentToken = "";

        foreach (var c in str) {
            if (char.IsUpper(c) && currentToken.Length > 0) {
                tokens.Add(currentToken);
                currentToken = "";
            }

            currentToken += char.ToLower(c, CultureInfo.InvariantCulture);
        }

        if (currentToken.Length > 0)
            tokens.Add(currentToken);

        return [.. tokens];
    }

    private static string[] TokenizeSnake(string str) {
        return [
            .. str.Split('_')
                .Select(s => s.ToLower(CultureInfo.InvariantCulture))
                .Where(s => s.Length > 0)
        ];
    }

    private static string[] TokenizeScreamingSnake(string str) {
        return [
            .. str.Split('_')
                .Select(s => s.ToLower(CultureInfo.InvariantCulture))
                .Where(s => s.Length > 0)
        ];
    }

    private static string[] TokenizeKebab(string str) {
        return [
            .. str.Split('-')
                .Select(s => s.ToLower(CultureInfo.InvariantCulture))
                .Where(s => s.Length > 0)
        ];
    }

    private static string[] TokenizeSpacedCamel(string str) {
        return [
            .. str.Split(' ')
                .Select(s => s.ToLower(CultureInfo.InvariantCulture))
                .Where(s => s.Length > 0)
        ];
    }

    private static string[] TokenizeTrain(string str) {
        return [
            .. str.Split('-')
                .Select(s => s.ToLower(CultureInfo.InvariantCulture))
                .Where(s => s.Length > 0)
        ];
    }

    private static string FromTokensCamel(string[] tokens) {
        if (tokens.Length == 0)
            return string.Empty;

        var result = tokens[0].ToLower(CultureInfo.InvariantCulture);

        for (var i = 1; i < tokens.Length; i++)
            if (tokens[i].Length > 0)
                result += char.ToUpper(tokens[i][0], CultureInfo.InvariantCulture) +
                    tokens[i][1..].ToLowerInvariant();

        return result;
    }

    private static string FromTokensPascal(string[] tokens) {
        if (tokens.Length == 0)
            return string.Empty;

        var result = "";

        foreach (var token in tokens)
            if (token.Length > 0)
                result += char.ToUpper(token[0], CultureInfo.InvariantCulture) + token[1..].ToLower(CultureInfo.InvariantCulture);

        return result;
    }

    private static string FromTokensSnake(string[] tokens) {
        return string.Join("_", tokens.Select(t => t.ToLower(CultureInfo.InvariantCulture)));
    }

    private static string FromTokensScreamingSnake(string[] tokens) {
        return string.Join("_", tokens.Select(t => t.ToUpper(CultureInfo.InvariantCulture)));
    }

    private static string FromTokensKebab(string[] tokens) {
        return string.Join("-", tokens.Select(t => t.ToLower(CultureInfo.InvariantCulture)));
    }

    private static string FromTokensSpacedCamel(string[] tokens) {
        if (tokens.Length == 0)
            return string.Empty;

        var result = tokens[0].ToLower(CultureInfo.InvariantCulture);

        for (var i = 1; i < tokens.Length; i++)
            if (tokens[i].Length > 0)
                result += " " + char.ToUpper(tokens[i][0], CultureInfo.InvariantCulture) +
                    tokens[i][1..].ToLower(CultureInfo.InvariantCulture);

        return result;
    }

    private static string FromTokensTrain(string[] tokens) {
        return string.Join("-", tokens.Select(t => t.ToUpper(CultureInfo.InvariantCulture)));
    }

    public enum NamingCase {

        /// <summary>
        ///     Represents a naming convention where words are concatenated without spaces,
        ///     and each word starts with an uppercase letter except the first word, which starts with
        ///     a lowercase letter.
        /// </summary>
        /// <example>helloWorld</example>
        CAMEL,

        /// <summary>
        ///     Represents a naming convention where words are concatenated without spaces,
        ///     and each word starts with an uppercase letter, including the first word.
        /// </summary>
        /// <example>HelloWorld</example>
        PASCAL,

        /// <summary>
        ///     Represents a naming convention where words are concatenated using underscores as
        ///     separators,
        ///     with all letters in lowercase.
        /// </summary>
        /// <example>hello_world</example>
        SNAKE,

        /// <summary>
        ///     Represents a naming convention where words are written in uppercase letters
        ///     and separated by underscores, commonly used for constants or enums.
        /// </summary>
        /// <example>HELLO_WORLD</example>
        SCREAMING_SNAKE,

        /// <summary>
        ///     Represents a naming convention where words are concatenated using hyphens ('-'),
        ///     with all letters typically in lowercase.
        /// </summary>
        /// <example>hello-world</example>
        KEBAB,

        /// <summary>
        ///     Represents a naming convention where words are separated by spaces,
        ///     and each word starts with an uppercase letter except the first word, which starts with
        ///     a lowercase letter.
        /// </summary>
        /// <example>Hello World</example>
        SPACED_CAMEL,

        /// <summary>
        ///     Represents a naming convention where words are separated by hyphens,
        ///     and each word starts with an uppercase letter.
        /// </summary>
        /// <example>HELLO-WORLD</example>
        TRAIN
    }
}