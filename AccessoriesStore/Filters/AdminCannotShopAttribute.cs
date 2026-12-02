using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace AccessoriesStore.Filters
{
    // Put [AdminCannotShop] above a controller class.
    // If the logged-in user is an Admin, every action of that controller sends him to the home page.
    // Customers and guests are not affected.
    public class AdminCannotShopAttribute : ActionFilterAttribute
    {
        public override void OnActionExecuting(ActionExecutingContext context)
        {
            if (context.HttpContext.User.IsInRole("Admin"))
            {
                context.Result = new RedirectToActionResult("Index", "Home", null);
            }
        }
    }
}