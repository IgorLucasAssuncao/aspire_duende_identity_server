using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace front_end.Controllers;

public class HomeController : Controller
{
    private readonly IHttpClientFactory _httpClientFactory;

    public HomeController(IHttpClientFactory httpClientFactory)
    {
        _httpClientFactory = httpClientFactory;
    }

    [Authorize]
    public async Task<IActionResult> Index()
    {
        if (User.Identity != null && User.Identity.IsAuthenticated)
        {
            var client = _httpClientFactory.CreateClient("MeuBff");

            var response = await client.GetAsync("/api/dados");

            if (response.IsSuccessStatusCode)
                ViewBag.MensagemDoBff = await response.Content.ReadAsStringAsync();
            else
                ViewBag.MensagemDoBff = "Erro ao se comunicar com a API.";
        }
        else
        {
            ViewBag.MensagemDoBff = "Você precisa fazer login para ver os dados secretos.";
        }

        return View();
    }
}