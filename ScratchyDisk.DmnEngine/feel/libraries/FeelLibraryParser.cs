using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace ScratchyDisk.DmnEngine.Feel.Libraries
{
    /// <summary>
    /// Parser for the DMN 1.7 FEEL library syntax (section 10.3.5).
    /// </summary>
    public static class FeelLibraryParser
    {
        /// <summary>
        /// Parses a FEEL library declaration.
        /// </summary>
        public static FeelLibrary Parse(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
                throw new FeelParseException("A FEEL library cannot be empty");

            var cursor = new Cursor(StripComments(text));

            cursor.SkipWhitespace();
            cursor.ExpectWord("namespace");
            var libraryNamespace = cursor.ReadUntil(';').Trim();
            cursor.Expect(';');

            cursor.SkipWhitespace();
            var libraryName = cursor.ReadUntil('{').Trim();
            cursor.Expect('{');

            var functions = new List<FeelLibraryFunction>();
            var closed = false;
            while (!cursor.End)
            {
                cursor.SkipWhitespaceAndSemicolons();
                if (cursor.End) break;
                if (cursor.Peek() == '}')
                {
                    cursor.Advance();
                    closed = true;
                    break;
                }

                cursor.ExpectWord("function");
                var functionName = cursor.ReadUntil('(').Trim();
                cursor.Expect('(');
                var parameterText = cursor.ReadBalanced('(', ')');

                cursor.SkipWhitespace();
                cursor.Expect(':');
                var returnType = cursor.ReadTypeUntilSemicolonOrBrace(out var brace);
                functions.Add(new FeelLibraryFunction(functionName,
                    ParseParameters(parameterText), returnType));
                if (brace)
                {
                    closed = true;
                    break;
                }
            }

            if (!closed)
                throw new FeelParseException("Unterminated FEEL library body");
            if (functions.Count == 0)
                throw new FeelParseException($"FEEL library '{libraryName}' declares no functions");

            return new FeelLibrary(libraryNamespace, libraryName, functions);
        }

        /// <summary>
        /// Parses a FEEL library file.
        /// </summary>
        public static FeelLibrary ParseFile(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
                throw new ArgumentException("A FEEL library path is required", nameof(path));
            if (!File.Exists(path))
                throw new FileNotFoundException($"FEEL library file not found: {path}", path);

            return Parse(File.ReadAllText(path));
        }

        private static IReadOnlyList<FeelLibraryParameter> ParseParameters(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return Array.Empty<FeelLibraryParameter>();

            var parameters = new List<FeelLibraryParameter>();
            foreach (var part in SplitTopLevel(text, ','))
            {
                var parameter = part.Trim();
                if (parameter.Length == 0) continue;

                var separator = parameter.IndexOf(':');
                if (separator <= 0)
                    throw new FeelParseException($"Invalid FEEL library parameter: {parameter}");

                var name = parameter[..separator].Trim();
                var type = parameter[(separator + 1)..].Trim();
                if (name.Length == 0 || type.Length == 0)
                    throw new FeelParseException($"Invalid FEEL library parameter: {parameter}");

                parameters.Add(new FeelLibraryParameter(name, type));
            }
            return parameters;
        }

        private static IEnumerable<string> SplitTopLevel(string text, char separator)
        {
            var depth = 0;
            var start = 0;
            for (var i = 0; i < text.Length; i++)
            {
                switch (text[i])
                {
                    case '<':
                        depth++;
                        break;
                    case '>':
                        if (depth > 0) depth--;
                        break;
                    default:
                        if (text[i] == separator && depth == 0)
                        {
                            yield return text[start..i];
                            start = i + 1;
                        }
                        break;
                }
            }
            yield return text[start..];
        }

        private static string StripComments(string text)
        {
            var result = new StringBuilder(text.Length);
            for (var i = 0; i < text.Length;)
            {
                if (text[i] == '/' && i + 1 < text.Length && text[i + 1] == '/')
                {
                    while (i < text.Length && text[i] != '\n') i++;
                    continue;
                }
                if (text[i] == '/' && i + 1 < text.Length && text[i + 1] == '*')
                {
                    i += 2;
                    while (i + 1 < text.Length && !(text[i] == '*' && text[i + 1] == '/'))
                    {
                        if (text[i] == '\n') result.Append('\n');
                        i++;
                    }
                    i += 2;
                    continue;
                }

                result.Append(text[i]);
                i++;
            }
            return result.ToString();
        }

        private sealed class Cursor
        {
            private readonly string text;
            private int position;

            public Cursor(string text)
            {
                this.text = text ?? string.Empty;
            }

            public bool End => position >= text.Length;

            public char Peek() => End ? '\0' : text[position];

            public void Advance() => position++;

            public void SkipWhitespace()
            {
                while (!End && char.IsWhiteSpace(text[position])) position++;
            }

            public void SkipWhitespaceAndSemicolons()
            {
                while (!End && (char.IsWhiteSpace(text[position]) || text[position] == ';')) position++;
            }

            public void Expect(char expected)
            {
                SkipWhitespace();
                if (End || text[position] != expected)
                    throw new FeelParseException($"Expected '{expected}' at position {position}");
                position++;
            }

            public void ExpectWord(string word)
            {
                SkipWhitespace();
                if (position + word.Length > text.Length
                    || !string.Equals(text.Substring(position, word.Length), word,
                        StringComparison.OrdinalIgnoreCase))
                {
                    throw new FeelParseException($"Expected '{word}' at position {position}");
                }
                position += word.Length;
                if (!End && (char.IsLetterOrDigit(text[position]) || text[position] == '_'))
                    throw new FeelParseException($"Expected '{word}' at position {position - word.Length}");
            }

            public string ReadUntil(char terminator)
            {
                var start = position;
                while (!End && text[position] != terminator) position++;
                if (End)
                    throw new FeelParseException($"Expected '{terminator}' at position {position}");
                var value = text[start..position];
                return value;
            }

            public string ReadBalanced(char open, char close)
            {
                var start = position;
                var depth = 1;
                while (!End)
                {
                    if (text[position] == open) depth++;
                    else if (text[position] == close)
                    {
                        depth--;
                        if (depth == 0)
                        {
                            var value = text[start..position];
                            position++;
                            return value;
                        }
                    }
                    position++;
                }
                throw new FeelParseException($"Unterminated '{open}' at position {start}");
            }

            public string ReadTypeUntilSemicolonOrBrace(out bool brace)
            {
                var start = position;
                var angleDepth = 0;
                while (!End)
                {
                    var current = text[position];
                    if (current == '<') angleDepth++;
                    else if (current == '>' && angleDepth > 0) angleDepth--;
                    else if (angleDepth == 0 && current is ';' or '}')
                    {
                        var value = text[start..position].Trim();
                        if (value.Length == 0)
                            throw new FeelParseException($"Missing return type at position {start}");
                        brace = current == '}';
                        position++;
                        return value;
                    }
                    position++;
                }
                throw new FeelParseException($"Unterminated function declaration at position {start}");
            }
        }
    }
}
