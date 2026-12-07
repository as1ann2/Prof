using System;
using System.Net.Http;
using System.Net.Http.Headers;

namespace ProfDesktop;

public static class Api
{
    public static readonly HttpClient Client = new HttpClient()
    {
        BaseAddress = new Uri("http://localhost:5056/")
    };

    public static void ApplyToken()
    {
        Client.DefaultRequestHeaders.Authorization=
            new AuthenticationHeaderValue("Bearer", Session.Token);
    }
}