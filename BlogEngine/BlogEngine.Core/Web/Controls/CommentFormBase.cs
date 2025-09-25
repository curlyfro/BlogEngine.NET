using Microsoft.AspNetCore.SystemWebAdapters.UI;
using Microsoft.AspNetCore.Components;

namespace BlogEngine.Core.Web.Controls
{
    /// <summary>
    /// Base class for comment form control
    /// </summary>
public class CommentFormBase : Microsoft.AspNetCore.Components.ComponentBase
    {
        /// <summary>
        /// Current post
        /// </summary>
        public IPublishable PostItem { get; set; }
    }
}
