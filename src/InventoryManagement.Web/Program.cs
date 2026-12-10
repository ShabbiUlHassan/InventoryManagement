using InventoryManagement.Application;
using InventoryManagement.Infrastructure;
using InventoryManagement.Web.Extensions;
using InventoryManagement.Web.Filters;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

// Serilog configuration
builder.Host.UseSerilog((context, services, configuration) => configuration
    .ReadFrom.Configuration(context.Configuration)
    .ReadFrom.Services(services)
    .Enrich.FromLogContext());
   // .Enrich.WithThreadId()
   // .Enrich.WithProcessId());

// Add services
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

builder.Services.AddControllersWithViews(options =>
{
    options.Filters.Add<ValidationFilter>();
    options.Filters.Add<AutoValidateAntiforgeryTokenAttribute>();
})
.AddRazorRuntimeCompilation();

var app = builder.Build();

// Configure pipeline
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}
else
{
    app.UseDeveloperExceptionPage();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseSerilogRequestLogging();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Dashboard}/{action=Index}/{id?}");

// Ensure database created and seeded
using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<InventoryManagement.Infrastructure.Persistence.ApplicationDbContext>();
    context.Database.Migrate();
    await InventoryManagement.Infrastructure.Seed.DatabaseSeeder.SeedAsync(context);
}

app.Run();