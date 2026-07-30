namespace BlogEngine.Core.Web.HttpHandlers
{
    using System;
    using System.ComponentModel;
    using System.Linq;
    using System.Net;
    using System.Text.RegularExpressions;
    using System.Web;

    /// <summary>
    /// Trackback Handler
    /// </summary>
    public class TrackbackHandler : IHttpHandler
    {
        #region Constants and Fields

        private static readonly Regex RegexHtml =
            new Regex(
                @"</?\w+((\s+\w+(\s*=\s*(?:"".*?""|'.*?'|[^'"">\s]+))?)+\s*|\s*)/?>",
                RegexOptions.Singleline | RegexOptions.Compiled);

        private bool sourceHasLink;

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
            if (Spammed != null) Spammed(url, EventArgs.Empty);
        }

        #endregion

        #region Implemented Interfaces

        #region IHttpHandler

        public void ProcessRequest(HttpContext context)
        {
            if (!BlogSettings.Instance.IsCommentsEnabled || !BlogSettings.Instance.EnableTrackBackReceive)
            {
                context.Response.StatusCode = 404;
                context.Response.End();
            }

            var e = new CancelEventArgs();
            this.OnReceived(e);
            if (e.Cancel) return;

            var postId = context.Request.Params["id"];
            var title = context.Request.Params["title"];
            var excerpt = context.Request.Params["excerpt"];
            var blogName = context.Request.Params["blog_name"];
            var url = string.Empty;

            if (context.Request.Params["url"] != null)
            {
                url = context.Request.Params["url"].Split(',')[0];
            }

            Post post;

            if (!string.IsNullOrEmpty(title) && !string.IsNullOrEmpty(postId) && !string.IsNullOrEmpty(blogName) &&
                postId.Length == 36)
            {
                post = Post.GetPost(new Guid(postId));
                this.ExamineSourcePage(url, post.AbsoluteLink.AbsoluteUri);
                var containsHtml = !string.IsNullOrEmpty(excerpt) &&
                                   (RegexHtml.IsMatch(excerpt) || RegexHtml.IsMatch(title) ||
                                    RegexHtml.IsMatch(blogName));

                if (IsFirstPingBack(post, url) && this.sourceHasLink && !containsHtml)
                {
                    AddComment(url, post, blogName, title, excerpt);
                    this.OnAccepted(url);
                    context.Response.Write(
                        "<?xml version=\"1.0\" encoding=\"iso-8859-1\"?><response><error>0</error></response>");
                    context.Response.End();
                }
                else if (!IsFirstPingBack(post, url))
                {
                    this.OnRejected(url);
                    context.Response.Write(
                        "<?xml version=\"1.0\" encoding=\"iso-8859-1\"?><response><error>Trackback already registered</error></response>");
                    context.Response.End();
                }
                else if (!this.sourceHasLink || containsHtml)
                {
                    OnSpammed(url);
                    context.Response.Write(
                        "<?xml version=\"1.0\" encoding=\"iso-8859-1\"?><response><error>The source page does not link</error></response>");
                    context.Response.End();
                }
            }
            else
            {
                context.Response.Redirect(Utils.RelativeWebRoot);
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

        private static void AddComment(string sourceUrl, Post post, string blogName, string title, string excerpt)
        {
            var comment = new Comment
                {
                    Id = Guid.NewGuid(),
                    Author = blogName,
                    Website = new Uri(sourceUrl),
                    Content = title + Environment.NewLine + Environment.NewLine + excerpt,
                    Email = "trackback",
                    Parent = post,
                    DateCreated = DateTime.Now,
                    IP = Utils.GetClientIP(),
                    IsApproved = true
                };
            post.AddComment(comment);
        }

        private static bool IsFirstPingBack(Post post, string sourceUrl)
        {
            return
                !post.Comments.Any(
                    comment =>
                        comment.Website != null &&
                        comment.Website.ToString().Equals(sourceUrl, StringComparison.OrdinalIgnoreCase)) &&
                !post.Comments.Any(
                    comment =>
                        comment.IP != null &&
                        comment.IP == Utils.GetClientIP());
        }

        private void ExamineSourcePage(string sourceUrl, string targetUrl)
        {
            try
            {
                var remoteFile = new RemoteFile(new Uri(sourceUrl), true);
                var html = remoteFile.GetFileAsString();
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
