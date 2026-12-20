using System.Globalization;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;

// The client takes the culture of the server, so that the text a component prints is the same in every rendering.
CultureInfo.DefaultThreadCurrentCulture = CultureInfo.DefaultThreadCurrentUICulture = new CultureInfo("en-US");

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.Services.AddFluentCmsComponents();

await builder.Build().RunAsync();
