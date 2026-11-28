using System;
using System.Globalization;
using System.Web.Mvc;

namespace recruitment_website.Infrastructure
{
    public sealed class InvariantDecimalModelBinder : IModelBinder
    {
        public object BindModel(ControllerContext controllerContext, ModelBindingContext bindingContext)
        {
            if (bindingContext == null) throw new ArgumentNullException("bindingContext");

            var valueResult = bindingContext.ValueProvider.GetValue(bindingContext.ModelName);
            if (valueResult == null) return null;
            bindingContext.ModelState.SetModelValue(bindingContext.ModelName, valueResult);

            var value = (valueResult.AttemptedValue ?? string.Empty).Trim();
            var isNullable = Nullable.GetUnderlyingType(bindingContext.ModelType) != null;
            if (value.Length == 0)
            {
                if (isNullable) return null;
                bindingContext.ModelState.AddModelError(bindingContext.ModelName, "Giá trị số không hợp lệ.");
                return null;
            }

            const NumberStyles styles = NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingWhite | NumberStyles.AllowTrailingWhite;
            decimal parsed;
            var normalized = value.IndexOf(',') >= 0 ? value.Replace(',', '.') : value;
            if (decimal.TryParse(normalized, styles, CultureInfo.InvariantCulture, out parsed)
                || decimal.TryParse(value, styles, CultureInfo.GetCultureInfo("vi-VN"), out parsed))
                return parsed;

            bindingContext.ModelState.AddModelError(bindingContext.ModelName, "Giá trị số không hợp lệ.");
            return null;
        }
    }
}
