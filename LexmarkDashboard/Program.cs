var builder = WebApplication.CreateBuilder(args);

LexmarkDashboard.Services.AppPaths.Init(builder.Configuration["DataDir"]);

// Add services to the container.
builder.Services.AddControllersWithViews();
builder.Services.AddHttpClient(); // <--- ASEGÚRATE DE QUE ESTÉ AQUÍ

var app = builder.Build(); // <--- El build siempre va al final de los servicios

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
Directory.CreateDirectory(LexmarkDashboard.Services.AppPaths.Uploads);
app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new Microsoft.Extensions.FileProviders.PhysicalFileProvider(LexmarkDashboard.Services.AppPaths.Uploads),
    RequestPath = "/files"
});

app.UseRouting();

app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();