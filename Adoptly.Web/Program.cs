using Adoptly.Web.Data;
using Adoptly.Web.Managers;
using Microsoft.EntityFrameworkCore;
using Azure.Storage.Blobs;

var builder = WebApplication.CreateBuilder(args);

// -----------------------------
// Registrar servicios
// -----------------------------

// DbContext
builder.Services.AddDbContext<DataContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DataContext"))
);

// BlobServiceClient
builder.Services.AddSingleton(provider =>
{
    var configuration = provider.GetRequiredService<IConfiguration>();
    var blobConnectionString = configuration.GetConnectionString("BlobStorage");

    if (string.IsNullOrEmpty(blobConnectionString))
        throw new InvalidOperationException("La cadena de conexión 'BlobStorage' no está configurada en appsettings.json");

    return new BlobServiceClient(blobConnectionString);
});

// BlobManager
builder.Services.AddSingleton<BlobManager>();

// Managers
builder.Services.AddScoped<AdopterManager>();
builder.Services.AddScoped<LoginManager>();
builder.Services.AddScoped<ShelterManager>(); // si existe
builder.Services.AddScoped<AdminManager>();   // si existe

// Servicios MVC
builder.Services.AddControllersWithViews();

// Autenticación y autorización
builder.Services.AddAuthentication();
builder.Services.AddAuthorization();

// Configuración de sesión
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

// -----------------------------
// Construir aplicación
// -----------------------------
var app = builder.Build();

// -----------------------------
// Inicializar SeedData
// -----------------------------
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;

    try
    {
        await SeedData.InitialiseAsync(services);
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Error inicializando SeedData: {ex.Message}");
        throw;
    }
}

// -----------------------------
// Middlewares
// -----------------------------
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseSession(); // Muy importante: activar sesión antes de acceder a HttpContext.Session
app.UseAuthentication();
app.UseAuthorization();

// Rutas MVC
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}"
);

// -----------------------------
// Ejecutar aplicación
// -----------------------------
app.Run();






