// --------------------------------------------------------------------------------------------------------------------
// <summary>
//   The Post Calendar
// </summary>
// --------------------------------------------------------------------------------------------------------------------

namespace App_Code.Controls
{
    using System;
    using System.IO;
    using System.Linq;
    using System.Net;
    using System.Text;
    using System.Collections.Generic;

    using BlogEngine.Core;
    using Microsoft.AspNetCore.Http;

    /// <summary>
    /// The Post Calendar.
    /// Ported from Web Forms Calendar control to a plain class that renders calendar HTML.
    /// </summary>
    public class PostCalendar
    {
        #region Constants and Fields

        private readonly IHttpContextAccessor _httpContextAccessor;

        #endregion

        #region Constructors

        public PostCalendar(IHttpContextAccessor httpContextAccessor)
        {
            _httpContextAccessor = httpContextAccessor;
            VisibleDate = DateTime.Now;
            ShowPostTitles = false;
            ShowTitle = true;
            PrevMonthText = "&lt;";
            NextMonthText = "&gt;";
        }

        #endregion

        #region Properties

        /// <summary>
        /// Gets or sets a value indicating whether ShowPostTitles.
        /// </summary>
        public bool ShowPostTitles { get; set; }

        /// <summary>
        /// Gets or sets the visible date.
        /// </summary>
        public DateTime VisibleDate { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether to show the title.
        /// </summary>
        public bool ShowTitle { get; set; }

        /// <summary>
        /// Gets or sets the previous month text.
        /// </summary>
        public string PrevMonthText { get; set; }

        /// <summary>
        /// Gets or sets the next month text.
        /// </summary>
        public string NextMonthText { get; set; }

        #endregion

        #region Public Methods

        /// <summary>
        /// Renders the calendar HTML for a given date context.
        /// </summary>
        /// <param name="dateParam">Optional date query string value to set the visible date.</param>
        /// <returns>The rendered calendar HTML.</returns>
        public string RenderCalendar(string dateParam = null)
        {
            if (!string.IsNullOrEmpty(dateParam))
            {
                DateTime date;
                if (DateTime.TryParse(dateParam, out date))
                {
                    VisibleDate = date;
                }
            }

            if (VisibleDate == DateTime.MinValue)
            {
                VisibleDate = DateTime.Now;
            }

            if (!ShowPostTitles)
            {
                ShowTitle = false;
            }

            var sb = new StringBuilder();

            if (ShowPostTitles)
            {
                RenderPostTitleCalendar(sb);
            }
            else
            {
                RenderCompactCalendar(sb);
            }

            return sb.ToString();
        }

        /// <summary>
        /// Renders the calendar for a callback navigation (returns just the calendar portion).
        /// </summary>
        /// <param name="eventArgument">The date string argument.</param>
        /// <returns>The rendered calendar HTML for the given month.</returns>
        public string GetCallbackResult(string eventArgument)
        {
            DateTime date;
            if (!DateTime.TryParse(eventArgument, out date))
            {
                return string.Empty;
            }

            VisibleDate = date;
            ShowTitle = false;
            return RenderCalendar(eventArgument);
        }

        #endregion

        #region Private Methods

        private void RenderCompactCalendar(StringBuilder writer)
        {
            writer.Append("<div id=\"calendarContainer\">");
            writer.Append("<table class=\"calendar\" summary=\"\" style=\";border-collapse:collapse;\">");
            writer.Append("<tr><td>");

            var oldest = GetOldestPostDate();

            if (VisibleDate.Year != oldest.Year || VisibleDate.Month != oldest.Month)
            {
                writer.AppendFormat("<a href=\"javascript:BlogEngine.Calendar.nav('{0}')\">{1}</a>&nbsp;&nbsp;",
                    VisibleDate.AddMonths(-1).ToString("yyyy-MM-dd"),
                    WebUtility.HtmlEncode(PrevMonthText));
            }
            else
            {
                writer.AppendFormat("{0}&nbsp;&nbsp;", WebUtility.HtmlEncode(PrevMonthText));
            }

            writer.Append("</td><td style=\"text-align:center;width:100px\">");
            writer.Append(VisibleDate.ToString("MMMM yyyy"));
            writer.Append("</td><td align=\"right\">");

            if (VisibleDate.Year != DateTime.Now.Year || VisibleDate.Month != DateTime.Now.Month)
            {
                writer.AppendFormat("&nbsp;&nbsp;<a href=\"javascript:BlogEngine.Calendar.nav('{0}')\">{1}</a>",
                    VisibleDate.AddMonths(1).ToString("yyyy-MM-dd"),
                    WebUtility.HtmlEncode(NextMonthText));
            }
            else
            {
                writer.AppendFormat("&nbsp;&nbsp;{0}", WebUtility.HtmlEncode(NextMonthText));
            }

            writer.Append("</td></tr>");
            writer.Append("</table>");

            // Render the days grid
            RenderDaysGrid(writer);

            writer.Append("</div>");

            // Render the script
            writer.Append(Script());
        }

        private void RenderPostTitleCalendar(StringBuilder writer)
        {
            RenderDaysGrid(writer);
        }

        private void RenderDaysGrid(StringBuilder writer)
        {
            writer.Append("<table class=\"calendar\" summary=\"Post calendar\" style=\"border-collapse:collapse;\">");

            // Render day headers
            writer.Append("<tr>");
            var firstDayOfWeek = System.Globalization.CultureInfo.CurrentCulture.DateTimeFormat.FirstDayOfWeek;
            for (int i = 0; i < 7; i++)
            {
                var day = (DayOfWeek)(((int)firstDayOfWeek + i) % 7);
                writer.AppendFormat("<th>{0}</th>",
                    System.Globalization.CultureInfo.CurrentCulture.DateTimeFormat.AbbreviatedDayNames[(int)day]);
            }
            writer.Append("</tr>");

            // Calculate the first date to display
            var firstOfMonth = new DateTime(VisibleDate.Year, VisibleDate.Month, 1);
            int daysInMonth = DateTime.DaysInMonth(VisibleDate.Year, VisibleDate.Month);
            int startOffset = ((int)firstOfMonth.DayOfWeek - (int)firstDayOfWeek + 7) % 7;

            var startDate = firstOfMonth.AddDays(-startOffset);

            // Render 6 weeks
            for (int week = 0; week < 6; week++)
            {
                writer.Append("<tr>");
                for (int d = 0; d < 7; d++)
                {
                    var currentDate = startDate.AddDays(week * 7 + d);
                    bool isCurrentMonth = currentDate.Month == VisibleDate.Month;
                    bool isToday = currentDate.Date == DateTime.Now.Date;

                    string idAttr = isToday ? " id=\"today\"" : "";
                    string cssClass = isCurrentMonth ? "" : " class=\"OtherMonth\"";

                    if (isCurrentMonth)
                    {
                        var list = Post.GetPostsByDate(currentDate, currentDate);
                        if (list.Count > 0)
                        {
                            writer.AppendFormat("<td{0}{1}>", idAttr, cssClass);
                            if (ShowPostTitles)
                            {
                                writer.Append(currentDate.Day.ToString());
                                foreach (var post in list.Where(p => p.IsVisible))
                                {
                                    writer.AppendFormat("<br /><br /><a href=\"{0}\">{1}</a>",
                                        post.RelativeOrAbsoluteLink,
                                        WebUtility.HtmlEncode(post.Title));
                                }
                            }
                            else
                            {
                                if (list[0].IsVisible)
                                {
                                    writer.AppendFormat("<a class=\"exist\" href=\"{0}{1}/{2}/{3}/default{4}\">{5}</a>",
                                        Utils.RelativeOrAbsoluteWebRoot,
                                        currentDate.Year,
                                        currentDate.Month.ToString("00"),
                                        currentDate.Day.ToString("00"),
                                        BlogConfig.FileExtension,
                                        currentDate.Day);
                                }
                                else
                                {
                                    writer.Append(currentDate.Day.ToString());
                                }
                            }
                            writer.Append("</td>");
                        }
                        else
                        {
                            writer.AppendFormat("<td{0}{1}>{2}</td>", idAttr, cssClass, currentDate.Day);
                        }
                    }
                    else
                    {
                        writer.AppendFormat("<td{0} class=\"OtherMonth\">{1}</td>", idAttr, currentDate.Day);
                    }
                }
                writer.Append("</tr>");

                // Stop if we've passed the end of the month
                var lastDateInWeek = startDate.AddDays((week + 1) * 7 - 1);
                if (lastDateInWeek.Month > VisibleDate.Month || lastDateInWeek.Year > VisibleDate.Year)
                {
                    break;
                }
            }

            writer.Append("</table>");
        }

        /// <summary>
        /// Gets the oldest post date.
        /// </summary>
        /// <returns>The oldest post date.</returns>
        private static DateTime GetOldestPostDate()
        {
            List<Post> applicablePosts = Post.ApplicablePosts;
            return applicablePosts.Count > 0 ? applicablePosts[applicablePosts.Count - 1].DateCreated : DateTime.Now;
        }

        /// <summary>
        /// Scripts this instance.
        /// </summary>
        /// <returns>The script.</returns>
        private string Script()
        {
            var sb = new StringBuilder();
            sb.Append(@"<script type=""text/javascript"">
function setupBlogEngineCalendar() {
  BlogEngine.Calendar = {
      months: {},
      nav: function(date) {
          var m = BlogEngine.Calendar.months;
          if (m[date] == null || m[date] == 'undefined')  {
              // Make an AJAX call to get the calendar for the given month
              fetch('/PostCalendar/callback?date=' + encodeURIComponent(date))
                .then(function(response) { return response.text(); })
                .then(function(html) { BlogEngine.updateCalendar(html, date); });
          } else {
              BlogEngine.updateCalendar(m[date], date);
          }
      }
  };
}
if (typeof BlogEngine !== 'undefined' && BlogEngine.addLoadEvent) {
  BlogEngine.addLoadEvent(setupBlogEngineCalendar);
} else {
  document.addEventListener('DOMContentLoaded', setupBlogEngineCalendar);
}
</script>");

            return sb.ToString();
        }

        #endregion
    }
}
