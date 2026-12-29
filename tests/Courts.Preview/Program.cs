using Microsoft.AspNetCore.Mvc.Filters;
using SM.Web.Preview;
using SM.Web.ViewModels;

var builder = WebApplication.CreateBuilder(new WebApplicationOptions {
    Args = args, WebRootPath = Path.Combine(AppContext.BaseDirectory, "wwwroot")
});
builder.WebHost.UseUrls("http://127.0.0.1:5298");
builder.Services.AddControllersWithViews(options => options.Filters.Add<PreviewLabel>());
builder.Services.AddScoped<ICourtCatalog, PreviewCatalog>();
var app = builder.Build();
app.UseStaticFiles();
app.MapGet("/", () => Results.Redirect("/courts"));
app.MapControllers();
app.Run();

sealed class PreviewLabel : ActionFilterAttribute
{
    public override void OnActionExecuting(ActionExecutingContext context)
    {
        if (context.Controller is Microsoft.AspNetCore.Mvc.Controller controller)
            controller.ViewData["CourtPreview"] = true;
    }
}
