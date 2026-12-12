using DotDojo.Widget;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;

var builder = WebAssemblyHostBuilder.CreateDefault(args);

// The same tag as variant B: a host page uses one or the other.
builder.RootComponents.RegisterCustomElement<QuestionOfTheDay>("dotdojo-question-du-jour");

// No base address: the widget runs on someone else's page, and the loader tells it where DotDojo is.
builder.Services.AddScoped(_ => new HttpClient());

await builder.Build().RunAsync();
