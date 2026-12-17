using System.Text.Encodings.Web;
using System.Text.Unicode;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.Extensions.WebEncoders;
using QuanLyThuVienXml.Services;

var builder = WebApplication.CreateBuilder(args);

// Add MVC Controllers with Views and Web API support
builder.Services.AddControllersWithViews();
builder.Services.Configure<WebEncoderOptions>(options =>
{
    options.TextEncoderSettings = new TextEncoderSettings(UnicodeRanges.All);
});
builder.Services.AddDataProtection().UseEphemeralDataProtectionProvider();

// Session for role-based login (Admin, Thủ thư / Bán hàng, Độc giả / Khách)
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromHours(4);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    options.Cookie.Name = ".UTE.ThuVienXml.Session";
});

// Register core XML & SQL Sync services
builder.Services.AddSingleton<XmlThuVienService>();
builder.Services.AddScoped<DongBoSqlXmlService>();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

var contentTypeProvider = new FileExtensionContentTypeProvider();
contentTypeProvider.Mappings[".xsl"] = "application/xml; charset=utf-8";
contentTypeProvider.Mappings[".xslt"] = "application/xml; charset=utf-8";
contentTypeProvider.Mappings[".xsd"] = "application/xml; charset=utf-8";

app.UseStaticFiles(new StaticFileOptions
{
    ContentTypeProvider = contentTypeProvider
});
app.UseRouting();
app.UseSession();
app.UseAuthorization();

app.MapControllers();
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
