// --------------------------------------------------------------------------------------------------------------------
// <summary>
//   Linq Length Expression Builder
// </summary>
// --------------------------------------------------------------------------------------------------------------------

namespace BlogEngine.Core.Compilation
{
    using System;
    using System.Linq;

    // [PORT-TODO: System.Web.Compilation.ExpressionBuilder, BoundPropertyEntry, ExpressionBuilderContext, ExpressionPrefix attribute, and BuildManager.GetType do not exist in ASP.NET Core. The Web Forms expression builder pipeline has no equivalent. This class is stubbed per customer instructions.]

    /// <summary>
    /// Linq Length Expression Builder
    /// </summary>
    /// <remarks>
    /// The example usage below uses an Employee table with a Name column. Employee may need to be namespace referenced
    ///     like improvGroup.Manager.Data.Employee if the namespace of the page is different than the data entity namespace.
    /// </remarks>
    /// <example>
    /// &lt;asp:TextBox ID="TextBoxName" runat="server" MaxLength='&lt;%$LinqLength:Employee.Name%&gt;' /&gt;
    /// </example>
    public class LinqLengthExpressionBuilder
    {
        // [PORT-TODO: GetCodeExpression relied on BoundPropertyEntry, ExpressionBuilderContext, and BuildManager.GetType from System.Web.Compilation which do not exist in ASP.NET Core.]

        #region Methods

        /// <summary>
        /// Gets the end of the string after the last instance of the last.
        /// </summary>
        /// <param name="value">
        /// The string value.
        /// </param>
        /// <param name="last">
        /// The value to search for.
        /// </param>
        /// <returns>
        /// The string after the last instance of last.
        /// </returns>
        private static string AfterLast(string value, string last)
        {
            if (value == null)
            {
                throw new ArgumentNullException(nameof(value));
            }

            return value.Substring(value.LastIndexOf(last) + last.Length);
        }

        /// <summary>
        /// Get the string up to the last instance of last.
        /// </summary>
        /// <param name="value">
        /// The string value.
        /// </param>
        /// <param name="last">
        /// The instance to search for the last of.
        /// </param>
        /// <returns>
        /// The string up to the last instance of last.
        /// </returns>
        private static string BeforeLast(string value, string last)
        {
            if (value == null)
            {
                throw new ArgumentNullException(nameof(value));
            }

            if (last == null)
            {
                throw new ArgumentNullException(nameof(last));
            }

            return value.Substring(0, value.LastIndexOf(last));
        }

        /// <summary>
        /// Gets the string value between the start and the end.
        /// </summary>
        /// <param name="value">
        /// The value to search.
        /// </param>
        /// <param name="startText">
        /// The start text to skip.
        /// </param>
        /// <param name="endText">
        /// The end text to skip.
        /// </param>
        /// <returns>
        /// The middle of the string between start and end.
        /// </returns>
        private static string BetweenFirst(string value, string startText, string endText)
        {
            if (value == null)
            {
                throw new ArgumentNullException(nameof(value));
            }

            var start = value.IndexOf(startText, StringComparison.OrdinalIgnoreCase) + startText.Length;
            var end = value.IndexOf(endText, start, StringComparison.OrdinalIgnoreCase);

            return value.Substring(start, end - start);
        }

        // [PORT-TODO: PropertyLength used BuildManager.GetType (System.Web.Compilation) and System.Data.Linq.Mapping.ColumnAttribute (LINQ to SQL), neither of which are available in ASP.NET Core.]

        #endregion
    }
}
