using Xunit;
using Moq;
using Microsoft.AspNetCore.Mvc;
using GymNetwork.Api.Controllers;
using GymNetwork.Api.Data;
using GymNetwork.Api.Models;
using GymNetwork.Api.Services;
using System.Collections.Generic;

namespace GymNetwork.Tests
{
    public class SubscriptionsControllerTests
    {
        private readonly Mock<IRepository<Subscription>> _mockSubRepo;
        private readonly Mock<IRepository<Member>> _mockMemberRepo;
        private readonly SubscriptionsController _controller;

        public SubscriptionsControllerTests()
        {
            _mockSubRepo = new Mock<IRepository<Subscription>>();
            _mockMemberRepo = new Mock<IRepository<Member>>();
            var service = new SubscriptionService();

            _controller = new SubscriptionsController(service, _mockSubRepo.Object, _mockMemberRepo.Object);
        }

        //  Неправильний тип підписки (число, якого немає в Enum)
        [Fact]
        public void Create_InvalidEnumType_ReturnsBadRequest()
        {
            var dto = new SubscriptionCreateDto { Type = 99 }; // Такого типу немає

            var result = _controller.CreateSubscription("1", dto);

            var badRequest = Assert.IsType<BadRequestObjectResult>(result);
            Assert.Contains("Некоректний тип", badRequest.Value.ToString());
        }

        // Неправильний тип підписки (текст)
        [Fact]
        public void Create_InvalidStringEnum_ReturnsBadRequest()
        {
            var dto = new SubscriptionCreateDto { Type = "SuperVip" }; // Такого типу немає

            var result = _controller.CreateSubscription("1", dto);

            var badRequest = Assert.IsType<BadRequestObjectResult>(result);
            Assert.Contains("Некоректний тип", badRequest.Value.ToString());
        }
    }
}