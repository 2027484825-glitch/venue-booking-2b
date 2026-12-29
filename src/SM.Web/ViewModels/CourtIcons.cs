using Microsoft.AspNetCore.Html;
using System.Text.Encodings.Web;

namespace SM.Web.ViewModels;

public static class CourtIcons
{
    public static IHtmlContent Icon(string name) => new HtmlString(
        $"<svg aria-hidden='true' class='court-icon'><use href='/court/icons.svg#{HtmlEncoder.Default.Encode(name)}'/></svg>");
}
