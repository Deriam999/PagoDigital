using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using PagoDigital.Data;
using PagoDigital.Models;
using PagoDigital.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews(opciones =>
{
    opciones.ModelBindingMessageProvider.SetValueMustBeANumberAccessor(
        campo => $"El campo {campo} debe ser un número válido.");
    opciones.ModelBindingMessageProvider.SetAttemptedValueIsInvalidAccessor(
        (valor, campo) => $"El valor '{valor}' no es válido para {campo}.");
});

// Base de datos: la cadena de conexión viene de User Secrets, nunca del código
var cadenaConexion = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("No se encontró la cadena de conexión 'DefaultConnection'.");

builder.Services.AddDbContext<AppDbContext>(opciones =>
    opciones.UseSqlServer(cadenaConexion));

// ASP.NET Core Identity con roles
builder.Services
    .AddIdentity<Usuario, IdentityRole>(opciones =>
    {
        // Política mínima de contraseña (RF-01)
        opciones.Password.RequiredLength = 8;
        opciones.Password.RequireDigit = true;
        opciones.Password.RequireLowercase = true;
        opciones.Password.RequireUppercase = true;
        opciones.Password.RequireNonAlphanumeric = false;

        // El correo es único (RF-01)
        opciones.User.RequireUniqueEmail = true;

        // Bloqueo temporal tras varios intentos fallidos de login
        opciones.Lockout.MaxFailedAccessAttempts = 5;
        opciones.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
        opciones.Lockout.AllowedForNewUsers = true;
    })
    .AddEntityFrameworkStores<AppDbContext>()
    .AddErrorDescriber<DescriptorErroresIdentity>();

// Cookie de sesión: a dónde enviar al usuario sin sesión o sin permiso
builder.Services.ConfigureApplicationCookie(opciones =>
{
    opciones.LoginPath = "/Autenticacion/Login";
    opciones.AccessDeniedPath = "/Autenticacion/AccesoDenegado";
    opciones.Cookie.HttpOnly = true;
    opciones.ExpireTimeSpan = TimeSpan.FromMinutes(30);
    opciones.SlidingExpiration = true;
});

// Inyección de dependencias de nuestros servicios
builder.Services.AddScoped<IRegistroService, RegistroService>();
builder.Services.AddScoped<ICuentaService, CuentaService>();
builder.Services.AddScoped<IRecargaService, RecargaService>();
builder.Services.AddScoped<ICobroService, CobroService>();
builder.Services.AddSingleton<IControlIntentosService, ControlIntentosService>();
builder.Services.AddScoped<IPagoService, PagoService>();
builder.Services.AddScoped<IReporteService, ReporteService>();

var app = builder.Build();

// Crea los roles Cliente y Conductor al iniciar la aplicación
using (var alcance = app.Services.CreateScope())
{
    await InicializadorDatos.CrearRolesAsync(alcance.ServiceProvider);
}

if (!app.Environment.IsDevelopment())
{
    // Muestra una página amigable para respuestas como 404 o 403 (en vez de una página en blanco)
    app.UseStatusCodePagesWithReExecute("/Home/CodigoEstado", "?codigo={0}");
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

// El orden importa: primero se identifica al usuario, luego se revisan sus permisos
app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();