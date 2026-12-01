using DAL;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RecipeWeb.Tests.Repositoiries
{
    public class RecipeRepositoryTests : IDisposable
    {
        private readonly SqliteConnection _connection;
        private readonly RecipesDB _context;
        private readonly RecipeRepository _repo;

        public RecipeRepositoryTests()
        {
            // המסד חי כל עוד החיבור פתוח
            _connection = new SqliteConnection("DataSource=:memory:");
            _connection.Open();

            var options = new DbContextOptionsBuilder<RecipesDB>()
                .UseSqlite(_connection)
                .Options;

            _context = new RecipesDB(options);
            _context.Database.EnsureCreated();//יוצר את הטבלאות במסד
            _repo = new RecipeRepository(_context);

            // מתכון חייב משתמש וקטגוריה קיימים (מפתחות זרים), ולכן מכניסים אותם מראש
            _context.Categories.Add(
                new Category { Id = 1, Name = "קינוחים", Description = "", Icon = "" });
            _context.Users.AddRange(
                new User { Id = 1, Mail = "a@test.com", Password = "x" },
                new User { Id = 2, Mail = "b@test.com", Password = "x" });
            _context.SaveChanges();
        }

        // כל שדות ה-string במתכון הם חובה במסד (NOT NULL), ולכן ממלאים את כולם
        private static Recipe MakeRecipe(string title, int userId) => new Recipe
        {
            Title = title,
            Ingredients = "-",
            Content = "-",
            PrepareTime = "-",
            Image = "",
            UserId = userId,
            CategoryId = 1
        };

        [Fact]
        public void GetByUser_ReturnsOnlyThatUsersRecipes()
        {
            // Arrange
            _context.Recipes.AddRange(
                MakeRecipe("פנקייק", userId: 1),
                MakeRecipe("שקשוקה", userId: 2),
                MakeRecipe("עוגה", userId: 1));
            _context.SaveChanges();

            // Act
            var result = _repo.GetByUser(1);

            // Assert
            Assert.Equal(2, result.Count);
            Assert.All(result, r => Assert.Equal(1, r.UserId));
        }
        [Fact]
        public void GetByUser_ReturnsEmpty_WhenUserHasNoRecipes()
        {
            _context.Recipes.Add(MakeRecipe("פנקייק", userId: 1));
            _context.SaveChanges();

            Assert.Empty(_repo.GetByUser(2));
        }
        public void Dispose()
        {
            _context.Dispose();
            _connection.Dispose();
        }
    }
}
