using BLL.Services;
using DTO;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using RecipeWeb.Controllers;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;

namespace RecipeWeb.Tests.Controllers
{
    public class RecipesControllerTests
    {

        private readonly Mock<IRecipeService> _service = new();
        private readonly RecipesController _controller;

        public RecipesControllerTests()
        {
            _controller = new RecipesController(_service.Object);

            // Delete קורא ל-User.GetUserId(), שקורא את המזהה מהטוקן.
            // בבדיקה אין טוקן ואין בקשה, ולכן יוצרים משתמש מחובר מזויף עם מזהה 3
            var user = new ClaimsPrincipal(new ClaimsIdentity(
                new[] { new Claim(ClaimTypes.NameIdentifier, "3") }, "Test"));

            _controller.ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { User = user }
            };
        }

        [Fact]
        public void GetById_ReturnsOkWithRecipe_WhenRecipeExists()
        {
            var dto = new RecipeDTO { Id = 5, Title = "עוגה" };
            _service.Setup(s => s.GetRecipeById(5)).Returns(dto);

            var result = _controller.GetById(5);

            var ok = Assert.IsType<OkObjectResult>(result.Result);
            Assert.Equal(dto, ok.Value);
        }
    }
}
