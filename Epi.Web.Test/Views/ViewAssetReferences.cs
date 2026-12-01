using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.RegularExpressions;

namespace Epi.Web.MVC.Test.Views
{
    /// <summary>
    /// Reads the Epi.Web source tree (views, scripts, stylesheets, csproj) rather than the build output,
    /// so these static checks work wherever the test assembly is built.
    /// </summary>
    internal static class WebProject
    {
        public static readonly string Root = Locate();

        private static string Locate([CallerFilePath] string sourceFile = "")
        {
            string root = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(sourceFile), "..", "..", "Epi.Web"));
            if (!Directory.Exists(Path.Combine(root, "Views")))
            {
                throw new DirectoryNotFoundException("Epi.Web source tree not found relative to the compiled test source: " + root);
            }

            return root;
        }

        public static string MapPath(string appRelativePath)
        {
            if (!appRelativePath.StartsWith("~/", StringComparison.Ordinal))
            {
                throw new ArgumentException("Expected an app-relative path: " + appRelativePath);
            }

            return Path.Combine(Root, appRelativePath.Substring(2).Replace('/', Path.DirectorySeparatorChar));
        }

        public static bool FileExists(string appRelativePath)
        {
            return File.Exists(MapPath(appRelativePath));
        }

        public static string Read(string appRelativePath)
        {
            return File.ReadAllText(MapPath(appRelativePath));
        }

        public static IEnumerable<string> AllViews()
        {
            return Directory.GetFiles(Path.Combine(Root, "Views"), "*.cshtml", SearchOption.AllDirectories)
                .Select(path => "~/" + path.Substring(Root.Length + 1).Replace(Path.DirectorySeparatorChar, '/'))
                .OrderBy(path => path, StringComparer.OrdinalIgnoreCase);
        }

        public static IEnumerable<string> BrowserAssetFiles()
        {
            return new[] { "Scripts", "Content" }
                .SelectMany(directory => Directory.GetFiles(Path.Combine(Root, directory), "*", SearchOption.AllDirectories))
                .Where(path =>
                    Path.GetExtension(path).Equals(".js", StringComparison.OrdinalIgnoreCase) ||
                    Path.GetExtension(path).Equals(".css", StringComparison.OrdinalIgnoreCase))
                .Select(path => "~/" + path.Substring(Root.Length + 1).Replace(Path.DirectorySeparatorChar, '/'))
                .OrderBy(path => path, StringComparer.OrdinalIgnoreCase);
        }

        public static ISet<string> CsprojContentItems()
        {
            string csproj = File.ReadAllText(Path.Combine(Root, "Epi.Web.csproj"));
            return new HashSet<string>(
                Regex.Matches(csproj, "<Content Include=\"(?<path>[^\"]+)\"").Cast<Match>()
                    .Select(match => "~/" + match.Groups["path"].Value.Replace('\\', '/')),
                StringComparer.OrdinalIgnoreCase);
        }
    }

    internal enum AssetKind
    {
        Script,
        Stylesheet
    }

    internal enum MediaAssetKind
    {
        AppRelative,
        RootRelative,
        Relative,
        External,
        Dynamic
    }

    internal sealed class AssetReference
    {
        public AssetReference(AssetKind kind, string url, int line, bool hasIntegrity)
        {
            Kind = kind;
            Url = url;
            Line = line;
            HasIntegrity = hasIntegrity;
        }

        public AssetKind Kind { get; private set; }
        public string Url { get; private set; }
        public int Line { get; private set; }
        public bool HasIntegrity { get; private set; }
        public bool IsAppRelative { get { return Url.StartsWith("~/", StringComparison.Ordinal); } }

        public override string ToString()
        {
            return (Kind == AssetKind.Script ? "script " : "style  ") + Url;
        }
    }

    internal sealed class MediaAssetReference
    {
        public MediaAssetReference(string viewPath, int line, string tag, string attribute, string value, char quote, MediaAssetKind kind)
        {
            ViewPath = viewPath;
            Line = line;
            Tag = tag;
            Attribute = attribute;
            Value = value;
            Quote = quote;
            Kind = kind;
        }

        public string ViewPath { get; private set; }
        public int Line { get; private set; }
        public string Tag { get; private set; }
        public string Attribute { get; private set; }
        public string Value { get; private set; }
        public char Quote { get; private set; }
        public MediaAssetKind Kind { get; private set; }

        public override string ToString()
        {
            return ViewPath + ":" + Line + " " + Tag + "." + Attribute + "=" + Quote + Value + Quote;
        }
    }

    /// <summary>
    /// Static extraction of what a Razor view asks the browser to load. Razor and HTML comments are removed
    /// (the browser never fetches them); every remaining tag is listed in source order, including both branches
    /// of server-side conditionals such as the CUSTOM_THEME switch. This does not execute Razor.
    /// </summary>
    internal static class ViewAssetReferences
    {
        private static readonly Regex RazorComment = new Regex(@"@\*.*?\*@", RegexOptions.Singleline);
        private static readonly Regex HtmlComment = new Regex(@"<!--.*?-->", RegexOptions.Singleline);
        private static readonly Regex Tag = new Regex(@"<(?<tag>script|link)\b(?<attributes>[^>]*)>", RegexOptions.IgnoreCase);
        private static readonly Regex AssetTag = new Regex(@"<(?<tag>script|link|img)\b(?<attributes>[^>]*)>", RegexOptions.IgnoreCase);
        private static readonly Regex MediaTag = new Regex(@"<(?<tag>img|source|video|audio|track|iframe|object|embed)\b(?<attributes>[^>]*)>", RegexOptions.IgnoreCase);
        private static readonly Regex Source = new Regex(
            @"\b(?:src|href)\s*=\s*""(?:@Url\.Content\(\s*""(?<url>[^""]+)""\s*\)|(?<url>[^""@]+))""", RegexOptions.IgnoreCase);
        private static readonly Regex SourceAttribute = new Regex(@"\b(?<attribute>src|href)\s*=\s*""(?<url>[^""]*)""", RegexOptions.IgnoreCase);
        private static readonly Regex MediaSourceAttribute = new Regex(
            @"\b(?<attribute>srcset|src|poster|data)\s*=\s*(?:\\?""(?<double>[^""]*)\\?""|'(?<single>[^']*)')",
            RegexOptions.IgnoreCase);
        private static readonly Regex ScriptBlock = new Regex(
            @"(?<opening><script\b[^>]*>)(?<body>.*?)(?<closing></script\s*>)",
            RegexOptions.IgnoreCase | RegexOptions.Singleline);
        private static readonly Regex Stylesheet = new Regex(@"\brel\s*=\s*""stylesheet""", RegexOptions.IgnoreCase);
        private static readonly Regex Integrity = new Regex(@"\bintegrity\s*=", RegexOptions.IgnoreCase);
        private static readonly Regex AppRelativeFile = new Regex(@"Url\.Content\(\s*""(?<url>~/[^""]+\.[A-Za-z0-9]+)""\s*\)");
        private static readonly Regex UrlContentLiteral = new Regex(@"Url\.Content\(\s*""(?<url>[^""]*)""\s*\)");
        private static readonly Regex UrlContentCall = new Regex(@"Url\.Content\s*\(", RegexOptions.IgnoreCase);
        private static readonly Regex CssImport = new Regex(@"@import\s+(?:url\()?\s*[""']?(?<url>[^""'\)\s;]+)");

        public static string StripComments(string source)
        {
            MatchEvaluator blank = match => Regex.Replace(match.Value, @"[^\n]", " ");
            return HtmlComment.Replace(RazorComment.Replace(source, blank), blank);
        }

        public static IList<AssetReference> ScriptsAndStylesheets(string viewSource)
        {
            string source = StripComments(viewSource);
            var references = new List<AssetReference>();
            foreach (Match tag in Tag.Matches(source))
            {
                string attributes = tag.Groups["attributes"].Value;
                Match url = Source.Match(attributes);
                if (!url.Success)
                {
                    continue;
                }

                bool isScript = tag.Groups["tag"].Value.Equals("script", StringComparison.OrdinalIgnoreCase);
                if (!isScript && !Stylesheet.IsMatch(attributes))
                {
                    continue;
                }

                references.Add(new AssetReference(
                    isScript ? AssetKind.Script : AssetKind.Stylesheet,
                    url.Groups["url"].Value.Trim(),
                    LineOf(source, tag.Index),
                    Integrity.IsMatch(attributes)));
            }

            return references;
        }

        /// <summary>Every literal <c>Url.Content("~/...ext")</c> in uncommented markup (scripts, stylesheets, images).</summary>
        public static IEnumerable<KeyValuePair<string, int>> AppRelativeFiles(string viewSource)
        {
            string source = StripComments(viewSource);
            return AppRelativeFile.Matches(source).Cast<Match>()
                .Select(match => new KeyValuePair<string, int>(match.Groups["url"].Value, LineOf(source, match.Index)));
        }

        public static IEnumerable<KeyValuePair<string, int>> UrlContentLiterals(string viewSource)
        {
            string source = StripComments(viewSource);
            return UrlContentLiteral.Matches(source).Cast<Match>()
                .Select(match => new KeyValuePair<string, int>(match.Groups["url"].Value.Trim(), LineOf(source, match.Index)));
        }

        public static IEnumerable<int> DynamicUrlContentLines(string viewSource)
        {
            string source = StripComments(viewSource);
            foreach (Match call in UrlContentCall.Matches(source))
            {
                int openingParenthesis = source.IndexOf('(', call.Index);
                int closingParenthesis = ClosingParenthesis(source, openingParenthesis);
                if (closingParenthesis < 0)
                {
                    continue;
                }

                string argument = source.Substring(openingParenthesis + 1, closingParenthesis - openingParenthesis - 1).Trim();
                if (!IsQuotedString(argument))
                {
                    yield return LineOf(source, call.Index);
                }
            }
        }

        public static IEnumerable<string> DynamicAssetAttributes(string viewSource, string viewPath)
        {
            string source = StripJavaScriptComments(StripComments(viewSource));
            foreach (Match tag in AssetTag.Matches(source))
            {
                Match attribute = SourceAttribute.Match(tag.Groups["attributes"].Value);
                if (!attribute.Success)
                {
                    continue;
                }

                string value = attribute.Groups["url"].Value;
                if (value.IndexOf('@') >= 0 && value.IndexOf("Url.Content(", StringComparison.OrdinalIgnoreCase) < 0)
                {
                    yield return viewPath + ":" + LineOf(source, tag.Index) + " " +
                        tag.Groups["tag"].Value.ToLowerInvariant() + " " +
                        attribute.Groups["attribute"].Value.ToLowerInvariant();
                }
            }
        }

        public static IEnumerable<MediaAssetReference> MediaReferences(string viewSource, string viewPath)
        {
            string source = StripJavaScriptComments(StripComments(viewSource));
            foreach (Match tag in MediaTag.Matches(source))
            {
                foreach (Match attribute in MediaSourceAttribute.Matches(tag.Groups["attributes"].Value))
                {
                    string attributeName = attribute.Groups["attribute"].Value.ToLowerInvariant();
                    string rawValue = attribute.Groups["double"].Success
                        ? attribute.Groups["double"].Value
                        : attribute.Groups["single"].Value;
                    char quote = attribute.Groups["double"].Success ? '"' : '\'';
                    if (quote == '"' && rawValue.EndsWith("\\", StringComparison.Ordinal))
                    {
                        rawValue = rawValue.Substring(0, rawValue.Length - 1);
                    }

                    if (rawValue.IndexOf("Url.Content(", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        continue;
                    }

                    foreach (string value in MediaAttributeValues(attributeName, rawValue))
                    {
                        yield return new MediaAssetReference(
                            viewPath,
                            LineOf(source, tag.Index),
                            tag.Groups["tag"].Value.ToLowerInvariant(),
                            attributeName,
                            value,
                            quote,
                            ClassifyMediaValue(value));
                    }
                }
            }
        }

        /// <summary>Follows <c>@import</c> chains from an app-relative stylesheet; returns each imported path.</summary>
        public static IEnumerable<string> CssImports(string appRelativeStylesheet)
        {
            if (!WebProject.FileExists(appRelativeStylesheet))
            {
                yield break;
            }

            string directory = appRelativeStylesheet.Substring(0, appRelativeStylesheet.LastIndexOf('/') + 1);
            foreach (Match import in CssImport.Matches(WebProject.Read(appRelativeStylesheet)))
            {
                string imported = directory + import.Groups["url"].Value;
                yield return imported;
                foreach (string nested in CssImports(imported))
                {
                    yield return nested;
                }
            }
        }

        private static IEnumerable<string> MediaAttributeValues(string attribute, string value)
        {
            if (!attribute.Equals("srcset", StringComparison.OrdinalIgnoreCase))
            {
                yield return value.Trim();
                yield break;
            }

            foreach (string candidate in value.Split(','))
            {
                string path = candidate.Trim().Split((char[])null, StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();
                if (!string.IsNullOrEmpty(path))
                {
                    yield return path;
                }
            }
        }

        private static string StripJavaScriptComments(string source)
        {
            return ScriptBlock.Replace(source, match =>
            {
                string body = match.Groups["body"].Value;
                var characters = body.ToCharArray();
                char quote = '\0';
                bool escaped = false;
                for (int i = 0; i < characters.Length; i++)
                {
                    char current = characters[i];
                    if (quote != '\0')
                    {
                        if (escaped)
                        {
                            escaped = false;
                        }
                        else if (current == '\\')
                        {
                            escaped = true;
                        }
                        else if (current == quote)
                        {
                            quote = '\0';
                        }

                        continue;
                    }

                    if (current == '"' || current == '\'' || current == '`')
                    {
                        quote = current;
                    }
                    else if (current == '/' && i + 1 < characters.Length && characters[i + 1] == '/')
                    {
                        while (i < characters.Length && characters[i] != '\r' && characters[i] != '\n')
                        {
                            characters[i++] = ' ';
                        }
                    }
                    else if (current == '/' && i + 1 < characters.Length && characters[i + 1] == '*')
                    {
                        characters[i++] = ' ';
                        characters[i++] = ' ';
                        while (i < characters.Length)
                        {
                            if (characters[i] == '*' && i + 1 < characters.Length && characters[i + 1] == '/')
                            {
                                characters[i++] = ' ';
                                characters[i] = ' ';
                                break;
                            }

                            if (characters[i] != '\r' && characters[i] != '\n')
                            {
                                characters[i] = ' ';
                            }

                            i++;
                        }
                    }
                }

                int bodyOffset = match.Groups["body"].Index - match.Index;
                return match.Value.Substring(0, bodyOffset) + new string(characters) +
                    match.Value.Substring(bodyOffset + body.Length);
            });
        }

        private static MediaAssetKind ClassifyMediaValue(string value)
        {
            if (value.IndexOf('@') >= 0)
            {
                return MediaAssetKind.Dynamic;
            }

            if (value.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                value.StartsWith("https://", StringComparison.OrdinalIgnoreCase) ||
                value.StartsWith("//", StringComparison.Ordinal) ||
                value.StartsWith("data:", StringComparison.OrdinalIgnoreCase) ||
                value.StartsWith("blob:", StringComparison.OrdinalIgnoreCase))
            {
                return MediaAssetKind.External;
            }

            if (value.StartsWith("~/", StringComparison.Ordinal))
            {
                return MediaAssetKind.AppRelative;
            }

            if (value.StartsWith("/", StringComparison.Ordinal))
            {
                return MediaAssetKind.RootRelative;
            }

            return MediaAssetKind.Relative;
        }

        private static bool IsQuotedString(string value)
        {
            return value.Length >= 2 &&
                ((value[0] == '"' && value[value.Length - 1] == '"') ||
                (value[0] == '\'' && value[value.Length - 1] == '\''));
        }

        private static int ClosingParenthesis(string source, int openingParenthesis)
        {
            int depth = 0;
            char quote = '\0';
            bool escaped = false;
            for (int i = openingParenthesis; i < source.Length; i++)
            {
                char current = source[i];
                if (quote != '\0')
                {
                    if (escaped)
                    {
                        escaped = false;
                    }
                    else if (current == '\\')
                    {
                        escaped = true;
                    }
                    else if (current == quote)
                    {
                        quote = '\0';
                    }

                    continue;
                }

                if (current == '"' || current == '\'')
                {
                    quote = current;
                }
                else if (current == '(')
                {
                    depth++;
                }
                else if (current == ')' && --depth == 0)
                {
                    return i;
                }
            }

            return -1;
        }

        private static int LineOf(string source, int index)
        {
            int line = 1;
            for (int i = 0; i < index; i++)
            {
                if (source[i] == '\n')
                {
                    line++;
                }
            }

            return line;
        }
    }
}
