using Docs.Client;
using Docs.Client.Content;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.Services.AddFluentCmsComponents();
builder.Services.AddSingleton<DocCatalog>();
builder.Services.AddScoped<SiteLocation>();
await builder.Build().RunAsync();
