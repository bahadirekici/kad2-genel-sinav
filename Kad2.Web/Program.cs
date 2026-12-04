using Kad2.Web;
using Kad2.Web.Services;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

builder.Services.AddScoped(_ => new HttpClient
{
    BaseAddress = new Uri(builder.HostEnvironment.BaseAddress),
});

builder.Services.AddScoped<LocalStore>();
builder.Services.AddScoped<QuestionRepository>();
builder.Services.AddScoped<StatsStore>();
builder.Services.AddScoped<ExamRunner>();

await builder.Build().RunAsync();
