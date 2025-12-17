using ItalianRestorant.Data;
using ItalianRestorant.Models;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;


namespace ItalianRestoran
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            builder.Services.AddDbContext<ApplicationDBContext>(options => options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

            builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie(options =>
            {
                options.LoginPath = "/login";
                options.LogoutPath = "/logout";
            });
            builder.Services.AddAuthorization();

            var app = builder.Build();

            app.UseStaticFiles();
            app.UseAuthentication();
            app.UseAuthorization();

            //init db
            using (var scope = app.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<ApplicationDBContext>();
                db.Database.EnsureCreated();
                if (!db.Users.Any())
                {
                    db.Users.Add(new User
                    {
                        Username = "admin",
                        PasswordHash = "admin123",
                        IsAdmin = true
                    });
                    db.SaveChanges();
                }
                if (!db.Categories.Any())
                {
                    db.Categories.AddRange(
                        new Category
                        {
                            Name = "Піца",
                            Description = "Традиційна італійська піца на тонкому тісті",
                            ImageUrl = "https://images.unsplash.com/photo-1513104890138-7c749659a591?w=400"
                        },
                        new Category
                        {
                            Name = "Паста",
                            Description = "Свіжа паста з різними соусами",
                            ImageUrl = "https://images.unsplash.com/photo-1621996346565-e3dbc646d9a9?w=400"
                        },
                        new Category
                        {
                            Name = "Десерти",
                            Description = "Вишукані італійські десерти",
                            ImageUrl = "https://images.unsplash.com/photo-1488477181946-6428a0291777?w=400"
                        },
                        new Category
                        {
                            Name = "Напої",
                            Description = "Освіжаючі напої та кава",
                            ImageUrl = "https://images.unsplash.com/photo-1556679343-c7306c1976bc?w=400"
                        }
                    );
                    db.SaveChanges();
                }
                if (!db.MenuItems.Any())
                {
                    db.MenuItems.AddRange(
                        new MenuItem
                        {
                            Name = "Маргарита",
                            Description = "Томатний соус, моцарела, базилік, оливкова олія",
                            Price = 189,
                            ImageUrl = "https://images.unsplash.com/photo-1574071318508-1cdbab80d002?w=400",
                            CategoryId = 1,
                            IsAvailable = true
                        },
                        new MenuItem
                        {
                            Name = "Карбонара",
                            Description = "Спагетті, бекон, вершки, пармезан, яєчний жовток",
                            Price = 215,
                            ImageUrl = "https://images.unsplash.com/photo-1612874742237-6526221588e3?w=400",
                            CategoryId = 2,
                            IsAvailable = true
                        },
                        new MenuItem
                        {
                            Name = "Тірамісу",
                            Description = "Класичний італійський десерт з маскарпоне та кавою",
                            Price = 95,
                            ImageUrl = "https://images.unsplash.com/photo-1571877227200-a0d98ea607e9?w=400",
                            CategoryId = 3,
                            IsAvailable = true
                        }
                    );
                    db.SaveChanges();
                }
            }

            app.MapGet("/", async (ApplicationDBContext db) =>
            {
                var html = await File.ReadAllTextAsync("Pages/index.html");
                return Results.Content(html, "text/html");
            });

            app.MapGet("/api/categories", async (ApplicationDBContext db) =>
            {
                var categories = await db.Categories.ToListAsync();
                return Results.Json(categories);
            });

            app.MapGet("/api/menu-items", async (ApplicationDBContext db) =>
            {
                var menuItems = await db.MenuItems.Include(m => m.Category).Where(m => m.IsAvailable).ToListAsync();
                return Results.Json(menuItems);
            });

            app.MapGet("/login", async () =>
            {
                var html = await File.ReadAllTextAsync("Pages/login.html");
                return Results.Content(html, "text/html");
            });

            app.MapPost("/login", async (HttpContext context, ApplicationDBContext db) =>
            {
                var form = await context.Request.ReadFormAsync();
                var username = form["username"].ToString();
                var password = form["password"].ToString();

                var user = await db.Users.FirstOrDefaultAsync(u => u.Username == username);

                if (user != null && user.PasswordHash == password && user.IsAdmin)
                {
                    var claims = new[]
                    {
            new Claim(ClaimTypes.Name, username),
            new Claim(ClaimTypes.Role, "Admin")
                };

                    var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
                    var principal = new ClaimsPrincipal(identity);

                    await context.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal);

                    return Results.Redirect("/admin");
                }

                return Results.Redirect("/login");
            });

            app.MapGet("/logout", async (HttpContext context) =>
            {
                await context.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                return Results.Redirect("/");
            });

            app.MapGet("/admin", async (HttpContext context) =>
            {
                if (!context.User.Identity?.IsAuthenticated ?? true)
                    return Results.Redirect("/login");

                var html = await File.ReadAllTextAsync("Pages/admin.html");
                return Results.Content(html, "text/html");
            });

            app.MapGet("/api/admin/menu-items", async (ApplicationDBContext db) =>
            {
                var menuItems = await db.MenuItems.Include(m => m.Category).ToListAsync();
                return Results.Json(menuItems);
            });

            app.MapGet("/admin/add-item", async (HttpContext context) =>
            {
                if (!context.User.Identity?.IsAuthenticated ?? true)
                    return Results.Redirect("/login");
                var html = await File.ReadAllTextAsync("Pages/add-item.html");
                return Results.Content(html, "text/html");
            }).RequireAuthorization();

            app.MapPost("/admin/add-item", async (HttpContext context, ApplicationDBContext db) =>
            {
                if (!context.User.Identity?.IsAuthenticated ?? true)
                    return Results.Redirect("/login");

                var form = await context.Request.ReadFormAsync();

                var menuItem = new MenuItem
                {
                    Name = form["name"],
                    Description = form["description"],
                    Price = decimal.Parse(form["price"]),
                    ImageUrl = form["imageUrl"],
                    CategoryId = int.Parse(form["categoryId"]),
                    IsAvailable = true
                };

                db.MenuItems.Add(menuItem);

                return Results.Redirect("/admin");
            }).RequireAuthorization();

            app.MapGet("/admin/edit-item/{id}", async (int id, HttpContext context) =>
            {
                if (!context.User.Identity?.IsAuthenticated ?? true)
                    return Results.Redirect("/login");

                var html = await File.ReadAllTextAsync("Pages/edit-item.html");
                return Results.Content(html, "text/html");
            }).RequireAuthorization();

            app.MapGet("/api/menu-items/{id}", async (int id, ApplicationDBContext db) =>
            {
                var menuItem = await db.MenuItems.FindAsync(id);
                return Results.Json(menuItem);
            });

            app.MapPost("/admin/edit-item/{id}", async (int id, HttpContext context, ApplicationDBContext db) =>
            {
                if (!context.User.Identity?.IsAuthenticated ?? true)
                    return Results.Redirect("/login");

                var item = await db.MenuItems.FindAsync(id);
                if (item == null)
                    return Results.Redirect("/admin");

                var form = await context.Request.ReadFormAsync();

                item.Name = form["name"];
                item.Description = form["description"];
                item.Price = decimal.Parse(form["price"]);
                item.ImageUrl = form["imageUrl"];
                item.CategoryId = int.Parse(form["categoryId"]);
                await db.SaveChangesAsync();
                return Results.Redirect("/admin");
            }).RequireAuthorization();

            app.MapPost("/admin/delete-item{id}", async (int id, HttpContext context, ApplicationDBContext db) =>
            {
                if (!context.User.Identity?.IsAuthenticated ?? true)
                    return Results.Redirect("/login");

                var item = await db.MenuItems.FindAsync(id);
                if (item != null)
                {
                    db.MenuItems.Remove(item);
                    await db.SaveChangesAsync();
                }
                return Results.Redirect("/admin");

            }).RequireAuthorization();

            app.MapGet("/admin/add-category", async (HttpContext context) =>

            {

                if (!context.User.Identity?.IsAuthenticated ?? true)

                    return Results.Redirect("/login");

                var html = await File.ReadAllTextAsync("Pages/add-category.html");

                return Results.Content(html, "text/html");

            }).RequireAuthorization();

            app.MapPost("/admin/add-category", async (HttpContext context, ApplicationDBContext db) =>
            {
                if (!context.User.Identity?.IsAuthenticated ?? true)
                    return Results.Redirect("/login");

                var form = await context.Request.ReadFormAsync();

                var category = new Category
                {
                    Name = form["name"],
                    Description = form["description"],
                    ImageUrl = form["imageUrl"]
                };

                db.Categories.Add(category);
                await db.SaveChangesAsync();

                return Results.Redirect("/admin");
            }).RequireAuthorization();

            app.Run();
        }
    }
}
