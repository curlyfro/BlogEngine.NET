namespace BlogEngine.Core.Web.HttpHandlers
{
    using System;
    using System.ComponentModel;
    using System.Linq;
    using System.Net;
    using System.Text;
    using System.Text.RegularExpressions;
    using System.Web;
    using System.Xml;

    /// <summary>
    /// Recieves pingbacks from other blogs and websites, and 
    ///     registers them as a comment.
    /// </summary>
    public class PingbackHandler : IHttpHandler
    {
        #region Constants and Fields

        private const string Success =
            "<methodResponse><params><param><value><string>Thanks!</string></value></param></params></methodResponse>";

        private static readonly Regex RegexHtml =
            new Regex(
                @"</?\w+((\s+\w+(\s*=\s*(?:"".*?""|'.*?'|[^'"">\s]+))?)+\s*|\s*)/?>",
                RegexOptions.Singleline | RegexOptions.Compiled);

        private static readonly Regex RegexTitle = new Regex(
            @"(?<=<title.*>)([\s\S]*)(?=</title>)", RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private bool containsHtml;
        private bool sourceHasLink;
        private string title;

        #endregion

        #region Events

        public static event EventHandler<EventArgs> Accepted;
        public static event EventHandler<CancelEventArgs> Received;
        public static event EventHandler<EventArgs> Rejected;
        public static event EventHandler<EventArgs> Spammed;

        #endregion

        #region Properties

        public bool IsReusable
        {
            get { return true; }
        }

        #endregion

        #region Public Methods

        public static void OnSpammed(string url)
        {
            if (Spammed != null)
            {
                Spammed(url, EventArgs.Empty);
            }
        }

        #endregion

        #region Implemented Interfaces

        #region IHttpHandler

        public void ProcessRequest(HttpContext context)
        {
            if (!BlogSettings.Instance.IsCommentsEnabled || !BlogSettings.Instance.EnablePingBackReceive)
            {
                context.Response.StatusCode = 404;
                context.Response.End();
            }

            var e = new CancelEventArgs();
            this.OnReceived(e);
            if (e.Cancel)
            {
                return;
            }

            var doc = RetrieveXmlDocument(context);
            var list = doc.SelectNodes("methodCall/params/param/value/string") ??
                       doc.SelectNodes("methodCall/params/param/value");

            if (list == null)
            {
                return;
            }

            var sourceUrl = list[0].InnerText.Trim();
            var targetUrl = list[1].InnerText.Trim();

            this.ExamineSourcePage(sourceUrl, targetUrl);
            context.Response.ContentType = "text/xml";

            var post = GetPostByUrl(targetUrl);
            if (post != null)
            {
                if (IsFirstPingBack(post, sourceUrl))
                {
                    if (this.sourceHasLink && !this.containsHtml)
                    {
                        this.AddComment(sourceUrl, post);
                        this.OnAccepted(sourceUrl);
                        context.Response.Write(Success);
                    }
                    else if (!this.sourceHasLink)
                    {
                        SendError(context, 17, "The source URI does not contain a link to the target URI, and so cannot be used as a source.");
                    }
                    else
                    {
                        OnSpammed(sourceUrl);
                        context.Response.StatusCode = 404;
                    }
                }
                else
                {
                    this.OnRejected(sourceUrl);
                    SendError(context, 48, "The pingback has already been registered.");
                }
            }
            else
            {
                SendError(context, 32, "The specified target URI does not exist.");
            }
        }

        #endregion

        #endregion

        #region Methods

        protected virtual void OnAccepted(string url)
        {
            if (Accepted != null) Accepted(url, EventArgs.Empty);
        }

        protected virtual void OnReceived(CancelEventArgs e)
        {
            if (Received != null) Received(null, e);
        }

        protected virtual void OnRejected(string url)
        {
            if (Rejected != null) Rejected(url, EventArgs.Empty);
        }

        private static string GetDomain(string sourceUrl)
        {
            var start = sourceUrl.IndexOf("://") + 3;
            var stop = sourceUrl.IndexOf("/", start);
            return sourceUrl.Substring(start, stop - start).Replace("www.", string.Empty);
        }

        private static Post GetPostByUrl(string url)
        {
            var start = url.LastIndexOf("/") + 1;
            var stop = url.ToUpperInvariant().IndexOf(".ASPX");
            var name = url.Substring(start, stop - start).ToLowerInvariant();

            return (from post in Post.Posts
                    let legalTitle = Utils.RemoveIllegalCharacters(post.Title).ToLowerInvariant()
                    where name == legalTitle
                    select post).FirstOrDefault();
        }

        private static bool IsFirstPingBack(Post post, string sourceUrl)
        {
            foreach (var comment in post.Comments)
            {
                if (comment.Website != null &&
                    comment.Website.ToString().Equals(sourceUrl, StringComparison.OrdinalIgnoreCase))
                {
                    return false;
                }

                if (comment.IP != null && comment.IP == Utils.GetClientIP())
                {
                    return false;
                }
            }

            return true;
        }

        private static string ParseRequest(HttpContext context)
        {
            var buffer = new byte[context.Request.InputStream.Length];
            context.Request.InputStream.Read(buffer, 0, buffer.Length);
            return Encoding.Default.GetString(buffer);
        }

        private static XmlDocument RetrieveXmlDocument(HttpContext context)
        {
            var xml = ParseRequest(context);
            if (!xml.Contains("<methodName>pingback.ping</methodName>"))
            {
                context.Response.StatusCode = 404;
                context.Response.End();
            }

            var doc = new XmlDocument() { XmlResolver = null };
            doc.LoadXml(xml);
            return doc;
        }

        private static void SendError(HttpContext context, int code, string message)
        {
            var sb = new StringBuilder();
            sb.Append("<?xml version=\"1.0\"?>");
            sb.Append("<methodResponse>");
            sb.Append("<fault>");
            sb.Append("<value>");
            sb.Append("<struct>");
            sb.Append("<member>");
            sb.Append("<name>faultCode</name>");
            sb.AppendFormat("<value><int>{0}</int></value>", code);
            sb.Append("</member>");
            sb.Append("<member>");
            sb.Append("<name>faultString</name>");
            sb.AppendFormat("<value><string>{0}</string></value>", message);
            sb.Append("</member>");
            sb.Append("</struct>");
            sb.Append("</value>");
            sb.Append("</fault>");
            sb.Append("</methodResponse>");

            context.Response.Write(sb.ToString());
        }

        private void AddComment(string sourceUrl, Post post)
        {
            var comment = new Comment
                {
                    Id = Guid.NewGuid(),
                    Author = GetDomain(sourceUrl),
                    Website = new Uri(sourceUrl)
                };
            comment.Content = $"Pingback from {comment.Author}{Environment.NewLine}{Environment.NewLine}{title}";
            comment.DateCreated = DateTime.Now;
            comment.Email = "pingback";
            comment.IP = Utils.GetClientIP();
            comment.Parent = post;
            comment.IsApproved = true;
            post.AddComment(comment);
        }

        private void ExamineSourcePage(string sourceUrl, string targetUrl)
        {
            try
            {
                var remoteFile = new RemoteFile(new Uri(sourceUrl), true);
                var html = remoteFile.GetFileAsString();
                this.title = RegexTitle.Match(html).Value.Trim();
                this.containsHtml = RegexHtml.IsMatch(this.title);
                this.sourceHasLink = html.ToUpperInvariant().Contains(targetUrl.ToUpperInvariant());
            }
            catch (WebException)
            {
                this.sourceHasLink = false;
            }
        }

        #endregion
    }
}
