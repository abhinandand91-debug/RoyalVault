using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;

namespace RoyalVault.Tests
{
    // The C# rules in docs/CodingStandards.md, checked on every source file we own
    public sealed class CodingStandardsTests
    {
        private static readonly string[] Roots = { "GameKit", "SlotKit", "RoyalVault" };

        private static readonly Regex ControlKeyword = new Regex(@"(?<![\w.#])(if|for|foreach|while)\s*\(");
        private static readonly Regex ElseKeyword = new Regex(@"(?<![\w.#])else\b");
        private static readonly Regex Accessors = new Regex(@"\{\s*((private|protected|internal)\s+)?(get|set|init)\b");
        private static readonly Regex InlineBlock = new Regex(@"\{[^{}]*;[^{}]*\}");

        [Test]
        public void ControlStatementsAlwaysUseBraces()
        {
            var violations = new List<string>();

            foreach (string path in SourceFiles())
            {
                string code = StripLiteralsAndComments(File.ReadAllText(path));
                violations.AddRange(UnbracedControls(path, code));
                violations.AddRange(UnbracedElses(path, code));
            }

            AssertNone(violations, "control statements without braces");
        }

        [Test]
        public void OneStatementPerLine()
        {
            var violations = new List<string>();

            foreach (string path in SourceFiles())
            {
                string[] lines = StripLiteralsAndComments(File.ReadAllText(path)).Split('\n');
                for (int lineIndex = 0; lineIndex < lines.Length; lineIndex++)
                {
                    bool crowded = TopLevelSemicolons(lines[lineIndex]) > 1 || InlineBlock.IsMatch(lines[lineIndex]);
                    if (crowded && !Accessors.IsMatch(lines[lineIndex]))
                    {
                        violations.Add(Where(path, lineIndex + 1));
                    }
                }
            }

            AssertNone(violations, "lines with more than one statement");
        }

        // Attributes sit on their own line, with the field, property, method or type they mark on the next
        [Test]
        public void AttributesSitAboveTheirDeclaration()
        {
            var violations = new List<string>();
            foreach (string path in SourceFiles())
            {
                string[] lines = StripLiteralsAndComments(File.ReadAllText(path)).Split('\n');
                for (int lineIndex = 0; lineIndex < lines.Length; lineIndex++)
                {
                    if (AttributeThenDeclaration.IsMatch(lines[lineIndex]))
                    {
                        violations.Add(Where(path, lineIndex + 1));
                    }
                }
            }

            AssertNone(violations, "attributes sharing a line with their declaration");
        }

        private static readonly Regex AttributeThenDeclaration = new Regex(@"^\s*\[\s*[A-Za-z_][^\]]*\]\s*(\[[^\]]*\]\s*)*[A-Za-z_]");

        [Test]
        public void OpeningBracesSitOnTheirOwnLine()
        {
            var violations = new List<string>();

            foreach (string path in SourceFiles())
            {
                string[] lines = StripLiteralsAndComments(File.ReadAllText(path)).Split('\n');
                for (int lineIndex = 0; lineIndex < lines.Length; lineIndex++)
                {
                    string line = lines[lineIndex].Trim();
                    if (line.EndsWith("{") && line != "{")
                    {
                        violations.Add(Where(path, lineIndex + 1));
                    }
                }
            }

            AssertNone(violations, "opening braces at the end of a line");
        }

        // Update, LateUpdate and FixedUpdate only hand work to named methods (a frame's time may be read first)
        [Test]
        public void FrameMethodsOnlyCallNamedMethods()
        {
            var violations = new List<string>();
            foreach (string path in SourceFiles())
            {
                string code = StripLiteralsAndComments(File.ReadAllText(path));
                foreach (Match match in FrameMethod.Matches(code))
                {
                    int open = code.IndexOf('{', match.Index);
                    int close = ClosingBrace(code, open);
                    string body = code.Substring(open + 1, close - open - 1);
                    foreach (string line in body.Split('\n'))
                    {
                        string statement = line.Trim();
                        if (statement.Length > 0 && !NamedCall.IsMatch(statement) && !FrameTime.IsMatch(statement))
                        {
                            violations.Add(Where(path, LineOf(code, open)) + " " + statement);
                        }
                    }
                }
            }

            AssertNone(violations, "frame methods with logic of their own");
        }

        // Runtime code is handed its references when it is built; it never searches for components or objects
        [Test]
        public void RuntimeCodeNeverLooksUpComponents()
        {
            var violations = new List<string>();
            foreach (string folder in RuntimeFolders)
            {
                string root = Path.Combine(Application.dataPath, folder);
                if (!Directory.Exists(root))
                {
                    continue;
                }

                foreach (string path in Directory.GetFiles(root, "*.cs", SearchOption.AllDirectories))
                {
                    string code = StripLiteralsAndComments(File.ReadAllText(path));
                    foreach (Match match in Lookup.Matches(code))
                    {
                        violations.Add(Where(path, LineOf(code, match.Index)) + " " + match.Value);
                    }
                }
            }

            AssertNone(violations, "component or object lookups in runtime code");
        }

        private static readonly string[] RuntimeFolders = { "GameKit/Runtime", "GameKit/UIParticle", "SlotKit", "RoyalVault/Unity", "RoyalVault/Core" };

        private static readonly Regex Lookup = new Regex(
            @"\b(GetComponents?|GetComponents?InChildren|GetComponents?InParent|TryGetComponent|FindObjectsOfType|FindObjectOfType|FindFirstObjectByType"
            + @"|FindAnyObjectByType|FindObjectsByType|FindWithTag|FindGameObjectsWithTag|FindGameObjectWithTag)\b|GameObject\.Find\(|transform\.Find\(");

        private static readonly Regex FrameMethod = new Regex(@"void\s+(Update|LateUpdate|FixedUpdate)\s*\(\s*\)\s*\{");
        private static readonly Regex NamedCall = new Regex(@"^[A-Za-z_][\w.]*\(.*\);$");
        private static readonly Regex FrameTime = new Regex(@"^(float|double)\s+\w+\s*=\s*Time\.[\w.]+\s*;$");

        private static int ClosingBrace(string code, int open)
        {
            int depth = 0;
            for (int codeIndex = open; codeIndex < code.Length; codeIndex++)
            {
                if (code[codeIndex] == '{')
                {
                    depth++;
                }
                else if (code[codeIndex] == '}')
                {
                    depth--;
                    if (depth == 0)
                    {
                        return codeIndex;
                    }
                }
            }

            return code.Length - 1;
        }

        private static IEnumerable<string> SourceFiles()
        {
            foreach (string root in Roots)
            {
                string folder = Path.Combine(Application.dataPath, root);
                if (!Directory.Exists(folder))
                {
                    continue;
                }

                foreach (string path in Directory.GetFiles(folder, "*.cs", SearchOption.AllDirectories))
                {
                    yield return path;
                }
            }
        }

        // An if, for, foreach or while must open a block; a while may also close a do loop
        private static IEnumerable<string> UnbracedControls(string path, string code)
        {
            foreach (Match match in ControlKeyword.Matches(code))
            {
                int close = ClosingParen(code, match.Index + match.Length - 1);
                char next = NextVisible(code, close + 1);
                bool doLoopEnd = match.Groups[1].Value == "while" && next == ';';

                if (next != '{' && !doLoopEnd)
                {
                    yield return Where(path, LineOf(code, match.Index));
                }
            }
        }

        // An else must open a block or continue with another if
        private static IEnumerable<string> UnbracedElses(string path, string code)
        {
            foreach (Match match in ElseKeyword.Matches(code))
            {
                int start = match.Index + match.Length;
                char next = NextVisible(code, start);
                string rest = code.Substring(start).TrimStart();

                if (next != '{' && !rest.StartsWith("if"))
                {
                    yield return Where(path, LineOf(code, match.Index));
                }
            }
        }

        private static int TopLevelSemicolons(string line)
        {
            int depth = 0;
            int count = 0;

            foreach (char character in line)
            {
                if (character == '(')
                {
                    depth++;
                }
                else if (character == ')')
                {
                    depth--;
                }
                else if (character == ';' && depth == 0)
                {
                    count++;
                }
            }

            return count;
        }

        private static int ClosingParen(string code, int open)
        {
            int depth = 0;

            for (int codeIndex = open; codeIndex < code.Length; codeIndex++)
            {
                if (code[codeIndex] == '(')
                {
                    depth++;
                }
                else if (code[codeIndex] == ')')
                {
                    depth--;
                    if (depth == 0)
                    {
                        return codeIndex;
                    }
                }
            }

            return code.Length - 1;
        }

        private static char NextVisible(string code, int from)
        {
            for (int codeIndex = from; codeIndex < code.Length; codeIndex++)
            {
                if (!char.IsWhiteSpace(code[codeIndex]))
                {
                    return code[codeIndex];
                }
            }

            return '\0';
        }

        private static int LineOf(string code, int index)
        {
            return code.Take(index).Count(character => character == '\n') + 1;
        }

        private static string Where(string path, int line)
        {
            string relative = path.Substring(Application.dataPath.Length + 1).Replace('\\', '/');
            return relative + ":" + line;
        }

        private static void AssertNone(List<string> violations, string what)
        {
            string list = string.Join("\n", violations.Take(30));
            Assert.IsEmpty(violations, violations.Count + " " + what + " (see docs/CodingStandards.md):\n" + list);
        }

        // Blanks out strings, chars and comments, keeping line breaks so line numbers stay right
        private static string StripLiteralsAndComments(string code)
        {
            var result = new StringBuilder(code.Length);
            int index = 0;

            while (index < code.Length)
            {
                if (StartsWith(code, index, "//"))
                {
                    index = SkipTo(code, index, "\n", result, false);
                }
                else if (StartsWith(code, index, "/*"))
                {
                    index = SkipTo(code, index + 2, "*/", result, true);
                }
                else if (code[index] == '"' || code[index] == '\'')
                {
                    index = SkipLiteral(code, index, result);
                }
                else
                {
                    result.Append(code[index]);
                    index++;
                }
            }

            return result.ToString();
        }

        private static bool StartsWith(string code, int index, string text)
        {
            return string.CompareOrdinal(code, index, text, 0, text.Length) == 0;
        }

        private static int SkipTo(string code, int index, string end, StringBuilder result, bool consumeEnd)
        {
            int stop = code.IndexOf(end, index, System.StringComparison.Ordinal);
            if (stop < 0)
            {
                stop = code.Length;
            }

            foreach (char character in code.Substring(index, stop - index).Where(newline => newline == '\n'))
            {
                result.Append(character);
            }

            return consumeEnd ? Mathf.Min(code.Length, stop + end.Length) : stop;
        }

        private static int SkipLiteral(string code, int index, StringBuilder result)
        {
            char quote = code[index];
            bool verbatim = index > 0 && code[index - 1] == '@';
            int scanIndex = index + 1;

            while (scanIndex < code.Length && code[scanIndex] != quote)
            {
                if (code[scanIndex] == '\\' && !verbatim)
                {
                    scanIndex++;
                }

                scanIndex++;
            }

            result.Append(quote).Append(quote);
            return scanIndex + 1;
        }
    }
}
