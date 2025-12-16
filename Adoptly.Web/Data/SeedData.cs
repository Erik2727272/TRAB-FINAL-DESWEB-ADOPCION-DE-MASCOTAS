using System.Text;
using Adoptly.Web.Managers;
using Adoptly.Web.Models;
using Adoptly.Web.Models.Enums;
using SimpleHashing.Net;
using Adoptly.Web.Utilities;

namespace Adoptly.Web.Data;

public static class SeedData
{
    private static readonly Random _random = new();
    private static readonly List<Shelter> _shelters = new();
    private static readonly int _petsPerShelter = 20;
    private static readonly ISimpleHash _simpleHash = new SimpleHash();

    private static readonly string _path = "wwwroot/assets/img/seed";
    private static readonly string _petContainer = "pet-profile-pictures";
    private static readonly string _shelterContainer = "shelter-profile-pictures";
    private static readonly string _adopterContainer = "adopter-profile-pictures";
    private static readonly string _adminContainer = "admin-profile-pictures";

    // ✅ CONTRASEÑA PARA TODOS LOS USUARIOS SEMBRADOS
    private static readonly string _pass = "Password123!";

    // ===============================
    // INITIALISE
    // ===============================
    public static async Task InitialiseAsync(IServiceProvider serviceProvider)
    {
        var context = serviceProvider.GetRequiredService<DataContext>();
        var blobManager = serviceProvider.GetRequiredService<BlobManager>();
        await InitialiseAsync(context, blobManager);
    }

    public static async Task InitialiseAsync(DataContext context, BlobManager blobManager)
    {
        // Evitar duplicar datos
        if (context.Logins.Any())
            return;

        // Limpiar blobs (opcional pero seguro)
        try
        {
            await Task.WhenAll(
                DeleteProfilePictures(_petContainer, blobManager),
                DeleteProfilePictures(_adopterContainer, blobManager),
                DeleteProfilePictures(_shelterContainer, blobManager),
                DeleteProfilePictures(_adminContainer, blobManager)
            );
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error al eliminar blobs: {ex.Message}");
        }

        // ===============================
        // LOGINS
        // ===============================
        var loginJohn = MakeLogin("john.smith@gmail.com");
        var loginShelter1 = MakeLogin("contact@friendsforever.com");
        var loginShelter2 = MakeLogin("adopt@secondchances.com");
        var loginAdmin = MakeLogin("admin@adoptly.com");
        var loginSally = MakeLogin("sally.rose@hotmail.com");
        var loginShelter3 = MakeLogin("rescue@hopefultails.com");

        context.Logins.AddRange(
            loginJohn,
            loginShelter1,
            loginShelter2,
            loginAdmin,
            loginSally,
            loginShelter3
        );

        context.SaveChanges();

        // ===============================
        // USERS
        // ===============================
        var adopter1 = new Adopter
        {
            LoginId = loginJohn.Id,
            Username = "JohnSmith88",
            FirstName = "John",
            LastName = "Smith",
            State = Utils.RandomEnum<State>()
        };

        var adopter2 = new Adopter
        {
            LoginId = loginSally.Id,
            Username = "SallyRose",
            FirstName = "Sally",
            LastName = "Rose",
            State = Utils.RandomEnum<State>()
        };

        var admin = new Admin
        {
            LoginId = loginAdmin.Id,
            Username = "AdminAdoptly",
            FirstName = "Admin",
            LastName = "System"
        };

        var shelter1 = new Shelter
        {
            LoginId = loginShelter1.Id,
            Username = "FriendsForever",
            Name = "Friends Forever",
            State = Utils.RandomEnum<State>()
        };

        var shelter2 = new Shelter
        {
            LoginId = loginShelter2.Id,
            Username = "SecondChances",
            Name = "Second Chances",
            State = Utils.RandomEnum<State>()
        };

        var shelter3 = new Shelter
        {
            LoginId = loginShelter3.Id,
            Username = "HopefulTails",
            Name = "Hopeful Tails",
            State = Utils.RandomEnum<State>()
        };

        context.Adopters.AddRange(adopter1, adopter2);
        context.Admins.Add(admin);
        context.Shelters.AddRange(shelter1, shelter2, shelter3);

        context.SaveChanges();
    }

    // ===============================
    // LOGIN (FIX CRÍTICO)
    // ===============================
    private static Login MakeLogin(string email)
    {
        return new Login
        {
            Email = email,
            Verified = true,
            DateCreated = DateTime.UtcNow.AddDays(-10),
            DateVerified = DateTime.UtcNow.AddDays(-9),
            PasswordHash = _simpleHash.Compute(_pass) // ✅ FIX REAL
        };
    }

    // ===============================
    // HELPERS
    // ===============================
    private static async Task DeleteProfilePictures(string container, BlobManager blobManager)
    {
        var blobs = await blobManager.ListBlobsAsync(container);
        foreach (var blob in blobs)
        {
            await blobManager.DeleteBlobAsync(blob, container);
        }
    }
}

