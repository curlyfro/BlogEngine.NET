// --------------------------------------------------------------------------------------------------------------------
// <summary>
//   Base Server Object Expression Builder
// </summary>
// --------------------------------------------------------------------------------------------------------------------

namespace BlogEngine.Core.Compilation
{
    using System;
    using System.CodeDom;
    using System.ComponentModel;
    using Microsoft.AspNetCore.Http;

    // [PORT-TODO: System.Web.Compilation.ExpressionBuilder, BoundPropertyEntry, and ExpressionBuilderContext do not exist in ASP.NET Core. The Web Forms expression builder pipeline has no equivalent. This class is stubbed per customer instructions.]

    /// <summary>
    /// Base Server Object Expression Builder
    /// </summary>
    public abstract class BaseServerObjectExpressionBuilder
    {
        #region Properties

        /// <summary>
        ///     Gets the name of the source object.
        /// </summary>
        /// <value>The name of the source object.</value>
        public abstract string SourceObjectName { get; }

        /// <summary>
        ///     When overridden in a derived class, returns a value indicating whether the current expression builder object supports no-compile pages.
        /// </summary>
        /// <returns>true if the expression builder supports expression evaluation; otherwise, false.</returns>
        public virtual bool SupportsEvaluate
        {
            get
            {
                return true;
            }
        }

        #endregion

        #region Public Methods

        // [PORT-TODO: EvaluateExpression relied on BoundPropertyEntry and ExpressionBuilderContext from System.Web.Compilation which do not exist in ASP.NET Core. Stubbed.]

        // [PORT-TODO: GetCodeExpression relied on BoundPropertyEntry and ExpressionBuilderContext from System.Web.Compilation which do not exist in ASP.NET Core. Stubbed.]

        /// <summary>
        /// Gets the requested value.
        /// </summary>
        /// <param name="key">
        /// The key of the requested value.
        /// </param>
        /// <param name="targetType">
        /// Type of the target.
        /// </param>
        /// <param name="propertyName">
        /// Name of the property.
        /// </param>
        /// <returns>
        /// The requested value.
        /// </returns>
        public object GetRequestedValue(string key, Type targetType, string propertyName)
        {
            // Get the value
            var value = this.GetValue(key);

            // Make sure that the value exists
            if (value == null)
            {
                throw new InvalidOperationException(
                    $"{SourceObjectName} field '{key}' not found.");
            }

            // If the value is being assigned to a control property we may need to convert it
            if (targetType != null)
            {
                var propDesc = TypeDescriptor.GetProperties(targetType)[propertyName];

                // Type mismatch - make sure that the value can be converted
                if (propDesc != null && propDesc.PropertyType != value.GetType() && propDesc.Converter != null)
                {
                    if (propDesc.Converter.CanConvertFrom(value.GetType()) == false)
                    {
                        throw new InvalidOperationException(
                            $"{SourceObjectName} value '{key}' cannot be converted to type {propDesc.PropertyType}.");
                    }

                    return propDesc.Converter.ConvertFrom(value);
                }
            }

            // If we reach here, no type mismatch - return the value
            return value;
        }

        #endregion

        #region Methods

        /// <summary>
        /// Gets the value.
        /// </summary>
        /// <param name="key">
        /// The key of the value to retrieve.
        /// </param>
        /// <returns>
        /// The value.
        /// </returns>
        protected abstract object GetValue(string key);

        #endregion
    }
}
