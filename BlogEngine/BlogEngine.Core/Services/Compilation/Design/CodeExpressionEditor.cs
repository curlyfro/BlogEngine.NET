// --------------------------------------------------------------------------------------------------------------------
// <summary>
//   Code Expression Editor
// </summary>
// --------------------------------------------------------------------------------------------------------------------

namespace BlogEngine.Core.Compilation.Design
{
using System;

    /// <summary>
    /// Base Expression Editor for .NET Core - replacement for System.Web.UI.Design.ExpressionEditor
    /// </summary>
    public abstract class ExpressionEditor
    {
        /// <summary>
        /// Evaluates an expression string and provides the design-time value for a control property.
        /// </summary>
        /// <param name="expression">An expression string to evaluate.</param>
        /// <param name="parseTimeData">An object containing additional parsing information.</param>
        /// <param name="propertyType">The type of the property to which expression is bound.</param>
        /// <param name="serviceProvider">A service provider implementation.</param>
        /// <returns>The object referenced by the evaluated expression string.</returns>
        public virtual object EvaluateExpression(
            string expression, object parseTimeData, Type propertyType, IServiceProvider serviceProvider)
        {
            return null;
        }
    }

    /// <summary>
    /// Code Expression Editor
    /// </summary>
    public class CodeExpressionEditor : ExpressionEditor
    {
        #region Public Methods

        /// <summary>
        /// Evaluates an expression string and provides the design-time value for a control property.
        /// </summary>
        /// <param name="expression">
        /// An expression string to evaluate. The expression does not include the expression prefix.
        /// </param>
        /// <param name="parseTimeData">
        /// An object containing additional parsing information for evaluating <paramref name="expression"/>. This typically is provided by the expression builder.
        /// </param>
        /// <param name="propertyType">
        /// The type of the control property to which <paramref name="expression"/> is bound.
        /// </param>
        /// <param name="serviceProvider">
        /// A service provider implementation supplied by the designer host, used to obtain additional design-time services.
        /// </param>
        /// <returns>
        /// The object referenced by the evaluated expression string, if the expression evaluation succeeded; otherwise, null.
        /// </returns>
        public override object EvaluateExpression(
            string expression, object parseTimeData, Type propertyType, IServiceProvider serviceProvider)
        {
            return string.Concat("[Code:", expression, "]");
        }

        #endregion
    }
}
