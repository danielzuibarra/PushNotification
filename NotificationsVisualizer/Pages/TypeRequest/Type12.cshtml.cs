using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace NotificationsVisualizer.Pages.TypeRequest
{
    public class Type12Model : PageModel
    {
        [BindProperty(SupportsGet = true)]
        public int IdRequest { get; set; }
        public void OnGet()
        {
        }
    }
}
