/****************************************************************************
Modification History:
*****************************************************************************
Date        Author      Description
*****************************************************************************
08/29/2007  brian.kuhn		Created SyndicationGenerator Class
02/12/2008  rtur.net
14/03/2011  CreepinJesus    Updated comment links for use with Disqus
****************************************************************************/
namespace BlogEngine.Core
{
    using BlogEngine.Core.Data.Services;
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.IO;
    using System.Linq;
    using System.Text;
    using System.Text.RegularExpressions;
    using System.Web;
    using System.Xml;

    /// <summary>
    /// Generates syndication feeds for blog entities.
    /// </summary>
    public class SyndicationGenerator
    {
        #region Constants and Fields

        private const string GeneratorName = "BlogEngine.Net Syndication Generator";
        private static readonly Uri GeneratorUri = new Uri("https://blogengine.io/");
        private static readonly Version GeneratorVersion = new Version("1.0.0.0");
        private static bool fileExists;
        private static long fileSize;
        private static Dictionary<string, string> xmlNamespaces;
        private List<Category> blogCategories;
        private BlogSettings blogSettings;

        #endregion

        #region Constructors and Destructors

        public SyndicationGenerator(BlogSettings settings, List<Category> categories)
        {
            if (settings == null) throw new ArgumentNullException(nameof(settings));
            if (categories == null) throw new ArgumentNullException(nameof(categories));

            this.Settings = settings;

            if (categories.Count <= 0) return;

            var values = new Category[categories.Count];
            categories.CopyTo(values);
            foreach (var category in values) this.Categories.Add(category);
        }

        #endregion

        #region Properties

        public static Dictionary<string, string> SupportedNamespaces
        {
            get
            {
                return xmlNamespaces ??
                       (xmlNamespaces =
                        new Dictionary<string, string>
                            {
                                { "blogChannel", "http://backend.userland.com/blogChannelModule" },
                                { "dc", "http://purl.org/dc/elements/1.1/" },
                                { "pingback", "http://madskills.com/public/xml/rss/module/pingback/" },
                                { "trackback", "http://madskills.com/public/xml/rss/module/trackback/" },
                                { "wfw", "http://wellformedweb.org/CommentAPI/" },
                                { "slash", "http://purl.org/rss/1.0/modules/slash/" },
                                { "geo", "http://www.w3.org/2003/01/geo/wgs84_pos#" },
                                { "betag", "https://blogengine.io/schemas/tags"}
                            });
            }
        }

        public List<Category> Categories
        {
            get { return this.blogCategories ?? (this.blogCategories = new List<Category>()); }
        }

        public BlogSettings Settings
        {
            get { return this.blogSettings; }
            protected set
            {
                if (value == null) throw new ArgumentNullException(nameof(value));
                this.blogSettings = value;
            }
        }

        private static Dictionary<string, string> SupportedMedia
        {
            get
            {
                return new Dictionary<string, string>
                    {
                        { ".mp3", "audio/mpeg" },
                        { ".m4a3", "audio/x-m4a" },
                        { ".mp4", "video/mp4" },
                        { ".m4v", "video/x-m4v" },
                        { ".mov", "video/quicktime" },
                        { ".pdf", "application/pdf" }
                    };
            }
        }

        #endregion

        #region Public Methods

        public static string ToRfc822DateTime(DateTime dateTime) => RssDateString(dateTime);

        static string RssDateString(DateTime pubDate)
        {
            pubDate = BlogSettings.Instance.FromUtc(pubDate);
            var zone = DateTime.Now.ToString("zzzz").Replace(":", "");
            return pubDate.ToString("ddd',' d MMM yyyy HH':'mm':'ss") + " " + zone;
        }

        public void WriteFeed(SyndicationFormat format, Stream stream, List<IPublishable> publishables, string title)
        {
            if (stream == null) throw new ArgumentNullException(nameof(stream));
            if (publishables == null) throw new ArgumentNullException(nameof(publishables));
            if (!stream.CanWrite)
                throw new ArgumentException($"Unable to generate {format} syndication feed. The provided stream does not support writing.", "stream");

            switch (format)
            {
                case SyndicationFormat.Atom: this.WriteAtomFeed(stream, publishables, title); break;
                case SyndicationFormat.Rss: this.WriteRssFeed(stream, publishables, title); break;
            }
        }

        #endregion

        #region Methods

        private static string FormatW3COffset(TimeSpan offset, string separator)
        {
            var formattedOffset = offset >= TimeSpan.Zero ? "+" : String.Empty;
            return String.Concat(formattedOffset, offset.Hours.ToString("00", CultureInfo.InvariantCulture), separator, offset.Minutes.ToString("00", CultureInfo.InvariantCulture));
        }

        private static string GetEnclosure(string content, IPublishable publishable)
        {
            var enclosure = string.Empty;
            fileSize = 0;
            fileExists = false;
            foreach (var media in SupportedMedia)
            {
                enclosure = GetMediaEnclosure(publishable, content, media.Key, media.Value);
                if (enclosure.Length > 0) break;
            }
            return enclosure;
        }

        private static string GetMediaEnclosure(IPublishable publishable, string content, string media, string mediatype)
        {
            const string RegexLink = @"<a href=((.|\n)*?)>((.|\n)*?)</a>";
            var enclosure = "<enclosure url=\"{0}\" length=\"{1}\" type=\"{2}\" />";
            var matches = Regex.Matches(content, RegexLink);

            if (matches.Count > 0)
            {
                foreach (var match in matches.Cast<Match>().Where(match => match.Value.Contains(media)))
                {
                    var filename = match.Value.Substring(match.Value.IndexOf("http"));
                    filename = filename.Substring(0, filename.IndexOf(">")).Replace("\"", string.Empty).Trim();
                    filename = ValidateFileName(publishable, filename);
                    if (!fileExists) continue;
                    enclosure = string.Format(enclosure, filename, fileSize, mediatype);
                    return enclosure;
                }
            }
            return string.Empty;
        }

        private static Uri GetPermaLink(IPublishable publishable)
        {
            var post = publishable as Post;
            return post != null ? post.PermaLink : publishable.AbsoluteLink;
        }

        private static string ToW3CDateTime(DateTime utcDateTime)
        {
            var utcOffset = TimeSpan.Zero;
            return (utcDateTime + utcOffset).ToString("yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture) + FormatW3COffset(utcOffset, ":");
        }

        private static string ValidateFileName(IPublishable publishable, string fileName)
        {
            fileName = fileName.Replace(publishable.Blog.AbsoluteWebRoot.ToString(), string.Empty);
            try
            {
                var physicalPath = HttpContext.Current.Server.MapPath(fileName);
                var info = new FileInfo(physicalPath);
                fileSize = info.Length;
                fileExists = true;
            }
            catch (Exception)
            {
                if (fileName.IndexOf("/") > 0)
                {
                    fileName = fileName.Substring(fileName.IndexOf("/") + 1);
                    ValidateFileName(publishable, fileName);
                }
            }
            return publishable.Blog.AbsoluteWebRoot + fileName;
        }

        private static void WriteAtomEntry(XmlWriter writer, IPublishable publishable)
        {
            var post = publishable as Post;
            var arg = new ServingEventArgs(publishable.Content, ServingLocation.Feed);
            publishable.OnServing(arg);
            if (arg.Cancel) return;

            var content = Utils.ConvertPublishablePathsToAbsolute(arg.Body, publishable);

            writer.WriteStartElement("entry");
            writer.WriteElementString("id", publishable.AbsoluteLink.ToString());
            writer.WriteElementString("title", publishable.Title);
            writer.WriteElementString("updated", ToW3CDateTime(publishable.DateCreated.ToUniversalTime()));

            writer.WriteStartElement("link");
            writer.WriteAttributeString("rel", "self");
            writer.WriteAttributeString("href", GetPermaLink(publishable).ToString());
            writer.WriteEndElement();

            writer.WriteStartElement("link");
            writer.WriteAttributeString("href", publishable.AbsoluteLink.AbsoluteUri);
            writer.WriteEndElement();

            writer.WriteStartElement("author");
            writer.WriteElementString("name", publishable.Author);
            writer.WriteEndElement();

            writer.WriteStartElement("summary");
            writer.WriteAttributeString("type", "html");
            writer.WriteString(content);
            writer.WriteEndElement();

            writer.WriteElementString("published", ToW3CDateTime(publishable.DateCreated.ToUniversalTime()));

            writer.WriteStartElement("link");
            writer.WriteAttributeString("rel", "related");
            writer.WriteAttributeString("href", String.Concat(publishable.AbsoluteLink.AbsoluteUri, "#comment"));
            writer.WriteEndElement();

            if (BlogSettings.Instance.EnableEnclosures)
            {
                var encloser = GetEnclosure(content, publishable);
                if (!string.IsNullOrEmpty(encloser)) writer.WriteRaw(encloser);
            }

            if (publishable.Categories != null)
                foreach (var category in publishable.Categories)
                {
                    writer.WriteStartElement("category");
                    writer.WriteAttributeString("term", category.Title);
                    writer.WriteEndElement();
                }

            if (BlogSettings.Instance.EnableTagExport && publishable.Categories != null)
                foreach (var tag in publishable.Tags)
                    writer.WriteElementString("betag", "tag", "https://blogengine.io/schemas/tags", tag);

            if (!String.IsNullOrEmpty(publishable.Author))
                writer.WriteElementString("dc", "publisher", "http://purl.org/dc/elements/1.1/", publishable.Author);
            if (!String.IsNullOrEmpty(publishable.Description))
                writer.WriteElementString("dc", "description", "http://purl.org/dc/elements/1.1/", publishable.Description);

            Uri pingbackServer;
            if (Uri.TryCreate(String.Concat(publishable.Blog.AbsoluteWebRoot.ToString().TrimEnd('/'), "/pingback.axd"), UriKind.RelativeOrAbsolute, out pingbackServer))
            {
                writer.WriteElementString("pingback", "server", "http://madskills.com/public/xml/rss/module/pingback/", pingbackServer.ToString());
                writer.WriteElementString("pingback", "target", "http://madskills.com/public/xml/rss/module/pingback/", GetPermaLink(publishable).ToString());
            }

            if (post != null && post.Comments != null)
                writer.WriteElementString("slash", "comments", "http://purl.org/rss/1.0/modules/slash/", post.Comments.Count.ToString(CultureInfo.InvariantCulture));
            if (post != null && post.TrackbackLink != null)
                writer.WriteElementString("trackback", "ping", "http://madskills.com/public/xml/rss/module/trackback/", post.TrackbackLink.ToString());

            writer.WriteElementString("wfw", "comment", "http://wellformedweb.org/CommentAPI/", String.Concat(publishable.AbsoluteLink.AbsoluteUri, "#comment"));
            writer.WriteElementString("wfw", "commentRss", "http://wellformedweb.org/CommentAPI/", string.Format("{0}/syndication.axd?post={1}", publishable.Blog.AbsoluteWebRoot.ToString().TrimEnd('/'), publishable.Id));

            writer.WriteEndElement();
        }

        private static void WriteRssItem(XmlWriter writer, IPublishable publishable)
        {
            var post = publishable as Post;
            var comment = publishable as Comment;

            var arg = new ServingEventArgs(publishable.Content, ServingLocation.Feed);
            publishable.OnServing(arg);
            if (arg.Cancel) return;

            var content = Utils.ConvertPublishablePathsToAbsolute(arg.Body, publishable);
            content = CustomFieldsParser.GetPageHtml(content);
            if (comment != null) content = content.Replace(Environment.NewLine, "<br />");

            writer.WriteStartElement("item");

            if (comment != null)
                writer.WriteElementString("title", publishable.Author + " on " + comment.Parent.Title);
            else
                writer.WriteElementString("title", publishable.Title);

            writer.WriteElementString("description", content);
            writer.WriteElementString("link", publishable.AbsoluteLink.AbsoluteUri);

            if (BlogSettings.Instance.EnableEnclosures)
            {
                var encloser = GetEnclosure(content, publishable);
                if (!string.IsNullOrEmpty(encloser)) writer.WriteRaw(encloser);
            }

            if (!string.IsNullOrEmpty(BlogSettings.Instance.FeedAuthor))
                writer.WriteElementString("author", BlogSettings.Instance.FeedAuthor);
            if (post != null)
                writer.WriteElementString("comments", String.Concat(publishable.AbsoluteLink.AbsoluteUri, "#comment"));

            writer.WriteElementString("guid", GetPermaLink(publishable).ToString());
            writer.WriteElementString("pubDate", RssDateString(publishable.DateCreated));

            if (publishable.Categories != null)
                foreach (var category in publishable.Categories)
                    writer.WriteElementString("category", category.Title);

            if (BlogSettings.Instance.EnableTagExport && publishable.Categories != null)
                foreach (var tag in publishable.Tags)
                    writer.WriteElementString("betag", "tag", "https://blogengine.io/schemas/tags", tag);

            if (!String.IsNullOrEmpty(publishable.Author))
                writer.WriteElementString("dc", "publisher", "http://purl.org/dc/elements/1.1/", publishable.Author);

            Uri pingbackServer;
            if (Uri.TryCreate(String.Concat(publishable.Blog.AbsoluteWebRoot.ToString().TrimEnd('/'), "/pingback.axd"), UriKind.RelativeOrAbsolute, out pingbackServer))
            {
                writer.WriteElementString("pingback", "server", "http://madskills.com/public/xml/rss/module/pingback/", pingbackServer.ToString());
                writer.WriteElementString("pingback", "target", "http://madskills.com/public/xml/rss/module/pingback/", GetPermaLink(publishable).ToString());
            }

            if (post != null && post.Comments != null)
                writer.WriteElementString("slash", "comments", "http://purl.org/rss/1.0/modules/slash/", post.Comments.Count.ToString(CultureInfo.InvariantCulture));
            if (post != null && post.TrackbackLink != null)
                writer.WriteElementString("trackback", "ping", "http://madskills.com/public/xml/rss/module/trackback/", post.TrackbackLink.ToString());

            writer.WriteElementString("wfw", "comment", "http://wellformedweb.org/CommentAPI/", String.Concat(publishable.AbsoluteLink.AbsoluteUri, "#comment"));
            writer.WriteElementString("wfw", "commentRss", "http://wellformedweb.org/CommentAPI/", string.Format("{0}/syndication.axd?post={1}", publishable.Blog.AbsoluteWebRoot.ToString().TrimEnd('/'), publishable.Id));

            writer.WriteEndElement();
        }

        private void WriteAtomContent(XmlWriter writer, List<IPublishable> publishables, string title)
        {
            writer.WriteElementString("id", Utils.AbsoluteWebRoot.ToString());
            writer.WriteElementString("title", title);
            var updated = publishables.Count > 0 ? ToW3CDateTime(publishables[0].DateModified.ToUniversalTime()) : ToW3CDateTime(DateTime.UtcNow);
            writer.WriteElementString("updated", updated);

            writer.WriteStartElement("link");
            writer.WriteAttributeString("href", Utils.AbsoluteWebRoot.ToString());
            writer.WriteEndElement();

            writer.WriteStartElement("link");
            writer.WriteAttributeString("rel", "self");
            writer.WriteAttributeString("href", $"{Utils.AbsoluteWebRoot}syndication.axd?format=atom");
            writer.WriteEndElement();

            writer.WriteElementString("subtitle", this.Settings.Description);
            this.WriteAtomContentCommonElements(writer);

            foreach (var publishable in publishables.Where(publishable => publishable.IsVisible))
                WriteAtomEntry(writer, publishable);
        }

        private void WriteAtomContentCommonElements(XmlWriter writer)
        {
            writer.WriteStartElement("author");
            writer.WriteElementString("name", this.Settings.AuthorName);
            writer.WriteEndElement();

            writer.WriteStartElement("generator");
            writer.WriteAttributeString("uri", GeneratorUri.ToString());
            writer.WriteAttributeString("version", GeneratorVersion.ToString());
            writer.WriteString(GeneratorName);
            writer.WriteEndElement();

            Uri blogRoll;
            if (Uri.TryCreate(String.Concat(Utils.AbsoluteWebRoot.ToString().TrimEnd('/'), "/opml.axd"), UriKind.RelativeOrAbsolute, out blogRoll))
                writer.WriteElementString("blogChannel", "blogRoll", "http://backend.userland.com/blogChannelModule", blogRoll.ToString());

            if (!String.IsNullOrEmpty(this.Settings.Endorsement))
            {
                Uri blink;
                if (Uri.TryCreate(this.Settings.Endorsement, UriKind.RelativeOrAbsolute, out blink))
                    writer.WriteElementString("blogChannel", "blink", "http://backend.userland.com/blogChannelModule", blink.ToString());
            }

            if (!String.IsNullOrEmpty(this.Settings.AuthorName))
                writer.WriteElementString("dc", "creator", "http://purl.org/dc/elements/1.1/", this.Settings.AuthorName);
            if (!String.IsNullOrEmpty(this.Settings.Description))
                writer.WriteElementString("dc", "description", "http://purl.org/dc/elements/1.1/", this.Settings.Description);
            if (!String.IsNullOrEmpty(this.Settings.Language))
                writer.WriteElementString("dc", "language", "http://purl.org/dc/elements/1.1/", this.Settings.Language);
            if (!String.IsNullOrEmpty(this.Settings.Name))
                writer.WriteElementString("dc", "title", "http://purl.org/dc/elements/1.1/", this.Settings.Name);

            var decimalFormatInfo = new NumberFormatInfo { NumberDecimalDigits = 6 };
            if (this.Settings.GeocodingLatitude != Single.MinValue)
                writer.WriteElementString("geo", "lat", "http://www.w3.org/2003/01/geo/wgs84_pos#", this.Settings.GeocodingLatitude.ToString("N", decimalFormatInfo));
            if (this.Settings.GeocodingLongitude != Single.MinValue)
                writer.WriteElementString("geo", "long", "http://www.w3.org/2003/01/geo/wgs84_pos#", this.Settings.GeocodingLongitude.ToString("N", decimalFormatInfo));
        }

        private void WriteAtomFeed(Stream stream, List<IPublishable> publishables, string title)
        {
            var writerSettings = new XmlWriterSettings { Encoding = Encoding.UTF8, Indent = true };
            using (var writer = XmlWriter.Create(stream, writerSettings))
            {
                writer.WriteStartElement("feed", "http://www.w3.org/2005/Atom");
                foreach (var prefix in SupportedNamespaces.Keys)
                    writer.WriteAttributeString("xmlns", prefix, null, SupportedNamespaces[prefix]);
                this.WriteAtomContent(writer, publishables, title);
                writer.WriteFullEndElement();
            }
        }

        private void WriteRssChannel(XmlWriter writer, IEnumerable<IPublishable> publishables, string title)
        {
            writer.WriteStartElement("channel");
            writer.WriteElementString("title", title);
            writer.WriteElementString("description", this.Settings.Description);
            writer.WriteElementString("link", Utils.AbsoluteWebRoot.ToString());
            this.WriteRssChannelCommonElements(writer);
            foreach (var publishable in publishables.Where(publishable => publishable.IsVisible))
                WriteRssItem(writer, publishable);
            writer.WriteEndElement();
        }

        private void WriteRssChannelCommonElements(XmlWriter writer)
        {
            writer.WriteElementString("docs", "http://www.rssboard.org/rss-specification");
            writer.WriteElementString("generator", $"BlogEngine.NET {BlogSettings.Instance.Version()}");
            if (!String.IsNullOrEmpty(this.Settings.Language))
                writer.WriteElementString("language", this.Settings.Language);

            Uri blogRoll;
            if (Uri.TryCreate(String.Concat(Utils.AbsoluteWebRoot.ToString().TrimEnd('/'), "/opml.axd"), UriKind.RelativeOrAbsolute, out blogRoll))
                writer.WriteElementString("blogChannel", "blogRoll", "http://backend.userland.com/blogChannelModule", blogRoll.ToString());

            if (!String.IsNullOrEmpty(this.Settings.Endorsement))
            {
                Uri blink;
                if (Uri.TryCreate(this.Settings.Endorsement, UriKind.RelativeOrAbsolute, out blink))
                    writer.WriteElementString("blogChannel", "blink", "http://backend.userland.com/blogChannelModule", blink.ToString());
            }

            if (!String.IsNullOrEmpty(this.Settings.AuthorName))
                writer.WriteElementString("dc", "creator", "http://purl.org/dc/elements/1.1/", this.Settings.AuthorName);
            if (!String.IsNullOrEmpty(this.Settings.Name))
                writer.WriteElementString("dc", "title", "http://purl.org/dc/elements/1.1/", this.Settings.Name);

            var decimalFormatInfo = new NumberFormatInfo { NumberDecimalDigits = 6 };
            if (this.Settings.GeocodingLatitude != Single.MinValue)
                writer.WriteElementString("geo", "lat", "http://www.w3.org/2003/01/geo/wgs84_pos#", this.Settings.GeocodingLatitude.ToString("N", decimalFormatInfo));
            if (this.Settings.GeocodingLongitude != Single.MinValue)
                writer.WriteElementString("geo", "long", "http://www.w3.org/2003/01/geo/wgs84_pos#", this.Settings.GeocodingLongitude.ToString("N", decimalFormatInfo));
        }

        private void WriteRssFeed(Stream stream, IEnumerable<IPublishable> publishables, string title)
        {
            var writerSettings = new XmlWriterSettings { Encoding = Encoding.UTF8, Indent = true };
            using (var writer = XmlWriter.Create(stream, writerSettings))
            {
                writer.WriteStartElement("rss");
                writer.WriteAttributeString("version", "2.0");
                foreach (var prefix in SupportedNamespaces.Keys)
                    writer.WriteAttributeString("xmlns", prefix, null, SupportedNamespaces[prefix]);
                this.WriteRssChannel(writer, publishables, title);
                writer.WriteFullEndElement();
            }
        }

        #endregion
    }
}
