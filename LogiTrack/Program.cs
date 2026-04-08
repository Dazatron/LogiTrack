
using LogiTrack.Models;
using LogiTrack.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Text;

namespace LogiTrack
{
    public class Program
    {
        public static async Task Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            builder.Services.AddDbContext<LogiTrackContext>(options =>
                options.UseSqlServer(
                    builder.Configuration.GetConnectionString("DefaultConnection"),
                    o => o.EnableRetryOnFailure()
                )
            );

            builder.Services.AddIdentity<ApplicationUser, IdentityRole>()
                .AddEntityFrameworkStores<LogiTrackContext>();

            builder.Services.AddScoped<TokenService>();

            builder.Services.Configure<JwtSettings>(builder.Configuration.GetSection("JwtSettings"));

            JwtSettings? jwtSettings = builder.Configuration.GetSection("JwtSettings").Get<JwtSettings>();

            builder.Services.AddControllers();

            builder.Services.AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
                options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
            })
                .AddJwtBearer(options =>
                {
                    options.TokenValidationParameters = new TokenValidationParameters
                    {
                        ValidateIssuer = true,
                        ValidateAudience = true,
                        ValidateLifetime = true,
                        ValidateIssuerSigningKey = true,
                        ValidIssuer = jwtSettings.Issuer,
                        ValidAudience = jwtSettings.Audience,
                        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings.Key))
                    };
                });

            builder.Services.AddAuthorization();

            builder.Services.AddMemoryCache();

            // Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
            builder.Services.AddOpenApi();

            var app = builder.Build();

            //seed roles
            using (var scope = app.Services.CreateScope())
            {
                await DbSeeder.SeedAsync(scope.ServiceProvider);
            }

            // Configure the HTTP request pipeline.
            if (app.Environment.IsDevelopment())
            {
                app.MapOpenApi();
            }

            app.UseHttpsRedirection();

            app.UseAuthentication();
            app.UseAuthorization();

            app.UseExceptionHandler("/error");

            app.MapControllers();

            app.Run();
        }

        public static class DbSeeder
        {
            public static async Task SeedAsync(IServiceProvider services)
            {
                var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
                var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();

                // 1️ Roles
                string[] roles = { "User", "Manager" };

                foreach (var role in roles)
                {
                    if (!await roleManager.RoleExistsAsync(role))
                    {
                        await roleManager.CreateAsync(new IdentityRole(role));
                    }
                }

                // 2️ Manager
                string managerEmail = "manager@logitrack.com";
                string managerPassword = "ManagerPassword123!";

                var manager = await userManager.FindByEmailAsync(managerEmail);

                if (manager == null)
                {
                    manager = new ApplicationUser
                    {
                        UserName = managerEmail,
                        Email = managerEmail
                    };

                    var result = await userManager.CreateAsync(manager, managerPassword);

                    if (!result.Succeeded)
                        throw new Exception($"Manager creation failed: {string.Join(", ", result.Errors.Select(e => e.Description))}");

                    await userManager.AddToRoleAsync(manager, "Manager");
                }

                // 3️ User
                string userEmail = "user@logitrack.com";
                string userPassword = "Password123!";

                var user = await userManager.FindByEmailAsync(userEmail);

                if (user == null)
                {
                    user = new ApplicationUser
                    {
                        UserName = userEmail,
                        Email = userEmail
                    };

                    var result = await userManager.CreateAsync(user, userPassword);

                    if (!result.Succeeded)
                        throw new Exception($"User creation failed: {string.Join(", ", result.Errors.Select(e => e.Description))}");

                    await userManager.AddToRoleAsync(user, "User");
                }
            }
        }
    }
}
