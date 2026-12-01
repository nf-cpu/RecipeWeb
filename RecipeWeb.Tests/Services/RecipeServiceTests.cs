using AutoMapper;
using BLL;
using BLL.Exceptions;
using BLL.Services;
using DAL;
using DTO;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RecipeWeb.Tests.Services
{
    public class RecipeServiceTests
    {
        private readonly Mock<IRecipeRepository> _repo = new();
        private readonly Mock<ICategoryRepository> _categories = new();
        private readonly Mock<IImageService> _images = new();
        private readonly RecipeService _service;

        // xUnit יוצר מופע חדש של המחלקה לכל בדיקה, כך שהבנאי רץ מחדש
        // והבדיקות לא משפיעות זו על זו
        public RecipeServiceTests()
        {
            var config = new MapperConfiguration(
                cfg => cfg.AddProfile<MappingProfile>(),
                NullLoggerFactory.Instance);    
            
            IMapper mapper = config.CreateMapper();

            _service = new RecipeService(_repo.Object, _categories.Object, mapper, _images.Object);
        }

        private static Recipe MakeRecipe(int id, string title, int userId = 1) => new Recipe
        {
            Id = id,
            Title = title,
            UserId = userId,
            CategoryId = 1,
            Category = new Category { Id = 1, Name = "קינוחים" }
        };
        [Fact]
        public void GetAllRecipes_ReturnsDtosWithCategoryName()
        {
            _repo.Setup(r => r.GetAll())
                 .Returns(new List<Recipe> { MakeRecipe(1, "עוגה"), MakeRecipe(2, "פשטידה") });

            var result = _service.GetAllRecipes();

            Assert.Equal(2, result.Count);
            Assert.Equal("עוגה", result[0].Title);
            Assert.Equal("קינוחים", result[0].CategoryName);   // Flattening מ-Category.Name
        }
        [Fact]
        public void GetRecipeById_ThrowsNotFound_WhenRecipeDoesNotExist()
        {
            _repo.Setup(r => r.GetById(99)).Returns((Recipe?)null);

            var ex = Assert.Throws<NotFoundException>(() => _service.GetRecipeById(99));

            Assert.Contains("99", ex.Message);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(99)]
        public void AddRecipe_Throws_WhenCategoryDoesNotExist(int categoryId)
        {
            _categories.Setup(c => c.Exists(categoryId)).Returns(false);
            var dto = new RecipePostDto { Title = "עוגה", CategoryId = categoryId, UserId = 1 };

            Assert.Throws<BusinessRuleException>(() => _service.AddRecipe(dto));

            _repo.Verify(r => r.Add(It.IsAny<Recipe>()), Times.Never);
        }

        [Fact]
        public void AddRecipe_SavesRecipeAndReturnsDto_WhenCategoryExists()
        {
            var dto = new RecipePostDto { Title = "עוגה", CategoryId = 1, UserId = 1 };
            _categories.Setup(c => c.Exists(1)).Returns(true);

            // Add מחזירה void. ה-Id נקבע על ידי המסד, ובבדיקה מדמים אותו ב-Callback
            _repo.Setup(r => r.Add(It.IsAny<Recipe>()))
                 .Callback<Recipe>(r => r.Id = 7);

            var result = _service.AddRecipe(dto);

            Assert.Equal(7, result.Id);
            Assert.Equal("עוגה", result.Title);
            _repo.Verify(r => r.Add(It.Is<Recipe>(x => x.Title == "עוגה" && x.CategoryId == 1)), Times.Once);
        }

        [Fact]
        public void UpdateRecipe_UpdatesFields_ButKeepsIdAndOwner()
        {
            var existing = MakeRecipe(5, "ישן", userId: 1);
            _repo.Setup(r => r.GetById(5)).Returns(existing);

            var dto = new RecipeDTO { Id = 999, Title = "חדש", UserId = 2, CategoryId = 1 };

            _service.UpdateRecipe(5, dto);

            Assert.Equal("חדש", existing.Title);
            Assert.Equal(5, existing.Id);        // המזהה לא נדרס
            Assert.Equal(1, existing.UserId);    // אי אפשר להעביר מתכון למשתמש אחר
        }
    }
}
