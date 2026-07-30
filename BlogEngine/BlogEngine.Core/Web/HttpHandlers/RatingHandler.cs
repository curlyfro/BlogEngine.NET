namespace BlogEngine.Core.Web.HttpHandlers
{
    using System;
    using System.Web;

    /// <summary>
    /// Receives and records all ratings comming in from the rating control.
    /// </summary>
    public class RatingHandler : IHttpHandler
    {
        #region Properties

        public bool IsReusable
        {
            get { return false; }
        }

        #endregion

        #region Implemented Interfaces

        #region IHttpHandler

        public void ProcessRequest(HttpContext context)
        {
            if (!BlogSettings.Instance.EnableRating || !Security.IsAuthorizedTo(Rights.SubmitRatingsOnPosts))
            {
                throw new System.Security.SecurityException();
            }
            else
            {
                var rating = context.Request.QueryString["rating"];
                int rate;
                if (rating != null && int.TryParse(rating, out rate))
                {
                    var id = context.Request.QueryString["id"];
                    if (id != null && id.Length == 36 && rate > 0 && rate < 6)
                    {
                        try
                        {
                            if (HasRated(id))
                            {
                                context.Response.Write($"{rate}HASRATED");
                                context.Response.End();
                            }
                            else
                            {
                                var post = Post.GetPost(new Guid(id));
                                post.Rate(rate);

                                SetCookie(id, context);
                                context.Response.Write($"{rate}OK");
                                context.Response.End();
                            }
                        }
                        catch (Exception)
                        {
                            // Something failed.
                        }
                    }
                }
                context.Response.Write("FAIL");
            }
        }

        #endregion

        #endregion

        #region Methods

        private static bool HasRated(string postId)
        {
            var ratingCookie = HttpContext.Current.Request.Cookies["rating"];

            if (ratingCookie != null)
            {
                return ratingCookie.Value.Contains(postId);
            }

            return false;
        }

        private static void SetCookie(string id, HttpContext context)
        {
            var cookie = context.Request.Cookies["rating"] ?? new HttpCookie("rating");

            cookie.Expires = DateTime.Now.AddYears(2);
            cookie.Value += id;
            context.Response.Cookies.Add(cookie);
        }

        #endregion
    }
}
