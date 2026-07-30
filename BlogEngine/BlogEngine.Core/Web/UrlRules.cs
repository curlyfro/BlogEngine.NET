using System;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using System.Web;

namespace BlogEngine.Core.Web
{
    /// <summary>
    /// URL rewrite rules
    /// </summary>
    public class UrlRules
    {
        #region Constants and Fields

        private static readonly Regex YearRegex = new Regex(
            "/([0-9][0-9][0-9][0-9])/",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Regex YearMonthRegex = new Regex(
            "/([0-9][0-9][0-9][0-9])/([0-1][0-9])/",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Regex YearMonthDayRegex = new Regex(
            "/([0-9][0-9][0-9][0-9])/([0-1][0-9])/([0-3][0-9])/",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        #endregion

        #region Rules

        public static void RewritePost(HttpContext context, string url)
        {
            int year, month, day;
            var haveDate = ExtractDate(context, out year, out month, out day);
            var slug = ExtractTitle(context, url);

            var post = Post.ApplicablePosts.Find(
                p =>
                (!haveDate || (p.DateCreated.Year == year && p.DateCreated.Month == month)) &&
                ((!haveDate || (day == 0 || p.DateCreated.Day == day)) &&
                 slug.Equals(Utils.RemoveIllegalCharacters(p.Slug), StringComparison.OrdinalIgnoreCase)));

            if (post == null) return;

            var q = GetQueryString(context);
            if (q.Contains("id=" + post.Id, StringComparison.OrdinalIgnoreCase))
                q = $"{Utils.ApplicationRelativeWebRoot}post.aspx?{q}";
            else
                q = $"{Utils.ApplicationRelativeWebRoot}post.aspx?id={post.Id}{q}";

            context.RewritePath(
                url.Contains("/FEED/")
                    ? $"syndication.axd?post={post.Id}{GetQueryString(context)}"
                    : q,
                false);
        }

        public static void RewritePage(HttpContext context, string url)
        {
            var slug = ExtractTitle(context, url);
            var page = Page.Pages.Find(
                    p => slug.Equals(Utils.RemoveIllegalCharacters(p.Slug), StringComparison.OrdinalIgnoreCase));

            if (page != null)
            {
                context.RewritePath($"{Utils.ApplicationRelativeWebRoot}page.aspx?id={page.Id}{GetQueryString(context)}", false);
            }
        }

        public static void RewriteContact(HttpContext context, string url)
        {
            RewritePhysicalPageGeneric(context, url, "contact.aspx");
        }

        public static void RewriteArchive(HttpContext context, string url)
        {
            RewritePhysicalPageGeneric(context, url, "archive.aspx");
        }

        public static void RewriteSearch(HttpContext context, string url)
        {
            RewritePhysicalPageGeneric(context, url, "search.aspx");
        }

        private static void RewritePhysicalPageGeneric(HttpContext context, string url, string relativePath)
        {
            string query = GetQueryString(context);
            if (query.Length > 0 && query.StartsWith("&"))
                query = "?" + query.Substring(1);
            context.RewritePath($"{Utils.ApplicationRelativeWebRoot}{relativePath}{query}", false);
        }

        public static void RewriteCategory(HttpContext context, string url)
        {
            var title = ExtractTitle(context, url);
            foreach (var cat in from cat in Category.ApplicableCategories
                                let legalTitle = Utils.RemoveIllegalCharacters(cat.Title).ToLowerInvariant()
                                where title.Equals(legalTitle, StringComparison.OrdinalIgnoreCase)
                                select cat)
            {
                if (url.Contains("/FEED/"))
                {
                    context.RewritePath($"syndication.axd?category={cat.Id}{GetQueryString(context)}", false);
                }
                else
                {
                    context.RewritePath(
                        $"{Utils.ApplicationRelativeWebRoot}default.aspx?id={cat.Id}{GetQueryString(context)}", false);
                    break;
                }
            }
        }

        public static void RewriteTag(HttpContext context, string url)
        {
            var tag = ExtractTitle(context, url);

            if (url.Contains("/FEED/"))
                tag = $"syndication.axd?tag={tag}{GetQueryString(context)}";
            else
                tag = $"{Utils.ApplicationRelativeWebRoot}default.aspx?tag=/{tag}{GetQueryString(context)}";

            context.RewritePath(tag, false);
        }

        public static void RewriteCalendar(HttpContext context, string url)
        {
            url = url.ToLower();
            var validUrl = Utils.RelativeWebRoot.ToLower() + "calendar";
            
            if (!url.StartsWith(validUrl))
                throw new HttpException(404, "File not found");
            
            if(url.Contains("default.aspx") && !url.Contains("calendar/default.aspx"))
                throw new HttpException(404, "File not found");

            context.RewritePath($"{Utils.ApplicationRelativeWebRoot}default.aspx?calendar=show", false);
        }

        public static void RewriteAuthor(HttpContext context, string url)
        {
            var author = ExtractTitle(context, url);
            var path = $"{Utils.ApplicationRelativeWebRoot}default.aspx?name={author}{GetQueryString(context)}";
            context.RewritePath(path, false);
        }

        public static void RewriteBlog(HttpContext context, string url)
        {
            var path = $"{Utils.ApplicationRelativeWebRoot}default.aspx?blog=true{GetQueryString(context)}";
            context.RewritePath(path, false);
        }

        public static void RewriteFilePath(HttpContext context, string url)
        {
            var wr = url.Substring(0, url.IndexOf("/FILES/") + 6);
            url = url.Replace(wr, "");
            url = url.Substring(0, url.LastIndexOf(System.IO.Path.GetExtension(url)));
            var npath = $"{Utils.ApplicationRelativeWebRoot}file.axd?file={url}";
            context.RewritePath(npath);
        }

        public static void RewriteImagePath(HttpContext context, string url)
        {
            var wr = url.Substring(0, url.IndexOf("/IMAGES/") + 7);
            url = url.Replace(wr, "");
            url = url.Substring(0, url.LastIndexOf(System.IO.Path.GetExtension(url)));
            var npath = $"{Utils.ApplicationRelativeWebRoot}image.axd?picture={url}";
            context.RewritePath(npath);
        }

        public static void RewriteDefault(HttpContext context)
        {
            var url = GetUrlWithQueryString(context);
            var page = $"&page={context.Request.QueryString["page"]}";

            if (string.IsNullOrEmpty(context.Request.QueryString["page"]))
                page = null;

            if (YearMonthDayRegex.IsMatch(url))
            {
                var match = YearMonthDayRegex.Match(url);
                var year = match.Groups[1].Value;
                var month = match.Groups[2].Value;
                var day = match.Groups[3].Value;
                var date = $"{year}-{month}-{day}";
                url = $"{Utils.ApplicationRelativeWebRoot}default.aspx?date={date}{page}";
            }
            else if (YearMonthRegex.IsMatch(url))
            {
                var match = YearMonthRegex.Match(url);
                var year = match.Groups[1].Value;
                var month = match.Groups[2].Value;
                var path = $"default.aspx?year={year}&month={month}";
                url = Utils.ApplicationRelativeWebRoot + path + page;
            }
            else if (YearRegex.IsMatch(url))
            {
                var match = YearRegex.Match(url);
                var year = match.Groups[1].Value;
                var path = $"default.aspx?year={year}";
                url = Utils.ApplicationRelativeWebRoot + path + page;
            }
            else
            {
                string newUrl = url.Replace("Default.aspx", "default.aspx");
                int defaultStart = url.IndexOf("default.aspx", StringComparison.OrdinalIgnoreCase);
                url = Utils.ApplicationRelativeWebRoot + url.Substring(defaultStart);
            }

            context.RewritePath(url, false);
        }

        #endregion

        #region Methods

        public static bool DefaultPageRequested(HttpContext context)
        {
            var url = context.Request.Url.ToString();
            var match = $"{Utils.AbsoluteWebRoot}DEFAULT{BlogConfig.FileExtension}";

            var u = GetUrlWithQueryString(context);
            var m = YearMonthDayRegex.Match(u);

            if (!m.Success)
                m = YearMonthRegex.Match(u);

            if (m.Success)
            {
                var s = string.Format("{0}{1}DEFAULT{2}", Utils.AbsoluteWebRoot, m.ToString().Substring(1), BlogConfig.FileExtension);
                if (url.Contains(s, StringComparison.OrdinalIgnoreCase))
                    return true;
            }

            return url.Contains(match, StringComparison.InvariantCultureIgnoreCase);
        }

        private static bool ExtractDate(HttpContext context, out int year, out int month, out int day)
        {
            year = 0;
            month = 0;
            day = 0;

            if (!BlogSettings.Instance.TimeStampPostLinks)
                return false;

            var match = YearMonthDayRegex.Match(GetUrlWithQueryString(context));
            if (match.Success)
            {
                year = int.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture);
                month = int.Parse(match.Groups[2].Value, CultureInfo.InvariantCulture);
                day = int.Parse(match.Groups[3].Value, CultureInfo.InvariantCulture);
                return true;
            }

            match = YearMonthRegex.Match(GetUrlWithQueryString(context));
            if (match.Success)
            {
                year = int.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture);
                month = int.Parse(match.Groups[2].Value, CultureInfo.InvariantCulture);
                return true;
            }

            return false;
        }

        public static string ExtractTitle(HttpContext context, string url)
        {
            url = url.ToLowerInvariant().Replace("---", "-");

            if (string.IsNullOrEmpty(BlogConfig.FileExtension))
            {
                if (url.Contains("?"))
                    url = url.Substring(0, url.LastIndexOf("?"));

                if (url.EndsWith("/"))
                    url = url.Substring(0, url.Length - 1);

                if (url.Contains("/"))
                    url = url.Substring(url.LastIndexOf("/") + 1);

                return System.Net.WebUtility.HtmlEncode(url);
            }

            if (url.Contains(BlogConfig.FileExtension) && url.EndsWith("/"))
            {
                url = url.Substring(0, url.Length - 1);
                context.Response.AppendHeader("location", url);
                context.Response.StatusCode = 301;
            }

            if (url.Contains(BlogConfig.FileExtension))
                url = url.Substring(0, url.IndexOf(BlogConfig.FileExtension));

            var index = url.LastIndexOf("/") + 1;
            var title = url.Substring(index);
            return System.Net.WebUtility.HtmlEncode(title);
        }

        public static string GetQueryString(HttpContext context)
        {
            var query = context.Request.QueryString.ToString();
            return !string.IsNullOrEmpty(query) ? $"&{query}" : string.Empty;
        }

        public static string GetUrlWithQueryString(HttpContext context)
        {
            return $"{context.Request.Path}?{context.Request.QueryString}";
        }

        #endregion
    }
}
